using Basil.Application.Users.Messages;
using Basil.Domain.Game;
using Basil.Domain.Sessions;
using Basil.Domain.Users;
using Basil.Host.Shared.Views;

namespace Basil.Host.Rest.Http.Samples;

/// <summary>The fictional accounts and sessions of the sample world; the account records are built by the rules of the domain, so a name, a country or a privilege set that breaks them fails the first time the reference is generated.</summary>
internal static class SampleUsers
{
	/// <summary>The moment the sample world "is": the timestamp of every example answer. Everything else in the world happened before it.</summary>
	public static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	public static readonly UserRecord Mirai = Make(2, "Mirai", Country.Jp,
		UserPrivileges.Player | UserPrivileges.Supporter | UserPrivileges.Owner | UserPrivileges.Tournament, 1204, 0, 0, 15830);

	public static readonly UserRecord Kuroneko = Make(3, "kuroneko", Country.Us,
		UserPrivileges.Player | UserPrivileges.Supporter | UserPrivileges.Moderator, 4310, 0, 0, 0);

	public static readonly UserRecord Aki = Make(4, "Hoshino_Aki", Country.Kr, UserPrivileges.Player | UserPrivileges.Supporter,
		2788, 0, 0, 0);

	public static readonly UserRecord Nimbus = Make(5, "Nimbus", Country.De, UserPrivileges.Player, 7315, 0, 12044, 0);

	public static readonly UserRecord PixelFox = Make(6, "pixel_fox", Country.Br, UserPrivileges.Player, 15902, 0, 0, 0);

	public static readonly UserRecord TrollVex = Make(8, "troll_vex", Country.Gb, UserPrivileges.Player, 0, 0, 0, 0);

	public static readonly UserRecord Lumen = Make(9, "Lumen", Country.Fr, UserPrivileges.Player, 0, 0, 0, 0);

	public static readonly UserRecord Ghost = Make(10, "ghostwriter7", Country.Us, UserPrivileges.Player, 0, 0, 0, 0);

	public static readonly IReadOnlyList<UserRecord> All = [Mirai, Kuroneko, Aki, Nimbus, PixelFox, TrollVex, Lumen, Ghost];

	/// <summary>The account as the API shows it.</summary>
	public static UserView View(UserRecord user)
	{
		return UserView.Of(new UserStanding(user, user.Value.Privileges, null));
	}

	public static UserRef Ref(UserRecord user)
	{
		return UserRef.Of(user);
	}

	/// <summary>Mirai's osu! client, open since before the match; the session of the osu! client has the client's own text.</summary>
	public static readonly SessionView StableSession = new(47, SessionType.Stable, "203.0.113.24", "osu!stable b20251210.2",
		Now.AddHours(-3).AddMinutes(-18).AddSeconds(-5), Now.AddMinutes(-1), null, null);

	/// <summary>The API session the sample requests use: it is the one that signed in with the login example.</summary>
	public static readonly SessionView ApiSession = new(51, SessionType.Api, "198.51.100.17", null,
		Now.AddMinutes(-17).AddSeconds(-52), Now.AddSeconds(-19), null, null);

	public static readonly SessionView OldApiSession = new(33, SessionType.Api, "198.51.100.17", null,
		Now.AddDays(-2).AddHours(-1), Now.AddDays(-2).AddHours(7).AddMinutes(-3), Now.AddDays(-2).AddHours(7).AddMinutes(-3),
		SessionEndReason.TimedOut);

	private static UserRecord Make(int id, string name, Country country, UserPrivileges privileges, int standard, int taiko,
		int @catch, int mania)
	{
		return new UserRecord
		{
			Id = id,
			Value = new UserData
			{
				Name = name, Country = country, Privileges = privileges,
				Ranks = new UserRanks { Standard = standard, Taiko = taiko, Catch = @catch, Mania = mania }
			}
		};
	}
}
