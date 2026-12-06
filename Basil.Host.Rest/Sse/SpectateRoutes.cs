using Basil.Application.Sessions.Messages;
using Basil.Application.Sessions.Objects.Events;
using Basil.Application.Users;
using Basil.Application.Users.Messages;
using Basil.Application.Sessions.Objects;
using Basil.Domain.Sessions;
using Basil.Domain.Game;
using Basil.Domain.Spectating;
using Basil.Domain.Users;
using Basil.Host.Rest.Http;
using Basil.Host.Shared.Views;
using Mediator;

namespace Basil.Host.Rest.Sse;

internal static class SpectateRoutes
{
	public static string KeyOf(int userId)
	{
		return "spectate:" + userId;
	}

	public static void MapSpectate(this RouteGroupBuilder users)
	{
		users.MapGet("/{id:int}/spectate", SpectateAsync).Sse()
			.Refuses(SessionAuthResult.Denied, SessionAuthResult.TargetOffline, SessionAuthResult.Closed)
			.Fails(RestErrors.NoSuchUser, RestErrors.TooManyStreams)
			.Emits(
				new StreamEvent("snapshot", typeof(SpectateSnapshotView),
					"The player and what they are doing; sent once, when the stream opens."),
				new StreamEvent("replay", typeof(SpectateReplayView),
					"The replay frames and the latest score update the player's game client sent since the previous event, up to once a second.",
					true),
				new StreamEvent("activity", typeof(SpectatedStatusView),
					"The new status of the player each time it changes, up to once a second.", true))
			.WithSummary("Spectate Player")
			.WithDescription("""
			                 Watches a player's play live, as an osu! client spectating them would.

			                 **Preconditions**

			                 - The caller has the Player privilege.
			                 - The player is in game.

			                 **Business Rules**

			                 - The player's game client shows the caller as a spectator, unless the caller is the player.
			                 - A block by the player does not prevent it.

			                 **Behavior**

			                 - The stream stays on the player it was opened on, whatever the caller's game client does, and ends when the player goes offline.
			                 - It only watches: it joins no chat channel.
			                 """);
	}

	/// <param name="id">The id of the player to watch.</param>
	internal static async Task<IResult> SpectateAsync(HttpContext context, int id, ISender sender)
	{
		if (await sender.Send(new GetUser(id), context.RequestAborted) is not { } record)
			return Api.Error(RestErrors.NoSuchUser);

		var connection = context.Session();
		var (spectated, status) = await sender.Send(new SpectateUser(connection, id), context.RequestAborted);
		if (spectated != SessionAuthResult.Ok) return spectated.Refusal();

		var result = await context.StreamAsync(KeyOf(id), _ => Task.FromResult<(object, string?)>((new SpectateSnapshotView(
			new SpectatedUserView(record.Id, record.Value.Name, record.Value.Country.ToAcronym().ToLowerInvariant()),
			StatusOf(status!)), null)), () => _ = StopAsync(sender, connection, id,
			context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(SpectateRoutes))));
		if (result is not SseResult) await sender.Send(new StopSpectating(connection, id));
		return result;
	}

	private static async Task StopAsync(ISender sender, ApiSession connection, int id, ILogger logger)
	{
		try
		{
			await sender.Send(new StopSpectating(connection, id));
		}
		catch (Exception exception)
		{
			logger.LogWarning(exception, "! error spectate stop");
		}
	}

	internal static SpectatedStatusView StatusOf(UserStatus status)
	{
		return new SpectatedStatusView(status.Activity, status.Detail?.BeatmapReference.FullName ?? string.Empty,
			status.Detail?.BeatmapReference.Id, status.Detail?.Mods ?? GameMods.NoMod,
			status.Detail?.Mode ?? GameMode.Standard);
	}

	internal static SpectateReplayView BundleOf(SpectatorBundle bundle)
	{
		// Compact on purpose: one array per frame instead of an object per frame.
		var state = bundle.ScoreFrame.State;
		return new SpectateReplayView(bundle.Action, bundle.Sequence,
			[
				.. bundle.ReplayFrames.Select(f => new object[]
					{ (byte)f.Keys, (byte)f.Drum, f.Position.X, f.Position.Y, (int)f.Time.TotalMilliseconds })
			],
			new SpectateScoreView((int)bundle.ScoreFrame.Time.TotalMilliseconds, state.TotalScore,
				state.CurrentCombo, state.MaxCombo, state.HitCounts.Num300, state.HitCounts.Num100,
				state.HitCounts.Num50, state.HitCounts.NumGeki, state.HitCounts.NumKatu, state.HitCounts.NumMiss,
				bundle.ScoreFrame.Health));
	}
}

internal sealed class SpectateFramesFeed(SseHub hub) : INotificationHandler<SpectatorFramesReceived>
{
	public ValueTask Handle(SpectatorFramesReceived notification, CancellationToken ct)
	{
		hub.Publish(SpectateRoutes.KeyOf(notification.Host.Record.Id), SpectateRoutes.BundleOf(notification.Bundle),
			eventName: "replay");
		return ValueTask.CompletedTask;
	}
}

internal sealed class SpectateStatusFeed(SseHub hub) : INotificationHandler<SessionStatusChanged>
{
	public ValueTask Handle(SessionStatusChanged notification, CancellationToken ct)
	{
		hub.Publish(SpectateRoutes.KeyOf(notification.Session.Record.Id),
			SpectateRoutes.StatusOf(notification.Status), eventName: "activity");
		return ValueTask.CompletedTask;
	}
}

internal sealed class SpectateEnd(SseHub hub) : INotificationHandler<SpectatorLeft>
{
	public ValueTask Handle(SpectatorLeft notification, CancellationToken ct)
	{
		if (notification.Spectator is ApiSession)
			hub.Close(SpectateRoutes.KeyOf(notification.Host.Record.Id), notification.Spectator);
		return ValueTask.CompletedTask;
	}
}