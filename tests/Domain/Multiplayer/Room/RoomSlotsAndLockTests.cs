using Basil.Domain.Game;
using Basil.Domain.Multiplayer.Room;
using Microsoft.Extensions.Time.Testing;

namespace Basil.Domain.Tests.Multiplayer.Room;

public sealed class RoomSlotsAndLockTests
{
	// U1 BVA 1.3 (BB-29 to BB-35): slots numbered 1..16.
	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Story", "NR-1")]
	[Trait("Source", "tests/Design/black-box.md")]
	[InlineData("BB-29", 0)]
	[InlineData("BB-30", -1)]
	[InlineData("BB-35", 17)]
	public void BB_29_30_35_SlotIndexOutOfRange_ThrowsOnIndexer_AndReturnsSlotNotOpen(string caseId, int index)
	{
		var player = RoomTestData.User(2);
		var room = RoomTestData.NormalRoom(player);
		room.Slots.Seat(player);

		var indexer = () => _ = room.Slots[index];
		indexer.Should().Throw<ArgumentOutOfRangeException>(caseId);
		room.Slots.ChangeSlot(player, index).Outcome.Should().Be(RoomActionResult.SlotNotOpen, caseId);
		room.Slots.MovePlayer(player, index).Outcome.Should().Be(RoomActionResult.SlotNotOpen, caseId);
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Story", "NR-1")]
	[Trait("Source", "tests/Design/black-box.md")]
	[InlineData("BB-31", 1)]
	[InlineData("BB-32", 2)]
	[InlineData("BB-33", 15)]
	[InlineData("BB-34", 16)]
	public void BB_31_To_34_SlotIndexInRange_IndexesAndMovesToTarget(string caseId, int targetIndex)
	{
		var player = RoomTestData.User(2);
		var room = RoomTestData.NormalRoom(player);
		room.Slots.Seat(player); // seated in slot 1

		room.Slots[targetIndex].Index.Should().Be(targetIndex, caseId);
		var (outcome, move) = room.Slots.ChangeSlot(player, targetIndex);
		outcome.Should().Be(RoomActionResult.Ok, caseId);
		if (targetIndex == 1)
			move.Should().BeNull(caseId);
		else
			move.Should().Be((1, targetIndex), caseId);
		room.Slots.Find(player)!.Index.Should().Be(targetIndex, caseId);
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Story", "NR-3")]
	[Trait("Source", "tests/Design/black-box.md")]
	[InlineData("BB-36", 1)]
	[InlineData("BB-39", 17)]
	public void BB_36_39_Resize_Outside2To16_ThrowsInvalidRoomSettings(string caseId, int size)
	{
		var host = RoomTestData.User(2);
		var room = RoomTestData.NormalRoom(host);

		var act = () => room.Settings.Configure(host, new RoomSettingsChange(Size: size));

		act.Should().Throw<InvalidRoomSettingsException>(caseId);
	}

	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Story", "NR-3")]
	[Trait("Source", "tests/Design/black-box.md")]
	public void BB_37_38_Resize_At2And16_OpensExactSlotCount()
	{
		var host = RoomTestData.User(2);
		var room = RoomTestData.NormalRoom(host);

		room.Settings.Configure(host, new RoomSettingsChange(Size: 2)).Outcome.Should().Be(RoomActionResult.Ok);
		room.Slots.Count(s => !s.Locked).Should().Be(2, "BB-37");
		room.Slots.Count(s => s.Locked).Should().Be(14, "BB-37");

		room.Settings.Configure(host, new RoomSettingsChange(Size: 16)).Outcome.Should().Be(RoomActionResult.Ok);
		room.Slots.Count(s => !s.Locked).Should().Be(16, "BB-38");
	}

	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Story", "NR-2")]
	[Trait("Source", "tests/Design/black-box.md")]
	public void BB_40_41_Seat_Accepts16thPlayer_AndRefuses17thWithFull()
	{
		var host = RoomTestData.User(2);
		var room = RoomTestData.NormalRoom(host);

		for (var i = 1; i <= 15; i++)
			room.Slots.Seat(RoomTestData.User(10 + i)).Outcome.Should().Be(RoomActionResult.Ok);

		var (sixteenthOutcome, sixteenthSlot) = room.Slots.Seat(RoomTestData.User(26));
		sixteenthOutcome.Should().Be(RoomActionResult.Ok, "BB-40");
		sixteenthSlot!.Index.Should().Be(16, "BB-40");

		var (seventeenthOutcome, seventeenthSlot) = room.Slots.Seat(RoomTestData.User(27));
		seventeenthOutcome.Should().Be(RoomActionResult.Full, "BB-41");
		seventeenthSlot.Should().BeNull("BB-41");
	}

	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Story", "NR-3")]
	[Trait("Source", "tests/Design/black-box.md")]
	public void BB_42_ResizeDown_KeepsPlayerInSlot16_AndLeavesOneOpenSlot()
	{
		var playerA = RoomTestData.User(2, "playerA");
		var playerB = RoomTestData.User(3, "playerB");
		var room = RoomTestData.NormalRoom(playerA);
		room.Slots.Seat(playerA);
		room.Slots.ChangeSlot(playerA, 16);

		room.Settings.Configure(playerA, new RoomSettingsChange(Size: 2)).Outcome.Should().Be(RoomActionResult.Ok);

		room.Slots[16].Player.Should().Be(playerA);
		room.Slots.Count(s => s.Player is null && !s.Locked).Should().Be(1);
		room.Slots.Seat(playerB).Outcome.Should().Be(RoomActionResult.Ok);
		room.Slots.Seat(RoomTestData.User(4)).Outcome.Should().Be(RoomActionResult.Full);
	}

	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Story", "NR-6")]
	[Trait("Source", "tests/Design/black-box.md")]
	public void BB_43_LockSlot_EnforcesBounds_BlocksOwnSlot_AndEvictsOtherPlayer()
	{
		var host = RoomTestData.User(2, "host");
		var guest = RoomTestData.User(3, "guest");
		var room = RoomTestData.NormalRoom(host);
		room.Slots.Seat(host);  // slot 1
		room.Slots.Seat(guest); // slot 2

		room.Slots.LockSlot(host, 0, RoomTestData.BaseTime).Outcome.Should().Be(RoomActionResult.SlotNotOpen);
		room.Slots.LockSlot(host, 17, RoomTestData.BaseTime).Outcome.Should().Be(RoomActionResult.SlotNotOpen);
		room.Slots.LockSlot(host, 1, RoomTestData.BaseTime).Outcome.Should().Be(RoomActionResult.OwnSlot);

		var (outcome, slot, locked, evicted, _) = room.Slots.LockSlot(host, 2, RoomTestData.BaseTime);
		outcome.Should().Be(RoomActionResult.Ok);
		slot.Should().Be(2);
		locked.Should().BeTrue();
		evicted.Should().Be(guest);
		room.Slots[2].Player.Should().BeNull();
		room.Slots[2].Locked.Should().BeTrue();

		var unlock = room.Slots.LockSlot(host, 2, RoomTestData.BaseTime);
		unlock.Outcome.Should().Be(RoomActionResult.Ok);
		unlock.Locked.Should().BeFalse();
	}

	[Fact]
	[Trait("Technique", "ST")]
	[Trait("Story", "TR-9")]
	[Trait("Source", "multiplayer.md")]
	public void RoomSlotLock_BlocksPlayerSelfMoveAndTeamToggle_AllowsManagerMove()
	{
		var host = RoomTestData.User(2, "host");
		var room = RoomTestData.NormalRoom(host);
		room.Settings.Configure(host, new RoomSettingsChange(TeamType: GameTeamType.TeamVs));
		room.Slots.Seat(host);

		room.Slots.SetLocked(true).Should().Be((RoomActionResult.Ok, true));
		room.Slots.ChangeSlot(host, 5).Outcome.Should().Be(RoomActionResult.RoomLocked);
		room.Slots.ToggleTeam(host).Outcome.Should().Be(RoomActionResult.RoomLocked);
		room.Slots.MovePlayer(host, 5).Outcome.Should().Be(RoomActionResult.Ok);
		room.Slots.Find(host)!.Index.Should().Be(5);
	}

	[Fact]
	[Trait("Technique", "ST")]
	[Trait("Story", "TR-9")]
	[Trait("Source", "multiplayer.md")]
	public void RoundLock_BlocksGameplayAndSlotChanges_AllowsNamePasswordAndPrivacy()
	{
		var creator = RoomTestData.User(2, "creator");
		var player = RoomTestData.User(3, "player");
		var room = RoomTestData.TournamentRoom(creator, password: "pw1");
		room.Settings.Configure(creator, new RoomSettingsChange(Beatmap: RoomTestData.SampleMap, TeamType: GameTeamType.TeamVs));
		room.Slots.Seat(player);
		room.Rounds.StartRound(RoomTestData.BaseTime).Outcome.Should().Be(RoomActionResult.Ok);

		// Gameplay settings are locked during a running round.
		room.Settings.Configure(creator, new RoomSettingsChange(Beatmap: RoomTestData.SampleMap)).Outcome.Should().Be(RoomActionResult.InProgress);
		room.Settings.Configure(creator, new RoomSettingsChange(ClearBeatmap: true)).Outcome.Should().Be(RoomActionResult.InProgress);
		room.Settings.Configure(creator, new RoomSettingsChange(Mode: GameMode.Taiko)).Outcome.Should().Be(RoomActionResult.InProgress);
		room.Settings.Configure(creator, new RoomSettingsChange(Mods: GameMods.Hidden)).Outcome.Should().Be(RoomActionResult.InProgress);
		room.Settings.Configure(creator, new RoomSettingsChange(Freemods: true)).Outcome.Should().Be(RoomActionResult.InProgress);
		room.Settings.Configure(creator, new RoomSettingsChange(TeamType: GameTeamType.HeadToHead)).Outcome.Should().Be(RoomActionResult.InProgress);
		room.Settings.Configure(creator, new RoomSettingsChange(WinCondition: GameWinCondition.Accuracy)).Outcome.Should().Be(RoomActionResult.InProgress);
		room.Settings.Configure(creator, new RoomSettingsChange(Size: 4)).Outcome.Should().Be(RoomActionResult.InProgress);

		// Slot mutations are locked during a running round.
		room.Slots.ChangeSlot(player, 2).Outcome.Should().Be(RoomActionResult.InProgress);
		room.Slots.MovePlayer(player, 2).Outcome.Should().Be(RoomActionResult.InProgress);
		room.Slots.SetReady(player, true).Outcome.Should().Be(RoomActionResult.InProgress);
		room.Slots.ToggleTeam(player).Outcome.Should().Be(RoomActionResult.InProgress);
		room.Slots.SetTeam(player, GameTeam.Blue).Outcome.Should().Be(RoomActionResult.InProgress);
		room.Slots.LockSlot(creator, 2, RoomTestData.BaseTime).Outcome.Should().Be(RoomActionResult.InProgress);

		// Name, password and privacy remain mutable during a running round.
		room.Settings.Configure(creator, new RoomSettingsChange(Name: "Finals G2", Password: "pw2", IsPrivate: true))
			.Should().Be((RoomActionResult.Ok, true));
		room.Settings.Name.Should().Be("Finals G2");
		room.Settings.Password.Should().Be("pw2");
		room.Settings.IsPrivate.Should().BeTrue();
	}

	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Story", "TR-10")]
	[Trait("Source", "multiplayer.md")]
	public void DropUnloaded_Uses60sLoadTimeoutWithFakeTimeProvider()
	{
		var clock = new FakeTimeProvider(RoomTestData.BaseTime);
		var p1 = RoomTestData.User(2, "fast");
		var p2 = RoomTestData.User(3, "slow");
		var room = RoomTestData.NormalRoom(p1);
		room.Settings.Configure(p1, new RoomSettingsChange(Beatmap: RoomTestData.SampleMap));
		room.Slots.Seat(p1);
		room.Slots.Seat(p2);
		room.Rounds.StartRound(clock.GetUtcNow());

		room.Rounds.MarkLoaded(p1, clock.GetUtcNow()).Outcome.Should().Be(RoomActionResult.Ok);

		clock.Advance(TimeSpan.FromMilliseconds(59_999));
		room.Rounds.DropUnloaded(clock.GetUtcNow()).Should().BeNull();

		clock.Advance(TimeSpan.FromMilliseconds(1));
		var progress = room.Rounds.DropUnloaded(clock.GetUtcNow());
		progress.Should().NotBeNull();
		progress!.AllLoaded.Should().BeTrue();
		progress.Dropped.Should().Equal([2]);
		room.Slots[2].Status.Should().Be(RoomSlotStatus.NotReady);
	}

	[Fact]
	[Trait("Technique", "DT")]
	[Trait("Story", "NR-3")]
	[Trait("Source", "multiplayer.md")]
	public void NR_3_NR_4_FreemodSplitsHostMods_AndStripsPlayerSpeedMods()
	{
		var host = RoomTestData.User(2, "host");
		var guest = RoomTestData.User(3, "guest");
		var room = RoomTestData.NormalRoom(host);
		room.Slots.Seat(host);
		room.Slots.Seat(guest);

		// Freemod off: host sets room mods; guest cannot set own slot mods.
		room.Settings.Configure(host, new RoomSettingsChange(Mods: GameMods.DoubleTime | GameMods.Hidden));
		room.Settings.MatchSettings.Mods.Should().Be(GameMods.DoubleTime | GameMods.Hidden);
		room.Slots.SetMods(guest, GameMods.HardRock).Outcome.Should().Be(RoomActionResult.NotFreemod);

		// Freemod on: speed mods stay on room, non-speed mods go to caller's slot; guest speed mods stripped.
		room.Settings.Configure(host, new RoomSettingsChange(Freemods: true));
		room.Settings.Configure(host, new RoomSettingsChange(Mods: GameMods.DoubleTime | GameMods.HardRock));
		room.Settings.MatchSettings.Mods.Should().Be(GameMods.DoubleTime);
		room.Slots.Find(host)!.Mods.Should().Be(GameMods.HardRock);

		room.Slots.SetMods(guest, GameMods.HalfTime | GameMods.Hidden).Outcome.Should().Be(RoomActionResult.Ok);
		room.Slots.Find(guest)!.Mods.Should().Be(GameMods.Hidden);
	}
}
