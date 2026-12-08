using System.Text;
using Basil.Application.Sessions.Objects;
using Basil.Application.Sessions.Registry;
using Basil.Application.Shared.Settings;
using Basil.Application.Users.Capabilities;
using Basil.Domain.Users;
using Basil.Shared.Structures.Cryptography;

namespace Basil.Application.Sessions.Capabilities;

public readonly struct ScopedUserCredentials(SessionRegistry registry, ScopedUser scoped, Session actor)
{
	public async Task<UserActionResult> MayChangePasswordAsync()
	{
		if (await scoped.IsProfilesLockedAsync())
			return UserActionResult.Locked;
		return !scoped.IsSelf && !scoped.ManagesPeople ? UserActionResult.Denied : UserActionResult.Ok;
	}

	public async Task<UserActionResult> ChangePasswordAsync(string newPassword, Md5Hash? currentPasswordHash,
		bool includeCurrent = false)
	{
		if (await scoped.IsProfilesLockedAsync())
			return UserActionResult.Locked;
		if (!scoped.IsSelf && !scoped.ManagesPeople) return UserActionResult.Denied;
		if (await scoped.ResolveAsync() is not { } user) return UserActionResult.NotFound;
		if (scoped.Guard(user, true) is { } refused) return refused;
		if (!PasswordRules.IsValid(newPassword)) return UserActionResult.PasswordTooShort;
		return await registry.Of(user.Record).Credentials.ChangeAsync(new Md5Hash(Encoding.UTF8.GetBytes(newPassword)),
			currentPasswordHash, actor, includeCurrent);
	}
}