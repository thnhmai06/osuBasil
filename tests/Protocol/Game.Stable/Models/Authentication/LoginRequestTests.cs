using System.Text;
using Basil.Domain.Client;
using Basil.Protocol.Game.Stable.Models.Authentication;

namespace Basil.Protocol.Game.Stable.Tests.Models.Authentication;

public sealed class LoginRequestTests
{
	private const string ValidFingerprintText =
		"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa:1.2.3.:bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb:" +
		"cccccccccccccccccccccccccccccccc:dddddddddddddddddddddddddddddddd:";

	// bancho.py's case with its hash fields replaced by 32-digit hex values, because Basil keeps them as MD5 hashes:
	// path hash a…, adapters hash b…, uninstall hash c…, disk signature hash d….
	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source",
		"bancho.py tests/unit/api/domains/cho_test.py::test_parse_login_data_handles_protocol_trailing_newline")]
	public void BP_57_Parse_ReadsEveryFieldOfBodyEndingWithNewline()
	{
		var request = LoginRequest.Parse(
			"cmyui\n"u8 +
			"password-md5\n"u8 +
			"b20230814.2cuttingedge|-5|1|"u8 +
			"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa:1.2.3.:bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb:"u8 +
			"cccccccccccccccccccccccccccccccc:dddddddddddddddddddddddddddddddd:|1\n"u8);

		request.Username.Should().Be("cmyui");
		request.PasswordMd5.Should().Be("password-md5");
		request.OsuVersion.Should().Be(new OsuVersion(new DateOnly(2023, 8, 14), 2, OsuVersionStream.CuttingEdge));
		request.UtcOffset.Should().Be(-5);
		request.DisplayCity.Should().BeTrue();
		request.BlockNonFriendDms.Should().BeTrue();
		request.Fingerprint.PathHash.HashValue.Should().Be("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa");
		request.Fingerprint.NetworkAdapters.Adapters.Should().Be("1.2.3.");
		request.Fingerprint.NetworkAdapters.Hash.HashValue.Should().Be("bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb");
		request.Fingerprint.UninstallHash.HashValue.Should().Be("cccccccccccccccccccccccccccccccc");
		request.Fingerprint.DiskSignatureHash.HashValue.Should().Be("dddddddddddddddddddddddddddddddd");
	}

	[Fact]
	[Trait("Story", "U5")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "LoginRequest")]
	public void LR_PB_01_ParseSpan_ValidUtf8Bytes_ReturnsLoginRequest()
	{
		var body = Encoding.UTF8.GetBytes(BuildBody());

		var request = LoginRequest.Parse(body.AsSpan());

		request.Username.Should().Be("cmyui");
		request.PasswordMd5.Should().Be("password-md5");
		request.OsuVersion.Should().Be(new OsuVersion(new DateOnly(2023, 8, 14), 2, OsuVersionStream.CuttingEdge));
		request.UtcOffset.Should().Be(-5);
		request.DisplayCity.Should().BeTrue();
		request.BlockNonFriendDms.Should().BeTrue();
		AssertFingerprint(request.Fingerprint);
	}

	[Fact]
	[Trait("Story", "U5")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "LoginRequest")]
	public void LR_PB_02_ParseSpan_InvalidUtf8Bytes_ThrowsFormatException()
	{
		byte[] body =
		[
			.. "cmyui"u8, 0xFF, 0xFE,
			.. Encoding.ASCII.GetBytes($"\npassword-md5\n20240102|0|1|{ValidFingerprintText}|1\n")
		];

		var act = () => LoginRequest.Parse(body.AsSpan());

		act.Should().Throw<FormatException>().WithInnerException<DecoderFallbackException>();
	}

	[Fact]
	[Trait("Story", "U5")]
	[Trait("Technique", "Branch")]
	[Trait("Source", "LoginRequest")]
	public void LR_PB_03_ParseSpan_ValidUtf8ButMalformedBody_ThrowsFormatExceptionWithoutDecoderFallback()
	{
		var body = "cmyui\npassword-md5"u8.ToArray();

		var act = () => LoginRequest.Parse(body);

		act.Should().Throw<FormatException>().Which.InnerException.Should().BeNull();
	}

	[Fact]
	[Trait("Story", "U5")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "LoginRequest")]
	public void LR_PS_01_ParseString_ValidBodyWithTrailingNewline_ReturnsLoginRequest()
	{
		var body = BuildBody(thirdLine: $"20240102|+7|1|{ValidFingerprintText}|1", suffix: "\n\n");

		var request = LoginRequest.Parse(body);

		request.Username.Should().Be("cmyui");
		request.PasswordMd5.Should().Be("password-md5");
		request.OsuVersion.Should().Be(new OsuVersion(new DateOnly(2024, 1, 2), null, OsuVersionStream.Stable));
		request.UtcOffset.Should().Be(7);
		request.DisplayCity.Should().BeTrue();
		request.BlockNonFriendDms.Should().BeTrue();
		AssertFingerprint(request.Fingerprint);
	}

	[Theory]
	[Trait("Story", "U5")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "LoginRequest")]
	[InlineData("")]
	[InlineData("cmyui\npassword-md5")]
	[InlineData("cmyui\npassword-md5\n")]
	public void LR_PS_02_ParseString_LineCountNotEqualThree_ThrowsFormatException(string body)
	{
		var act = () => LoginRequest.Parse(body);

		act.Should().Throw<FormatException>();
	}

	[Theory]
	[Trait("Story", "U5")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "LoginRequest")]
	[InlineData("20240102")]
	[InlineData($"20240102|0|1|{ValidFingerprintText}")]
	public void LR_PS_03_ParseString_FieldCountNotEqualFive_ThrowsFormatException(string thirdLine)
	{
		var body = BuildBody(thirdLine: thirdLine);

		var act = () => LoginRequest.Parse(body);

		act.Should().Throw<FormatException>();
	}

	[Theory]
	[Trait("Story", "U5")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "LoginRequest")]
	[InlineData("abc")]
	[InlineData(" 5")]
	[InlineData("")]
	public void LR_PS_04_ParseString_InvalidUtcOffset_ThrowsFormatException(string utcOffset)
	{
		var body = BuildBody(thirdLine: $"20240102|{utcOffset}|1|{ValidFingerprintText}|1");

		var act = () => LoginRequest.Parse(body);

		act.Should().Throw<FormatException>();
	}

	[Fact]
	[Trait("Story", "U5")]
	[Trait("Technique", "Branch")]
	[Trait("Source", "LoginRequest")]
	public void LR_BR_01_ParseString_ZeroBooleanFlagsAndZeroUtcOffset_ReturnsFalseFlags()
	{
		var body = BuildBody(thirdLine: $"20240102|0|0|{ValidFingerprintText}|0");

		var request = LoginRequest.Parse(body);

		request.UtcOffset.Should().Be(0);
		request.DisplayCity.Should().BeFalse();
		request.BlockNonFriendDms.Should().BeFalse();
	}

	[Fact]
	[Trait("Story", "U5")]
	[Trait("Technique", "Branch")]
	[Trait("Source", "LoginRequest")]
	public void LR_BR_02_ParseString_ExtraPipeBeyondFiveFields_KeepsFifthFieldWithTrailingSegment()
	{
		var body = BuildBody(thirdLine: $"20240102|0|1|{ValidFingerprintText}|1|extra");

		var request = LoginRequest.Parse(body);

		request.DisplayCity.Should().BeTrue();
		request.BlockNonFriendDms.Should().BeFalse();
	}

	[Fact]
	[Trait("Story", "U5")]
	[Trait("Technique", "Branch")]
	[Trait("Source", "LoginRequest")]
	public void LR_BR_03_ParseString_InvalidOsuVersionField_ThrowsFormatException()
	{
		var body = BuildBody(thirdLine: $"not-a-build|0|1|{ValidFingerprintText}|1");

		var act = () => LoginRequest.Parse(body);

		act.Should().Throw<FormatException>();
	}

	[Fact]
	[Trait("Story", "U5")]
	[Trait("Technique", "Branch")]
	[Trait("Source", "LoginRequest")]
	public void LR_BR_04_ParseString_InvalidFingerprintField_ThrowsFormatException()
	{
		var body = BuildBody(thirdLine: "20240102|0|1|bad-fingerprint|1");

		var act = () => LoginRequest.Parse(body);

		act.Should().Throw<FormatException>();
	}

	[Fact]
	[Trait("Story", "U5")]
	[Trait("Technique", "Branch")]
	[Trait("Source", "LoginRequest")]
	public void LR_BR_05_ParseString_FingerprintWithoutTrailingColon_ThrowsFormatException()
	{
		var body = BuildBody(thirdLine: $"20240102|0|1|{ValidFingerprintText.TrimEnd(':')}|1");

		var act = () => LoginRequest.Parse(body);

		act.Should().Throw<FormatException>();
	}

	private static string BuildBody(
		string username = "cmyui",
		string passwordMd5 = "password-md5",
		string thirdLine = $"b20230814.2cuttingedge|-5|1|{ValidFingerprintText}|1",
		string suffix = "\n")
	{
		return $"{username}\n{passwordMd5}\n{thirdLine}{suffix}";
	}

	private static void AssertFingerprint(ClientFingerprint fingerprint)
	{
		fingerprint.PathHash.HashValue.Should().Be("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa");
		fingerprint.NetworkAdapters.Adapters.Should().Be("1.2.3.");
		fingerprint.NetworkAdapters.Hash.HashValue.Should().Be("bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb");
		fingerprint.UninstallHash.HashValue.Should().Be("cccccccccccccccccccccccccccccccc");
		fingerprint.DiskSignatureHash.HashValue.Should().Be("dddddddddddddddddddddddddddddddd");
	}
}
