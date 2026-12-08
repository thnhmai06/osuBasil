using Basil.Application.Shared.Replies;
using Basil.Application.Bot.Commands;
using Basil.Application.Bot.Replies;
using Basil.Application.Multiplayer.Messages;
using Basil.Domain.Beatmaps;
using Basil.Domain.Game;
using Basil.Domain.Multiplayer.Room;
using Basil.Domain.Users;
using Room = Basil.Application.Multiplayer.Objects.Rooms.Room;

namespace Basil.Infrastructure.Bot.Handlers.Commands.Mp;

internal sealed partial class MpCommands
{
	// ── !mp settings ─────────────────────────────────────────────────────────────────────

	private static async Task<bool> SettingsAsync(CommandContext context, Room room,
		CancellationToken ct)
	{
		var replies = context.Replies;
		var lines = new List<string>
		{
			replies.Text(BotReply.MpSettingsRoomName, new { name = room.Settings.Name, room = LabelOf(context, room) }),
			room.Settings.Beatmap is not { } beatmap
				? replies.Text(BotReply.MpSettingsBeatmapNotSelected)
				: replies.Text(BotReply.MpSettingsBeatmap, new { beatmap = beatmap.Id, name = beatmap.FullName }),
			replies.Text(BotReply.MpSettingsTeamMode,
				new
				{
					teamType = room.Settings.MatchSettings.TeamType.ToString(),
					winCondition = room.Settings.MatchSettings.WinCondition.ToString()
				})
		};

		if (ActiveModsLine(replies, room) is { } modsLine) lines.Add(modsLine);

		var creator = room.Creator;
		lines.Add(replies.Text(BotReply.MpSettingsCreator, new { id = creator.Id, name = creator.Value.Name }));

		var none = replies.Text(BotReply.MpNone);
		lines.Add(replies.Text(BotReply.MpSettingsSize, new { size = room.Slots.Count(slot => !slot.Locked) }));
		lines.Add(replies.Text(BotReply.MpSettingsHost,
			new { host = room.State.Members.Host is { } host ? host.Record.Value.Name : none }));
		lines.Add(replies.Text(BotReply.MpSettingsReferees,
			new
			{
				referees = room.Referees.Count == 0
					? none
					: string.Join(", ", room.Referees.Select(referee => referee.Value.Name))
			}));
		lines.Add(replies.Text(BotReply.MpSettingsAccess,
			new
			{
				locked = YesNo(replies, room.Slots.Locked),
				@private = YesNo(replies, room.Settings.IsPrivate),
				password = YesNo(replies, room.Settings.Password.Length > 0)
			}));

		var occupied = room.Slots.Count(slot => slot.Player is not null);
		lines.Add(replies.Text(BotReply.MpSettingsPlayers, new { count = occupied }));

		var showTeam = room.Settings.MatchSettings.TeamType is GameTeamType.TeamVs or GameTeamType.TagTeamVs;
		foreach (var slot in room.Slots)
		{
			if (slot.Player is not { } player) continue;
			lines.Add(SlotLine(replies, room, slot, player, showTeam));
		}

		await context.Say(string.Join('\n', lines), ct);
		return true;
	}

	private static string YesNo(IReplies<BotReply> replies, bool value)
	{
		return replies.Text(value ? BotReply.BotYes : BotReply.BotNo);
	}

	private static string? ActiveModsLine(IReplies<BotReply> replies, Room room)
	{
		var activeMods = new List<string>();
		if (room.Settings.MatchSettings.Mods != GameMods.NoMod)
			activeMods.Add(room.Settings.MatchSettings.Mods.ToString());
		if (room.Settings.MatchSettings.Freemods) activeMods.Add(replies.Text(BotReply.MpFreemod));
		return activeMods.Count > 0
			? replies.Text(BotReply.MpSettingsActiveMods, new { mods = string.Join(", ", activeMods) })
			: null;
	}

	private static string SlotLine(IReplies<BotReply> replies, Room room, RoomSlot slot, UserRecord player,
		bool showTeam)
	{
		var tags = new List<string>();
		if (room.State.Members.Host is not null && player.Equals(room.State.Members.Host.Record))
			tags.Add(replies.Text(BotReply.MpHostTag));
		if (slot.Mods is { } slotMods && slotMods != GameMods.NoMod) tags.Add(slotMods.ToString());
		var tagText = tags.Count > 0
			? replies.Text(BotReply.MpTags, new { tags = string.Join(" / ", tags) })
			: string.Empty;
		var teamText = showTeam && slot.Team is { } team ? $"{team,-5} " : string.Empty;
		return replies.Text(BotReply.MpSettingsSlot, new
		{
			slot = $"{slot.Index,2}",
			status = $"{SlotStatusText(replies, slot.Status),-10}",
			team = teamText,
			id = $"{player.Id,6}",
			name = $"{player.Value.Name,-16}",
			tags = tagText
		});
	}

	private static string SlotStatusText(IReplies<BotReply> replies, RoomSlotStatus? status)
	{
		return status switch
		{
			RoomSlotStatus.NotReady => replies.Text(BotReply.MpSlotStatusNotReady),
			RoomSlotStatus.NoMap => replies.Text(BotReply.MpSlotStatusNoMap),
			_ => status?.ToString() ?? string.Empty
		};
	}

	// ── !mp set / size / name / password / private / lock / unlock / map / mods ─────────────────────

	private async Task<bool> ChangeSettingsAsync(CommandContext context, Room room, string subcommand,
		IReadOnlyList<string> args, CancellationToken ct)
	{
		if (await PrepareSettingsAsync(context, room, subcommand, args, ct) is not { } step) return false;

		var outcome = RoomActionResult.Ok;
		if (step.Change != new RoomSettingsChange())
			outcome = await sender.Send(new ConfigureRoom(context.Actor, room, step.Change), ct);
		if (outcome == RoomActionResult.Ok && step.Locked is { } locked)
			outcome = await sender.Send(new SetRoomLocked(context.Actor, room, locked), ct);
		if (outcome != RoomActionResult.Ok)
		{
			await context.Say(MpReplies.Describe(context.Replies, outcome), ct);
			return false;
		}

		await step.Confirm(ct);
		return true;
	}

	/// <summary>Reads a command that changes the room's settings into the change it asks for, saying why when it is malformed.</summary>
	private async Task<SettingsStep?> PrepareSettingsAsync(CommandContext context, Room room, string subcommand,
		IReadOnlyList<string> args, CancellationToken ct)
	{
		return subcommand switch
		{
			"lock" => Locking(context, true, ct),
			"unlock" => Locking(context, false, ct),
			"private" => await PreparePrivateAsync(context, room, args, ct),
			"size" => await PrepareSizeAsync(context, args, ct),
			"name" => await PrepareNameAsync(context, args, ct),
			"password" => PreparePassword(context, room, args, ct),
			"set" => await PrepareSetAsync(context, room, args, ct),
			"map" => await PrepareMapAsync(context, args, ct),
			_ => await PrepareModsAsync(context, room, args, ct)
		};
	}

	private static SettingsStep Locking(CommandContext context, bool locked, CancellationToken ct)
	{
		return new SettingsStep(new RoomSettingsChange(), locked,
			_ => context.Reply(locked ? BotReply.MpLockedMatch : BotReply.MpUnlockedMatch, ct));
	}

	private static async Task<SettingsStep?> PreparePrivateAsync(CommandContext context, Room room,
		IReadOnlyList<string> args, CancellationToken ct)
	{
		if (args.Count == 0)
			return new SettingsStep(new RoomSettingsChange(), null,
				_ => context.Reply(BotReply.MpMatchIsPrivateNow,
					new { privacy = room.Settings.IsPrivate ? "private" : "public" }, ct));

		var isPrivate = args[0].ToLowerInvariant() switch
		{
			"on" => true,
			"off" => false,
			_ => (bool?)null
		};
		if (isPrivate is null)
		{
			await context.Reply(BotReply.MpPrivateUsage, ct);
			return null;
		}

		return new SettingsStep(new RoomSettingsChange(IsPrivate: isPrivate), null,
			_ => context.Reply(isPrivate is true ? BotReply.MpMatchNowPrivate : BotReply.MpMatchNowPublic, ct));
	}

	private static async Task<SettingsStep?> PrepareSizeAsync(CommandContext context, IReadOnlyList<string> args,
		CancellationToken ct)
	{
		if (args.Count < 1 || !int.TryParse(args[0], out var size))
		{
			await context.Reply(BotReply.MpSizeUsage, ct);
			return null;
		}

		if (size is < RoomRules.MinPlayers or > RoomRules.MaxPlayers)
		{
			await context.Reply(BotReply.MpSizeOutOfRange,
				new { min = RoomRules.MinPlayers, max = RoomRules.MaxPlayers }, ct);
			return null;
		}

		return new SettingsStep(new RoomSettingsChange(Size: size), null,
			_ => context.Reply(BotReply.MpChangedMatchSize, new { size }, ct));
	}

	private static async Task<SettingsStep?> PrepareNameAsync(CommandContext context, IReadOnlyList<string> args,
		CancellationToken ct)
	{
		if (args.Count < 1)
		{
			await context.Reply(BotReply.MpNameUsage, ct);
			return null;
		}

		var name = string.Join(' ', args);
		return new SettingsStep(new RoomSettingsChange(name), null,
			_ => context.Reply(BotReply.MpRoomNameUpdated, new { name }, ct));
	}

	private static SettingsStep PreparePassword(CommandContext context, Room room, IReadOnlyList<string> args,
		CancellationToken ct)
	{
		var password = args.Count == 0 ? string.Empty : string.Join(' ', args);
		return new SettingsStep(new RoomSettingsChange(Password: password), null, async _ =>
		{
			if (room.Kind is RoomKind.Tournament)
			{
				await context.Reply(BotReply.MpChangedMatchPassword, ct);
				// The channel may be read by viewers: a generated password goes to the typist alone.
				if (args.Count == 0)
					await context.SayPrivately(
						context.Replies.Text(BotReply.MpPasswordNow, new { password = room.Settings.Password }), ct);
				return;
			}

			await context.Reply(args.Count == 0 ? BotReply.MpRemovedMatchPassword : BotReply.MpChangedMatchPassword, ct);
		});
	}

	private static async Task<SettingsStep?> PrepareSetAsync(CommandContext context, Room room,
		IReadOnlyList<string> args, CancellationToken ct)
	{
		if (!TryParseSetArguments(args, out var teamValue, out var winCondition, out var size))
		{
			await context.Reply(BotReply.MpSetUsage, ct);
			return null;
		}

		var change = new RoomSettingsChange(TeamType: (GameTeamType)teamValue, WinCondition: winCondition, Size: size);
		return new SettingsStep(change, null, _ => context.Reply(BotReply.MpChangedMatchSettings,
			new
			{
				teamType = room.Settings.MatchSettings.TeamType.ToString(),
				winCondition = room.Settings.MatchSettings.WinCondition.ToString(),
				size = size?.ToString() ?? "none"
			}, ct));
	}

	private static bool TryParseSetArguments(IReadOnlyList<string> args, out int teamValue,
		out GameWinCondition? winCondition, out int? size)
	{
		winCondition = null;
		size = null;
		teamValue = 0;
		if (args.Count < 1 || !int.TryParse(args[0], out teamValue) || teamValue is < 0 or > 3) return false;

		return TryParseWinCondition(args, out winCondition) && TryParseSize(args, out size);
	}

	private static bool TryParseWinCondition(IReadOnlyList<string> args, out GameWinCondition? winCondition)
	{
		winCondition = null;
		if (args.Count < 2) return true;
		if (!int.TryParse(args[1], out var winValue) || winValue is < 0 or > 3) return false;

		winCondition = (GameWinCondition)winValue;
		return true;
	}

	private static bool TryParseSize(IReadOnlyList<string> args, out int? size)
	{
		size = null;
		if (args.Count < 3) return true;
		if (!int.TryParse(args[2], out var parsedSize) || parsedSize is < RoomRules.MinPlayers or > RoomRules.MaxPlayers) return false;

		size = parsedSize;
		return true;
	}

	private async Task<SettingsStep?> PrepareMapAsync(CommandContext context, IReadOnlyList<string> args,
		CancellationToken ct)
	{
		if (args.Count < 1 || !int.TryParse(args[0], out var beatmapId))
		{
			await context.Reply(BotReply.MpMapUsage, ct);
			return null;
		}

		GameMode? mode = null;
		if (args.Count > 1)
		{
			if (!int.TryParse(args[1], out var modeValue) || modeValue is < 0 or > 3)
			{
				await context.Reply(BotReply.MpMapUsage, ct);
				return null;
			}

			mode = (GameMode)modeValue;
		}

		var beatmap = await beatmaps.GetAsync(beatmapId, ct);
		if (beatmap is null)
		{
			await context.Reply(BotReply.MpNoBeatmapWithId, new { beatmap = beatmapId }, ct);
			return null;
		}

		return new SettingsStep(new RoomSettingsChange(Beatmap: beatmap.Reference, Mode: ModeFor(beatmap.Metadata.Mode, mode)), null,
			_ => context.Reply(BotReply.MpChangedBeatmap,
				new
				{
					artist = beatmap.Beatmapset.Metadata.Artist,
					title = beatmap.Beatmapset.Metadata.Title,
					version = beatmap.Metadata.VersionName
				}, ct));
	}

	private static GameMode ModeFor(GameMode beatmapMode, GameMode? requested)
	{
		return beatmapMode == GameMode.Standard ? requested ?? beatmapMode : beatmapMode;
	}

	private static async Task<SettingsStep?> PrepareModsAsync(CommandContext context, Room room,
		IReadOnlyList<string> args, CancellationToken ct)
	{
		if (args.Count < 1)
		{
			await context.Reply(BotReply.MpModsUsage, ct);
			return null;
		}

		var before = room.Settings.MatchSettings.Mods;
		var wasFreemod = room.Settings.MatchSettings.Freemods;

		var mods = GameMods.NoMod;
		var freemod = false;
		foreach (var token in args)
		{
			if (token.Equals("None", StringComparison.OrdinalIgnoreCase))
				continue;

			if (token.Equals("Freemod", StringComparison.OrdinalIgnoreCase))
			{
				freemod = true;
				continue;
			}

			if (!ModsExtensions.TryParseStrict(token, out var named, out var unknown))
			{
				await context.Reply(BotReply.MpUnknownMod, new { mod = unknown }, ct);
				return null;
			}

			mods |= named;
		}

		// Combinations the current mode does not allow are dropped (HT with DT keeps HT), not refused.
		mods = mods.RemoveInvalidMods(room.Settings.MatchSettings.Mode);
		return new SettingsStep(new RoomSettingsChange(Mods: mods, Freemods: freemod), null, _ =>
		{
			var after = room.Settings.MatchSettings.Mods;
			var isFreemod = room.Settings.MatchSettings.Freemods;
			return context.Say(DescribeModChange(context.Replies, before, after, wasFreemod, isFreemod), ct);
		});
	}

	private static string DescribeModChange(IReplies<BotReply> replies, GameMods before, GameMods after, bool wasFreemod,
		bool isFreemod)
	{
		var enabled = after & ~before;
		var disabled = before & ~after;
		var parts = new List<string>();

		if (enabled != GameMods.NoMod)
			parts.Add(replies.Text(BotReply.MpEnabledMods, new { mods = enabled.ToString() }));
		if (disabled != GameMods.NoMod)
			parts.Add(replies.Text(BotReply.MpDisabledMods, new { mods = disabled.ToString() }));
		switch (wasFreemod)
		{
			case true when !isFreemod:
				parts.Add(replies.Text(BotReply.MpDisabledFreemod));
				break;
			case false when isFreemod:
				parts.Add(replies.Text(BotReply.MpEnabledFreemod));
				break;
		}

		return parts.Count > 0 ? string.Join(", ", parts) : replies.Text(BotReply.MpNoModChanges);
	}
}

/// <summary>A command that changes the room's settings, read and ready to be applied.</summary>
/// <param name="Change">The settings it asks for.</param>
/// <param name="Locked">Whether it locks or unlocks the room's slots, or <see langword="null"/> when it does neither.</param>
/// <param name="Confirm">Says what the command did once it is applied.</param>
internal sealed record SettingsStep(RoomSettingsChange Change, bool? Locked, Func<CancellationToken, Task> Confirm);