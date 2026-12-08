using Basil.Domain.Game;
using Basil.Domain.Multiplayer.Room;
using Basil.Domain.Users;
using Basil.Shared.Structures.Cryptography;
using static Basil.Domain.Tests.Multiplayer.Room.RoomTestData;

namespace Basil.Domain.Tests.Multiplayer.Room;

using Room = Basil.Domain.Multiplayer.Room.Room;

// Source for every case: docs/explanation/multiplayer/multiplayer.md ("Slots", "Closing", "Invariants").
public sealed class RoomMutationTests
{
	private static readonly UserRecord A = User(1), B = User(2), C = User(3);

	private static Room Seated(params UserRecord[] players)
	{
		var room = NormalRoom(A);
		foreach (var player in players) room.Slots.Seat(player);
		return room;
	}

	// A tournament room, so that its creator A is a manager.
	private static Room Tournament(params UserRecord[] players)
	{
		var room = TournamentRoom(A);
		foreach (var player in players) room.Slots.Seat(player);
		return room;
	}

	private static void Set(Room room, RoomSettingsChange change, UserRecord? caller = null) =>
		room.Settings.Configure(caller, change).Outcome.Should().Be(RoomActionResult.Ok);

	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_20_ArrangeSlots_MovesPlayersAndLocks()
	{
		var room = Seated(A, B);
		Set(room, new RoomSettingsChange(TeamType: GameTeamType.TeamVs));
		room.Slots.SetReady(B, true);

		room.Slots.ArrangeSlots([
			new SlotArrangement(1, null, null, true),
			new SlotArrangement(2, A, GameTeam.Blue, false),
			new SlotArrangement(16, B, null, false)
		]).Should().Be(RoomActionResult.Ok);

		room.Slots[1].Player.Should().BeNull();
		room.Slots[1].Locked.Should().BeTrue();
		room.Slots[2].Player.Should().Be(A);
		room.Slots[2].Team.Should().Be(GameTeam.Blue);
		room.Slots[16].Player.Should().Be(B);
		room.Slots[16].Team.Should().Be(GameTeam.Red);
		room.Slots[16].Status.Should().Be(RoomSlotStatus.Ready);
	}

	[Theory]
	[Trait("Technique", "Mutation")]
	[InlineData("index 0"), InlineData("index 17"), InlineData("player on locked slot"), InlineData("duplicate index")]
	[InlineData("player missing"), InlineData("stranger instead"), InlineData("player twice")]
	public void M1_DOM_21_ArrangeSlots_InvalidArrangementChangesNothing(string flaw)
	{
		var room = Seated(A, B);
		var a = new SlotArrangement(1, A, null, false);
		var b = new SlotArrangement(2, B, null, false);
		SlotArrangement[] arrangement = flaw switch
		{
			"index 0" => [a, b, new SlotArrangement(0, null, null, false)],
			"index 17" => [a, b, new SlotArrangement(17, null, null, false)],
			"player on locked slot" => [a, b with { Locked = true }],
			"duplicate index" => [a, b, new SlotArrangement(2, null, null, false)],
			"player missing" => [a],
			"stranger instead" => [a, b with { Player = C }],
			_ => [a, b, new SlotArrangement(3, B, null, false)]
		};

		FluentActions.Invoking(() => room.Slots.ArrangeSlots(arrangement)).Should().Throw<InvalidRoomSettingsException>();
		room.Slots[1].Player.Should().Be(A);
		room.Slots[2].Player.Should().Be(B);
	}

	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_22_ReadyAndMapChanges_ReportTheChangedSlot()
	{
		var room = Seated(A);

		room.Slots.SetReady(A, true).Changed.Should().Be(1);
		room.Slots[1].Status.Should().Be(RoomSlotStatus.Ready);
		room.Slots.SetReady(A, true).Changed.Should().BeNull();
		room.Slots.SetReady(A, false).Changed.Should().Be(1);
		room.Slots[1].Status.Should().Be(RoomSlotStatus.NotReady);
		room.Slots.SetHasMap(A, false).Changed.Should().Be(1);
		room.Slots[1].Status.Should().Be(RoomSlotStatus.NoMap);
		room.Slots.SetHasMap(A, false).Changed.Should().BeNull();
		room.Slots.SetHasMap(A, true).Changed.Should().Be(1);
		room.Slots[1].Status.Should().Be(RoomSlotStatus.NotReady);
	}

	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_37_TeamChanges_NeedATeamMode_AndReportTheChangedSlot()
	{
		var room = Seated(A);

		room.Slots.ToggleTeam(A).Outcome.Should().Be(RoomActionResult.NoTeams);
		room.Slots.SetTeam(A, GameTeam.Blue).Outcome.Should().Be(RoomActionResult.NoTeams);
		Set(room, new RoomSettingsChange(TeamType: GameTeamType.TeamVs));
		room.Slots.ToggleTeam(A).Team.Should().Be(GameTeam.Blue);
		room.Slots.ToggleTeam(A).Team.Should().Be(GameTeam.Red);
		room.Slots.SetTeam(A, GameTeam.Red).Changed.Should().BeNull();
		room.Slots.SetTeam(A, GameTeam.Blue).Changed.Should().Be(1);
	}

	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_38_PlayerMods_ReportTheChangedSlotOnce()
	{
		var room = Seated(A);
		Set(room, new RoomSettingsChange(Freemods: true));

		room.Slots.SetMods(A, GameMods.Hidden).Changed.Should().Be(1);
		room.Slots.SetMods(A, GameMods.Hidden).Changed.Should().BeNull();
	}

	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_23_OccupiedSlotsAreNotOpen()
	{
		var room = Seated(A, B);

		room.Slots.ChangeSlot(A, 2).Outcome.Should().Be(RoomActionResult.SlotNotOpen);
		room.Slots.MovePlayer(A, 2).Outcome.Should().Be(RoomActionResult.SlotNotOpen);
		room.Slots[2].Player.Should().Be(B);
	}

	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_24_ReseatResetsTheSlotButKeepsTheTeam_AndLockIsIdempotent()
	{
		var room = Seated(A);
		Set(room, new RoomSettingsChange(TeamType: GameTeamType.TeamVs));
		room.Slots.SetTeam(A, GameTeam.Blue);
		room.Slots.SetReady(A, true);

		room.Slots.Reseat(A, BaseTime).Outcome.Should().Be(RoomActionResult.Ok);

		room.Slots[1].Status.Should().Be(RoomSlotStatus.NotReady);
		room.Slots[1].Team.Should().Be(GameTeam.Blue);
		room.Slots.SetLocked(false).Changed.Should().BeFalse();
		room.Slots.SetLocked(true).Changed.Should().BeTrue();
		room.Slots.SetLocked(true).Changed.Should().BeFalse();
	}

	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_25_ClosedRoom_RefusesEveryAction()
	{
		var room = Seated(A);
		var member = room.Members.Of(B);
		room.Close(BaseTime);

		room.Members.Add(B).Should().Be(RoomActionResult.RoomClosed);
		room.Members.Remove(A).Should().Be(RoomActionResult.RoomClosed);
		room.Members.Unban(member).Should().Be(RoomActionResult.RoomClosed);
		room.Members.SetHost(null).Should().Be((RoomActionResult.RoomClosed, false));
		var ban = room.Members.Ban(member, BaseTime);
		ban.Outcome.Should().Be(RoomActionResult.RoomClosed);
		ban.Added.Should().BeFalse();
		room.Settings.Configure(null, new RoomSettingsChange(Name: "x")).Should().Be((RoomActionResult.RoomClosed, false));
		room.Slots.ArrangeSlots([]).Should().Be(RoomActionResult.RoomClosed);
		room.Slots.SetLocked(true).Should().Be((RoomActionResult.RoomClosed, false));
		var locked = room.Slots.LockSlot(null, 2, BaseTime);
		locked.Outcome.Should().Be(RoomActionResult.RoomClosed);
		locked.Locked.Should().BeFalse();
		room.Slots.Reseat(A, BaseTime).Outcome.Should().Be(RoomActionResult.RoomClosed);
	}

	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_26_RunningRound_RefusesArrangementLockAndSettings()
	{
		var room = Seated(A);
		Set(room, new RoomSettingsChange(Beatmap: SampleMap));
		room.Rounds.StartRound(BaseTime);

		room.Slots.ArrangeSlots([]).Should().Be(RoomActionResult.InProgress);
		var locked = room.Slots.LockSlot(null, 2, BaseTime);
		locked.Outcome.Should().Be(RoomActionResult.InProgress);
		locked.Locked.Should().BeFalse();
		room.Settings.Configure(null, new RoomSettingsChange(Size: 4)).Should().Be((RoomActionResult.InProgress, false));
	}

	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_27_LockSlotRefusals_DoNotReportALock()
	{
		var room = Seated(A);

		var missing = room.Slots.LockSlot(null, 17, BaseTime);
		missing.Outcome.Should().Be(RoomActionResult.SlotNotOpen);
		missing.Locked.Should().BeFalse();
		var own = room.Slots.LockSlot(A, 1, BaseTime);
		own.Outcome.Should().Be(RoomActionResult.OwnSlot);
		own.Locked.Should().BeFalse();
	}

	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_28_MembersCanBeAddedRemovedBannedAndUnbanned()
	{
		var room = Tournament(A);
		var b = room.Members.Of(B);

		room.Members.Remove(B).Should().Be(RoomActionResult.NotInRoom);
		room.Members.Add(B).Should().Be(RoomActionResult.Ok);
		room.Members.Add(B).Should().Be(RoomActionResult.AlreadyMember);
		room.Members.Remove(A).Should().Be(RoomActionResult.IsManager);
		room.Members.Remove(B).Should().Be(RoomActionResult.Ok);
		room.Members.Find(B).Should().BeNull();

		room.Members.Unban(b).Should().Be(RoomActionResult.NotBanned);
		room.Members.Add(B);
		var ban = room.Members.Ban(b, BaseTime);
		ban.Added.Should().BeTrue();
		ban.Vacated.Should().BeNull();
		room.Members.Find(B).Should().BeNull();
		room.Members.Add(B).Should().Be(RoomActionResult.Banned);
		room.Members.Ban(b, BaseTime).Added.Should().BeFalse();
		room.Members.Unban(b).Should().Be(RoomActionResult.Ok);
		room.Members.Add(B).Should().Be(RoomActionResult.Ok);
	}

	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_29_SeatedPlayerIsNotRemovable_ABanVacates_AndManagersAreNotBanned()
	{
		var room = Tournament(A, B);

		room.Members.Remove(B).Should().Be(RoomActionResult.IsPlayer);
		var ban = room.Members.Ban(room.Members.Of(B), BaseTime);

		ban.Vacated.Should().Be(2);
		room.Slots[2].Player.Should().BeNull();
		var host = room.Members.Ban(room.Members.Of(A), BaseTime);
		host.Outcome.Should().Be(RoomActionResult.IsManager);
		host.Added.Should().BeFalse();
		room.Members.Banned.Should().Equal(B);
	}

	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_30_HostMovesOnlyToASeatedPlayer()
	{
		var room = Seated(A, B, C);

		room.Members.SetHost(room.Members.Of(User(9))).Should().Be((RoomActionResult.NotInRoom, false));
		room.Members.SetHost(room.Members.Of(A)).Should().Be((RoomActionResult.Ok, false));
		room.Members.SetHost(room.Members.Of(C)).Should().Be((RoomActionResult.Ok, true));
		room.Members.Host!.Record.Should().Be(C);
		room.Members.Find(A)!.Has(RoomPrivileges.Host).Should().BeFalse();

		room.Slots.Leave(B, BaseTime);
		room.Members.Host!.Record.Should().Be(C);
		room.Members.Find(A)!.Has(RoomPrivileges.Host).Should().BeFalse();
		room.Members.Find(B).Should().BeNull();

		room.Members.SetHost(null).Should().Be((RoomActionResult.Ok, true));
		room.Members.Host.Should().BeNull();
	}

	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_31_OfKeepsTheRolesOfAnExistingMember()
	{
		var room = TournamentRoom(A);

		room.Members.Of(A).Has(RoomPrivileges.Creator).Should().BeTrue();
	}

	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_32_TagTypes_ExistOnlyInStandard()
	{
		var room = Seated(A);

		room.Settings.Configure(null, new RoomSettingsChange(Mode: GameMode.Taiko, TeamType: GameTeamType.TagCoop))
			.Should().Be((RoomActionResult.TagNotAvailable, false));
		Set(room, new RoomSettingsChange(TeamType: GameTeamType.TagCoop));
		Set(room, new RoomSettingsChange(Mode: GameMode.Taiko));
		room.Settings.MatchSettings.TeamType.Should().Be(GameTeamType.HeadToHead);

		Set(room, new RoomSettingsChange(Mode: GameMode.Standard, TeamType: GameTeamType.TagTeamVs));
		room.Settings.MatchSettings.TeamType.Should().Be(GameTeamType.TagTeamVs);
		Set(room, new RoomSettingsChange(Mode: GameMode.Catch));
		room.Settings.MatchSettings.TeamType.Should().Be(GameTeamType.TeamVs);
		room.Slots[1].Team.Should().Be(GameTeam.Red);
		Set(room, new RoomSettingsChange(TeamType: GameTeamType.HeadToHead));
		room.Slots[1].Team.Should().BeNull();
	}

	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_33_NewBeatmapUnreadiesPlayers_OtherChangesDoNot()
	{
		var room = Seated(A);
		Set(room, new RoomSettingsChange(Beatmap: SampleMap));
		room.Slots.SetReady(A, true);

		room.Settings.Configure(null, new RoomSettingsChange()).Should().Be((RoomActionResult.Ok, false));
		Set(room, new RoomSettingsChange(Name: "renamed"));
		room.Slots[1].Status.Should().Be(RoomSlotStatus.Ready);
		room.Settings.Beatmap.Should().Be(SampleMap);

		Set(room, new RoomSettingsChange(ClearBeatmap: true));
		room.Slots[1].Status.Should().Be(RoomSlotStatus.NotReady);
		room.Settings.Beatmap.Should().BeNull();
	}

	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_34_Freemods_SpeedModsStayWithTheRoom_OthersWithThePlayers()
	{
		var room = Seated(A, B);
		Set(room, new RoomSettingsChange(Mods: GameMods.Hidden | GameMods.DoubleTime));

		Set(room, new RoomSettingsChange(Freemods: true));
		room.Settings.MatchSettings.Mods.Should().Be(GameMods.DoubleTime);
		room.Slots[2].Mods.Should().Be(GameMods.Hidden);

		room.Slots.SetMods(A, GameMods.HardRock);
		Set(room, new RoomSettingsChange(Freemods: false));
		room.Settings.MatchSettings.Freemods.Should().BeFalse();
		room.Settings.MatchSettings.Mods.Should().Be(GameMods.DoubleTime | GameMods.HardRock);
		room.Slots[1].Mods.Should().Be(GameMods.NoMod);

		// One change that turns free mods on and names mods: the seated caller keeps the non-speed ones.
		Set(room, new RoomSettingsChange(Freemods: true, Mods: GameMods.Flashlight | GameMods.HalfTime), B);
		room.Settings.MatchSettings.Mods.Should().Be(GameMods.HalfTime);
		room.Slots[2].Mods.Should().Be(GameMods.Flashlight);
	}

	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_35_ModeChangeStripsModsTheModeDoesNotAllow()
	{
		var room = Seated(A);
		Set(room, new RoomSettingsChange(Freemods: true));
		room.Slots.SetMods(A, GameMods.SpunOut | GameMods.Hidden);

		Set(room, new RoomSettingsChange(Mode: GameMode.Taiko));

		room.Slots[1].Mods.Should().Be(GameMods.Hidden);
	}

	// Source: bancho.py app/api/domains/cho.py MatchChangeSettings - a client sends its full settings and
	// only what differs from the room is applied.
	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_36_ChangeTowards_NamesOnlyTheDifferences()
	{
		var room = Seated(A);
		Set(room, new RoomSettingsChange(Beatmap: SampleMap));
		var now = room.Settings.MatchSettings;

		room.Settings.ChangeTowards(new WantedRoomSettings(room.Settings.Name, now.Mods, now.Freemods, SampleMap,
			now.Mode, now.TeamType, now.WinCondition)).Should().Be(new RoomSettingsChange());

		var other = SampleMap with { Hash = Md5Hash.Parse("ffffffffffffffffffffffffffffffff") };
		room.Settings.ChangeTowards(new WantedRoomSettings("renamed", GameMods.Hidden, true, other,
				GameMode.Taiko, GameTeamType.TeamVs, GameWinCondition.Accuracy))
			.Should().Be(new RoomSettingsChange("renamed", other, GameMode.Taiko, GameMods.Hidden, true,
				GameTeamType.TeamVs, GameWinCondition.Accuracy));
	}
}
