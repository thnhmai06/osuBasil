using Basil.Application.Bot.Replies;
using Basil.Application.Shared.Replies;
using Basil.Application.Beatmaps.Persistence;
using Basil.Application.Bot.Commands;
using Basil.Application.Chat.Objects;
using Basil.Application.Multiplayer.Messages;
using Room = Basil.Application.Multiplayer.Objects.Rooms.Room;
using Basil.Application.Multiplayer.Registry;
using Basil.Application.Users.Persistence;
using Basil.Application.Shared.Settings;
using Basil.Domain.Chat;
using Basil.Domain.Game;
using Basil.Domain.Multiplayer.Room;
using Basil.Domain.Users;
using Mediator;

namespace Basil.Infrastructure.Bot.Handlers.Commands.Mp;

internal sealed partial class MpCommands(
	Lobby lobby,
	IUserRepository users,
	IBeatmapRepository beatmaps,
	ISender sender,
	ISettingsRepository settings)
{
	public async Task<bool> ExecuteAsync(CommandContext context, IReadOnlyList<string> args,
		CancellationToken ct)
	{
		var subcommand = args.Count > 0 ? args[0].ToLowerInvariant() : "";
		var subArgs = args.Count > 1 ? args.Skip(1).ToArray() : Array.Empty<string>();

		if (subcommand is "" or "help")
		{
			await context.SayPrivately(Help(context.Replies, subArgs), ct);
			return true;
		}

		return await Guarded(context, ct, async () =>
		{
			if (subcommand is "make" or "makeprivate" or "join")
			{
				if (context.InRoomChannel)
				{
					await context.Reply(BotReply.MpOutsideRoomChannelOnly, ct);
					return false;
				}

				return subcommand switch
				{
					"make" => await MakeAsync(context, subArgs, false, ct),
					"makeprivate" => await MakeAsync(context, subArgs, true, ct),
					_ => await JoinAsync(context, subArgs, ct)
				};
			}

			if (!CommandCatalog.All.Any(command => command.Path == "mp " + subcommand))
				return await UnknownSubcommandAsync(context, args[0], ct);

			if (RoomOf(context) is not { } room)
			{
				await context.Reply(BotReply.MpNotInRoomChannel, ct);
				return false;
			}

			return await RunInRoomAsync(NameRoom(context, room), room, subcommand, subArgs, ct);
		});
	}

	private static async Task<bool> Guarded(CommandContext context, CancellationToken ct, Func<Task<bool>> run)
	{
		try
		{
			return await run();
		}
		catch (InvalidModsException)
		{
			await context.Reply(BotReply.MpInvalidMods, ct);
			return false;
		}
		catch (InvalidRoomSettingsException)
		{
			await context.Reply(BotReply.MpSettingsInvalid, ct);
			return false;
		}
	}

	private string Help(IReplies<BotReply> replies, IReadOnlyList<string> args)
	{
		if (args.Count == 0) return HelpList(replies);

		var subcommand = args[0].ToLowerInvariant();
		return CommandCatalog.Line(replies, "mp " + subcommand, settings.Current.Bot.CommandPrefix) ??
		       replies.Text(BotReply.MpUnknownMpSubcommand, new { subcommand = args[0] });
	}

	/// <summary>Gets the one-message list of the <c>!mp</c> subcommands.</summary>
	public static string HelpList(IReplies<BotReply> replies)
	{
		return replies.Text(BotReply.MpHelpList,
			new
			{
				commands = string.Join(", ",
					CommandCatalog.All.Where(command => command.Path.StartsWith("mp ", StringComparison.Ordinal))
						.Select(command => command.Path[3..]))
			});
	}

	private async Task<bool> RunInRoomAsync(CommandContext context, Room room, string subcommand,
		IReadOnlyList<string> args, CancellationToken ct)
	{
		if (await RefusedAsync(context, room, subcommand, ct)) return false;

		return subcommand switch
		{
			"set" or "size" or "name" or "password" or "private" or "lock" or "unlock" or "map" or "mods" =>
				await ChangeSettingsAsync(context, room, subcommand, args, ct),
			"invite" or "host" or "clearhost" or "move" or "team" or "kick" or "ban" or "unban" or "addref"
				or "removeref" => await PeopleAsync(context, room, subcommand, args, ct),
			"settings" => await SettingsAsync(context, room, ct),
			"listrefs" => await ListRefsAsync(context, room, ct),
			"listbans" => await ListBansAsync(context, room, ct),
			"start" => await StartAsync(context, room, args, ct),
			"timer" => await TimerAsync(context, room, args, ct),
			"aborttimer" => await AbortTimerAsync(context, room, ct),
			"abort" => await AbortAsync(context, room, ct),
			"close" => await CloseAsync(context, room, ct),
			_ => await UnknownSubcommandAsync(context, subcommand, ct)
		};
	}

	/// <summary>Gets what names a room in a reply: its match id for a tournament room, "this room" for a normal one, which has none.</summary>
	private static string LabelOf(CommandContext context, Room room)
	{
		return room.MatchId is { } matchId ? "#" + matchId : context.Replies.Text(BotReply.MpThisRoom);
	}

	// A private line names the room it is about, because the typist reads it among other messages.
	private static CommandContext NameRoom(CommandContext context, Room room)
	{
		var prefix = context.Replies.Text(BotReply.MpRoomPrefix, new { room = LabelOf(context, room) });

		return context with
		{
			SayPrivately = (text, ct) => context.SayPrivately(
				string.Join('\n', text.Split('\n').Select(line => line.Length == 0 ? line : prefix + line)), ct)
		};
	}

	// ── scope resolution ─────────────────────────────────────────────────────────────────

	// A room command acts on the room whose channel it was typed in; the osu! client's #multiplayer reaches the room
	// channel already.
	private Room? RoomOf(CommandContext context)
	{
		if (context.Channel is null) return null;

		return RoomChannelRules.TryParse(context.Channel, out var matchId)
			? lobby.Find(matchId)
			: RoomChannelRules.TryParseNormal(context.Channel, out var wireId)
				? lobby.FindByWireId(wireId)
				: null;
	}

	// ── authority ────────────────────────────────────────────────────────────────────────

	// Asks the room's capability whether the typist may give the command, before anything the command names is looked
	// up, so a refused typist learns nothing; the capability stays the one rule, the bot adds none.
	private async Task<bool> RefusedAsync(CommandContext context, Room room, string subcommand, CancellationToken ct)
	{
		if (subcommand is "addref" or "removeref" or "listrefs" && room.Kind is not RoomKind.Tournament)
		{
			await context.Reply(BotReply.MpRoomHasNoReferees, ct);
			return true;
		}

		var allowed = subcommand switch
		{
			"settings" or "listbans" => room.ScopeTo(context.Actor).CanView
				? RoomActionResult.Ok
				: RoomActionResult.Denied,
			_ => await sender.Send(new MayCommandRoom(context.Actor, room, RolesFor(subcommand)), ct)
		};
		if (allowed == RoomActionResult.Ok) return false;

		await context.Say(MpReplies.Describe(context.Replies, allowed), ct);
		return true;
	}

	private static RoomPrivileges RolesFor(string subcommand)
	{
		return subcommand switch
		{
			"invite" => RoomPrivileges.Player | RoomPrivileges.Staff,
			"addref" or "removeref" => RoomPrivileges.Creator,
			"listrefs" => RoomPrivileges.Moderators,
			_ => RoomPrivileges.Staff
		};
	}

	// ── unknown subcommand ───────────────────────────────────────────────────────────────

	private static async Task<bool> UnknownSubcommandAsync(CommandContext context, string subcommand,
		CancellationToken ct)
	{
		await context.ReplyToUnknownCommand(BotReply.MpUnknownMpSubcommand, new { subcommand }, ct);
		return false;
	}

	// ── helpers ──────────────────────────────────────────────────────────────────────────

	private ValueTask<UserRecord?> ResolveUserAsync(string raw, CancellationToken ct)
	{
		return users.ResolveAsync(raw, ct);
	}
}