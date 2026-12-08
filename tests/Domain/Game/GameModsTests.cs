using Basil.Domain.Game;

namespace Basil.Domain.Tests.Game;

public sealed class GameModsTests
{
	// Direct port of bancho.py/tests/unit/constants/mods_test.py::test_filter_invalid_combos_removes_incompatible_mods.
	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Story", "U6")]
	[Trait("Source", "bancho.py/tests/unit/constants/mods_test.py")]
	[InlineData(GameMods.DoubleTime | GameMods.Nightcore, GameMode.Standard, GameMods.Nightcore)]
	[InlineData(GameMods.DoubleTime | GameMods.HalfTime, GameMode.Standard, GameMods.DoubleTime)]
	[InlineData(GameMods.Easy | GameMods.HardRock, GameMode.Standard, GameMods.Easy)]
	[InlineData(GameMods.NoFail | GameMods.SuddenDeath | GameMods.Perfect, GameMode.Standard, GameMods.NoFail)]
	[InlineData(GameMods.Relax | GameMods.NoFail, GameMode.Standard, GameMods.Relax)]
	[InlineData(GameMods.Autopilot | GameMods.SpunOut, GameMode.Standard, GameMods.SpunOut)]
	[InlineData(GameMods.Hidden | GameMods.FadeIn, GameMode.Mania, GameMods.Hidden)]
	[InlineData(GameMods.Relax | GameMods.Key4, GameMode.Mania, GameMods.Key4)]
	public void BanchoPort_RemoveInvalidMods_RemovesIncompatibleMods(GameMods mods, GameMode mode, GameMods expected)
	{
		mods.RemoveInvalidMods(mode).Should().Be(expected);
	}

	// Direct port of bancho.py/tests/unit/constants/mods_test.py::test_filter_invalid_combos_keeps_first_mania_key_mod.
	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "U6")]
	[Trait("Source", "bancho.py/tests/unit/constants/mods_test.py")]
	public void BB_156_BanchoPort_RemoveInvalidMods_KeepsFirstManiaKeyMod()
	{
		(GameMods.Key4 | GameMods.Key7).RemoveInvalidMods(GameMode.Mania).Should().Be(GameMods.Key4);
		(GameMods.Key1 | GameMods.Key2 | GameMods.Key3).RemoveInvalidMods(GameMode.Mania).Should().Be(GameMods.Key1);
		(GameMods.Key4 | GameMods.Key7).IsValid(GameMode.Mania).Should().BeFalse();
	}

	// Direct port of bancho.py/tests/unit/constants/mods_test.py::test_from_np_filters_user_supplied_mods_for_mode.
	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "U6")]
	[Trait("Source", "bancho.py/tests/unit/constants/mods_test.py")]
	public void BB_164_BanchoPort_FromNowPlayingString_FiltersForMode()
	{
		ModsExtensions.FromNowPlayingString("+Hidden +FadeIn |4K| |7K|", GameMode.Mania)
			.Should().Be(GameMods.Hidden | GameMods.Key4);
		ModsExtensions.FromNowPlayingString("|10K|", GameMode.Mania)
			.Should().Be(GameMods.Key5 | GameMods.KeyCoop);
		ModsExtensions.FromNowPlayingString("|10K|", GameMode.Standard)
			.Should().Be(GameMods.NoMod);
		ModsExtensions.FromNowPlayingString("+Hidden +DoubleTime", GameMode.Standard)
			.Should().Be(GameMods.Hidden | GameMods.DoubleTime);
		ModsExtensions.FromNowPlayingString("~Relax~ -NoFail", GameMode.Standard)
			.Should().Be(GameMods.Relax);
	}

	// U1 EP 2.3 (BB-134, BB-135): common mods and osu! client canonical pairs across all 4 modes.
	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Story", "U6")]
	[Trait("Source", "tests/Design/black-box.md")]
	[InlineData(GameMode.Standard)]
	[InlineData(GameMode.Taiko)]
	[InlineData(GameMode.Catch)]
	[InlineData(GameMode.Mania)]
	public void BB_134_135_CommonModsAndCanonicalPairs_ValidInEveryMode(GameMode mode)
	{
		GameMods[] common =
		[
			GameMods.NoMod, GameMods.Hidden, GameMods.HardRock, GameMods.DoubleTime, GameMods.HalfTime,
			GameMods.Easy, GameMods.Flashlight, GameMods.NoFail, GameMods.SuddenDeath, GameMods.Perfect,
			GameMods.ScoreV2
		];
		foreach (var mod in common)
			mod.IsValid(mode).Should().BeTrue($"BB-134: {mod} in {mode}");

		(GameMods.DoubleTime | GameMods.Nightcore).IsValid(mode).Should().BeTrue("BB-135");
		(GameMods.DoubleTime | GameMods.Nightcore).RemoveInvalidMods(mode).Should().Be(GameMods.Nightcore, "BB-135");
		(GameMods.SuddenDeath | GameMods.Perfect).IsValid(mode).Should().BeTrue("BB-135");
		(GameMods.SuddenDeath | GameMods.Perfect).RemoveInvalidMods(mode).Should().Be(GameMods.Perfect, "BB-135");
	}

	// U1 BB-136 to BB-144, BB-166 to BB-170: mode-specific allow/deny rules.
	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Story", "U6")]
	[Trait("Source", "tests/Design/black-box.md")]
	[InlineData("BB-136", GameMode.Standard, GameMods.Autopilot, true)]
	[InlineData("BB-136", GameMode.Standard, GameMods.SpunOut, true)]
	[InlineData("BB-136", GameMode.Standard, GameMods.Target, true)]
	[InlineData("BB-136", GameMode.Standard, GameMods.Relax, true)]
	[InlineData("BB-136", GameMode.Standard, GameMods.TouchScreen, true)]
	[InlineData("BB-137", GameMode.Standard, GameMods.FadeIn, false)]
	[InlineData("BB-137", GameMode.Standard, GameMods.Random, false)]
	[InlineData("BB-137", GameMode.Standard, GameMods.Mirror, false)]
	[InlineData("BB-137", GameMode.Standard, GameMods.KeyCoop, false)]
	[InlineData("BB-137", GameMode.Standard, GameMods.Key4, false)]
	[InlineData("BB-138", GameMode.Taiko, GameMods.Relax, true)]
	[InlineData("BB-138", GameMode.Taiko, GameMods.Hidden | GameMods.DoubleTime, true)]
	[InlineData("BB-139", GameMode.Taiko, GameMods.Autopilot, false)]
	[InlineData("BB-139", GameMode.Taiko, GameMods.SpunOut, false)]
	[InlineData("BB-139", GameMode.Taiko, GameMods.Target, false)]
	[InlineData("BB-139", GameMode.Taiko, GameMods.FadeIn, false)]
	[InlineData("BB-139", GameMode.Taiko, GameMods.Key4, false)]
	[InlineData("BB-166", GameMode.Taiko, GameMods.KeyCoop, false)]
	[InlineData("BB-140", GameMode.Catch, GameMods.Relax, true)]
	[InlineData("BB-140", GameMode.Catch, GameMods.HardRock | GameMods.Perfect, true)]
	[InlineData("BB-141", GameMode.Catch, GameMods.Autopilot, false)]
	[InlineData("BB-141", GameMode.Catch, GameMods.SpunOut, false)]
	[InlineData("BB-141", GameMode.Catch, GameMods.Key7, false)]
	[InlineData("BB-166", GameMode.Catch, GameMods.KeyCoop, false)]
	[InlineData("BB-142", GameMode.Mania, GameMods.FadeIn, true)]
	[InlineData("BB-142", GameMode.Mania, GameMods.Random, true)]
	[InlineData("BB-142", GameMode.Mania, GameMods.Mirror, true)]
	[InlineData("BB-142", GameMode.Mania, GameMods.Key5 | GameMods.KeyCoop, true)]
	[InlineData("BB-143", GameMode.Mania, GameMods.Relax, false)]
	[InlineData("BB-144", GameMode.Mania, GameMods.Autopilot, false)]
	[InlineData("BB-144", GameMode.Mania, GameMods.SpunOut, false)]
	[InlineData("BB-144", GameMode.Mania, GameMods.Target, false)]
	[InlineData("BB-167", GameMode.Standard, GameMods.Autopilot | GameMods.Nightcore | GameMods.DoubleTime, true)]
	[InlineData("BB-168", GameMode.Standard, GameMods.NoFail | GameMods.Easy | GameMods.Hidden | GameMods.Flashlight | GameMods.SpunOut, true)]
	[InlineData("BB-169", GameMode.Mania, GameMods.NoFail | GameMods.HardRock | GameMods.DoubleTime | GameMods.Key4 | GameMods.Mirror | GameMods.ScoreV2, true)]
	[InlineData("BB-170", GameMode.Standard, GameMods.TouchScreen | GameMods.HardRock | GameMods.DoubleTime, true)]
	public void BB_136_To_170_ModeSpecificMods_Validity(string caseId, GameMode mode, GameMods mods, bool expectedValid)
	{
		mods.IsValid(mode).Should().Be(expectedValid, caseId);
	}

	// U1 BB-145 to BB-155: conflict resolution pairs.
	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Story", "U6")]
	[Trait("Source", "tests/Design/black-box.md")]
	[InlineData("BB-145", GameMode.Standard, GameMods.Easy | GameMods.HardRock, GameMods.Easy)]
	[InlineData("BB-146", GameMode.Standard, GameMods.DoubleTime | GameMods.HalfTime, GameMods.DoubleTime)]
	[InlineData("BB-146", GameMode.Standard, GameMods.Nightcore | GameMods.HalfTime, GameMods.Nightcore)]
	[InlineData("BB-148", GameMode.Standard, GameMods.NoFail | GameMods.SuddenDeath, GameMods.NoFail)]
	[InlineData("BB-148", GameMode.Standard, GameMods.NoFail | GameMods.Perfect, GameMods.NoFail)]
	[InlineData("BB-149", GameMode.Standard, GameMods.Relax | GameMods.NoFail, GameMods.Relax)]
	[InlineData("BB-149", GameMode.Standard, GameMods.Relax | GameMods.SuddenDeath, GameMods.Relax)]
	[InlineData("BB-149", GameMode.Standard, GameMods.Relax | GameMods.Perfect, GameMods.Relax)]
	[InlineData("BB-150", GameMode.Standard, GameMods.Autopilot | GameMods.NoFail, GameMods.Autopilot)]
	[InlineData("BB-150", GameMode.Standard, GameMods.Autopilot | GameMods.SuddenDeath, GameMods.Autopilot)]
	[InlineData("BB-150", GameMode.Standard, GameMods.Autopilot | GameMods.Perfect, GameMods.Autopilot)]
	[InlineData("BB-151", GameMode.Standard, GameMods.Autopilot | GameMods.Relax, GameMods.Relax)]
	[InlineData("BB-151", GameMode.Standard, GameMods.Autopilot | GameMods.SpunOut, GameMods.SpunOut)]
	[InlineData("BB-152", GameMode.Standard, GameMods.Autoplay | GameMods.SuddenDeath | GameMods.Relax, GameMods.Autoplay)]
	[InlineData("BB-152", GameMode.Standard, GameMods.Cinema | GameMods.Perfect | GameMods.SpunOut, GameMods.Cinema)]
	[InlineData("BB-154", GameMode.Mania, GameMods.Hidden | GameMods.FadeIn, GameMods.Hidden)]
	[InlineData("BB-155", GameMode.Mania, GameMods.Hidden | GameMods.Flashlight, GameMods.Flashlight)]
	[InlineData("BB-155", GameMode.Mania, GameMods.FadeIn | GameMods.Flashlight, GameMods.Flashlight)]
	public void BB_145_To_155_ConflictingMods_InvalidAndResolved(string caseId, GameMode mode, GameMods mods,
		GameMods expectedResolved)
	{
		mods.IsValid(mode).Should().BeFalse(caseId);
		mods.RemoveInvalidMods(mode).Should().Be(expectedResolved, caseId);
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "U6")]
	[Trait("Source", "tests/Design/black-box.md")]
	public void BB_153_TargetCombinedWithOtherMod_IsInvalid()
	{
		(GameMods.Target | GameMods.HardRock).IsValid(GameMode.Standard).Should().BeFalse();
	}

	// Finding F-U6-01: ResolveSpeedConflicts uses `else if` so DT|NC|HT drops DT but fails to strip HT,
	// leaving Nightcore|HalfTime which is still an invalid speed conflict.
	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "U6")]
	[Trait("Source", "tests/Design/black-box.md")]
	[Trait("Finding", "F-U6-01")]
	public void BB_147_DoubleTimeNightcoreHalfTime_ResolvesToNightcoreOnly()
	{
		const GameMods mods = GameMods.DoubleTime | GameMods.Nightcore | GameMods.HalfTime;

		mods.IsValid(GameMode.Standard).Should().BeFalse("BB-147");
		mods.RemoveInvalidMods(GameMode.Standard).Should().Be(GameMods.Nightcore, "BB-147");
	}

	// Finding F-U6-02: IsValid checks `canonical == canonical.RemoveInvalidMods(mode)` without rejecting
	// undefined bits outside GameMods (e.g. 1 << 31).
	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Story", "U6")]
	[Trait("Source", "tests/Design/black-box.md")]
	[Trait("Finding", "F-U6-02")]
	public void BB_165_UndefinedBitOutsideEnum_IsInvalid()
	{
		const GameMods undefinedBit = (GameMods)(1 << 31);

		undefinedBit.IsValid(GameMode.Standard).Should().BeFalse("BB-165");
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "U6")]
	[Trait("Source", "tests/Design/black-box.md")]
	public void BB_157_ThrowIfInvalid_AcceptsValidAndThrowsOnConflict()
	{
		var valid = () => (GameMods.Hidden | GameMods.DoubleTime).ThrowIfInvalid(GameMode.Standard);
		var invalid = () => (GameMods.Easy | GameMods.HardRock).ThrowIfInvalid(GameMode.Standard);

		valid.Should().NotThrow();
		invalid.Should().Throw<InvalidModsException>();
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "U6")]
	[Trait("Source", "tests/Design/black-box.md")]
	public void BB_158_159_ReduceToDifficulty_MapsNightcoreToDoubleTimeAndDropsNonDifficultyMods()
	{
		(GameMods.Hidden | GameMods.Nightcore | GameMods.NoFail | GameMods.SpunOut)
			.ReduceToDifficulty(GameMode.Standard)
			.Should().Be(GameMods.Hidden | GameMods.DoubleTime, "BB-158");

		(GameMods.Key5 | GameMods.KeyCoop | GameMods.Mirror | GameMods.Random | GameMods.SuddenDeath)
			.ReduceToDifficulty(GameMode.Mania)
			.Should().Be(GameMods.Key5 | GameMods.KeyCoop, "BB-159");
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Story", "U6")]
	[Trait("Source", "tests/Design/black-box.md")]
	[InlineData("BB-160", "HDDT", GameMods.Hidden | GameMods.DoubleTime)]
	[InlineData("BB-160", "hdhr", GameMods.Hidden | GameMods.HardRock)]
	[InlineData("BB-160", "EzFlV2", GameMods.Easy | GameMods.Flashlight | GameMods.ScoreV2)]
	[InlineData("BB-160", "", GameMods.NoMod)]
	[InlineData("BB-161", "HDXX", GameMods.Hidden)]
	[InlineData("BB-161", "HDX", GameMods.Hidden)]
	public void BB_160_161_FromModString_LenientParsing(string caseId, string input, GameMods expected)
	{
		ModsExtensions.FromModString(input).Should().Be(expected, caseId);
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Story", "U6")]
	[Trait("Source", "tests/Design/black-box.md")]
	[InlineData("BB-162", "NM", GameMods.NoMod)]
	[InlineData("BB-162", "HDDT", GameMods.Hidden | GameMods.DoubleTime)]
	[InlineData("BB-162", "4kco", GameMods.Key4 | GameMods.KeyCoop)]
	[InlineData("BB-162", "", GameMods.NoMod)]
	[InlineData("BB-171", "NMHD", GameMods.Hidden)]
	public void BB_162_171_TryParseStrict_ValidInputs(string caseId, string input, GameMods expected)
	{
		ModsExtensions.TryParseStrict(input, out var mods, out var unknown).Should().BeTrue(caseId);
		mods.Should().Be(expected, caseId);
		unknown.Should().BeNull(caseId);
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Story", "U6")]
	[Trait("Source", "tests/Design/black-box.md")]
	[InlineData("BB-163", "HDXX", "XX")]
	[InlineData("BB-163", "X", "X")]
	[InlineData("BB-163", "12", "12")]
	public void BB_163_TryParseStrict_InvalidInputsReportFirstUnknownToken(string caseId, string input,
		string expectedUnknown)
	{
		ModsExtensions.TryParseStrict(input, out var mods, out var unknown).Should().BeFalse(caseId);
		mods.Should().Be(GameMods.NoMod, caseId);
		unknown.Should().Be(expectedUnknown, caseId);
	}
}
