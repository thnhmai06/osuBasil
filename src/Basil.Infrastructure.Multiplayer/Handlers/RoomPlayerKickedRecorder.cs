using Basil.Application.Multiplayer.Objects.Events;
using Basil.Application.Multiplayer.Persistence;
using Basil.Domain.Multiplayer.Report.Matches;
using Mediator;

namespace Basil.Infrastructure.Multiplayer.Handlers;

internal sealed class RoomPlayerKickedRecorder(
	IRoundRepository rounds,
	IMatchEventRepository matchEvents) : INotificationHandler<RoomPlayerKicked>
{
	public async ValueTask Handle(RoomPlayerKicked @event, CancellationToken ct)
	{
		// A normal room keeps no report.
		if (@event.Room.Match is null) return;

		if (@event.RoundProgress is { Completed: true } progress)
			await rounds.CreateOrUpdateAsync(progress.Round);
		await matchEvents.RecordAsync(
			new MatchEvent(@event.Room.Match, MatchEventType.Kicked, @event.Timestamp, @event.Actor,
				@event.Player.Record, "Kicked"));
	}
}