using Basil.Domain.Beatmaps;
using Basil.Domain.Multiplayer.Report.Matches;
using Basil.Domain.Multiplayer.Room;
using Basil.Domain.Users;
using Basil.Shared.Structures.Cryptography;

namespace Basil.Domain.Tests.Multiplayer.Room;

internal static class RoomTestData
{
	public static readonly DateTimeOffset BaseTime = new(2026, 12, 8, 0, 0, 0, TimeSpan.Zero);

	public static readonly BeatmapReference SampleMap = new(
		Md5Hash.Parse("0123456789abcdef0123456789abcdef"),
		123,
		"Artist - Title [Diff]",
		null);

	public static UserRecord User(int id, string? name = null,
		UserPrivileges privileges = UserPrivilegesExtensions.Default)
	{
		return new UserRecord
		{
			Id = id,
			Value = new UserData
			{
				Name = name ?? $"player{id}",
				Privileges = privileges
			}
		};
	}

	public static Basil.Domain.Multiplayer.Room.Room NormalRoom(UserRecord creator, string password = "",
		MatchSettings? settings = null, bool requestPrivate = false)
	{
		var data = new MatchData
		{
			Name = "Normal Room",
			Creator = creator,
			StartedAt = BaseTime,
			EndedAt = null,
			IsPrivate = requestPrivate
		};
		return new Basil.Domain.Multiplayer.Room.Room(RoomKind.Normal, data, null, settings ?? new MatchSettings(), password);
	}

	public static Basil.Domain.Multiplayer.Room.Room TournamentRoom(UserRecord creator, string password = "secret",
		bool isPrivate = false, MatchSettings? settings = null, int matchId = 100)
	{
		var data = new MatchData
		{
			Name = "Tourney Match",
			Creator = creator,
			StartedAt = BaseTime,
			EndedAt = null,
			IsTournament = true,
			IsPrivate = isPrivate
		};
		var match = new MatchRecord { Id = matchId, Value = data };
		return new Basil.Domain.Multiplayer.Room.Room(RoomKind.Tournament, data, match, settings ?? new MatchSettings(), password);
	}
}
