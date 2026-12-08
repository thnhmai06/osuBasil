using Basil.Application.Shared.Actors;
using Basil.Application.Shared.Privileges;
using Basil.Application.Shared.Settings;
using Basil.Application.Users.Messages;
using Basil.Application.Users.Registry;
using Basil.Domain.Game;
using Basil.Domain.Users;
using User = Basil.Application.Users.Objects.User;

namespace Basil.Application.Users.Capabilities;

public readonly struct ScopedUser
{
	private readonly UserRegistry _registry;
	private readonly int _targetId;
	private readonly User? _user;

	public IActor Actor { get; }

	public UserPrivileges Effective { get; }

	public bool Lacks(UserPrivileges required)
	{
		return ScopedPrivileges.Lacks(Effective, required);
	}

	internal ScopedUser(User user, IActor actor)
	{
		Actor = actor;
		Effective = actor.EffectivePrivileges(user.Context.Clock.GetUtcNow());
		_registry = user.Context.Registry;
		_user = user;
	}

	internal ScopedUser(UserRegistry registry, int targetId, IActor actor)
	{
		Actor = actor;
		Effective = actor.EffectivePrivileges(registry.Context.Clock.GetUtcNow());
		_registry = registry;
		_targetId = targetId;
	}

	public ScopedUserProfile Profile => new(this);

	public ScopedUserPrivileges Privileges => new(this);

	public ScopedUserSilence Silence => new(this);

	public ScopedUserRelationships Relationships => new(this);

	/// <summary>The account of the actor, for what the actor does on its own behalf.</summary>
	internal User ActorUser => _registry.Of(Actor.Record);

	/// <summary>Whether the actor acts on every account, a staff account included, whatever it holds, which only the console's operator does.</summary>
	internal bool IsOperator => Actor.Outranks(UserPrivileges.None, UserPrivileges.Owner);

	public bool IsSelf => _user is { } user ? Actor.Record.Equals(user.Record) : _targetId == Actor.Record.Id;

	public async Task<User?> ResolveAsync(CancellationToken ct = default)
	{
		if (_user is { } resolved) return resolved;

		var users = _registry.Context.Users;
		var record = await users.GetAsync(_targetId, ct);
		return record != null && record.Value.DeletedAt is null ? _registry.Of(record) : null;
	}

	/// <summary>The same actor aimed at another account.</summary>
	internal ScopedUser Other(int targetId)
	{
		return new ScopedUser(_registry, targetId, Actor);
	}

	internal bool Outranks(User target)
	{
		return Actor.Outranks(Effective, target.Record.Value.Privileges);
	}

	public UserActionResult? Deny(UserPrivileges needed)
	{
		return Lacks(needed) ? UserActionResult.Denied : null;
	}

	public UserActionResult? Guard(User target, bool selfAllowed)
	{
		if (target.Record.Id == BasilBot.Id) return UserActionResult.SystemAccount;
		return GuardStaff(target, selfAllowed);
	}

	/// <summary>Checks only that the actor may act on the target's account: a staff target needs Owner, and acting on oneself is allowed when <paramref name="selfAllowed" />.</summary>
	internal UserActionResult? GuardStaff(User target, bool selfAllowed)
	{
		return (IsSelf ? selfAllowed : Outranks(target)) ? null : UserActionResult.NotOutranking;
	}

	/// <summary>Whether the actor holds Moderator, the people side of the server; a staff target also needs Owner.</summary>
	public bool ManagesPeople => !Lacks(UserPrivileges.Moderator);

	/// <summary>Whether the profiles are locked against the actor: the lock holds everyone but a Moderator.</summary>
	public async Task<bool> IsProfilesLockedAsync(CancellationToken ct = default)
	{
		return (await _registry.Context.Settings.GetAsync(ct)).Locks.LocksOut(Locks.Profiles, Effective);
	}

	/// <summary>Checks a change of the target's privileges before it is made: the actor may act on the target (BasilBot included, as any account), changing a staff privilege needs Owner, changing Supporter needs Moderator and the result keeps <see cref="UserPrivileges.Player" />.</summary>
	/// <param name="privileges">The privileges the target would hold.</param>
	/// <returns>The target when the change is allowed; otherwise the reason it is not.</returns>
	internal async Task<(User? Target, UserActionResult Refusal)> GuardPrivilegesAsync(UserPrivileges privileges)
	{
		if (!ManagesPeople && Lacks(UserPrivileges.Owner)) return (null, UserActionResult.Denied);
		if (await ResolveAsync() is not { } target) return (null, UserActionResult.NotFound);
		if (GuardStaff(target, true) is { } refused) return (null, refused);

		// Supporter is the Moderator's to grant or remove; every staff privilege is the Owner's.
		var changed = target.Record.Value.Privileges ^ privileges;
		if (((changed & UserPrivilegesExtensions.Staff) != 0 && Lacks(UserPrivileges.Owner)) ||
		    (changed.Allows(UserPrivileges.Supporter) && Lacks(UserPrivileges.Moderator)))
			return (null, UserActionResult.Denied);
		if (!privileges.Allows(UserPrivileges.Player)) return (null, UserActionResult.PlayerRequired);

		return (target, default);
	}

	/// <summary>Checks a change of the target's ranks before it is made: the actor may manage people and act on the target, the target is not BasilBot and every rank is valid; the actor's own account is allowed.</summary>
	/// <param name="ranks">The ranks asked for.</param>
	/// <returns>The target when the change is allowed; otherwise the reason it is not.</returns>
	internal async Task<(User? Target, UserActionResult Refusal)> GuardRanksAsync(IReadOnlyDictionary<GameMode, int> ranks)
	{
		if (!ManagesPeople) return (null, UserActionResult.Denied);
		if (await ResolveAsync() is not { } target) return (null, UserActionResult.NotFound);
		if (Guard(target, true) is { } refused) return (null, refused);
		if (ranks.Values.Any(rank => !UserRanks.IsValid(rank))) return (null, UserActionResult.InvalidRank);

		return (target, default);
	}

	/// <summary>Applies a change to the account: every refusal known beforehand is answered before anything changes, then the name, country, away message, private-message setting, privileges and ranks are set in that order.</summary>
	/// <param name="change">What to change.</param>
	public async Task<UserActionResult> UpdateAsync(UserChange change)
	{
		User? user = null;
		if (change.Name is not null || change.Country is not null)
		{
			var (guarded, refusal) = await Profile.GuardAsync();
			if (guarded is null) return refusal;

			user = guarded;
		}

		if ((change.Away is not null || change.PmPrivate is not null) && this is { IsSelf: false, IsOperator: false })
			return UserActionResult.NotSelf;

		var privileges = change.Privileges;
		if (privileges is { } asked)
		{
			var (target, refusal) = await GuardPrivilegesAsync(asked);
			if (target is null) return refusal;

			user ??= target;
		}

		var ranks = change.Ranks;
		if (ranks is not null)
		{
			var (target, refusal) = await GuardRanksAsync(ranks);
			if (target is null) return refusal;

			user ??= target;
		}

		user ??= await ResolveAsync();
		if (user is null) return UserActionResult.NotFound;

		if (change.Name is not null && await user.Profile.RenameAsync(change.Name) is var renamed and not UserActionResult.Ok)
			return renamed;
		if (change.Country is { } country) await user.Profile.SetCountryAsync(country);
		if (change.Away is not null) user.Profile.SetAway(change.Away.Length == 0 ? null : change.Away);
		if (change.PmPrivate is { } pmPrivate) user.Profile.SetPmPrivate(pmPrivate);
		if (privileges is { } set) await user.SetPrivilegesAsync(set);
		if (ranks is not null)
		{
			var held = user.Record.Value.Ranks;
			foreach (var (mode, rank) in ranks) held = held.With(mode, rank);
			await user.SetRanksAsync(held);
		}

		return UserActionResult.Ok;
	}

	/// <summary>Whether the actor may change this account at all: its own, or any when the actor holds Moderator.</summary>
	public UserActionResult MayUpdate()
	{
		return IsSelf || ManagesPeople ? UserActionResult.Ok : UserActionResult.Denied;
	}

	public async Task<UserActionResult> DeleteAsync()
	{
		if (Deny(UserPrivileges.Moderator) is { } denied) return denied;
		if (await ResolveAsync() is not { } user) return UserActionResult.NotFound;
		if (Guard(user, true) is { } refused) return refused;
		return await user.DeleteAsync();
	}
}