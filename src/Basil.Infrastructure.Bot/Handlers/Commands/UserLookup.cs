using Basil.Application.Users.Persistence;
using Basil.Domain.Users;

namespace Basil.Infrastructure.Bot.Handlers.Commands;

internal static class UserLookup
{
	/// <summary>Finds the account a command names: <c>#id</c> for an id, anything else for an account name.</summary>
	public static async ValueTask<UserRecord?> ResolveAsync(this IUserRepository users, string raw,
		CancellationToken ct)
	{
		if (raw.StartsWith('#') && int.TryParse(raw[1..], out var id))
			return await users.GetAsync(id, ct);
		return await users.GetByNameAsync(raw, ct);
	}
}
