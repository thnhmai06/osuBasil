using Basil.Application.Multiplayer.Objects.Events;
using Basil.Application.Sessions.Objects;
using Basil.Domain.Multiplayer.Room;

namespace Basil.Application.Multiplayer.Objects.Rooms;

public sealed partial class Room
{
	public RoomActionResult CheckStart()
	{
		using (Enter())
		{
			return State.Rounds.CheckStart();
		}
	}

	internal RoomActionResult StartRound()
	{
		using (Enter())
		{
			var (outcome, round, players, previous) = State.Rounds.StartRound(Now);
			if (outcome is not RoomActionResult.Ok) return outcome;

			SyncTimer();
			Publish(previous);
			Emit(new RoomRoundStarted(this, round!, [.. players.Select(player => SessionOf(player)!)]));
			if (round!.EndedAt is not null) SettleRound();
			return RoomActionResult.Ok;
		}
	}

	internal RoomActionResult AbortRound()
	{
		using (Enter())
		{
			var (outcome, round) = State.Rounds.AbortRound(Now);
			if (outcome is not RoomActionResult.Ok) return outcome;

			SyncTimer();
			Emit(new RoomRoundAborted(this, round!));
			return RoomActionResult.Ok;
		}
	}

	internal RoomActionResult MarkLoaded(Session actor)
	{
		using (Enter())
		{
			if (PlayerOf(actor) is not { } player)
				return IsClosed ? RoomActionResult.RoomClosed : RoomActionResult.NotPlaying;

			var (outcome, signal) = State.Rounds.MarkLoaded(player, Now);
			if (signal is { } s)
			{
				if (s.All)
					Emit(new RoomRoundAllLoaded(this, s.Round, s.Slot));
				else
					Emit(new RoomRoundPlayerLoaded(this, s.Round, s.Slot));
			}

			return outcome;
		}
	}

	internal RoomActionResult SkipIntro(Session actor)
	{
		using (Enter())
		{
			if (PlayerOf(actor) is not { } player)
				return IsClosed ? RoomActionResult.RoomClosed : RoomActionResult.NotPlaying;

			var (outcome, signal) = State.Rounds.SkipIntro(player);
			if (signal is { } s)
			{
				if (s.All)
					Emit(new RoomRoundAllSkipped(this, s.Round, s.Slot));
				else
					Emit(new RoomRoundPlayerSkipped(this, s.Round, s.Slot));
			}

			return outcome;
		}
	}

	internal RoomActionResult ReportFailed(Session actor)
	{
		using (Enter())
		{
			if (PlayerOf(actor) is not { } player)
				return IsClosed ? RoomActionResult.RoomClosed : RoomActionResult.NotPlaying;

			var (outcome, signal) = State.Rounds.ReportFailed(player);
			if (signal is { } s) Emit(new RoomRoundPlayerFailed(this, s.Round, s.Slot));
			return outcome;
		}
	}

	internal RoomActionResult ReportCompleted(Session actor)
	{
		using (Enter())
		{
			if (PlayerOf(actor) is not { } player)
				return IsClosed ? RoomActionResult.RoomClosed : RoomActionResult.NotPlaying;

			// The slots that took part, read before the round ends and resets them.
			var played = Players.Where(seated => SlotOf(seated) is { Status: RoomSlotStatus.Playing or RoomSlotStatus.Complete })
				.ToList();
			var (outcome, signal) = State.Rounds.ReportCompleted(player, Now);
			if (signal is { } s)
			{
				if (s.All)
				{
					Emit(new RoomRoundCompleted(this, s.Round, s.Slot, played));
					SettleRound();
				}
				else
				{
					Emit(new RoomRoundPlayerCompleted(this, s.Round, s.Slot));
				}
			}

			return outcome;
		}
	}
}