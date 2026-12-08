using Basil.Application.Beatmaps.Objects;
using Basil.Application.Shared.Actors;
using Basil.Application.Shared.Privileges;
using Basil.Domain.Users;

namespace Basil.Application.Beatmaps.Capabilities;

public readonly struct ScopedBeatmapReloads
{
	private readonly BeatmapReloads _reloads;
	private readonly UserPrivileges _privileges;

	internal ScopedBeatmapReloads(BeatmapReloads reloads, IActor actor)
	{
		_reloads = reloads;
		_privileges = actor.EffectivePrivileges(reloads.Clock.GetUtcNow());
	}

	public BeatmapReloadResult Reload()
	{
		return ScopedPrivileges.Lacks(_privileges, UserPrivileges.Developer)
			? BeatmapReloadResult.Denied
			: _reloads.Reload();
	}
}