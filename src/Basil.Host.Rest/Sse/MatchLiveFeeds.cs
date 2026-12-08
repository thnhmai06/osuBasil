using Basil.Application.Multiplayer.Messages;
using Basil.Application.Multiplayer.Objects.Events;
using Basil.Domain.Multiplayer.Report.Matches;
using Basil.Domain.Multiplayer.Report.Rounds;
using Basil.Domain.Users;
using Basil.Host.Shared.Views;
using Mediator;

namespace Basil.Host.Rest.Sse;

/// <summary>Sends what a room event changed in the match to the streams of that match.</summary>
internal abstract class MatchLiveFeed<TEvent>(SseHub hub) : INotificationHandler<TEvent>
	where TEvent : RoomEvent
{
	public ValueTask Handle(TEvent notification, CancellationToken ct)
	{
		// A normal room has no match and no stream.
		if (notification.Room.MatchId is not { } matchId) return ValueTask.CompletedTask;

		var key = MatchRoutes.KeyOf(matchId);
		// A private room's change may cost a watcher the view (made private, a referee removed, a player out).
		if (notification.Room.Settings.IsPrivate)
			hub.CloseUnless(key, session => notification.Room.CanBeViewedBy(session));
		if (hub.IsWatched(key) && Of(notification) is { } data) hub.Publish(key, data);
		return ValueTask.CompletedTask;
	}

	/// <summary>Builds the entry the event adds to the match, or null when it adds none.</summary>
	protected abstract object? Of(TEvent notification);

	protected static object RoundOf(Round round)
	{
		return MatchRoutes.EntryOf(new MatchReportEntry(round, []));
	}

	protected static object EventOf(TEvent notification, MatchEventType type, UserRecord? actor, UserRecord? target,
		string? detail = null)
	{
		return MatchRoutes.EntryOf(new MatchReportEntry(
			new MatchEvent(notification.Room.Match!, type, notification.Timestamp, actor, target, detail), []));
	}
}

internal sealed class MatchRoundStartedFeed(SseHub hub) : MatchLiveFeed<RoomRoundStarted>(hub)
{
	protected override object Of(RoomRoundStarted notification) => RoundOf(notification.Round);
}

internal sealed class MatchRoundAbortedFeed(SseHub hub) : MatchLiveFeed<RoomRoundAborted>(hub)
{
	protected override object Of(RoomRoundAborted notification) => RoundOf(notification.Round);
}

internal sealed class MatchRoundEndedFeed(SseHub hub) : MatchLiveFeed<RoomRoundEnded>(hub)
{
	protected override object Of(RoomRoundEnded notification) => RoundOf(notification.Round);
}

internal sealed class MatchRoundDecidedFeed(SseHub hub) : MatchLiveFeed<RoomRoundDecided>(hub)
{
	protected override object Of(RoomRoundDecided notification) => RoundOf(notification.Round);
}

internal sealed class MatchScoreFeed(SseHub hub) : MatchLiveFeed<RoomRoundScoreSubmitted>(hub)
{
	protected override object Of(RoomRoundScoreSubmitted notification)
	{
		return new ScoreEntryView(notification.Round.Index, MatchRoutes.ScoreOf(notification.Score));
	}
}

internal sealed class MatchPlayerJoinedFeed(SseHub hub) : MatchLiveFeed<RoomPlayerJoined>(hub)
{
	protected override object Of(RoomPlayerJoined notification)
	{
		return EventOf(notification, MatchEventType.PlayerJoined, null, notification.Player.Record);
	}
}

internal sealed class MatchPlayerLeftFeed(SseHub hub) : MatchLiveFeed<RoomPlayerLeft>(hub)
{
	protected override object Of(RoomPlayerLeft notification)
	{
		return EventOf(notification, MatchEventType.PlayerLeft, null, notification.Player.Record);
	}
}

internal sealed class MatchPlayerKickedFeed(SseHub hub) : MatchLiveFeed<RoomPlayerKicked>(hub)
{
	protected override object Of(RoomPlayerKicked notification)
	{
		return EventOf(notification, MatchEventType.Kicked, notification.Actor, notification.Player.Record);
	}
}

internal sealed class MatchPlayerBannedFeed(SseHub hub) : MatchLiveFeed<RoomPlayerBanned>(hub)
{
	protected override object Of(RoomPlayerBanned notification)
	{
		return EventOf(notification, MatchEventType.Kicked, notification.Actor, notification.Player, "Banned");
	}
}

internal sealed class MatchHostChangedFeed(SseHub hub) : MatchLiveFeed<RoomHostChanged>(hub)
{
	protected override object? Of(RoomHostChanged notification)
	{
		return notification.Host is { } host
			? EventOf(notification, MatchEventType.HostGranted, notification.Actor, host.Record)
			: null;
	}
}

internal sealed class MatchRefereeAddedFeed(SseHub hub) : MatchLiveFeed<RoomRefereeAdded>(hub)
{
	protected override object Of(RoomRefereeAdded notification)
	{
		return EventOf(notification, MatchEventType.RefAdded, notification.Actor, notification.Referee);
	}
}

internal sealed class MatchRefereeRemovedFeed(SseHub hub) : MatchLiveFeed<RoomRefereeRemoved>(hub)
{
	protected override object Of(RoomRefereeRemoved notification)
	{
		return EventOf(notification, MatchEventType.RefRemoved, notification.Actor, notification.Referee);
	}
}

internal sealed class MatchSettingsFeed(SseHub hub) : MatchLiveFeed<RoomSettingsChanged>(hub)
{
	protected override object Of(RoomSettingsChanged notification)
	{
		return new SettingsEntryView(RoomView.Of(notification.Room));
	}
}

/// <summary>Ends the streams of a match when the room closes.</summary>
internal sealed class MatchClosedFeed(SseHub hub) : INotificationHandler<LobbyRoomClosed>
{
	public ValueTask Handle(LobbyRoomClosed notification, CancellationToken ct)
	{
		if (notification.Room.MatchId is { } matchId) hub.Finish(MatchRoutes.KeyOf(matchId), new ClosedEntryView());
		return ValueTask.CompletedTask;
	}
}
