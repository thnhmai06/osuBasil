using Basil.Domain.Game;
using Basil.Domain.Multiplayer.Report.Matches;
using Basil.Domain.Multiplayer.Room;
using Basil.Domain.Users;

namespace Basil.Domain.Tests.Multiplayer.Room;

public sealed class RoomRulesAndLifecycleTests
{
	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "NR-1")]
	[Trait("Source", "multiplayer.md")]
	public void RoomKind_Normal_HasNoMatch_ForcesPublic_AndHostIsManager()
	{
		var opener = RoomTestData.User(2, "opener");

		var room = RoomTestData.NormalRoom(opener, password: "", requestPrivate: true);

		room.Kind.Should().Be(RoomKind.Normal);
		room.Match.Should().BeNull();
		room.Settings.IsPrivate.Should().BeFalse();
		room.Settings.Password.Should().BeEmpty();
		room.Managers.Should().Be(RoomPrivileges.Host);
		room.Members.Creator.Privileges.Should().Be(RoomPrivileges.Viewer);
		room.Members.Find(opener).Should().BeNull();
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "TR-1")]
	[Trait("Source", "multiplayer.md")]
	public void RoomKind_Tournament_RequiresMatch_AndModeratorsAreManagers()
	{
		var creator = RoomTestData.User(2, "creator", UserPrivileges.Player | UserPrivileges.Tournament);

		var room = RoomTestData.TournamentRoom(creator, password: "pw123");

		room.Kind.Should().Be(RoomKind.Tournament);
		room.Match.Should().NotBeNull();
		room.Managers.Should().Be(RoomPrivileges.Moderators);
		room.Managers.HasFlag(RoomPrivileges.Host).Should().BeFalse();
		room.Members.Creator.Privileges.Should().Be(RoomPrivileges.Creator);
		room.Members.Find(creator).Should().NotBeNull();
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "TR-1")]
	[Trait("Source", "multiplayer.md")]
	public void RoomCtor_KindAndMatchMismatch_ThrowsArgumentException()
	{
		var creator = RoomTestData.User(2);
		var data = new MatchData { Name = "Room", Creator = creator, StartedAt = RoomTestData.BaseTime, EndedAt = null };
		var otherData = new MatchData { Name = "Other", Creator = creator, StartedAt = RoomTestData.BaseTime, EndedAt = null };
		var match = new MatchRecord { Id = 1, Value = data };
		var otherMatch = new MatchRecord { Id = 2, Value = otherData };

		var normalWithMatch = () => new Basil.Domain.Multiplayer.Room.Room(RoomKind.Normal, data, match, new MatchSettings());
		var tournamentWithoutMatch = () => new Basil.Domain.Multiplayer.Room.Room(RoomKind.Tournament, data, null, new MatchSettings(), "pw");
		var tournamentWrongData = () => new Basil.Domain.Multiplayer.Room.Room(RoomKind.Tournament, data, otherMatch, new MatchSettings(), "pw");

		normalWithMatch.Should().Throw<ArgumentException>();
		tournamentWithoutMatch.Should().Throw<ArgumentException>();
		tournamentWrongData.Should().Throw<ArgumentException>();
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "TR-5")]
	[Trait("Source", "multiplayer.md")]
	public void TR_5_TournamentRoom_EmptyPasswordOnCreateOrConfigure_ThrowsInvalidRoomSettings()
	{
		var creator = RoomTestData.User(2);

		var createEmpty = () => RoomTestData.TournamentRoom(creator, password: "");
		createEmpty.Should().Throw<InvalidRoomSettingsException>();

		var room = RoomTestData.TournamentRoom(creator, password: "initial");
		var clearPassword = () => room.Settings.Configure(creator, new RoomSettingsChange(Password: ""));
		clearPassword.Should().Throw<InvalidRoomSettingsException>();
		room.Settings.Password.Should().Be("initial");
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "TR-6")]
	[Trait("Source", "multiplayer.md")]
	public void TR_6_TournamentRoom_NonEmptyPasswordChange_UpdatesAndChecksMatch()
	{
		var creator = RoomTestData.User(2);
		var room = RoomTestData.TournamentRoom(creator, password: "secret");

		// Ported from bancho.py/tests/unit/objects/match_test.py: incorrect password rejected.
		room.Settings.PasswordMatches("incorrect").Should().BeFalse();
		room.Settings.PasswordMatches("secret").Should().BeTrue();

		var (outcome, changed) = room.Settings.Configure(creator, new RoomSettingsChange(Password: "newpw"));
		outcome.Should().Be(RoomActionResult.Ok);
		changed.Should().BeTrue();
		room.Settings.PasswordMatches("secret").Should().BeFalse();
		room.Settings.PasswordMatches("newpw").Should().BeTrue();
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "NR-2")]
	[Trait("Source", "multiplayer.md")]
	public void NR_2_NormalRoom_EmptyPasswordMatchesAny_AndPrivateChangeRefused()
	{
		var opener = RoomTestData.User(2);
		var room = RoomTestData.NormalRoom(opener, password: "");

		room.Settings.PasswordMatches("").Should().BeTrue();
		room.Settings.PasswordMatches("anything").Should().BeTrue();

		var (outcome, changed) = room.Settings.Configure(opener, new RoomSettingsChange(IsPrivate: true));
		outcome.Should().Be(RoomActionResult.NotTournament);
		changed.Should().BeFalse();
		room.Settings.IsPrivate.Should().BeFalse();
	}

	// Decision Table 3.2 (BB-218 to BB-238): Room.Managers, Involves, and CanBeViewedBy rules.
	[Theory]
	[Trait("Technique", "DT")]
	[Trait("Story", "NR-9")]
	[Trait("Source", "tests/Design/black-box.md")]
	[InlineData("BB-218", UserPrivileges.Player, false, false)]
	[InlineData("BB-222", UserPrivileges.Player | UserPrivileges.Tournament, false, false)]
	[InlineData("BB-223", UserPrivileges.Player | UserPrivileges.Moderator, false, false)]
	[InlineData("BB-219", UserPrivileges.Player, true, true)]
	[InlineData("BB-221", UserPrivileges.Player | UserPrivileges.Tournament, true, true)]
	[InlineData("BB-224", UserPrivileges.Player | UserPrivileges.Owner, true, true)]
	public void BB_218_To_224_NormalRoom_VisibilityFollowsParticipation(string caseId, UserPrivileges effective,
		bool seated, bool expectedVisible)
	{
		var opener = RoomTestData.User(2, "opener");
		var actor = RoomTestData.User(3, "actor", effective);
		var room = RoomTestData.NormalRoom(opener);
		if (seated) room.Slots.Seat(actor);

		room.Managers.Should().Be(RoomPrivileges.Host, caseId);
		room.Involves(actor, effective).Should().Be(expectedVisible, caseId);
		room.CanBeViewedBy(actor, effective).Should().Be(expectedVisible, caseId);
	}

	[Theory]
	[Trait("Technique", "DT")]
	[Trait("Story", "TR-13")]
	[Trait("Source", "tests/Design/black-box.md")]
	[InlineData("BB-227", false, false, UserPrivileges.Player, false, true)]
	[InlineData("BB-228", true, false, UserPrivileges.Player, false, false)]
	[InlineData("BB-229", true, true, UserPrivileges.Player, true, true)]
	[InlineData("BB-234", true, false, UserPrivileges.Player | UserPrivileges.Tournament, true, true)]
	[InlineData("BB-235", true, false, UserPrivileges.Player | UserPrivileges.Moderator, false, false)]
	[InlineData("BB-236", true, false, UserPrivileges.Player | UserPrivileges.Owner, false, false)]
	public void BB_227_To_236_TournamentRoom_VisibilityAndInvolvement(string caseId, bool isPrivate, bool seated,
		UserPrivileges effective, bool expectedInvolves, bool expectedCanView)
	{
		var creator = RoomTestData.User(2, "creator", UserPrivileges.Player | UserPrivileges.Tournament);
		var actor = RoomTestData.User(3, "actor", effective);
		var room = RoomTestData.TournamentRoom(creator, isPrivate: isPrivate);
		if (seated) room.Slots.Seat(actor);

		room.Managers.Should().Be(RoomPrivileges.Moderators, caseId);
		room.Involves(actor, effective).Should().Be(expectedInvolves, caseId);
		room.CanBeViewedBy(actor, effective).Should().Be(expectedCanView, caseId);
	}

	[Fact]
	[Trait("Technique", "DT")]
	[Trait("Story", "TR-8")]
	[Trait("Source", "tests/Design/black-box.md")]
	public void BB_232_233_237_CreatorAndReferee_InvolvementRequiresPlayerWithoutTournament()
	{
		var creator = RoomTestData.User(2, "creator");
		var referee = RoomTestData.User(3, "referee");
		var room = RoomTestData.TournamentRoom(creator, isPrivate: true);
		room.Members.AddReferee(room.Members.Of(referee)).Should().Be(RoomActionResult.Ok);

		room.Involves(creator, UserPrivileges.Player).Should().BeTrue("BB-233");
		room.CanBeViewedBy(creator, UserPrivileges.Player).Should().BeTrue("BB-233");
		room.Involves(referee, UserPrivileges.Player).Should().BeTrue("BB-232");
		room.CanBeViewedBy(referee, UserPrivileges.Player).Should().BeTrue("BB-232");

		// BB-237: losing Player without Tournament drops involvement and private visibility.
		room.Involves(creator, UserPrivileges.None).Should().BeFalse("BB-237");
		room.CanBeViewedBy(creator, UserPrivileges.None).Should().BeFalse("BB-237");
		room.Involves(referee, UserPrivileges.None).Should().BeFalse("BB-237");
		room.CanBeViewedBy(referee, UserPrivileges.None).Should().BeFalse("BB-237");
	}

	// Ported from bancho.py/tests/unit/objects/match_test.py: join in TeamVs, host handoff on leave, empty room.
	[Fact]
	[Trait("Technique", "ST")]
	[Trait("Story", "NR-1")]
	[Trait("Source", "bancho.py/tests/unit/objects/match_test.py")]
	public void MatchLifecycle_TeamVsJoin_HostDepartureTransfersHost_LastLeaveEmpties()
	{
		var host = RoomTestData.User(3, "host");
		var guest = RoomTestData.User(4, "guest");
		var room = RoomTestData.NormalRoom(host, "secret", new MatchSettings { TeamType = GameTeamType.TeamVs });

		var (hOut, hSlot) = room.Slots.Seat(host);
		var (gOut, gSlot) = room.Slots.Seat(guest);

		hOut.Should().Be(RoomActionResult.Ok);
		gOut.Should().Be(RoomActionResult.Ok);
		hSlot!.Status.Should().Be(RoomSlotStatus.NotReady);
		gSlot!.Status.Should().Be(RoomSlotStatus.NotReady);
		gSlot.Team.Should().Be(GameTeam.Red);
		room.Members.Host!.Record.Should().Be(host);

		room.Slots.Leave(host, RoomTestData.BaseTime).Outcome.Should().Be(RoomActionResult.Ok);
		room.Slots[1].Player.Should().BeNull();
		room.Members.Host!.Record.Should().Be(guest);

		room.Slots.Leave(guest, RoomTestData.BaseTime).Outcome.Should().Be(RoomActionResult.Ok);
		room.Slots[2].Player.Should().BeNull();
		room.Members.Host.Should().BeNull();
	}

	// Ported from bancho.py/tests/unit/objects/match_test.py: start skips NoMap players.
	[Fact]
	[Trait("Technique", "ST")]
	[Trait("Story", "MAP-7")]
	[Trait("Source", "bancho.py/tests/unit/objects/match_test.py")]
	public void StartRound_OnlyIncludesPlayersWithBeatmap_LeavesNoMapPlayerInNoMap()
	{
		var ready = RoomTestData.User(3, "ready");
		var noMap = RoomTestData.User(4, "nomap");
		var room = RoomTestData.NormalRoom(ready);
		room.Settings.Configure(ready, new RoomSettingsChange(Beatmap: RoomTestData.SampleMap));
		room.Slots.Seat(ready);
		room.Slots.Seat(noMap);
		room.Slots.SetReady(ready, true);
		room.Slots.SetHasMap(noMap, false);

		var (outcome, round, players, _) = room.Rounds.StartRound(RoomTestData.BaseTime);

		outcome.Should().Be(RoomActionResult.Ok);
		round.Should().NotBeNull();
		room.Rounds.InProgress.Should().BeTrue();
		players.Should().ContainSingle().Which.Should().Be(ready);
		room.Slots[1].Status.Should().Be(RoomSlotStatus.Playing);
		room.Slots[2].Status.Should().Be(RoomSlotStatus.NoMap);
	}
}
