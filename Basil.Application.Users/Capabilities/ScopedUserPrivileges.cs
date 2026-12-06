using Basil.Domain.Users;

namespace Basil.Application.Users.Capabilities;

public readonly struct ScopedUserPrivileges(ScopedUser scoped)
{
	public async Task<UserActionResult> SetAsync(UserPrivileges privileges)
	{
		var (user, refusal) = await scoped.GuardPrivilegesAsync(privileges);
		return user is null ? refusal : await user.SetPrivilegesAsync(privileges);
	}
}