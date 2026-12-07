using Basil.Protocol.Game.Stable.Models.Chat;
using Basil.Protocol.Irc;
using Basil.Protocol.Irc.Models;
using Basil.Tests.Shared.Clients.Irc;
using Basil.Tests.Shared.Clients.Rest;
using Basil.Tests.Shared.Clients.Stable;
using Basil.Tests.Support;

namespace Basil.Tests.Stories;

/// <summary>Signing in and waiting for chat, shared by the USR and CHAT stories.</summary>
internal static class StoryClients
{
	public const string Password = "SecretPass123!";

	public static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);

	// How long a message that must not come is waited for.
	public static readonly TimeSpan Quiet = TimeSpan.FromSeconds(1.5);

	private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(50);

	public static async Task<RestClient> SignInAsync(BasilHost host, HttpClient http, StableIdentity identity,
		CancellationToken ct)
	{
		var rest = host.CreateRestClient(http);
		(await rest.SignInAsync(identity.Name, identity.Password, ct)).Success.Should().BeTrue();
		return rest;
	}

	/// <summary>Signs in on the osu! client.</summary>
	/// <returns>The client and the id of its account.</returns>
	public static async Task<(StableClient Client, int UserId)> OnlineAsync(BasilHost host, HttpClient http,
		StableIdentity identity, CancellationToken ct)
	{
		var client = host.CreateStableClient(http, identity);
		var login = await client.LoginAsync(ct);
		login.Accepted.Should().BeTrue();
		return (client, login.UserId);
	}

	public static async Task<IrcClient> OnIrcAsync(BasilHost host, StableIdentity identity, CancellationToken ct)
	{
		var irc = host.CreateIrcClient(identity.Name, identity.Password);
		(await irc.ConnectAsync(Wait, ct)).Welcomed.Should().BeTrue();
		return irc;
	}

	/// <summary>Polls until a message with this text comes.</summary>
	/// <returns>The message, or <see langword="null" /> when none came within <paramref name="timeout" />.</returns>
	public static async Task<StableMessage?> ReceivedAsync(StableClient client, string text, CancellationToken ct,
		TimeSpan? timeout = null)
	{
		var wait = await client.PollUntilAsync<MessageReceived>(packet => packet.Message.Text == text, Interval,
			timeout ?? Wait, ct);
		return wait.Match?.Message;
	}

	/// <summary>
	/// Finds a packet in the answer to a request the client just sent, or polls for it. The server answers a request with
	/// what it queued for the client meanwhile, so a reply to the client's own action often comes in that answer.
	/// </summary>
	public static async Task<T?> AnsweredAsync<T>(StableClient client, StableExchange sent, Func<T, bool> match,
		CancellationToken ct) where T : StablePacket
	{
		return sent.Packets.OfType<T>().FirstOrDefault(match) ??
		       (await client.PollUntilAsync(match, Interval, Wait, ct)).Match;
	}

	/// <summary>Sends a PRIVMSG and returns the refusal numeric (4xx) it got, if any came.</summary>
	public static Task<IrcMessage?> PrivmsgRefusalAsync(IrcClient irc, string target, string text,
		CancellationToken ct, TimeSpan? timeout = null)
	{
		return irc.RequestAsync(new IrcMessage(IrcVerb.Privmsg, null, target, text),
			line => line.Command is ['4', _, _], timeout ?? Quiet, ct);
	}

	/// <summary>Registers a wait for a PRIVMSG with this text, before whatever sends it.</summary>
	public static IrcExpectation ExpectPrivmsg(IrcClient irc, string text)
	{
		return irc.Expect(line => line.Command == IrcVerb.Privmsg && line.Parameters.Count >= 2 &&
		                          line.Parameters[1] == text);
	}
}
