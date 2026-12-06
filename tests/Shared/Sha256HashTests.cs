using System.Text;
using Basil.Shared.Structures.Cryptography;

namespace Basil.Shared.Tests;

public sealed class Sha256HashTests
{
	private const string EmptySha256 = "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855";
	private const string EmptySha256Upper = "E3B0C44298FC1C149AFBF4C8996FB92427AE41E4649B934CA495991B7852B855";
	private const string AbcSha256 = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";

	// Sha256Hash on develop currently exposes Sha256Hash(string) rather than IParsable<Sha256Hash>.Parse/TryParse;
	// BB-94..BB-99 exercise the string-parsing constructor across every equivalence partition.
	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", "FIPS 180-4")]
	[InlineData("BB-94", EmptySha256, EmptySha256)]
	[InlineData("BB-95", EmptySha256Upper, EmptySha256)]
	[InlineData("BB-95", "Ba7816Bf8F01CfEa414140De5Dae2223b00361a396177a9cb410ff61f20015Ad", AbcSha256)]
	[InlineData("BB-95", "0123456789abcdefABCDEF01234567890123456789abcdefABCDEF0123456789", "0123456789abcdefabcdef01234567890123456789abcdefabcdef0123456789")]
	public void BB_94_To_95_Constructor_ValidHex_NormalizesToLowercase(string caseId, string input, string expected)
	{
		var hash = new Sha256Hash(input);

		hash.HashValue.Should().Be(expected, caseId);
		hash.ToString().Should().Be(expected, caseId);
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", "C# contract")]
	public void BB_96_Constructor_NullString_ThrowsArgumentNullException()
	{
		Action construct = () => _ = new Sha256Hash((string)null!);

		construct.Should().Throw<ArgumentNullException>("BB-96");
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", "FIPS 180-4; Hex grammar")]
	[InlineData("BB-97", "")]
	[InlineData("BB-97", "d41d8cd98f00b204e9800998ecf8427e")]
	[InlineData("BB-97", "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b85")]
	[InlineData("BB-98", "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b8550")]
	[InlineData("BB-99", "z3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855")]
	[InlineData("BB-99", "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b85z")]
	[InlineData("BB-99", "e3b0c44298fc1c149afbf4c8996fb924/7ae41e4649b934ca495991b7852b855")]
	[InlineData("BB-99", "e3b0c44298fc1c149afbf4c8996fb924:7ae41e4649b934ca495991b7852b855")]
	[InlineData("BB-99", "e3b0c44298fc1c149afbf4c8996fb924@7ae41e4649b934ca495991b7852b855")]
	[InlineData("BB-99", "e3b0c44298fc1c149afbf4c8996fb924G7ae41e4649b934ca495991b7852b855")]
	[InlineData("BB-99", "e3b0c44298fc1c149afbf4c8996fb924`7ae41e4649b934ca495991b7852b855")]
	[InlineData("BB-99", "e3b0c442-98fc-1c14-9afb-f4c8996fb924-7ae41e4649b934ca495991b7852b8")]
	[InlineData("BB-99", " e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b85")]
	public void BB_97_To_99_Constructor_InvalidHex_ThrowsArgumentException(string caseId, string input)
	{
		Action construct = () => _ = new Sha256Hash(input);

		construct.Should().Throw<ArgumentException>(caseId);
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", "NIST FIPS 180-4; RFC 6234")]
	[InlineData("BB-100", "", EmptySha256)]
	[InlineData("BB-100", "abc", AbcSha256)]
	public void BB_100_ByteArrayConstructor_MatchesFips1804Vector(string caseId, string text, string expected)
	{
		var hash = new Sha256Hash(Encoding.UTF8.GetBytes(text));

		hash.HashValue.Should().Be(expected, caseId);
		new Sha256Hash(hash.ToString()).Should().Be(hash, caseId);
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", "Value equality")]
	public void BB_101_Equality_DifferentCase_IsEqualWithMatchingHashCode()
	{
		var lower = new Sha256Hash(EmptySha256);
		var upper = new Sha256Hash(EmptySha256Upper);
		var other = new Sha256Hash(AbcSha256);

		lower.Should().Be(upper, "BB-101");
		(lower == upper).Should().BeTrue();
		lower.GetHashCode().Should().Be(upper.GetHashCode());
		lower.Should().NotBe(other);
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", "NIST FIPS 180-4; RFC 6234")]
	[InlineData("BB-102", "", EmptySha256)]
	[InlineData("BB-102", "abc", AbcSha256)]
	public async Task BB_102_ComputeAsync_MatchesFips1804AndRoundTrips(string caseId, string text, string expected)
	{
		await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(text));

		var hash = await Sha256Hash.ComputeAsync(stream, TestContext.Current.CancellationToken);

		hash.HashValue.Should().Be(expected, caseId);
		new Sha256Hash(hash.ToString()).Should().Be(hash, caseId);
	}
}
