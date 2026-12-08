using Basil.Application.Shared.Settings;
using Basil.Domain.Content;

namespace Basil.Host.Shared.Views;

/// <summary>A help entry.</summary>
/// <param name="Entry">The name of the entry; an entry in a folder has the folder in its name, separated by <c>:</c>.</param>
/// <param name="Text">The text of the entry.</param>
public sealed record FaqView(string Entry, string Text);

/// <summary>A banner of the main menu.</summary>
/// <param name="Image">The file name of the picture, which also names the banner.</param>
/// <param name="Url">The address the banner opens.</param>
/// <param name="StartsAt">When the banner starts to show; null when it has no start.</param>
/// <param name="EndsAt">When the banner stops showing; null when it has no end.</param>
/// <param name="Current">Whether the banner is showing now.</param>
public sealed record BannerView(
	string Image,
	string Url,
	DateTimeOffset? StartsAt,
	DateTimeOffset? EndsAt,
	bool Current)
{
	public static BannerView Of(MenuBanner banner, DateTimeOffset now)
	{
		return new BannerView(Path.GetFileName(banner.Image.Value), banner.Url.AbsoluteUri, banner.StartsAt,
			banner.EndsAt,
			banner.IsCurrent(now));
	}
}

/// <summary>The icon of the main menu.</summary>
/// <param name="Image">The file name of the picture; null when the icon has none.</param>
/// <param name="Url">The address the icon opens; null when it has none.</param>
public sealed record IconView(string? Image, string? Url);

/// <summary>A screenshot players uploaded.</summary>
/// <param name="Id">The id of the screenshot, which is its file name.</param>
public sealed record ScreenshotView(string Id);

/// <summary>Which areas of the server are locked.</summary>
/// <param name="Accounts">Whether the accounts area is locked.</param>
/// <param name="Rooms">Whether the rooms area is locked.</param>
/// <param name="Beatmapsets">Whether the beatmapsets area is locked.</param>
/// <param name="Profiles">Whether the profiles area is locked; while it is, only staff can change a profile, an avatar or a password.</param>
public sealed record LocksView(bool Accounts, bool Rooms, bool Beatmapsets, bool Profiles)
{
	public static LocksView Of(Locks locks)
	{
		return new LocksView(locks.HasFlag(Locks.Accounts), locks.HasFlag(Locks.Rooms),
			locks.HasFlag(Locks.Beatmapsets), locks.HasFlag(Locks.Profiles));
	}

	public Locks ToLocks()
	{
		return (Accounts ? Locks.Accounts : 0) | (Rooms ? Locks.Rooms : 0) | (Beatmapsets ? Locks.Beatmapsets : 0) |
		       (Profiles ? Locks.Profiles : 0);
	}
}