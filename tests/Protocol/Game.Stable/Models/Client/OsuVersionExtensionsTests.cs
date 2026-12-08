using Basil.Domain.Client;
using Basil.Protocol.Game.Stable.Models.Client;

namespace Basil.Protocol.Game.Stable.Tests.Models.Client;

public sealed class OsuVersionExtensionsTests
{
	private const string Source = "bancho.py tests/unit/api/domains/cho_test.py::";

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_parse_osu_version_string")]
	[InlineData("b20230814", 2023, 8, 14, null, OsuVersionStream.Stable)]
	[InlineData("b20230814.2cuttingedge", 2023, 8, 14, 2, OsuVersionStream.CuttingEdge)]
	[InlineData("b20230814beta", 2023, 8, 14, null, OsuVersionStream.Beta)]
	public void BP_58_TryParse_ReadsDateRevisionAndStream(string text, int year, int month, int day, int? revision,
		OsuVersionStream stream)
	{
		OsuVersionExtensions.TryParse(text, out var version).Should().BeTrue();

		version.Should().Be(new OsuVersion(new DateOnly(year, month, day), revision, stream));
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_parse_osu_version_string_rejects_invalid_versions")]
	public void BP_59_TryParse_RejectsTextThatIsNotABuild()
	{
		OsuVersionExtensions.TryParse("definitely-not-osu", out _).Should().BeFalse();
	}
}
