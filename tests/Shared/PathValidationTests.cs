using Basil.Shared.Utilities;

namespace Basil.Shared.Tests;

public sealed class PathValidationTests
{
	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Source", "C# Null contract")]
	public void BB_67_IsValidPath_Null_ReturnsFalse()
	{
		PathValidation.IsValidPath(null).Should().BeFalse("BB-67");
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Source", "PathValidation contract")]
	[InlineData("BB-68", "")]
	[InlineData("BB-68", "   ")]
	[InlineData("BB-68", "\t")]
	public void BB_68_TryNormalizeAndIsValid_EmptyOrWhitespace_ReturnsFalse(string caseId, string input)
	{
		PathValidation.IsValidPath(input).Should().BeFalse(caseId);
		PathValidation.TryNormalizePath(input, out var canonical).Should().BeFalse(caseId);
		canonical.Should().BeNull(caseId);
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Source", "Windows Naming Files; PathValidation")]
	[InlineData("BB-69", "a")]
	[InlineData("BB-71", "my map.osz")]
	[InlineData("BB-71", "sub dir/my map.osu")]
	[InlineData("BB-74", ".gitignore")]
	[InlineData("BB-74", ".osu")]
	[InlineData("BB-74", "sub/.hidden")]
	[InlineData("BB-74", "a..b.txt")]
	public void BB_69_71_74_CanonicalValidPaths_ReturnTrueOnBothMethods(string caseId, string input)
	{
		PathValidation.IsValidPath(input).Should().BeTrue(caseId);
		PathValidation.TryNormalizePath(input, out var canonical).Should().BeTrue(caseId);
		canonical.Should().Be(input, caseId);
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Source", "PathValidation; Windows Naming Files")]
	[InlineData("BB-72", " a/b.txt ", "a/b.txt")]
	[InlineData("BB-75", "./a/./b", "a/b")]
	[InlineData("BB-75", "a//b", "a/b")]
	[InlineData("BB-75", "a/", "a")]
	[InlineData("BB-78", "dir\\sub\\map.osu", "dir/sub/map.osu")]
	public void BB_72_75_78_NonCanonicalValidPaths_NormalizeButFailIsValidPath(string caseId, string input, string expectedCanonical)
	{
		PathValidation.IsValidPath(input).Should().BeFalse(caseId);
		PathValidation.TryNormalizePath(input, out var canonical).Should().BeTrue(caseId);
		canonical.Should().Be(expectedCanonical, caseId);
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Source", "Windows Naming Files; OWASP Path Traversal")]
	[InlineData("BB-70", "a\0b")]
	[InlineData("BB-70", "a\u0001b")]
	[InlineData("BB-70", "a\tb")]
	[InlineData("BB-70", "a\nb")]
	[InlineData("BB-70", "a\rb")]
	[InlineData("BB-70", "a\u001fb")]
	[InlineData("BB-73", "dir /file.txt")]
	[InlineData("BB-73", "file.")]
	[InlineData("BB-73", "dir./a")]
	[InlineData("BB-73", "dir/file.")]
	[InlineData("BB-75", ".")]
	[InlineData("BB-75", "./.")]
	[InlineData("BB-75", "/")]
	[InlineData("BB-76", "..")]
	[InlineData("BB-76", "../a")]
	[InlineData("BB-76", "a/../b")]
	[InlineData("BB-76", "a/..")]
	[InlineData("BB-76", "a\\..\\b")]
	[InlineData("BB-77", "/a/b")]
	[InlineData("BB-77", "\\a\\b")]
	[InlineData("BB-77", "C:/a")]
	[InlineData("BB-77", "C:a")]
	[InlineData("BB-77", "sub/stream:alt")]
	[InlineData("BB-79", "bad<name.txt")]
	[InlineData("BB-79", "bad>name.txt")]
	[InlineData("BB-79", "bad:name.txt")]
	[InlineData("BB-79", "bad\"name.txt")]
	[InlineData("BB-79", "bad|name.txt")]
	[InlineData("BB-79", "bad?name.txt")]
	[InlineData("BB-79", "bad*name.txt")]
	public void BB_70_To_79_DisallowedCharactersTraversalAndEndings_ReturnFalse(string caseId, string input)
	{
		PathValidation.IsValidPath(input).Should().BeFalse(caseId);
		PathValidation.TryNormalizePath(input, out var canonical).Should().BeFalse(caseId);
		canonical.Should().BeNull(caseId);
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Source", "Microsoft Learn - Naming Files, Paths, and Namespaces")]
	[InlineData("BB-80", "CON")]
	[InlineData("BB-80", "con")]
	[InlineData("BB-80", "PRN.txt")]
	[InlineData("BB-80", "sub/AUX.osz")]
	[InlineData("BB-80", "NUL")]
	[InlineData("BB-80", "nul.osu.gz")]
	[InlineData("BB-83", "COM1")]
	[InlineData("BB-83", "LPT1")]
	[InlineData("BB-83", "COM1.txt")]
	[InlineData("BB-83", "sub/lpt5.osz")]
	[InlineData("BB-84", "COM9")]
	[InlineData("BB-84", "LPT9")]
	[InlineData("BB-84", "com9.osu")]
	public void BB_80_83_84_WindowsReservedDeviceNames_ReturnFalse(string caseId, string input)
	{
		PathValidation.IsValidPath(input).Should().BeFalse(caseId);
		PathValidation.TryNormalizePath(input, out var canonical).Should().BeFalse(caseId);
		canonical.Should().BeNull(caseId);
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Source", "Microsoft Learn - Naming Files, Paths, and Namespaces")]
	[InlineData("BB-81", "CO")]
	[InlineData("BB-81", "CONN")]
	[InlineData("BB-81", "NUL1")]
	[InlineData("BB-81", "mycon.txt")]
	[InlineData("BB-81", "PRNX")]
	[InlineData("BB-82", "COM0")]
	[InlineData("BB-82", "LPT0")]
	[InlineData("BB-82", "COM0.txt")]
	[InlineData("BB-85", "COM10")]
	[InlineData("BB-85", "LPT10")]
	[InlineData("BB-85", "com10.txt")]
	public void BB_81_82_85_NeighborsOutsideReservedDeviceNames_ReturnTrue(string caseId, string input)
	{
		PathValidation.IsValidPath(input).Should().BeTrue(caseId);
		PathValidation.TryNormalizePath(input, out var canonical).Should().BeTrue(caseId);
		canonical.Should().Be(input, caseId);
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Source", "Microsoft Learn - Naming Files, Paths, and Namespaces")]
	[Trait("Finding", "F-U2-01")]
	[InlineData("BB-86", "COM¹")]
	[InlineData("BB-86", "COM².txt")]
	[InlineData("BB-86", "COM³")]
	[InlineData("BB-86", "LPT¹")]
	[InlineData("BB-86", "LPT².osz")]
	[InlineData("BB-86", "LPT³")]
	public void BB_86_WindowsSuperscriptDeviceNames_ReturnFalse(string caseId, string input)
	{
		PathValidation.IsValidPath(input).Should().BeFalse(caseId);
		PathValidation.TryNormalizePath(input, out var canonical).Should().BeFalse(caseId);
		canonical.Should().BeNull(caseId);
	}
}
