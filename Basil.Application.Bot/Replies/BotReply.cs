using Basil.Application.Shared.Replies;

namespace Basil.Application.Bot.Replies;

/// <summary>Every reply BasilBot says, each with its default wording; the operator can reword them in <c>Data/Localizations/bot.json</c>.</summary>
internal enum BotReply
{
	// ── Room countdown ─────────────────────────────────────────────────────────────────────
	[Reply("Queued the round to start in {seconds} seconds.", "seconds")]
	AnnounceCountdownStartedForRound,

	[Reply("Started a {seconds}-second countdown.", "seconds")]
	AnnounceCountdownStarted,

	[Reply("The round starts in {seconds} seconds.", "seconds")]
	AnnounceCountdownTickedForRound,

	[Reply("{seconds} seconds remaining.", "seconds")]
	AnnounceCountdownTicked,

	[Reply("The round cannot start because no beatmap is selected.")]
	AnnounceCountdownElapsedForRound,

	[Reply("Countdown finished.")]
	AnnounceCountdownElapsed,

	[Reply("Countdown aborted.")]
	AnnounceCountdownCancelled,

	[Reply("Countdown cancelled with {seconds} seconds remaining. A new countdown is starting.", "seconds")]
	AnnounceCountdownReplaced,

	[Reply("Countdown cancelled because the round was started.")]
	AnnounceCountdownCancelledByRoundStart,

	[Reply("Countdown cancelled because the round was aborted.")]
	AnnounceCountdownCancelledByRoundAbort,


	// ── Room round ─────────────────────────────────────────────────────────────────────────
	[Reply("Good luck, have fun.")]
	AnnounceRoundStartedByCountdown,

	[Reply("The round cannot start because the room has no players.")]
	AnnounceRoundStartedNoPlayers,

	[Reply("The round was aborted.")]
	AnnounceRoundAborted,

	[Reply("Round #{id} has ended. Wait {seconds} seconds while the final results arrive.", "id", "seconds")]
	AnnounceRoundEnded,

	[Reply("All scores have been received.")]
	AnnounceScoresReceived,

	[Reply("All scores have been received except from:")]
	AnnounceScoresReceivedExcept,

	[Reply("{player}", "player")]
	AnnounceScoreMissing,


	// ── Room settings ──────────────────────────────────────────────────────────────────────
	[Reply("Round start cancelled because the room settings changed.")]
	AnnounceSettingsChangedCountdownCancelled,


	// ── Room closing ───────────────────────────────────────────────────────────────────────
	[Reply("This room is empty and will close in {minutes} minutes unless a player joins.", "minutes")]
	AnnounceRoomClosingAnnounced,

	[Reply("A player joined. The room will no longer close.")]
	AnnounceRoomPlayerJoinedClosing,


	// ── Anticheat ──────────────────────────────────────────────────────────────────────────
	[Reply("Anti-cheat flag for {player}: {reason}", "player", "reason")]
	AnnounceAnticheatFlagRoom,

	[Reply("Anti-cheat flag in {room} ({name}) for {player}: {reason}", "room", "name", "player", "reason")]
	AnnounceAnticheatFlagPm,


	// ── !where ───────────────────────────────────────────────────────────────────────────────
	[Reply("Usage: {prefix}where <username>")]
	BotWhereUsage,

	[Reply("The country of {name} is not known.", "name")]
	BotWhereUnknownCountry,

	[Reply("Unknown command {prefix}{command}. Type {prefix}help for the list.", "command")]
	BotUnknownCommand,

	[Reply("yes")]
	BotYes,

	[Reply("no")]
	BotNo,

	[Reply("{name} is in {country}.", "name", "country")]
	BotWhereIsIn,


	// ── !faq ─────────────────────────────────────────────────────────────────────────────────
	[Reply("Usage: {prefix}faq <entry>|list")]
	BotFaqUsage,

	[Reply("No FAQ entry found for ''{entry}''.", "entry")]
	BotNoFaqEntryFound,

	[Reply("No FAQ entries available.")]
	BotNoFaqEntriesAvailable,

	[Reply("Available FAQ entries: {entries}", "entries")]
	BotAvailableFaqEntries,


	// ── !roll ────────────────────────────────────────────────────────────────────────────────
	[Reply("{user} rolls {points} point(s)", "user", "points")]
	BotRollResult,

	[Reply("Usage: {prefix}roll [max], where max is a positive whole number.")]
	BotRollUsage,


	// ── !silence / !unsilence ────────────────────────────────────────────────────────────────
	[Reply("Usage: {prefix}silence <user> <duration> <reason>, for example {prefix}silence Alice 30m spamming")]
	BotSilenceUsage,

	[Reply("Usage: {prefix}unsilence <user>")]
	BotUnsilenceUsage,

	[Reply("Silenced {user} for {duration}.", "user", "duration")]
	BotSilenced,

	[Reply("{user} is no longer silenced.", "user")]
	BotUnsilenced,

	[Reply("Only a moderator can do that.")]
	BotSilenceDenied,

	[Reply("You can only do that to users under you.")]
	BotSilenceNotUnder,

	[Reply("BasilBot cannot be silenced.")]
	BotSilenceSystemAccount,

	[Reply("You cannot do that to yourself.")]
	BotSilenceSelf,

	[Reply("The server refused that: {outcome}.", "outcome")]
	BotSilenceRefused,

	[Reply("Commands: {commands}. Type {prefix}help <command> for its usage.", "commands")]
	BotHelpList,

	[Reply("Usage: {prefix}channel list | create <#name> [topic=<text>] [read=<mask>] [write=<mask>] [autojoin=<true|false>] [visible=<true|false>] | set <#name> <option>=<value>... | delete <#name>")]
	ChannelUsage,

	[Reply("{name} read={read} write={write} autojoin={autoJoin} visible={visible} topic={topic}", "name", "read", "write", "autoJoin", "visible", "topic")]
	ChannelListEntry,

	[Reply("There are no channels you can see.")]
	ChannelNoChannels,

	[Reply("Created channel {name}.", "name")]
	ChannelCreated,

	[Reply("Updated channel {name}.", "name")]
	ChannelUpdated,

	[Reply("Deleted channel {name}.", "name")]
	ChannelDeleted,

	[Reply("A channel named {name} already exists.", "name")]
	ChannelNameTaken,

	[Reply("There is no channel named {name}.", "name")]
	ChannelNotFound,

	[Reply("That is not a valid channel name or option. Type {prefix}channel for the usage.")]
	ChannelInvalidArguments,

	[Reply("Only a moderator can manage channels.")]
	ChannelMissingPrivileges,

	[Reply("The server refused that: {outcome}.", "outcome")]
	ChannelRefused,


	// ── room scope ─────────────────────────────────────────────────────────────────────────
	[Reply("[{room}] ", "room")]
	MpRoomPrefix,


	// ── !mp make / makeprivate ─────────────────────────────────────────────────────────────
	[Reply("Created room #{room} {name}{privacy, select, private { (private)} other {}}. Join {channel} to chat in it. Invite link: osump://{wire}/{password}", "room", "name", "privacy", "channel", "wire", "password")]
	MpCreatedMatch,

	[Reply("{name}'s room", "name")]
	MpDefaultRoomName,


	// ── !mp join ───────────────────────────────────────────────────────────────────────────
	[Reply("Usage: {prefix}mp join <MatchId>")]
	MpJoinUsage,

	[Reply("No active room with id {room}.", "room")]
	MpNoActiveRoomWithId,

	[Reply("You are banned from this room.")]
	MpBannedFromMatch,

	[Reply("Joined room #{room} {name}.", "room", "name")]
	MpJoinedMatch,

	[Reply("Incorrect password.")]
	MpIncorrectPassword,

	[Reply("The room is full.")]
	MpMatchIsFull,

	[Reply("The room is locked.")]
	MpMatchIsLocked,

	[Reply("Rooms are locked right now.")]
	MpRoomsLocked,


	
	// ── !mp settings ──────────────────────────────────────────────────────────────────────
	[Reply("Room name: {name} ({room})", "name", "room")]
	MpSettingsRoomName,

	[Reply("Beatmap: {beatmap} {name}", "beatmap", "name")]
	MpSettingsBeatmap,

	[Reply("Beatmap: None selected")]
	MpSettingsBeatmapNotSelected,

	[Reply("Team mode: {teamType}, Win condition: {winCondition}", "teamType", "winCondition")]
	MpSettingsTeamMode,

	[Reply("Active mods: {mods}", "mods")]
	MpSettingsActiveMods,

	[Reply("Creator: #{id} {name}", "id", "name")]
	MpSettingsCreator,

	[Reply("Size: {size} slots", "size")]
	MpSettingsSize,

	[Reply("Host: {host}", "host")]
	MpSettingsHost,

	[Reply("Referees: {referees}", "referees")]
	MpSettingsReferees,

	[Reply("Locked: {locked}, Private: {private}, Password: {password}", "locked", "private", "password")]
	MpSettingsAccess,

	[Reply("none")]
	MpNone,

	[Reply("Players: ({count})", "count")]
	MpSettingsPlayers,

	[Reply("Slot {slot}  {status} {team}{id} {name}{tags}", "slot", "status", "team", "id", "name", "tags")]
	MpSettingsSlot,

	[Reply("Not Ready")]
	MpSlotStatusNotReady,

	[Reply("No Map")]
	MpSlotStatusNoMap,

	[Reply("Host")]
	MpHostTag,

	[Reply("Freemod")]
	MpFreemod,

	[Reply(" [{tags}]", "tags")]
	MpTags,


	// ── !mp lock / unlock / size ───────────────────────────────────────────────────────────
	[Reply("Locked the room.")]
	MpLockedMatch,

	[Reply("Unlocked the room.")]
	MpUnlockedMatch,

	[Reply("Usage: {prefix}mp size <2-16>")]
	MpSizeUsage,

	[Reply("The room size must be between {min} and {max}.", "min", "max")]
	MpSizeOutOfRange,

	[Reply("Commands: {commands}. Type {prefix}mp help <command> for its usage.", "commands")]
	MpHelpList,



	[Reply("Changed the room size to {size}.", "size")]
	MpChangedMatchSize,


	// ── !mp move / host / clearhost ────────────────────────────────────────────────────────
	[Reply("Usage: {prefix}mp move <name/id> <slot 1-16>")]
	MpMoveUsage,

	[Reply("Destination slot is not open.")]
	MpDestinationSlotNotOpen,

	[Reply("Moved {player} into slot {slot}.", "player", "slot")]
	MpMovedToSlot,

	[Reply("Usage: {prefix}mp host <name/id>")]
	MpHostUsage,

	[Reply("Changed the room host to {player}.", "player")]
	MpChangedMatchHost,

	[Reply("Cleared the room host.")]
	MpClearedMatchHost,


	// ── !mp name / password / private ──────────────────────────────────────────────────────
	[Reply("Usage: {prefix}mp name <text>")]
	MpNameUsage,

	[Reply("Room name updated to \"{name}\".", "name")]
	MpRoomNameUpdated,

	[Reply("Removed the room password.")]
	MpRemovedMatchPassword,

	[Reply("Changed the room password.")]
	MpChangedMatchPassword,

	[Reply("This room is {privacy, select, private {private} other {not private}}.", "privacy")]
	MpMatchIsPrivateNow,

	[Reply("The room is now private. Only its staff, the people in it and users with Tournament can see it.")]
	MpMatchNowPrivate,

	[Reply("The room is now public.")]
	MpMatchNowPublic,

	[Reply("Usage: {prefix}mp private [on|off]")]
	MpPrivateUsage,


	// ── !mp invite ─────────────────────────────────────────────────────────────────────────
	[Reply("Usage: {prefix}mp invite <name/id>")]
	MpInviteUsage,

	[Reply("That user is already in a room.")]
	MpUserAlreadyInRoom,

	[Reply("Invited {player} to the room.", "player")]
	MpInvitedToRoom,


	// ── !mp addref / removeref / listrefs ──────────────────────────────────────────────────
	[Reply("Usage: {prefix}mp addref <name/id>")]
	MpAddRefUsage,

	[Reply("That user was not found.")]
	MpUserNotFound,

	[Reply("Added {player} as a referee of the room.", "player")]
	MpAddedReferee,

	[Reply("Usage: {prefix}mp removeref <name/id>")]
	MpRemoveRefUsage,

	[Reply("Removed {player} as a referee of the room.", "player")]
	MpRemovedReferee,

	[Reply("No referees.")]
	MpNoReferees,

	[Reply("Room referees:")]
	MpMatchReferees,

	[Reply("No banned players.")]
	MpNoBannedPlayers,

	[Reply("Room bans:")]
	MpMatchBans,


	// ── !mp team / set ─────────────────────────────────────────────────────────────────────
	[Reply("Usage: {prefix}mp team <name/id> <red|blue>")]
	MpTeamUsage,

	[Reply("Moved {player} to team {team}.", "player", "team")]
	MpMovedToTeam,

	[Reply("Usage: {prefix}mp set <teammode 0-3> [scoremode 0-3] [size 2-16]")]
	MpSetUsage,

	[Reply("Changed the room settings to {teamType}, {winCondition}{size, select, none {.} other {, {size} slots.}}", "teamType", "winCondition", "size")]
	MpChangedMatchSettings,


	// ── !mp map / mods ─────────────────────────────────────────────────────────────────────
	[Reply("Usage: {prefix}mp map <beatmap id> [playmode]")]
	MpMapUsage,

	[Reply("No beatmap with ID {beatmap} found.", "beatmap")]
	MpNoBeatmapWithId,

	[Reply("Changed beatmap to {artist} - {title} [{version}].", "artist", "title", "version")]
	MpChangedBeatmap,

	[Reply("Invalid mods.")]
	MpInvalidMods,

	[Reply("Usage: {prefix}mp mods <mods>|Freemod|None")]
	MpModsUsage,

	[Reply("Enabled {mods}", "mods")]
	MpEnabledMods,

	[Reply("Disabled {mods}", "mods")]
	MpDisabledMods,

	[Reply("Disabled Freemod")]
	MpDisabledFreemod,

	[Reply("Enabled Freemod")]
	MpEnabledFreemod,

	[Reply("No mod changes.")]
	MpNoModChanges,


	// ── !mp start / timer / aborttimer / abort ─────────────────────────────────────────────
	[Reply("A round is already in progress.")]
	MpMatchAlreadyInProgress,

	[Reply("Started the round.")]
	MpMatchStarted,

	[Reply("Usage: {prefix}mp timer [seconds]")]
	MpTimerUsage,

	[Reply("No countdown is running.")]
	MpNoCountdownRunning,

	[Reply("No round is in progress.")]
	MpMatchNotInProgress,

	[Reply("Aborted the round.")]
	MpAbortedMatch,


	// ── !mp kick / ban / unban / close ─────────────────────────────────────────────────────
	[Reply("Usage: {prefix}mp kick <name/id>")]
	MpKickUsage,

	[Reply("Kicked {player} from the room.", "player")]
	MpKickedFromMatch,

	[Reply("Usage: {prefix}mp ban <name/id>")]
	MpBanUsage,

	[Reply("Banned {player} from the room.", "player")]
	MpBannedPlayerFromMatch,

	[Reply("Usage: {prefix}mp unban <name/id>")]
	MpUnbanUsage,

	[Reply("Unbanned {player} from the room.", "player")]
	MpUnbannedFromMatch,

	[Reply("Closed the room.")]
	MpClosedMatch,


	// ── dispatch errors ────────────────────────────────────────────────────────────────────
	[Reply("Send that command in the room's channel.")]
	MpNotInRoomChannel,

	[Reply("Send that command in a private message or a general channel, not in a room's channel.")]
	MpOutsideRoomChannelOnly,

	[Reply("this room")]
	MpThisRoom,

	[Reply("This room has no referees.")]
	MpRoomHasNoReferees,

	[Reply("Unknown mod: {mod}.", "mod")]
	MpUnknownMod,

	[Reply("Unknown {prefix}mp subcommand: {subcommand}. Type {prefix}mp help to see the subcommands.", "subcommand")]
	MpUnknownMpSubcommand,

	[Reply("That could not be done ({outcome}).", "outcome")]
	MpGenericFailed,


	// ── outcome replies ───────────────────────────────────────────────────────────────────
	[Reply("You may not do that in this room.")]
	MpMissingPrivileges,

	[Reply("Only a player can do that.")]
	MpPlayersOnly,

	[Reply("Making a tournament room needs the Tournament privilege.")]
	MpTournamentRequired,

	[Reply("You are already in this room.")]
	MpAlreadyInThisMatch,

	[Reply("That player is in another room.")]
	MpTargetInAnotherMatch,

	[Reply("That player is watching this room as an observer.")]
	MpTargetIsObserver,

	[Reply("That player is not in this room.")]
	MpTargetNotInMatch,

	[Reply("That cannot be done to the room's creator or referees.")]
	MpTargetIsManager,

	[Reply("That player is not banned from this room.")]
	MpTargetNotBanned,

	[Reply("That player is banned from this room. Unban them first.")]
	MpTargetIsBanned,

	[Reply("That player is not in game.")]
	MpTargetNotOnline,

	[Reply("That player cannot be invited by you.")]
	MpCannotInvite,

	[Reply("That user is already a referee of this room.")]
	MpTargetAlreadyReferee,

	[Reply("That user is not a referee of this room.")]
	MpTargetNotReferee,

	[Reply("That user created this room.")]
	MpTargetIsCreator,

	[Reply("A room has at most {max} referees.", "max")]
	MpTooManyReferees,

	[Reply("Only tournament rooms have referees.")]
	MpNotTournament,

	[Reply("The room password is now {password}.", "password")]
	MpPasswordNow,

	[Reply("That user is playing in this room.")]
	MpTargetIsPlayer,

	[Reply("That user is not watching this room.")]
	MpTargetNotObserver,

	[Reply("You already have as many rooms open as you are allowed.")]
	MpRoomLimitReached,

	[Reply("No more rooms can be opened right now.")]
	MpNoMatchesAvailable,

	[Reply("You cannot lock your own slot.")]
	MpOwnSlotLocked,

	[Reply("This room has no teams.")]
	MpMatchHasNoTeams,

	[Reply("Freemod is not enabled.")]
	MpFreemodNotEnabled,

	[Reply("Speed-changing mods can only be set for the whole match.")]
	MpSpeedModsMatchWide,

	[Reply("Tag team types are only available in osu!.")]
	MpTagNotAvailable,

	[Reply("Mods cannot be changed while the player is ready.")]
	MpPlayerReady,

	[Reply("Those settings are not valid.")]
	MpSettingsInvalid,

	[Reply("No beatmap is selected.")]
	MpNoBeatmapSelected,

	[Reply("That player is not playing.")]
	MpTargetNotPlaying,

	[Reply("The countdown must be between 1 second and 1 hour.")]
	MpCountdownOutOfRange,

	[Reply("That score is not from the current round.")]
	MpScoreNotCurrentRound,

	[Reply("The room is closed.")]
	MpMatchClosed,


	// ── Command help
	[Reply("list the commands")]
	BotHelpHelp,

	[Reply("roll a random number from 0 to max (default 100)")]
	BotHelpRoll,

	[Reply("show a user's country")]
	BotHelpWhere,

	[Reply("print a FAQ entry, or list every entry")]
	BotHelpFaq,

	[Reply("list multiplayer subcommands")]
	BotHelpMp,

	[Reply("manage the general channels (needs privilege)")]
	BotHelpChannel,

	[Reply("silence a user for a time, with a reason (moderators; a staff account also needs an owner)")]
	BotHelpSilence,

	[Reply("end the silence of a user (moderators; a staff account also needs an owner)")]
	BotHelpUnsilence,

	[Reply("create a public room and become its creator")]
	MpHelpMake,

	[Reply("create a private room and become its creator")]
	MpHelpMakeprivate,

	[Reply("re-enter a tournament room you created or referee, without its password")]
	MpHelpJoin,

	[Reply("show the room's id, name, map, team type, win condition, mods, size, host, referees, lock, privacy and slots")]
	MpHelpSettings,

	[Reply("lock the slots, so players cannot change slot or team")]
	MpHelpLock,

	[Reply("unlock the room")]
	MpHelpUnlock,

	[Reply("show or set whether the room is private (seen only by its staff, the people in it and users with Tournament)")]
	MpHelpPrivate,

	[Reply("set the number of available slots")]
	MpHelpSize,

	[Reply("move a user to another slot")]
	MpHelpMove,

	[Reply("transfer host to another user")]
	MpHelpHost,

	[Reply("clear the current host")]
	MpHelpClearhost,

	[Reply("rename the room")]
	MpHelpName,

	[Reply("set the room password; without one, a normal room clears it and a tournament room gets a new random one")]
	MpHelpPassword,

	[Reply("invite an online user")]
	MpHelpInvite,

	[Reply("add a referee (creator only)")]
	MpHelpAddref,

	[Reply("remove a referee (creator only)")]
	MpHelpRemoveref,

	[Reply("list current referees")]
	MpHelpListrefs,

	[Reply("list players banned from this room")]
	MpHelpListbans,

	[Reply("assign a user's team")]
	MpHelpTeam,

	[Reply("change the selected map")]
	MpHelpMap,

	[Reply("set the room mods")]
	MpHelpMods,

	[Reply("set team type, win condition, and size at once")]
	MpHelpSet,

	[Reply("start now, or after a countdown")]
	MpHelpStart,

	[Reply("start a countdown without auto-starting")]
	MpHelpTimer,

	[Reply("cancel a running countdown")]
	MpHelpAborttimer,

	[Reply("abort the round in progress")]
	MpHelpAbort,

	[Reply("remove a user from the room")]
	MpHelpKick,

	[Reply("kick and block a user from rejoining")]
	MpHelpBan,

	[Reply("allow a banned user to rejoin")]
	MpHelpUnban,

	[Reply("close the room immediately")]
	MpHelpClose,
}
