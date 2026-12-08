using Basil.Domain.Game;
using Basil.Domain.Multiplayer.Room;
using Basil.Domain.Scores;
using Basil.Domain.Users;
using Basil.Shared.Structures.Cryptography;
using static Basil.Domain.Tests.Multiplayer.Room.RoomTestData;

namespace Basil.Domain.Tests.Multiplayer.Room;

using Room = Basil.Domain.Multiplayer.Room.Room;

// Source for every case: docs/explanation/multiplayer/multiplayer.md, "Rounds" and "How scores settle a round".
public sealed class RoundMutationTests
{
	private static readonly UserRecord A = User(1), B = User(2), C = User(3);

	private static DateTimeOffset At(int seconds) => BaseTime.AddSeconds(seconds);

	private static Room Seated(params UserRecord[] players)
	{
		var room = NormalRoom(A);
		foreach (var player in players) room.Slots.Seat(player);
		room.Settings.Configure(null, new RoomSettingsChange(Beatmap: SampleMap));
		return room;
	}

	private static Room Started(params UserRecord[] players)
	{
		var room = Seated(players);
		room.Rounds.StartRound(BaseTime);
		return room;
	}

	private static ScoreRecord Score(UserRecord player, Md5Hash? beatmap = null, int id = 1) => new()
	{
		Id = id,
		Value = new ScoreData(player.Id, beatmap ?? SampleMap.Hash, GameMode.Standard, GameMods.NoMod,
			new ScoreState(new HitCounts(1, 0, 0, 0, 0, 0), 100, 1, 1, true), Grade.X, true, BaseTime)
	};

	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_06_StartNeedsBeatmap_AndNumbersRoundsFromOne()
	{
		var room = NormalRoom(A);
		room.Slots.Seat(A);
		room.Rounds.CheckStart().Should().Be(RoomActionResult.NoBeatmap);
		room.Rounds.Settle().Outcome.Should().Be(RoomActionResult.NotInProgress);
		room.Rounds.AbortRound(BaseTime).Outcome.Should().Be(RoomActionResult.NotInProgress);

		room.Settings.Configure(null, new RoomSettingsChange(Beatmap: SampleMap));
		room.Rounds.CheckStart().Should().Be(RoomActionResult.Ok);
		room.Rounds.StartRound(BaseTime).Round!.Index.Should().Be(1);

		var (outcome, aborted) = room.Rounds.AbortRound(At(5));
		outcome.Should().Be(RoomActionResult.Ok);
		aborted!.Aborted.Should().BeTrue();
		aborted.EndedAt.Should().Be(At(5));
		room.Slots[1].Status.Should().Be(RoomSlotStatus.NotReady);
		room.Rounds.Settle().Outcome.Should().Be(RoomActionResult.RoundMismatch);
		room.Rounds.StartRound(At(6)).Round!.Index.Should().Be(2);
	}

	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_07_AllLoadedAndAllSkipped_AreAnnouncedOncePerRound()
	{
		var room = Started(A, B);
		for (var round = 0; round < 2; round++)
		{
			room.Slots[1].Loaded.Should().BeFalse();
			room.Slots[1].IntroSkipped.Should().BeFalse();

			room.Rounds.MarkLoaded(A, BaseTime).Signal!.Value.All.Should().BeFalse();
			room.Rounds.MarkLoaded(B, BaseTime).Signal!.Value.All.Should().BeTrue();
			room.Rounds.MarkLoaded(B, BaseTime).Signal.Should().BeNull();

			room.Rounds.SkipIntro(A).Signal!.Value.All.Should().BeFalse();
			room.Rounds.SkipIntro(A).Signal.Should().BeNull();
			room.Rounds.SkipIntro(B).Signal!.Value.All.Should().BeTrue();

			var failed = room.Rounds.ReportFailed(B);
			failed.Outcome.Should().Be(RoomActionResult.Ok);
			failed.Signal!.Value.All.Should().BeFalse();
			failed.Signal.Value.Slot.Should().Be(2);

			room.Rounds.AbortRound(BaseTime);
			room.Slots[1].Loaded.Should().BeNull();
			room.Slots[1].IntroSkipped.Should().BeNull();
			room.Rounds.StartRound(BaseTime);
		}
	}

	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_08_RoundEndsWhenTheLastPlayerFinishes()
	{
		var room = Started(A, B);

		var first = room.Rounds.ReportCompleted(A, At(1)).Signal!.Value;
		first.All.Should().BeFalse();
		room.Rounds.InProgress.Should().BeTrue();
		room.Slots[1].Status.Should().Be(RoomSlotStatus.Complete);
		room.Rounds.ReportCompleted(A, At(1)).Outcome.Should().Be(RoomActionResult.NotPlaying);
		room.Rounds.Settle().Outcome.Should().Be(RoomActionResult.InProgress);

		var last = room.Rounds.ReportCompleted(B, At(2)).Signal!.Value;
		last.All.Should().BeTrue();
		last.Round.Aborted.Should().BeFalse();
		last.Round.EndedAt.Should().Be(At(2));
		room.Slots[1].Status.Should().Be(RoomSlotStatus.NotReady);
	}

	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_09_ScoresAreAcceptedOncePerAwaitedPlayer_ThenDecidedOnce()
	{
		var room = Started(A, B);
		var other = Md5Hash.Parse("ffffffffffffffffffffffffffffffff");
		room.Rounds.AwaitsScore(A, SampleMap.Hash).Should().BeTrue();
		room.Rounds.AwaitsScore(A, other).Should().BeFalse();
		room.Rounds.AwaitsScore(C, SampleMap.Hash).Should().BeFalse();
		room.Rounds.ReportCompleted(A, At(1));
		room.Rounds.ReportCompleted(B, At(1));

		room.Rounds.ReceiveScore(Score(A, other), A).Outcome.Should().Be(RoomActionResult.RoundMismatch);
		var accepted = room.Rounds.ReceiveScore(Score(A), A);
		accepted.Outcome.Should().Be(RoomActionResult.Ok);
		accepted.Settlement!.Scores.Should().ContainSingle();
		accepted.Settlement.Missing.Should().Equal(B);
		room.Rounds.ReceiveScore(Score(A, id: 2), A).Outcome.Should().Be(RoomActionResult.RoundMismatch);

		var (outcome, decision) = room.Rounds.Settle();
		outcome.Should().Be(RoomActionResult.Ok);
		decision!.Missing.Should().Equal(B);
		decision.Result.Should().NotBeNull();
		decision.Round.Result.Should().Be(decision.Result);
		room.Rounds.Settlement!.Closed.Should().BeTrue();
		room.Rounds.Settle().Outcome.Should().Be(RoomActionResult.RoundMismatch);
		room.Rounds.ReceiveScore(Score(B, id: 3), B).Outcome.Should().Be(RoomActionResult.RoundMismatch);
		room.Rounds.AwaitsScore(B, SampleMap.Hash).Should().BeFalse();
	}

	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_10_LeaverBeforeFinishingOwesNoScore_FinishedLeaverStillDoes()
	{
		var room = Started(A, B, C);
		room.Rounds.ReportCompleted(A, At(1));
		room.Slots.Leave(A, At(2));
		room.Slots.Leave(B, At(2));

		room.Rounds.Settlement!.HasParticipants.Should().BeTrue();
		room.Rounds.Settlement.HasCompletions.Should().BeTrue();
		room.Rounds.Settlement.Missing.Should().BeEquivalentTo([A, C]);
		room.Rounds.ReceiveScore(Score(B), B).Outcome.Should().Be(RoomActionResult.RoundMismatch);
	}

	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_11_NobodyToPlay_EndsAtOnceWithoutResult()
	{
		var room = Seated(A);
		room.Slots.SetHasMap(A, false);

		var started = room.Rounds.StartRound(BaseTime);

		started.Players.Should().BeEmpty();
		room.Rounds.InProgress.Should().BeFalse();
		started.Round!.Aborted.Should().BeFalse();
		room.Rounds.Settlement!.HasParticipants.Should().BeFalse();
		room.Rounds.Settlement.HasCompletions.Should().BeFalse();
		room.Rounds.Settle().Decision.Should().BeNull();
	}

	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_12_NextRoundDecidesThePreviousOne()
	{
		var room = Started(A);
		var first = room.Rounds.LastRound!;
		room.Rounds.ReportCompleted(A, At(1));

		var previous = room.Rounds.StartRound(At(2)).Previous!;

		previous.Round.Should().BeSameAs(first);
		previous.Missing.Should().Equal(A);
	}

	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_13_LoadTimeoutRunsFromTheFirstLoad()
	{
		var room = Started(A, B, C);
		room.Rounds.MarkLoaded(A, At(10));
		room.Rounds.MarkLoaded(B, At(40));
		room.Rounds.DropUnloaded(At(69)).Should().BeNull();

		var progress = room.Rounds.DropUnloaded(At(70))!;

		progress.Dropped.Should().Equal(3);
		progress.AllLoaded.Should().BeTrue();
		progress.Completed.Should().BeFalse();
		room.Slots[3].Status.Should().Be(RoomSlotStatus.NotReady);
		room.Rounds.Settlement!.Missing.Should().BeEquivalentTo([A, B]);
		room.Rounds.DropUnloaded(At(71)).Should().BeNull();
	}

	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_14_LoadTimeoutRunsFromTheStartWhenNobodyLoaded()
	{
		var room = Started(A);
		room.Rounds.DropUnloaded(At(59)).Should().BeNull();

		var progress = room.Rounds.DropUnloaded(At(60))!;

		progress.Completed.Should().BeTrue();
		progress.Dropped.Should().Equal(1);
		progress.AllLoaded.Should().BeFalse();
		progress.AllSkipped.Should().BeFalse();
		room.Rounds.InProgress.Should().BeFalse();
		progress.Round.Aborted.Should().BeFalse();
	}

	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_15_DroppingTheLastUnloaded_AnnouncesAllLoadedAgainInANewRound()
	{
		var room = Started(A, B);
		room.Rounds.MarkLoaded(A, At(1));
		room.Rounds.MarkLoaded(B, At(1));
		room.Rounds.AbortRound(At(2));
		room.Rounds.StartRound(At(3));
		room.Rounds.MarkLoaded(A, At(4));

		var progress = room.Rounds.DropUnloaded(At(64))!;

		progress.Dropped.Should().Equal(2);
		progress.AllLoaded.Should().BeTrue();
		progress.AllSkipped.Should().BeFalse();
	}

	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_16_LeavingCanCompleteTheAllLoadedAndAllSkippedStates()
	{
		var d = User(4);
		var room = Started(A, B, C, d);
		room.Rounds.MarkLoaded(A, At(1));
		room.Rounds.SkipIntro(A);
		room.Slots.Leave(d, At(1)).Progress.Should().BeNull();
		room.Rounds.MarkLoaded(B, At(1));

		var loaded = room.Slots.Leave(C, At(2)).Progress!;
		loaded.AllLoaded.Should().BeTrue();
		loaded.AllSkipped.Should().BeFalse();
		loaded.Completed.Should().BeFalse();

		var skipped = room.Slots.Leave(B, At(3)).Progress!;
		skipped.AllLoaded.Should().BeFalse();
		skipped.AllSkipped.Should().BeTrue();

		var done = room.Slots.Leave(A, At(4)).Progress!;
		done.Completed.Should().BeTrue();
		done.AllLoaded.Should().BeFalse();
		done.AllSkipped.Should().BeFalse();
		done.Round.Aborted.Should().BeFalse();
		done.Round.EndedAt.Should().Be(At(4));
	}

	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_17_AnnouncedStatesAreNotRepeatedWhenAPlayerLeaves()
	{
		var room = Started(A, B);
		foreach (var player in new[] { A, B })
		{
			room.Rounds.MarkLoaded(player, At(1));
			room.Rounds.SkipIntro(player);
		}

		room.Slots.Leave(B, At(2)).Progress.Should().BeNull();
	}

	// "A closed room answers RoomClosed to everything", and closing aborts a running round.
	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_18_ClosingAbortsTheRound_AndRefusesRoundActions()
	{
		var room = Started(A);
		var round = room.Rounds.LastRound!;

		room.Close(At(9)).Should().Be(RoomActionResult.Ok);

		round.Aborted.Should().BeTrue();
		round.EndedAt.Should().Be(At(9));
		room.Close(At(10)).Should().Be(RoomActionResult.RoomClosed);
		room.Rounds.CheckStart().Should().Be(RoomActionResult.RoomClosed);
		room.Rounds.AbortRound(At(10)).Outcome.Should().Be(RoomActionResult.RoomClosed);
		room.Rounds.MarkLoaded(A, At(10)).Outcome.Should().Be(RoomActionResult.RoomClosed);
		room.Rounds.SkipIntro(A).Outcome.Should().Be(RoomActionResult.RoomClosed);
		room.Rounds.ReportFailed(A).Outcome.Should().Be(RoomActionResult.RoomClosed);
		room.Rounds.ReportCompleted(A, At(10)).Outcome.Should().Be(RoomActionResult.RoomClosed);
		room.Rounds.ReceiveScore(Score(A), A).Outcome.Should().Be(RoomActionResult.RoomClosed);
		room.Rounds.AwaitsScore(A, SampleMap.Hash).Should().BeFalse();
	}

	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_19_RoundActionsOutsideARound_AreNotPlaying()
	{
		var room = Seated(A);

		room.Rounds.MarkLoaded(A, At(1)).Outcome.Should().Be(RoomActionResult.NotPlaying);
		room.Rounds.SkipIntro(A).Outcome.Should().Be(RoomActionResult.NotPlaying);
		room.Rounds.ReportFailed(A).Outcome.Should().Be(RoomActionResult.NotPlaying);
		room.Rounds.ReportCompleted(A, At(1)).Outcome.Should().Be(RoomActionResult.NotPlaying);
	}
}
