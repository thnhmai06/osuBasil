using Basil.Domain.Beatmaps;
using Basil.Domain.Game;
using Basil.Domain.Multiplayer.Report.Matches;
using Basil.Domain.Users;

namespace Basil.Domain.Multiplayer.Room;

/// <summary>The settings of a room and the rules for changing them.</summary>
public sealed class RoomSettings
{
	private readonly MatchData _data;
	private readonly Room _room;

	/// <summary>Creates the settings of a room.</summary>
	/// <param name="room">The room the settings belong to.</param>
	/// <param name="data">The data of the room's match.</param>
	/// <param name="matchSettings">The settings the room starts with.</param>
	/// <param name="password">The password players must give to join; empty for none, which a tournament room refuses.</param>
	/// <exception cref="InvalidRoomSettingsException">The room is a tournament room and the password is empty.</exception>
	internal RoomSettings(Room room, MatchData data, MatchSettings matchSettings, string password)
	{
		_room = room;
		if (room.Kind is RoomKind.Tournament && string.IsNullOrEmpty(password)) throw new InvalidRoomSettingsException();

		Password = password;
		_data = data;
		Editable = matchSettings;
		MatchSettings = new MatchSettingsView(matchSettings);
	}

	/// <summary>Gets the match settings the room changes and copies into each round.</summary>
	internal MatchSettings Editable { get; }

	/// <summary>Gets a read-only view of the match settings.</summary>
	public IMatchSettings MatchSettings { get; }

	/// <summary>Gets the name of the room.</summary>
	public string Name => _data.Name;

	/// <summary>Gets whether the room is private.</summary>
	public bool IsPrivate => _data.IsPrivate;

	/// <summary>Gets the password players must give to join; empty when there is none.</summary>
	public string Password { get; internal set; }

	/// <summary>Gets the room's beatmap, or <see langword="null"/> when none is chosen.</summary>
	public BeatmapReference? Beatmap { get; internal set; }

	/// <summary>Applies a change to the room's settings; refused when the room is closed, when a round is in progress and the change touches what the round plays with (the beatmap, mode, mods, freemods, team type, win condition or size), or when it makes a normal room private.</summary>
	/// <remarks>Choosing a beatmap resets ready slots to not ready. Changing the mode strips mods the new mode does not allow from the room and every slot, and turns a tag team type into the matching team type without tags, as tag team types exist only in osu!. Changing the team type to another one puts every seated player on the red team in a team mode. Changing the size locks or opens empty slots. Turning freemods on or off moves mods between the room and the players' slots.</remarks>
	/// <param name="caller">The user making the change, whose own slot keeps the non-speed mods when the room is in freemods; <see langword="null"/> when no user acts.</param>
	/// <param name="change">The changes; a member left unset keeps its current value.</param>
	/// <returns>The outcome, and whether any setting changed (false for an empty change); <see cref="RoomActionResult.TagNotAvailable"/> when a tag team type is asked for in a mode other than osu!, <see cref="RoomActionResult.NotTournament"/> when the change sets the privacy of a normal room.</returns>
	/// <exception cref="InvalidRoomSettingsException">The name is blank, the size is outside <see cref="RoomRules.MinPlayers"/> to <see cref="RoomRules.MaxPlayers"/>, a beatmap is both set and cleared, an enum value is undefined, or a tournament room is given an empty password.</exception>
	/// <exception cref="InvalidModsException">The requested mods are not valid for the mode.</exception>
	public (RoomActionResult Outcome, bool Changed) Configure(UserRecord? caller, RoomSettingsChange change)
	{
		if (_room.IsClosed) return (RoomActionResult.RoomClosed, false);
		if (_room.Rounds.InProgress && change.AltersTheRound) return (RoomActionResult.InProgress, false);
		if (!AreValid(change) || (_room.Kind is RoomKind.Tournament && change.Password is { Length: 0 }))
			throw new InvalidRoomSettingsException();
		if (change == new RoomSettingsChange()) return (RoomActionResult.Ok, false);
		if (change.IsPrivate is not null && _room.Kind is RoomKind.Normal) return (RoomActionResult.NotTournament, false);

		var mode = change.Mode ?? Editable.Mode;
		var freemods = change.Freemods ?? Editable.Freemods;
		if (change.Mods is { } requestedMods && !requestedMods.IsValid(mode)) throw new InvalidModsException();
		if (change.TeamType is { } requestedType && requestedType.IsTagMode() && mode != GameMode.Standard)
			return (RoomActionResult.TagNotAvailable, false);

		if (change.Name is { } name) _data.Name = name;

		if (change.Password is { } password) Password = password;
		ApplyBeatmap(change);
		if (change.Mode is { } newMode) ApplyMode(newMode);
		if (change.Freemods is { } newFreemods && newFreemods != Editable.Freemods)
			ApplyFreemods(newFreemods);
		if (change.Mods is { } newMods) ApplyMods(caller, newMods, freemods);

		var teamType = change.TeamType ?? (mode != GameMode.Standard ? WithoutTags(Editable.TeamType) : null);
		if (teamType is { } newTeamType && newTeamType != Editable.TeamType) ApplyTeamType(newTeamType);
		if (change.WinCondition is { } winCondition) Editable.WinCondition = winCondition;
		if (change.Size is { } size) _room.Slots.Resize(size);
		if (change.IsPrivate is { } isPrivate) _data.IsPrivate = isPrivate;

		return (RoomActionResult.Ok, true);
	}

	/// <summary>Tells whether a mod change from this player's game client changes the room's mods rather than the player's own: only the host's does.</summary>
	/// <param name="player">The player whose client sent the change.</param>
	public bool ChangesRoomMods(UserRecord player)
	{
		return _room.Members.Host is { } host && host.Record.Equals(player);
	}

	/// <summary>Works out the change that brings the room's settings to the wanted ones; a setting that already matches is left out.</summary>
	/// <param name="wanted">The settings wanted.</param>
	public RoomSettingsChange ChangeTowards(WantedRoomSettings wanted)
	{
		return new RoomSettingsChange(
			wanted.Name != Name ? wanted.Name : null,
			wanted.Beatmap is { } beatmap && Beatmap?.Hash != beatmap.Hash ? beatmap : null,
			wanted.Mode is { } mode && mode != Editable.Mode ? mode : null,
			wanted.Mods != Editable.Mods ? wanted.Mods : null,
			wanted.Freemods != Editable.Freemods ? wanted.Freemods : null,
			wanted.TeamType is { } teamType && teamType != Editable.TeamType ? teamType : null,
			wanted.WinCondition is { } winCondition && winCondition != Editable.WinCondition ? winCondition : null);
	}

	private static bool AreValid(RoomSettingsChange change)
	{
		return !((change.Name is { } newName && !MatchData.IsValidName(newName)) ||
		         change.Size is < RoomRules.MinPlayers or > RoomRules.MaxPlayers ||
		         change is { ClearBeatmap: true, Beatmap: not null } ||
		         (change.Mode is { } requestedMode && !Enum.IsDefined(requestedMode)) ||
		         (change.TeamType is { } requestedTeamType && !Enum.IsDefined(requestedTeamType)) ||
		         (change.WinCondition is { } requestedWinCondition && !Enum.IsDefined(requestedWinCondition)));
	}

	private static GameTeamType WithoutTags(GameTeamType type)
	{
		return type switch
		{
			GameTeamType.TagCoop => GameTeamType.HeadToHead,
			GameTeamType.TagTeamVs => GameTeamType.TeamVs,
			_ => type
		};
	}

	private void ApplyBeatmap(RoomSettingsChange change)
	{
		if (change.Beatmap is null && !change.ClearBeatmap) return;

		Beatmap = change.Beatmap;
		foreach (var slot in _room.Slots.Where(s => s.Status is RoomSlotStatus.Ready))
			slot.SetStatus(RoomSlotStatus.NotReady);
	}

	private void ApplyMode(GameMode newMode)
	{
		Editable.Mods = Editable.Mods.RemoveInvalidMods(newMode);
		Editable.Mode = newMode;
		foreach (var slot in _room.Slots.Where(s => s.Mods is not null))
			slot.Mods = slot.Mods!.Value.RemoveInvalidMods(newMode);
	}

	private void ApplyMods(UserRecord? caller, GameMods newMods, bool freemods)
	{
		Editable.Mods = freemods ? newMods & GameModsGroups.SpeedChanging : newMods;
		// Under freemod a seated caller keeps the rest of the mods as their own.
		if (freemods && caller is not null && _room.Slots.Find(caller) is { } callerSlot)
			callerSlot.Mods = newMods & ~GameModsGroups.SpeedChanging;
	}

	private void ApplyFreemods(bool value)
	{
		var seated = _room.Slots.Where(s => s.Player is not null).ToList();
		if (value)
		{
			// Players take the room's mods that combine per player; the room keeps only the
			// speed-changing ones, which must stay the same for everyone.
			foreach (var slot in seated)
				slot.Mods = Editable.Mods & ~GameModsGroups.SpeedChanging;
			Editable.Mods &= GameModsGroups.SpeedChanging;
			Editable.Freemods = true;
		}
		else
		{
			Editable.Freemods = false;
			// The room keeps its speed-changing mods and takes the host's own mods.
			var hostMods = (_room.Members.Host is { } host ? _room.Slots.Find(host.Record)?.Mods : null) ?? GameMods.NoMod;
			Editable.Mods =
				(Editable.Mods & GameModsGroups.SpeedChanging) | hostMods;
			foreach (var slot in seated)
				slot.Mods = GameMods.NoMod;
		}
	}

	private void ApplyTeamType(GameTeamType value)
	{
		Editable.TeamType = value;

		foreach (var slot in _room.Slots.Where(s => s.Player is not null))
			slot.Team = value.IsTeamMode() ? GameTeam.Red : null;
	}

	/// <summary>Gets whether a password lets a player join: always when the room has no password, otherwise only when equal.</summary>
	/// <param name="password">The password the player gave.</param>
	public bool PasswordMatches(string password)
	{
		return string.IsNullOrEmpty(Password) || Password == password;
	}

	private sealed class MatchSettingsView(MatchSettings settings) : IMatchSettings
	{
		public GameMode Mode => settings.Mode;

		public GameMods Mods => settings.Mods;

		public bool Freemods => settings.Freemods;

		public GameTeamType TeamType => settings.TeamType;

		public GameWinCondition WinCondition => settings.WinCondition;

		public int Seed => settings.Seed;
	}
}