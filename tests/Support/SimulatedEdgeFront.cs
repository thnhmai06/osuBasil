using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace Basil.Tests.Support;

/// <summary>
/// Terminates TLS on random loopback ports and forwards HTTP and IRC traffic to the backend
/// with the client address attached via <c>X-Real-IP</c> or a PROXY protocol v1 header.
/// </summary>
public sealed class SimulatedEdgeFront : IAsyncDisposable
{
	private static readonly HashSet<string> NotCopied = new(StringComparer.OrdinalIgnoreCase)
	{
		"Connection", "Keep-Alive", "Transfer-Encoding", "Proxy-Connection", "Upgrade", "Content-Length", "Expect"
	};

	private static readonly HashSet<string> SetByEdge = new(StringComparer.OrdinalIgnoreCase)
	{
		"Host", "X-Real-IP", "X-Forwarded-Proto"
	};

	private readonly int _backendHttpPort;
	private readonly int _backendIrcPort;
	private readonly X509Certificate2 _certificate;
	private readonly TcpListener _httpListener;
	private readonly TcpListener _ircListener;
	private readonly CancellationTokenSource _cts = new();
	private readonly Lock _gate = new();
	private readonly List<Task> _tasks = [];
	private bool _disposing;

	private readonly HttpClient _invoker = new(new SocketsHttpHandler
	{
		AllowAutoRedirect = false,
		AutomaticDecompression = DecompressionMethods.None,
		UseCookies = false
	});

	/// <summary>
	/// Starts the HTTPS and IRC-over-TLS listeners for <paramref name="domain"/>.
	/// </summary>
	public SimulatedEdgeFront(int backendHttpPort, int backendIrcPort, string domain)
	{
		_backendHttpPort = backendHttpPort;
		_backendIrcPort = backendIrcPort;
		_certificate = CreateCertificate(domain);
		(_httpListener, var address) = CreateLoopbackListener();
		_ircListener = CreateLoopbackListener(address);
		LoopbackAddress = address.AddressFamily == AddressFamily.InterNetworkV6 ? "[::1]" : "127.0.0.1";
		TryTrack(() => AcceptLoopAsync(_httpListener, HandleHttpAsync));
		TryTrack(() => AcceptLoopAsync(_ircListener, HandleIrcAsync));
	}

	/// <summary>
	/// Loopback connect host (<c>[::1]</c> or <c>127.0.0.1</c>) bound by the edge listeners.
	/// </summary>
	public string LoopbackAddress { get; }

	/// <summary>
	/// Loopback port accepting HTTPS requests.
	/// </summary>
	public int HttpPort => ((IPEndPoint)_httpListener.LocalEndpoint).Port;

	/// <summary>
	/// Loopback port accepting IRC connections over TLS.
	/// </summary>
	public int IrcPort => ((IPEndPoint)_ircListener.LocalEndpoint).Port;

	/// <summary>
	/// Stops both listeners, waits for active connections to finish, and releases resources.
	/// </summary>
	public async ValueTask DisposeAsync()
	{
		Task[] tasks;
		lock (_gate)
		{
			_disposing = true;
			tasks = [.. _tasks];
		}

		await _cts.CancelAsync();
		_httpListener.Stop();
		_ircListener.Stop();
		await Task.WhenAll(tasks);
		_invoker.Dispose();
		_certificate.Dispose();
		_cts.Dispose();
	}

	private bool TryTrack(Func<Task> start)
	{
		lock (_gate)
		{
			if (_disposing)
				return false;
			_tasks.Add(start());
			return true;
		}
	}

	private static (TcpListener Listener, IPAddress Address) CreateLoopbackListener()
	{
		try
		{
			return (CreateLoopbackListener(IPAddress.IPv6Loopback), IPAddress.IPv6Loopback);
		}
		catch (SocketException)
		{
			return (CreateLoopbackListener(IPAddress.Loopback), IPAddress.Loopback);
		}
	}

	private static TcpListener CreateLoopbackListener(IPAddress address)
	{
		var listener = new TcpListener(address, 0);
		listener.Start();
		return listener;
	}

	private static IPAddress NormalizeAddress(IPAddress address)
		=> address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;

	private static X509Certificate2 CreateCertificate(string domain)
	{
		using var rsa = RSA.Create(2048);
		var request = new CertificateRequest("CN=localhost", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
		var san = new SubjectAlternativeNameBuilder();
		san.AddDnsName("localhost");
		san.AddDnsName($"*.{domain}");
		san.AddIpAddress(IPAddress.Loopback);
		san.AddIpAddress(IPAddress.IPv6Loopback);
		request.CertificateExtensions.Add(san.Build());
		request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid("1.3.6.1.5.5.7.3.1")], false));
		using var cert = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
		return X509CertificateLoader.LoadPkcs12(cert.Export(X509ContentType.Pfx), null);
	}

	private async Task AcceptLoopAsync(TcpListener listener, Func<TcpClient, Task> handle)
	{
		try
		{
			while (true)
			{
				var client = await listener.AcceptTcpClientAsync(_cts.Token);
				if (!TryTrack(() => handle(client)))
					client.Dispose();
			}
		}
		catch (Exception exception) when (exception is OperationCanceledException or ObjectDisposedException or SocketException)
		{
		}
	}

	private async Task HandleIrcAsync(TcpClient client)
	{
		using (client)
		{
			try
			{
				await using var ssl = new SslStream(client.GetStream());
				await ssl.AuthenticateAsServerAsync(_certificate, false, false);
				using var backend = new TcpClient { NoDelay = true };
				await backend.ConnectAsync(IPAddress.Loopback, _backendIrcPort, _cts.Token);
				var backendStream = backend.GetStream();
				var peer = (IPEndPoint)client.Client.RemoteEndPoint!;
				var sourceAddress = NormalizeAddress(peer.Address);
				var header = sourceAddress.AddressFamily == AddressFamily.InterNetworkV6
					? $"PROXY TCP6 {sourceAddress} ::1 {peer.Port} {IrcPort}\r\n"
					: $"PROXY TCP4 {sourceAddress} 127.0.0.1 {peer.Port} {IrcPort}\r\n";
				await backendStream.WriteAsync(Encoding.ASCII.GetBytes(header), _cts.Token);

				var clientToBackend = CopyHalfAsync(ssl, backendStream, () => backend.Client.Shutdown(SocketShutdown.Send), _cts.Token);
				var backendToClient = CopyHalfAsync(backendStream, ssl, null, _cts.Token);
				await Task.WhenAll(clientToBackend, backendToClient);
			}
			catch (Exception exception) when (IsConnectionEnd(exception))
			{
			}
		}
	}

	private static async Task CopyHalfAsync(Stream source, Stream destination, Action? onEnd, CancellationToken ct)
	{
		try
		{
			await source.CopyToAsync(destination, ct);
			await destination.FlushAsync(ct);
			onEnd?.Invoke();
		}
		catch (Exception exception) when (IsConnectionEnd(exception))
		{
		}
	}

	private async Task HandleHttpAsync(TcpClient client)
	{
		using (client)
		{
			try
			{
				await using var ssl = new SslStream(client.GetStream());
				await ssl.AuthenticateAsServerAsync(_certificate, false, false);
				var clientIp = NormalizeAddress(((IPEndPoint)client.Client.RemoteEndPoint!).Address).ToString();
				var input = new BufferedStream(ssl);
				try
				{
					while (await ReadLineAsync(input, _cts.Token) is { Length: > 0 } requestLine)
					{
						var headers = new List<(string Name, string Value)>();
						while (await ReadLineAsync(input, _cts.Token) is { Length: > 0 } line)
						{
							var colon = line.IndexOf(':');
							if (colon <= 0)
								continue;
							headers.Add((line[..colon], line[(colon + 1)..].Trim()));
						}

						if (HeaderValue(headers, "Expect")?.Contains("100-continue", StringComparison.OrdinalIgnoreCase) == true)
						{
							await ssl.WriteAsync("HTTP/1.1 100 Continue\r\n\r\n"u8.ToArray(), _cts.Token);
							await ssl.FlushAsync(_cts.Token);
						}

						var body = await ReadBodyAsync(input, headers, _cts.Token);
						var close = HeaderValue(headers, "Connection")?.Contains("close", StringComparison.OrdinalIgnoreCase) == true;
						await ForwardAsync(ssl, requestLine, headers, body, clientIp, close);
						if (close)
							break;
					}
				}
				catch (Exception exception) when (IsMalformedHttp(exception))
				{
					await ssl.WriteAsync("HTTP/1.1 400 Bad Request\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"u8.ToArray(), _cts.Token);
					await ssl.FlushAsync(_cts.Token);
				}
			}
			catch (Exception exception) when (IsConnectionEnd(exception))
			{
			}
		}
	}

	private async Task ForwardAsync(Stream output, string requestLine, List<(string Name, string Value)> headers,
		byte[]? body, string clientIp, bool close)
	{
		var parts = requestLine.Split(' ', 3);
		if (parts.Length < 3 || string.IsNullOrEmpty(parts[0]) || !parts[1].StartsWith('/'))
			throw new FormatException("Invalid HTTP request line.");

		using var request = new HttpRequestMessage(new HttpMethod(parts[0]), $"http://127.0.0.1:{_backendHttpPort}{parts[1]}")
		{
			Version = HttpVersion.Version11,
			Content = body is null ? null : new ByteArrayContent(body)
		};
		foreach (var (name, value) in headers)
		{
			if (NotCopied.Contains(name) || SetByEdge.Contains(name))
				continue;
			if (!request.Headers.TryAddWithoutValidation(name, value))
				request.Content?.Headers.TryAddWithoutValidation(name, value);
		}

		if (HeaderValue(headers, "Host") is { } host)
			request.Headers.Host = host;
		request.Headers.TryAddWithoutValidation("X-Real-IP", clientIp);
		request.Headers.TryAddWithoutValidation("X-Forwarded-Proto", "https");

		using var response = await _invoker.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, _cts.Token);
		var length = response.Content.Headers.ContentLength;
		var noBody = request.Method == HttpMethod.Head
		             || response.StatusCode is HttpStatusCode.NoContent or HttpStatusCode.NotModified;

		var head = new StringBuilder($"HTTP/1.1 {(int)response.StatusCode} {response.ReasonPhrase}\r\n");
		foreach (var (name, values) in response.Headers.Concat(response.Content.Headers))
		{
			if (NotCopied.Contains(name))
				continue;
			foreach (var value in values)
				head.Append($"{name}: {value}\r\n");
		}

		if (length is not null)
			head.Append($"Content-Length: {length}\r\n");
		else if (!noBody)
			head.Append("Transfer-Encoding: chunked\r\n");
		if (close)
			head.Append("Connection: close\r\n");
		head.Append("\r\n");
		await output.WriteAsync(Encoding.Latin1.GetBytes(head.ToString()), _cts.Token);

		if (!noBody)
		{
			await using var content = await response.Content.ReadAsStreamAsync(_cts.Token);
			if (length is not null)
				await content.CopyToAsync(output, _cts.Token);
			else
				await CopyChunkedAsync(content, output, _cts.Token);
		}

		await output.FlushAsync(_cts.Token);
	}

	private static async Task CopyChunkedAsync(Stream source, Stream output, CancellationToken ct)
	{
		var buffer = new byte[8192];
		int read;
		while ((read = await source.ReadAsync(buffer, ct)) > 0)
		{
			await output.WriteAsync(Encoding.ASCII.GetBytes($"{read:X}\r\n"), ct);
			await output.WriteAsync(buffer.AsMemory(0, read), ct);
			await output.WriteAsync("\r\n"u8.ToArray(), ct);
			await output.FlushAsync(ct);
		}

		await output.WriteAsync("0\r\n\r\n"u8.ToArray(), ct);
	}

	private static async Task<byte[]?> ReadBodyAsync(Stream input, List<(string Name, string Value)> headers, CancellationToken ct)
	{
		if (HeaderValue(headers, "Transfer-Encoding")?.Contains("chunked", StringComparison.OrdinalIgnoreCase) == true)
		{
			using var body = new MemoryStream();
			while (true)
			{
				var sizeLine = await ReadLineAsync(input, ct) ?? throw new EndOfStreamException("Unexpected end of chunked stream.");
				var size = Convert.ToInt32(sizeLine.Split(';')[0].Trim(), 16);
				if (size < 0)
					throw new FormatException("Negative chunk size.");
				if (size == 0)
					break;
				var chunk = new byte[size];
				await input.ReadExactlyAsync(chunk, ct);
				body.Write(chunk);
				if (await ReadLineAsync(input, ct) is null)
					throw new EndOfStreamException("Unexpected end of chunk trailer.");
			}

			while (await ReadLineAsync(input, ct) is { Length: > 0 })
			{
			}

			return body.ToArray();
		}

		if (!int.TryParse(HeaderValue(headers, "Content-Length"), out var length) || length <= 0)
			return null;
		var data = new byte[length];
		await input.ReadExactlyAsync(data, ct);
		return data;
	}

	private static string? HeaderValue(List<(string Name, string Value)> headers, string name)
		=> headers.FirstOrDefault(header => header.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).Value;

	private static async Task<string?> ReadLineAsync(Stream input, CancellationToken ct)
	{
		var bytes = new List<byte>();
		var one = new byte[1];
		while (await input.ReadAsync(one, ct) == 1)
		{
			if (one[0] == '\n')
				return Encoding.Latin1.GetString(bytes.ToArray()).TrimEnd('\r');
			bytes.Add(one[0]);
		}

		return null;
	}

	private static bool IsMalformedHttp(Exception exception)
		=> exception is FormatException or OverflowException or ArgumentException or UriFormatException or EndOfStreamException;

	private static bool IsConnectionEnd(Exception exception)
		=> exception is OperationCanceledException or ObjectDisposedException or IOException or SocketException
			or AuthenticationException or HttpRequestException;
}
