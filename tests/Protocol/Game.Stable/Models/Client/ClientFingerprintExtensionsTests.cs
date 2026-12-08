using Basil.Domain.Client;
using Basil.Protocol.Game.Stable.Models.Client;
using Basil.Shared.Structures.Cryptography;

namespace Basil.Protocol.Game.Stable.Tests.Models.Client;

// bancho.py parses the adapters field on its own (cho.parse_adapters_string); Basil parses it as part of the client hash,
// so each case goes through a whole client hash whose other fields are valid 32-digit hex values.
public sealed class ClientFingerprintExtensionsTests
{
	private const string Source = "bancho.py tests/unit/api/domains/cho_test.py::";

	private const string PathHash = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
	private const string AdaptersHash = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
	private const string UninstallHash = "cccccccccccccccccccccccccccccccc";
	private const string DiskSignatureHash = "dddddddddddddddddddddddddddddddd";

	// bancho.py app/objects/player.py
	private const string WineAdapterSentinel = "runningunderwine";

	private static string ClientHash(string adapters)
	{
		return $"{PathHash}:{adapters}:{AdaptersHash}:{UninstallHash}:{DiskSignatureHash}:";
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_parse_adapters_string")]
	public void BP_60_TryParse_KeepsAdapterListAndIsNotWine()
	{
		ClientFingerprintExtensions.TryParse(ClientHash("1.2.3."), out var fingerprint).Should().BeTrue();

		fingerprint.NetworkAdapters.Adapters.Should().Be("1.2.3.");
		fingerprint.NetworkAdapters.IsRunningUnderWine.Should().BeFalse();
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_parse_adapters_string_detects_wine")]
	public void BP_61_TryParse_DetectsWineSentinel()
	{
		ClientFingerprintExtensions.TryParse(ClientHash(WineAdapterSentinel), out var fingerprint).Should().BeTrue();

		fingerprint.NetworkAdapters.Adapters.Should().Be(WineAdapterSentinel);
		fingerprint.NetworkAdapters.IsRunningUnderWine.Should().BeTrue();
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_parse_adapters_string_rejects_non_wine_without_trailing_delimiter")]
	public void BP_62_TryParse_RejectsAdapterListWithoutTrailingDot()
	{
		ClientFingerprintExtensions.TryParse(ClientHash("1.2.3"), out _).Should().BeFalse();
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_client_details_client_hash_preserves_wine_adapter_sentinel")]
	public void BP_63_ToText_KeepsWineSentinelWithoutTrailingDot()
	{
		var fingerprint = new ClientFingerprint(new Md5Hash(PathHash), new Md5Hash(UninstallHash),
			new Md5Hash(DiskSignatureHash),
			new NetworkAdapters { Adapters = WineAdapterSentinel, Hash = new Md5Hash(AdaptersHash) });

		fingerprint.ToText().Should().Be(
			$"{PathHash}:{WineAdapterSentinel}:{AdaptersHash}:{UninstallHash}:{DiskSignatureHash}:");
	}
}
