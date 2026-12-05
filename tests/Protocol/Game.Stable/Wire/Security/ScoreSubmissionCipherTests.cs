using System.Text;
using Basil.Protocol.Game.Stable.Wire.Security;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Engines;
using Org.BouncyCastle.Crypto.Modes;
using Org.BouncyCastle.Crypto.Paddings;
using Org.BouncyCastle.Crypto.Parameters;

namespace Basil.Protocol.Game.Stable.Tests.Wire.Security;

public sealed class ScoreSubmissionCipherTests
{
	private const string SampleScoreText =
		"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa:cmyui:online-checksum:300:25:5:50:10:2:987654:512:" +
		"True:SH:136:True:0:240102030405:20240102       ";

	private static readonly byte[] ValidIv = [.. Enumerable.Range(0, 32).Select(i => (byte)i)];

	[Fact]
	[Trait("Story", "U5")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "ScoreSubmissionCipher")]
	public void SC_01_Decrypt_ThirtyTwoByteKeyAndValidIv_ReturnsPlaintext()
	{
		const string version = "20240102";
		var encrypted = Encrypt(SampleScoreText, ValidIv, version);

		var decrypted = ScoreSubmissionCipher.Decrypt(encrypted, Convert.ToBase64String(ValidIv), version);

		decrypted.Should().Be(SampleScoreText);
	}

	[Fact]
	[Trait("Story", "U5")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "ScoreSubmissionCipher")]
	public void SC_02_Decrypt_TwentyFourByteKeyAndValidIv_ReturnsPlaintext()
	{
		const string version = "";
		var encrypted = Encrypt(SampleScoreText, ValidIv, version);

		var decrypted = ScoreSubmissionCipher.Decrypt(encrypted, Convert.ToBase64String(ValidIv), version);

		decrypted.Should().Be(SampleScoreText);
	}

	[Theory]
	[Trait("Story", "U5")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "ScoreSubmissionCipher")]
	[InlineData("1")]
	[InlineData("2024010")]
	[InlineData("b20240102")]
	public void SC_03_Decrypt_UnsupportedKeyLength_ThrowsArgumentException(string version)
	{
		var act = () => ScoreSubmissionCipher.Decrypt("AAAA", Convert.ToBase64String(ValidIv), version);

		act.Should().Throw<ArgumentException>().WithParameterName("osuVersion");
	}

	[Theory]
	[Trait("Story", "U5")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "ScoreSubmissionCipher")]
	[InlineData(0)]
	[InlineData(31)]
	[InlineData(33)]
	public void SC_04_Decrypt_InvalidIvLength_ThrowsArgumentException(int ivLength)
	{
		var iv = new byte[ivLength];

		var act = () => ScoreSubmissionCipher.Decrypt("AAAA", Convert.ToBase64String(iv), "20240102");

		act.Should().Throw<ArgumentException>().WithParameterName("ivBase64");
	}

	[Fact]
	[Trait("Story", "U5")]
	[Trait("Technique", "BVA")]
	[Trait("Source", "ScoreSubmissionCipher")]
	public void SC_BR_01_Decrypt_EmptyPlaintext_ReturnsEmptyString()
	{
		const string version = "20240102";
		var encrypted = Encrypt(string.Empty, ValidIv, version);

		var decrypted = ScoreSubmissionCipher.Decrypt(encrypted, Convert.ToBase64String(ValidIv), version);

		decrypted.Should().BeEmpty();
	}

	[Fact]
	[Trait("Story", "U5")]
	[Trait("Technique", "Branch")]
	[Trait("Source", "ScoreSubmissionCipher")]
	public void SC_BR_02_Decrypt_InvalidIvBase64_ThrowsFormatException()
	{
		var act = () => ScoreSubmissionCipher.Decrypt("AAAA", "not-valid-base64!", "20240102");

		act.Should().Throw<FormatException>();
	}

	[Fact]
	[Trait("Story", "U5")]
	[Trait("Technique", "Branch")]
	[Trait("Source", "ScoreSubmissionCipher")]
	public void SC_BR_03_Decrypt_InvalidCiphertextBase64_ThrowsFormatException()
	{
		var act = () => ScoreSubmissionCipher.Decrypt("not-valid-base64!", Convert.ToBase64String(ValidIv), "20240102");

		act.Should().Throw<FormatException>();
	}

	[Fact]
	[Trait("Story", "U5")]
	[Trait("Technique", "Branch")]
	[Trait("Source", "ScoreSubmissionCipher")]
	public void SC_BR_04_Decrypt_TruncatedCiphertext_ThrowsDataLengthException()
	{
		const string version = "20240102";
		var fullBytes = Convert.FromBase64String(Encrypt(SampleScoreText, ValidIv, version));
		var truncated = Convert.ToBase64String(fullBytes[..16]);

		var act = () => ScoreSubmissionCipher.Decrypt(truncated, Convert.ToBase64String(ValidIv), version);

		act.Should().Throw<DataLengthException>();
	}

	[Fact]
	[Trait("Story", "U5")]
	[Trait("Technique", "Branch")]
	[Trait("Source", "ScoreSubmissionCipher")]
	public void SC_BR_05_Decrypt_WrongVersionPaddingMismatch_ThrowsInvalidCipherTextException()
	{
		var encrypted = Encrypt(SampleScoreText, ValidIv, "20240102");

		var act = () => ScoreSubmissionCipher.Decrypt(encrypted, Convert.ToBase64String(ValidIv), "20240103");

		act.Should().Throw<InvalidCipherTextException>();
	}

	private static string Encrypt(string plaintext, byte[] iv, string osuVersion)
	{
		var key = Encoding.UTF8.GetBytes($"osu!-scoreburgr---------{osuVersion}");
		var plaintextBytes = Encoding.UTF8.GetBytes(plaintext);

		var cipher = new PaddedBufferedBlockCipher(
			new CbcBlockCipher(new RijndaelEngine(256)),
			new Pkcs7Padding());
		cipher.Init(true, new ParametersWithIV(new KeyParameter(key), iv));

		var output = new byte[cipher.GetOutputSize(plaintextBytes.Length)];
		var length = cipher.ProcessBytes(plaintextBytes, 0, plaintextBytes.Length, output, 0);
		length += cipher.DoFinal(output, length);

		return Convert.ToBase64String(output, 0, length);
	}
}
