using Basil.Application.Bot.Replies;
using Basil.Application.Bot.Commands;
using Room = Basil.Application.Multiplayer.Objects.Rooms.Room;

namespace Basil.Infrastructure.Bot.Handlers.Commands.Mp;

internal sealed partial class MpCommands
{
	// ── !mp listrefs / listbans ──────────────────────────────────────────────────────────

	private static async Task<bool> ListRefsAsync(CommandContext context, Room room,
		CancellationToken ct)
	{
		if (room.Referees.Count == 0)
		{
			await context.Reply(BotReply.MpNoReferees, ct);
			return true;
		}

		var lines = room.Referees
			.Select(u => $"#{u.Id} {u.Value.Name}");
		await context.Say(context.Replies.Text(BotReply.MpMatchReferees) + "\n" + string.Join('\n', lines),
			ct);
		return true;
	}

	private static async Task<bool> ListBansAsync(CommandContext context, Room room, CancellationToken ct)
	{
		if (room.Members.Banned.Count == 0)
		{
			await context.Reply(BotReply.MpNoBannedPlayers, ct);
			return true;
		}

		var lines = room.Members.Banned
			.Select(u => $"#{u.Id} {u.Value.Name}");
		await context.Say(context.Replies.Text(BotReply.MpMatchBans) + "\n" + string.Join('\n', lines),
			ct);
		return true;
	}
}