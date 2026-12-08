using Basil.Domain.Game;

namespace Basil.Domain.Tests.Game;

public sealed class GameModsMutationTests
{
	// Source: bancho.py app/constants/mods.py, modstr2mod_dict.
	[Theory]
	[Trait("Technique", "Mutation")]
	[InlineData("NF", GameMods.NoFail), InlineData("EZ", GameMods.Easy), InlineData("TD", GameMods.TouchScreen)]
	[InlineData("HD", GameMods.Hidden), InlineData("HR", GameMods.HardRock), InlineData("SD", GameMods.SuddenDeath)]
	[InlineData("DT", GameMods.DoubleTime), InlineData("RX", GameMods.Relax), InlineData("HT", GameMods.HalfTime)]
	[InlineData("NC", GameMods.Nightcore), InlineData("FL", GameMods.Flashlight), InlineData("AU", GameMods.Autoplay)]
	[InlineData("SO", GameMods.SpunOut), InlineData("AP", GameMods.Autopilot), InlineData("PF", GameMods.Perfect)]
	[InlineData("FI", GameMods.FadeIn), InlineData("RN", GameMods.Random), InlineData("CN", GameMods.Cinema)]
	[InlineData("TP", GameMods.Target), InlineData("V2", GameMods.ScoreV2), InlineData("MR", GameMods.Mirror)]
	[InlineData("1K", GameMods.Key1), InlineData("2K", GameMods.Key2), InlineData("3K", GameMods.Key3)]
	[InlineData("4K", GameMods.Key4), InlineData("5K", GameMods.Key5), InlineData("6K", GameMods.Key6)]
	[InlineData("7K", GameMods.Key7), InlineData("8K", GameMods.Key8), InlineData("9K", GameMods.Key9)]
	[InlineData("CO", GameMods.KeyCoop)]
	public void M1_DOM_01_EveryAcronym_NamesItsMod(string acronym, GameMods expected)
	{
		ModsExtensions.FromModString(acronym).Should().Be(expected);
	}

	// Source: bancho.py app/constants/mods.py, npstr2mod_dict and filter_invalid_combos (mode of each mod).
	[Theory]
	[Trait("Technique", "Mutation")]
	[InlineData("-NoFail", GameMode.Standard, GameMods.NoFail), InlineData("-Easy", GameMode.Standard, GameMods.Easy)]
	[InlineData("+Hidden", GameMode.Standard, GameMods.Hidden), InlineData("+HardRock", GameMode.Standard, GameMods.HardRock)]
	[InlineData("+SuddenDeath", GameMode.Standard, GameMods.SuddenDeath)]
	[InlineData("+DoubleTime", GameMode.Standard, GameMods.DoubleTime), InlineData("~Relax~", GameMode.Standard, GameMods.Relax)]
	[InlineData("-HalfTime", GameMode.Standard, GameMods.HalfTime), InlineData("+Nightcore", GameMode.Standard, GameMods.Nightcore)]
	[InlineData("+Flashlight", GameMode.Standard, GameMods.Flashlight), InlineData("|Autoplay|", GameMode.Standard, GameMods.Autoplay)]
	[InlineData("-SpunOut", GameMode.Standard, GameMods.SpunOut), InlineData("~Autopilot~", GameMode.Standard, GameMods.Autopilot)]
	[InlineData("+Perfect", GameMode.Standard, GameMods.Perfect), InlineData("|Cinema|", GameMode.Standard, GameMods.Cinema)]
	[InlineData("~Target~", GameMode.Standard, GameMods.Target)]
	[InlineData("|1K|", GameMode.Mania, GameMods.Key1), InlineData("|2K|", GameMode.Mania, GameMods.Key2)]
	[InlineData("|3K|", GameMode.Mania, GameMods.Key3), InlineData("|4K|", GameMode.Mania, GameMods.Key4)]
	[InlineData("|5K|", GameMode.Mania, GameMods.Key5), InlineData("|6K|", GameMode.Mania, GameMods.Key6)]
	[InlineData("|7K|", GameMode.Mania, GameMods.Key7), InlineData("|8K|", GameMode.Mania, GameMods.Key8)]
	[InlineData("|9K|", GameMode.Mania, GameMods.Key9)]
	[InlineData("|10K|", GameMode.Mania, GameMods.Key5 | GameMods.KeyCoop)]
	[InlineData("|12K|", GameMode.Mania, GameMods.Key6 | GameMods.KeyCoop)]
	[InlineData("|14K|", GameMode.Mania, GameMods.Key7 | GameMods.KeyCoop)]
	[InlineData("|16K|", GameMode.Mania, GameMods.Key8 | GameMods.KeyCoop)]
	[InlineData("|18K|", GameMode.Mania, GameMods.Key9 | GameMods.KeyCoop)]
	public void M1_DOM_02_EveryNowPlayingToken_NamesItsMod(string token, GameMode mode, GameMods expected)
	{
		ModsExtensions.FromNowPlayingString(token, mode).Should().Be(expected);
	}
}
