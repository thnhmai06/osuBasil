using System.Text;
using Basil.Shared.Structures.Cryptography;

namespace Basil.Shared.Tests;

public sealed class Md5HashTests
{
	private const string EmptyMd5 = "d41d8cd98f00b204e9800998ecf8427e";
	private const string EmptyMd5Upper = "D41D8CD98F00B204E9800998ECF8427E";
	private const string AbcMd5 = "900150983cd24fb0d6963f7d28e17f72";

	// RFC 1321, appendix A.5: MD5("") = d41d8cd98f00b204e9800998ecf8427e.
	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", "RFC 1321 appendix A.5")]
	public void EmptyInput_HashesToRfc1321Vector()
	{
		new Md5Hash([]).HashValue.Should().Be(EmptyMd5);
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", "RFC 1321; IParsable<Md5Hash>")]
	[InlineData("BB-87", EmptyMd5, EmptyMd5)]
	[InlineData("BB-88", EmptyMd5Upper, EmptyMd5)]
	[InlineData("BB-88", "D41d8Cd98F00b204E9800998eCf8427E", EmptyMd5)]
	public void BB_87_To_88_ParseAndTryParse_ValidHex_NormalizesToLowercase(string caseId, string input, string expected)
	{
		var parsed = Md5Hash.TryParse(input, null, out var result);

		parsed.Should().BeTrue(caseId);
		result.HashValue.Should().Be(expected, caseId);
		result.ToString().Should().Be(expected, caseId);
		Md5Hash.Parse(input).Should().Be(result, caseId);
		((Md5Hash)input).Should().Be(result, caseId);
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", "RFC 1321; IParsable<Md5Hash>")]
	[InlineData("BB-89", null)]
	[InlineData("BB-90", "")]
	[InlineData("BB-90", "d41d8cd98f00b204e9800998ecf8427")]
	[InlineData("BB-91", "d41d8cd98f00b204e9800998ecf8427e0")]
	[InlineData("BB-91", "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855")]
	[InlineData("BB-92", "g41d8cd98f00b204e9800998ecf8427e")]
	[InlineData("BB-92", "d41d8cd98f00b204e9800998ecf8427g")]
	[InlineData("BB-92", "d41d8cd98f00b204/9800998ecf8427e")]
	[InlineData("BB-92", "d41d8cd98f00b204:9800998ecf8427e")]
	[InlineData("BB-92", "d41d8cd98f00b204@9800998ecf8427e")]
	[InlineData("BB-92", "d41d8cd98f00b204G9800998ecf8427e")]
	[InlineData("BB-92", "d41d8cd98f00b204`9800998ecf8427e")]
	[InlineData("BB-92", "d41d8cd9-f00b204-9800998ecf8427e")]
	[InlineData("BB-92", "0xd41d8cd98f00b204e9800998ecf842")]
	[InlineData("BB-92", " d41d8cd98f00b204e9800998ecf8427")]
	public void BB_89_To_92_ParseAndTryParse_InvalidInput_ReturnsFalseAndThrows(string caseId, string? input)
	{
		var parsed = Md5Hash.TryParse(input, null, out var result);

		parsed.Should().BeFalse(caseId);
		result.Should().Be(default(Md5Hash), caseId);
		Action parse = () => Md5Hash.Parse(input!);
		parse.Should().Throw<FormatException>(caseId);
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", "Md5Hash contract")]
	public void BB_89_Constructor_NullString_ThrowsArgumentNullException()
	{
		Action construct = () => _ = new Md5Hash((string)null!);

		construct.Should().Throw<ArgumentNullException>();
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", "RFC 1321")]
	[InlineData("BB-90", "")]
	[InlineData("BB-90", "d41d8cd98f00b204e9800998ecf8427")]
	[InlineData("BB-91", "d41d8cd98f00b204e9800998ecf8427e0")]
	[InlineData("BB-92", "g41d8cd98f00b204e9800998ecf8427e")]
	public void BB_90_To_92_Constructor_InvalidHex_ThrowsArgumentException(string caseId, string input)
	{
		Action construct = () => _ = new Md5Hash(input);

		construct.Should().Throw<ArgumentException>(caseId);
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", "RFC 1321 appendix A.5")]
	[InlineData("BB-93", "", EmptyMd5)]
	[InlineData("BB-93", "abc", AbcMd5)]
	[InlineData("BB-93", "message digest", "f96b697d7cb7938d525a2f31aaf161d0")]
	public void BB_93_ByteArrayAndStringRoundTrip_MatchesRfc1321(string caseId, string text, string expected)
	{
		var hash = new Md5Hash(Encoding.UTF8.GetBytes(text));

		hash.HashValue.Should().Be(expected, caseId);
		Md5Hash.Parse(hash.ToString()).Should().Be(hash, caseId);
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", "Value equality")]
	public void BB_101_Equality_DifferentCase_IsEqualWithMatchingHashCode()
	{
		var lower = Md5Hash.Parse(EmptyMd5);
		var upper = Md5Hash.Parse(EmptyMd5Upper);
		var other = Md5Hash.Parse(AbcMd5);

		lower.Should().Be(upper, "BB-101");
		(lower == upper).Should().BeTrue();
		lower.GetHashCode().Should().Be(upper.GetHashCode());
		lower.Should().NotBe(other);
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", "RFC 1321 appendix A.5")]
	[InlineData("BB-102", "", EmptyMd5)]
	[InlineData("BB-102", "abc", AbcMd5)]
	public async Task BB_102_ComputeAsync_MatchesRfc1321AndRoundTrips(string caseId, string text, string expected)
	{
		await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(text));

		var hash = await Md5Hash.ComputeAsync(stream, TestContext.Current.CancellationToken);

		hash.HashValue.Should().Be(expected, caseId);
		Md5Hash.Parse(hash.ToString()).Should().Be(hash, caseId);
	}
}
