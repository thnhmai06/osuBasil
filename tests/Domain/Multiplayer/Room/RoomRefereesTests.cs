using Basil.Domain.Multiplayer.Room;

namespace Basil.Domain.Tests.Multiplayer.Room;

public sealed class RoomRefereesTests
{
	// U1 BVA 1.4 (BB-44 to BB-50): tournament rooms allow at most 8 referees; normal rooms allow none.
	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Story", "TR-8")]
	[Trait("Source", "tests/Design/black-box.md")]
	public void BB_44_45_46_48_49_TournamentRoom_RefereeCapacityBoundaries()
	{
		var creator = RoomTestData.User(2, "creator");
		var room = RoomTestData.TournamentRoom(creator);

		// BB-44: 0 -> 1
		var ref1 = room.Members.Of(RoomTestData.User(11, "ref1"));
		room.Members.AddReferee(ref1).Should().Be(RoomActionResult.Ok, "BB-44");
		room.Members.Referees.Should().HaveCount(1);

		// Fill to 7, then BB-45: 7 -> 8
		for (var i = 12; i <= 17; i++)
			room.Members.AddReferee(room.Members.Of(RoomTestData.User(i))).Should().Be(RoomActionResult.Ok);
		var ref8 = room.Members.Of(RoomTestData.User(18, "ref8"));
		room.Members.AddReferee(ref8).Should().Be(RoomActionResult.Ok, "BB-45");
		room.Members.Referees.Should().HaveCount(RoomRules.MaxReferees);

		// BB-48: duplicate ref at capacity returns AlreadyReferee, not TooManyReferees
		room.Members.AddReferee(ref8).Should().Be(RoomActionResult.AlreadyReferee, "BB-48");

		// BB-46: 9th referee refused
		var ref9 = room.Members.Of(RoomTestData.User(19, "ref9"));
		room.Members.AddReferee(ref9).Should().Be(RoomActionResult.TooManyReferees, "BB-46");
		room.Members.Referees.Should().HaveCount(RoomRules.MaxReferees);

		// BB-49: remove 1 frees a slot for ref9
		room.Members.RemoveReferee(ref1).Should().Be(RoomActionResult.Ok, "BB-49");
		room.Members.AddReferee(ref9).Should().Be(RoomActionResult.Ok, "BB-49");
		room.Members.Referees.Should().HaveCount(RoomRules.MaxReferees);
	}

	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Story", "TR-8")]
	[Trait("Source", "tests/Design/black-box.md")]
	public void BB_47_AddReferee_Creator_ReturnsIsCreator()
	{
		var creator = RoomTestData.User(2, "creator");
		var room = RoomTestData.TournamentRoom(creator);

		room.Members.AddReferee(room.Members.Of(creator)).Should().Be(RoomActionResult.IsCreator);
		room.Members.Referees.Should().BeEmpty();
	}

	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Story", "NR-5")]
	[Trait("Source", "tests/Design/black-box.md")]
	public void BB_50_NormalRoom_AddReferee_ReturnsNotTournament()
	{
		var host = RoomTestData.User(2, "host");
		var other = RoomTestData.User(3, "other");
		var room = RoomTestData.NormalRoom(host);

		room.Members.AddReferee(room.Members.Of(other)).Should().Be(RoomActionResult.NotTournament);
	}

	[Fact]
	[Trait("Technique", "DT")]
	[Trait("Story", "TR-8")]
	[Trait("Source", "multiplayer.md")]
	public void CreatorAndReferees_CannotBeKickedOrBanned()
	{
		var creator = RoomTestData.User(2, "creator");
		var referee = RoomTestData.User(3, "referee");
		var room = RoomTestData.TournamentRoom(creator);
		room.Members.AddReferee(room.Members.Of(referee)).Should().Be(RoomActionResult.Ok);
		room.Slots.Seat(creator);
		room.Slots.Seat(referee);

		room.Members.Kick(room.Members.Of(creator), RoomTestData.BaseTime).Outcome.Should().Be(RoomActionResult.IsManager);
		room.Members.Kick(room.Members.Of(referee), RoomTestData.BaseTime).Outcome.Should().Be(RoomActionResult.IsManager);
		room.Members.Ban(room.Members.Of(creator), RoomTestData.BaseTime).Outcome.Should().Be(RoomActionResult.IsManager);
		room.Members.Ban(room.Members.Of(referee), RoomTestData.BaseTime).Outcome.Should().Be(RoomActionResult.IsManager);
	}
}
