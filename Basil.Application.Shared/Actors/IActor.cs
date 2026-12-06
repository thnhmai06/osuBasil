using Basil.Domain.Users;

namespace Basil.Application.Shared.Actors;

public interface IActor
{
	UserRecord Record { get; }

	UserPrivileges EffectivePrivileges(DateTimeOffset now);

	/// <summary>Whether an account that holds <paramref name="target"/> is under an actor that holds <paramref name="granted"/>.</summary>
	bool Outranks(UserPrivileges granted, UserPrivileges target)
	{
		return UserAuthority.Covers(granted, target);
	}
}