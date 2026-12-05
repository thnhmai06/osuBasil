using System.Text;

namespace Basil.Protocol.Irc.Tests;

public sealed class IrcLinesTests
{
	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Source", "RFC 1459 2.3; IRCv3 message-tags")]
	[InlineData("BB-01", 509, true)]
	[InlineData("BB-02", 510, true)]
	[InlineData("BB-03", 511, false)]
	[InlineData("BB-04", 512, false)]
	[InlineData("BB-05", 513, false)]
	public async Task BB_01_To_05_ReadAndBodyBytes_MeasuresUntaggedBodyAgainstRfc512WireLimit(
		string caseId, int bodyLength, bool fitsRfc512WireWithCrLf)
	{
		var body = new string('a', bodyLength);
		await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(body + "\r\n"));

		var lines = await ReadAllAsync(stream);

		lines.Should().Equal([body], caseId);
		IrcLines.BodyBytes(lines[0]!).Should().Be(bodyLength, caseId);
		(IrcLines.BodyBytes(lines[0]!) + IrcWire.LineEnd.Length <= IrcWire.MaxBodyBytes)
			.Should().Be(fitsRfc512WireWithCrLf, caseId);
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Source", "IRCv3 message-tags")]
	[InlineData("BB-06", "@a=b ", 510, 510)]
	[InlineData("BB-06", "@tag1=val1;tag2=val2 ", 0, 0)]
	[InlineData("BB-06", "@ ", 0, 0)]
	[InlineData("BB-06", "@tagWithoutSpace", 0, 16)]
	public void BB_06_BodyBytes_WithAndWithoutTagPrefix_MeasuresBodyOnly(
		string caseId, string prefix, int bodyLength, int expectedBytes)
	{
		var line = prefix + new string('x', bodyLength);

		IrcLines.BodyBytes(line).Should().Be(expectedBytes, caseId);
	}

	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Source", "IRCv3 message-tags")]
	public async Task BB_07_ReadAsync_MaxTagPlus510BodyWithCrLfTotal8703Bytes_ReturnsCompleteLine()
	{
		var tagPrefix = "@" + new string('t', IrcWire.MaxTagBytes - 2) + " ";
		var body = new string('b', 510);
		tagPrefix.Length.Should().Be(IrcWire.MaxTagBytes);

		var wire = Encoding.UTF8.GetBytes(tagPrefix + body + "\r\n");
		wire.Length.Should().Be(IrcWire.MaxLineBytes);
		await using var stream = new MemoryStream(wire);

		var lines = await ReadAllAsync(stream);

		lines.Should().Equal([tagPrefix + body], "BB-07");
		IrcLines.BodyBytes(lines[0]!).Should().Be(510, "BB-07");
	}

	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Source", "IRCv3 message-tags")]
	[Trait("Finding", "F-U2-03")]
	public async Task BB_07_ReadAsync_LineTotal8704WireBytesIncludingCrLf_ReturnsNullOverflow()
	{
		var payload = new string('x', IrcWire.MaxLineBytes - 1);
		var wire = Encoding.UTF8.GetBytes(payload + "\r\n");
		wire.Length.Should().Be(IrcWire.MaxLineBytes + 1);
		await using var stream = new MemoryStream(wire);

		var lines = await ReadAllAsync(stream);

		lines.Should().Equal([null], "8702 + CRLF = 8704 wire bytes exceeds 8703");
	}

	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Source", "IRCv3 message-tags; IrcWire.MaxLineBytes")]
	public async Task BB_08_ReadAsync_LineExceeding8703PayloadBytes_ReturnsNullAndReadsNextLine()
	{
		var oversized = new string('x', IrcWire.MaxLineBytes + 1) + "\r\nPING :ok\r\n";
		await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(oversized));

		var lines = await ReadAllAsync(stream);

		lines.Should().Equal([null, "PING :ok"], "BB-08");
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Source", "RFC 1459; UTF-8 IRCv3")]
	[InlineData("BB-09", 170, 510)]
	[InlineData("BB-10", 171, 513)]
	public async Task BB_09_To_10_ReadAndBodyBytes_MultiByteUtf8_CountsUtf8BytesNotCharLength(
		string caseId, int runeCount, int expectedUtf8Bytes)
	{
		var body = new string('ệ', runeCount);
		body.Length.Should().Be(runeCount);
		await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(body + "\r\n"));

		var lines = await ReadAllAsync(stream);

		lines.Should().Equal([body], caseId);
		IrcLines.BodyBytes(lines[0]!).Should().Be(expectedUtf8Bytes, caseId);
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", "RFC 1459 2.3")]
	public async Task ReadAsync_CrLfBareLfEmptyLinesAndChunkedReads_SplitsCleanly()
	{
		var raw = Encoding.UTF8.GetBytes("PING :1\r\n\r\nPRIVMSG #osu :hi\nmid\rchar\r\nTRAILING_NO_LF");
		await using var stream = new SingleByteReadStream(raw);

		var lines = await ReadAllAsync(stream);

		lines.Should().Equal("PING :1", "", "PRIVMSG #osu :hi", "mid\rchar");
	}

	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Source", "IrcLines contract")]
	public async Task ReadAsync_LineSpanningMultipleInternal4096ByteReads_PreservesFullContent()
	{
		var longTaggedLine = "@" + new string('a', 4998) + " PING";
		await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(longTaggedLine + "\r\n"));

		var lines = await ReadAllAsync(stream);

		lines.Should().Equal([longTaggedLine]);
	}

	private static async Task<List<string?>> ReadAllAsync(Stream stream)
	{
		var results = new List<string?>();
		await foreach (var line in IrcLines.ReadAsync(stream, TestContext.Current.CancellationToken))
			results.Add(line);
		return results;
	}

	private sealed class SingleByteReadStream(byte[] data) : Stream
	{
		private int _position;

		public override bool CanRead => true;
		public override bool CanSeek => false;
		public override bool CanWrite => false;
		public override long Length => data.Length;
		public override long Position { get => _position; set => throw new NotSupportedException(); }

		public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
		{
			cancellationToken.ThrowIfCancellationRequested();
			if (_position >= data.Length || buffer.Length == 0)
				return ValueTask.FromResult(0);

			buffer.Span[0] = data[_position++];
			return ValueTask.FromResult(1);
		}

		public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
		public override void Flush() => throw new NotSupportedException();
		public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
		public override void SetLength(long value) => throw new NotSupportedException();
		public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
	}
}
