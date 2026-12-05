using System.Net;
using System.Text;

namespace Basil.Protocol.Irc.Tests;

public sealed class ProxyProtocolTests
{
	[Theory]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "ProxyProtocol")]
	[InlineData("\r\n")]
	[InlineData("PROXY TCP4 203.0.113.10 10.0.0.5 54321 6697\r\n")]
	public void PP_IC_01_IsComplete_ValidCrLfSuffix_ReturnsTrue(string raw)
	{
		AssertIsComplete(raw, true, "PP-IC-01");
	}

	[Theory]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "ProxyProtocol")]
	[InlineData("")]
	[InlineData("\n")]
	public void PP_IC_02_IsComplete_LengthBelowTwo_ReturnsFalse(string raw)
	{
		AssertIsComplete(raw, false, "PP-IC-02");
	}

	[Theory]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "ProxyProtocol")]
	[InlineData("ab")]
	[InlineData("a\n")]
	public void PP_IC_03_IsComplete_SecondLastByteNotCr_ReturnsFalse(string raw)
	{
		AssertIsComplete(raw, false, "PP-IC-03");
	}

	[Theory]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "ProxyProtocol")]
	[InlineData("\r\r")]
	[InlineData("PROXY\rx")]
	public void PP_IC_04_IsComplete_LastByteNotLf_ReturnsFalse(string raw)
	{
		AssertIsComplete(raw, false, "PP-IC-04");
	}

	[Theory]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "ProxyProtocol")]
	[InlineData("PROXY TCP4 203.0.113.10 10.0.0.5 54321 6697\r\n", "203.0.113.10")]
	[InlineData("PROXY TCP4 127.0.0.1 127.0.0.1 0 65535\r\n", "127.0.0.1")]
	public void PP_TP_01_TryParse_ValidTcp4Header_ReturnsTrueAndSource(string raw, string expectedSource)
	{
		AssertValidTryParse(raw, expectedSource, "PP-TP-01");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "ProxyProtocol")]
	public void PP_TP_02_TryParse_ValidTcp6Header_ReturnsTrueAndSource()
	{
		AssertValidTryParse("PROXY TCP6 2001:db8::1 2001:db8::2 4444 6697\r\n", "2001:db8::1", "PP-TP-02");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "ProxyProtocol")]
	public void PP_TP_02_TryParse_Tcp6AtExactMaxLength107_ReturnsTrueAndSource()
	{
		const string raw = "PROXY TCP6 0000:0000:0000:0000:0000:ffff:192.168.10.10 0000:0000:0000:0000:0000:ffff:10.0.0.10 1234 65535\r\n";
		raw.Length.Should().Be(ProxyProtocol.MaxLength);

		AssertValidTryParse(raw, "::ffff:192.168.10.10", "PP-TP-02");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "ProxyProtocol")]
	public void PP_TP_03_TryParse_HeaderOverMaxLength107_ReturnsFalseAndNone()
	{
		var raw = "PROXY TCP4 127.0.0.1 127.0.0.1 80 " + new string('9', 72) + "\r\n";
		raw.Length.Should().Be(ProxyProtocol.MaxLength + 1);

		AssertInvalidTryParse(raw, "PP-TP-03");
	}

	[Theory]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "ProxyProtocol")]
	[InlineData("PROXY TCP4 203.0.113.10 10.0.0.5 80 443\n")]
	[InlineData("PROXY TCP4 203.0.113.10 10.0.0.5 80 443")]
	public void PP_TP_04_TryParse_MissingCrLf_ReturnsFalseAndNone(string raw)
	{
		AssertInvalidTryParse(raw, "PP-TP-04");
	}

	[Theory]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "ProxyProtocol")]
	[InlineData("PROXY TCP4 203.0.113.10 10.0.0.5 80\r\n")]
	[InlineData("PROXY TCP4 203.0.113.10 10.0.0.5 80 443 extra\r\n")]
	public void PP_TP_05_TryParse_UnexpectedPartCount_ReturnsFalseAndNone(string raw)
	{
		AssertInvalidTryParse(raw, "PP-TP-05");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "ProxyProtocol")]
	public void PP_TP_06_TryParse_WrongProtocolPrefix_ReturnsFalseAndNone()
	{
		AssertInvalidTryParse("HELLO TCP4 203.0.113.10 10.0.0.5 80 443\r\n", "PP-TP-06");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "ProxyProtocol")]
	public void PP_TP_07_TryParse_UnsupportedAddressFamily_ReturnsFalseAndNone()
	{
		AssertInvalidTryParse("PROXY UNKNOWN 203.0.113.10 10.0.0.5 80 443\r\n", "PP-TP-07");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "ProxyProtocol")]
	public void PP_TP_08_TryParse_InvalidSourceAddress_ReturnsFalseAndNone()
	{
		AssertInvalidTryParse("PROXY TCP4 not-an-ip 10.0.0.5 80 6697\r\n", "PP-TP-08");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "ProxyProtocol")]
	public void PP_TP_09_TryParse_Tcp4WithIpv6SourceAddress_ReturnsFalseAndNone()
	{
		AssertInvalidTryParse("PROXY TCP4 2001:db8::1 10.0.0.5 80 6697\r\n", "PP-TP-09");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "ProxyProtocol")]
	public void PP_TP_10_TryParse_InvalidDestinationAddress_ReturnsFalseAndNone()
	{
		AssertInvalidTryParse("PROXY TCP4 203.0.113.10 not-an-ip 80 6697\r\n", "PP-TP-10");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "ProxyProtocol")]
	public void PP_TP_11_TryParse_Tcp4WithIpv6DestinationAddress_ReturnsFalseAndNone()
	{
		AssertInvalidTryParse("PROXY TCP4 203.0.113.10 2001:db8::2 80 6697\r\n", "PP-TP-11");
	}

	[Theory]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "ProxyProtocol")]
	[InlineData("PROXY TCP4 203.0.113.10 10.0.0.5 65536 6697\r\n")]
	[InlineData("PROXY TCP4 203.0.113.10 10.0.0.5 abc 6697\r\n")]
	public void PP_TP_12_TryParse_InvalidSourcePort_ReturnsFalseAndNone(string raw)
	{
		AssertInvalidTryParse(raw, "PP-TP-12");
	}

	[Theory]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "ProxyProtocol")]
	[InlineData("PROXY TCP4 203.0.113.10 10.0.0.5 80 -1\r\n")]
	[InlineData("PROXY TCP4 203.0.113.10 10.0.0.5 80 65536\r\n")]
	public void PP_TP_13_TryParse_InvalidDestinationPort_ReturnsFalseAndNone(string raw)
	{
		AssertInvalidTryParse(raw, "PP-TP-13");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "DFT")]
	[Trait("Source", "ProxyProtocol")]
	public void PP_DU_36_TryParse_Tcp6WithIpv4SourceAddress_ReturnsFalseAndNone()
	{
		AssertInvalidTryParse("PROXY TCP6 203.0.113.10 2001:db8::2 4444 6697\r\n", "PP-DU-36");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "DFT")]
	[Trait("Source", "ProxyProtocol")]
	public void PP_DU_38_TryParse_Tcp6WithIpv4DestinationAddress_ReturnsFalseAndNone()
	{
		AssertInvalidTryParse("PROXY TCP6 2001:db8::1 10.0.0.5 4444 6697\r\n", "PP-DU-38");
	}

	private static void AssertIsComplete(string raw, bool expected, string caseId)
	{
		var bytes = Encoding.ASCII.GetBytes(raw);

		ProxyProtocol.IsComplete(bytes).Should().Be(expected, caseId);
	}

	private static void AssertValidTryParse(string raw, string expectedSource, string caseId)
	{
		var header = Encoding.ASCII.GetBytes(raw);

		var parsed = ProxyProtocol.TryParse(header, out var source);

		parsed.Should().BeTrue(caseId);
		source.Should().Be(IPAddress.Parse(expectedSource), caseId);
	}

	private static void AssertInvalidTryParse(string raw, string caseId)
	{
		var header = Encoding.ASCII.GetBytes(raw);

		var parsed = ProxyProtocol.TryParse(header, out var source);

		parsed.Should().BeFalse(caseId);
		source.Should().Be(IPAddress.None, caseId);
	}
}
