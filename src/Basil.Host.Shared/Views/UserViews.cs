using Basil.Application.Users.Messages;
using Basil.Domain.Game;
using Basil.Domain.Sessions;
using Basil.Domain.Users;
using Mediator;

namespace Basil.Host.Shared.Views;

/// <summary>A reference to an account: enough to name it and look it up.</summary>
/// <param name="Id">The id of the account.</param>
/// <param name="Name">The name of the account.</param>
public sealed record UserRef(int Id, string Name)
{
	public static UserRef Of(UserRecord user)
	{
		return new UserRef(user.Id, user.Value.Name);
	}
}

/// <summary>An account with its privileges, silence and ranks.</summary>
/// <param name="Id">The id of the account.</param>
/// <param name="Name">The name of the account.</param>
/// <param name="Country">The country of the account, as a lowercase two-letter code.</param>
/// <param name="Privileges">The privileges granted to the account.</param>
/// <param name="EffectivePrivileges">The privileges the account holds now, which can be fewer than the granted ones.</param>
/// <param name="SilencedUntil">When the silence in force ends; null when the account is not silenced.</param>
/// <param name="Ranks">The rank of the account in each game mode; 0 means no rank.</param>
public sealed record UserView(
	int Id,
	string Name,
	string Country,
	UserPrivileges Privileges,
	UserPrivileges EffectivePrivileges,
	DateTimeOffset? SilencedUntil,
	IReadOnlyDictionary<GameMode, int> Ranks)
{
	public static async Task<IReadOnlyList<UserView>> OfAsync(ISender sender, IReadOnlyList<UserRecord> records,
		CancellationToken ct)
	{
		return [.. (await sender.Send(new DescribeUsers(records), ct)).Select(Of)];
	}

	public static UserView Of(UserStanding standing)
	{
		var record = standing.Record;
		return new UserView(record.Id, record.Value.Name, record.Value.Country.ToAcronym().ToLowerInvariant(),
			record.Value.Privileges, standing.EffectivePrivileges, standing.SilencedUntil,
			Enum.GetValues<GameMode>().ToDictionary(mode => mode, mode => record.Value.Ranks[mode]));
	}
}

/// <summary>A sign-in of an account, from a game client, IRC or the API.</summary>
/// <param name="Id">The id of the session.</param>
/// <param name="Type">What kind of client signed in.</param>
/// <param name="Ip">The address the session signed in from.</param>
/// <param name="ClientInfo">What the client said about itself when it signed in; null when it said nothing.</param>
/// <param name="StartedAt">When the session began.</param>
/// <param name="LastActiveAt">When the session last made a request.</param>
/// <param name="EndedAt">When the session ended; null while it is open.</param>
/// <param name="EndReason">Why the session ended; null while it is open.</param>
public sealed record SessionView(
	long Id,
	SessionType Type,
	string Ip,
	string? ClientInfo,
	DateTimeOffset StartedAt,
	DateTimeOffset LastActiveAt,
	DateTimeOffset? EndedAt,
	SessionEndReason? EndReason)
{
	public static SessionView Of(SessionRecord record)
	{
		var data = record.Value;
		var device = data.Fingerprint;
		return new SessionView(record.Id, data.Type, device.Ip.ToString(), device.ClientInformation, data.StartedAt,
			data.LastActiveAt, data.Ended?.At, data.Ended?.Reason);
	}
}