using Basil.Application.Shared.Settings;
using Basil.Domain.Users;
using User = Basil.Application.Users.Objects.User;

namespace Basil.Application.Users.Capabilities;

public readonly struct ScopedUserProfile(ScopedUser scoped)
{
	public async Task<UserActionResult> SetAwayAsync(string? message)
	{
		if (scoped is { IsSelf: false, IsOperator: false }) return UserActionResult.Denied;
		if (await scoped.ResolveAsync() is not { } user) return UserActionResult.NotFound;

		user.Profile.SetAway(message);
		return UserActionResult.Ok;
	}

	public async Task<UserActionResult> SetPmPrivateAsync(bool pmPrivate)
	{
		if (scoped is { IsSelf: false, IsOperator: false }) return UserActionResult.Denied;
		if (await scoped.ResolveAsync() is not { } user) return UserActionResult.NotFound;

		user.Profile.SetPmPrivate(pmPrivate);
		return UserActionResult.Ok;
	}

	public async Task<UserActionResult> RenameAsync(string name)
	{
		var (user, refusal) = await GuardAsync();
		return user is null ? refusal : await user.Profile.RenameAsync(name);
	}

	public async Task<UserActionResult> SetCountryAsync(Country country)
	{
		var (user, refusal) = await GuardAsync();
		return user is null ? refusal : await user.Profile.SetCountryAsync(country);
	}

	public async Task<UserActionResult> MaySetAvatarAsync()
	{
		var (user, refusal) = await GuardAsync();
		return user is null ? refusal : UserActionResult.Ok;
	}

	public async Task<UserActionResult> SetAvatarAsync(Stream image, CancellationToken ct = default)
	{
		var (user, refusal) = await GuardAsync();
		return user is null ? refusal : await user.Profile.SetAvatarAsync(image, ct);
	}

	public async Task<UserActionResult> RemoveAvatarAsync()
	{
		var (user, refusal) = await GuardAsync();
		return user is null ? refusal : await user.Profile.RemoveAvatarAsync();
	}

	// The account itself, or a Moderator on any account; a staff account, BasilBot's included, also needs Owner.
	internal async Task<(User? User, UserActionResult Refusal)> GuardAsync()
	{
		if (await scoped.IsProfilesLockedAsync())
			return (null, UserActionResult.Locked);
		if (!scoped.IsSelf && !scoped.ManagesPeople) return (null, UserActionResult.Denied);
		if (await scoped.ResolveAsync() is not { } user) return (null, UserActionResult.NotFound);
		if (scoped.GuardStaff(user, true) is not null) return (null, UserActionResult.NotOutranking);

		return (user, default);
	}
}