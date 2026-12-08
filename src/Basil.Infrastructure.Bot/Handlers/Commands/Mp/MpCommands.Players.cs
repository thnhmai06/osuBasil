using Basil.Application.Bot.Commands;
using Basil.Application.Bot.Replies;
using Basil.Application.Multiplayer.Messages;
using Basil.Application.Multiplayer.Objects;
using Basil.Application.Shared.Replies;
using Basil.Domain.Game;
using Basil.Domain.Multiplayer.Room;
using Room = Basil.Application.Multiplayer.Objects.Rooms.Room;

namespace Basil.Infrastructure.Bot.Handlers.Commands.Mp;

internal sealed partial class MpCommands
{
	// ── !mp invite / host / clearhost / move / team / kick / ban / unban / addref / removeref ─────────

	private async Task<bool> PeopleAsync(CommandContext context, Room room, string subcommand,
		IReadOnlyList<string> args, CancellationToken ct)
	{
		var actor = context.Actor;
		if (subcommand == "clearhost")
		{
			var cleared = await sender.Send(new SetRoomHost(actor, room, null), ct);
			if (cleared != RoomActionResult.Ok)
			{
				await context.Say(MpReplies.Describe(context.Replies, cleared), ct);
				return false;
			}

			await context.Reply(BotReply.MpClearedMatchHost, ct);
			return true;
		}

		GameTeam team = default;
		var slot = 0;
		var nameArguments = args;
		switch (subcommand)
		{
			case "move":
				if (args.Count < 2 || !int.TryParse(args[^1], out slot) || slot is < 1 or > RoomRules.MaxPlayers)
				{
					await context.Reply(BotReply.MpMoveUsage, ct);
					return false;
				}

				nameArguments = [.. args.Take(args.Count - 1)];
				break;
			case "team":
				if (args.Count < 2 || args[^1].ToLowerInvariant() is not ("red" or "blue"))
				{
					await context.Reply(BotReply.MpTeamUsage, ct);
					return false;
				}

				team = args[^1].Equals("red", StringComparison.OrdinalIgnoreCase) ? GameTeam.Red : GameTeam.Blue;
				nameArguments = [.. args.Take(args.Count - 1)];
				break;
			default:
				if (args.Count < 1)
				{
					await context.Reply(UsageOf(subcommand), ct);
					return false;
				}

				break;
		}

		// The command was authorized before this, so looking the name up tells the typist nothing they may not know.
		var target = await ResolveUserAsync(string.Join(' ', nameArguments), ct);
		if (target is null)
		{
			await context.Reply(BotReply.MpUserNotFound, ct);
			return false;
		}

		var replies = context.Replies;
		var refusal = subcommand switch
		{
			"invite" => Refusal(replies, await sender.Send(new InvitePlayer(actor, room, target.Id), ct)),
			"host" => Refusal(replies, await sender.Send(new SetRoomHost(actor, room, target.Id), ct)),
			"move" => Refusal(replies, await sender.Send(new MovePlayer(actor, room, target.Id, slot), ct)),
			"team" => Refusal(replies, await sender.Send(new SetPlayerTeam(actor, room, target.Id, team), ct)),
			"kick" => Refusal(replies, await sender.Send(new KickPlayer(actor, room, target.Id), ct)),
			"ban" => Refusal(replies, await sender.Send(new BanPlayer(actor, room, target.Id), ct)),
			"unban" => Refusal(replies, await sender.Send(new UnbanPlayer(actor, room, target.Id), ct)),
			"addref" => Refusal(replies, await sender.Send(new AddReferee(actor, room, target.Id), ct)),
			_ => Refusal(replies, await sender.Send(new RemoveReferee(actor, room, target.Id), ct))
		};
		if (refusal is not null)
		{
			await context.Say(refusal, ct);
			return false;
		}

		var player = target.Value.Name;
		await (subcommand switch
		{
			"move" => context.Reply(BotReply.MpMovedToSlot, new { player, slot }, ct),
			"team" => context.Reply(BotReply.MpMovedToTeam,
				new { player, team = team == GameTeam.Red ? "Red" : "Blue" }, ct),
			"host" => context.Reply(BotReply.MpChangedMatchHost, new { player }, ct),
			"invite" => context.Reply(BotReply.MpInvitedToRoom, new { player }, ct),
			"kick" => context.Reply(BotReply.MpKickedFromMatch, new { player }, ct),
			"ban" => context.Reply(BotReply.MpBannedPlayerFromMatch, new { player }, ct),
			"unban" => context.Reply(BotReply.MpUnbannedFromMatch, new { player }, ct),
			"addref" => context.Reply(BotReply.MpAddedReferee, new { player }, ct),
			_ => context.Reply(BotReply.MpRemovedReferee, new { player }, ct)
		});
		return true;
	}

	private static string? Refusal(IReplies<BotReply> replies, RoomActionResult outcome)
	{
		return outcome == RoomActionResult.Ok ? null : MpReplies.Describe(replies, outcome);
	}

	private static string? Refusal(IReplies<BotReply> replies, RoomTargetResult outcome)
	{
		return outcome == RoomTargetResult.Ok ? null : MpReplies.Describe(replies, outcome);
	}

	private static string? Refusal(IReplies<BotReply> replies, RoomInviteResult outcome)
	{
		return outcome == RoomInviteResult.Ok ? null : MpReplies.Describe(replies, outcome);
	}

	private static BotReply UsageOf(string subcommand)
	{
		return subcommand switch
		{
			"invite" => BotReply.MpInviteUsage,
			"host" => BotReply.MpHostUsage,
			"kick" => BotReply.MpKickUsage,
			"ban" => BotReply.MpBanUsage,
			"unban" => BotReply.MpUnbanUsage,
			"addref" => BotReply.MpAddRefUsage,
			_ => BotReply.MpRemoveRefUsage
		};
	}
}