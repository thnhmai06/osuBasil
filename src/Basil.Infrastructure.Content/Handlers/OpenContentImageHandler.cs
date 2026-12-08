using Basil.Application.Content.Messages;
using Basil.Application.Content.Storage;
using Basil.Application.Shared.Storage;
using Basil.Domain.Content;
using Basil.Infrastructure.Shared.Storage;
using Mediator;

namespace Basil.Infrastructure.Content.Handlers;

internal sealed class OpenContentImageHandler(
	IMenuBannerStorage banners,
	IMenuSeasonalsStorage seasonals,
	IMenuIconStorage icon,
	IScreenshotStorage screenshots) : IRequestHandler<OpenContentImage, ImageFile?>
{
	public async ValueTask<ImageFile?> Handle(OpenContentImage request, CancellationToken ct)
	{
		var name = request.Name ?? string.Empty;
		return await ImageFiles.DescribeAsync(await OpenAsync(request.Kind, name, ct), ct);
	}

	private async Task<Stream?> OpenAsync(ContentImageKind kind, string name, CancellationToken ct)
	{
		return kind switch
		{
			ContentImageKind.Icon => (await icon.OpenAsync(ct))?.Content,
			ContentImageKind.Banner => await OpenBannerAsync(name, ct),
			ContentImageKind.Seasonal => await OpenNamedAsync(await seasonals.ListAsync(ct), name, seasonals.OpenAsync,
				ct),
			_ => await OpenNamedAsync(await screenshots.ListAsync(ct), name, screenshots.OpenAsync, ct)
		};
	}

	// The game may add or drop the "@2x" of a banner name, so the other copy answers when the named one is missing.
	private async Task<Stream?> OpenBannerAsync(string name, CancellationToken ct)
	{
		var stored = (await banners.ListAsync(ct)).ToList();
		var stem = Path.GetFileNameWithoutExtension(name);
		var other = (stem.EndsWith("@2x", StringComparison.OrdinalIgnoreCase) ? stem[..^3] : stem + "@2x") +
		            Path.GetExtension(name);
		return await OpenNamedAsync(stored, name, banners.OpenAsync, ct) ??
		       await OpenNamedAsync(stored, other, banners.OpenAsync, ct);
	}

	private static async Task<Stream?> OpenNamedAsync(IEnumerable<ContentReference> list, string name,
		Func<ContentReference, CancellationToken, Task<Stream?>> open, CancellationToken ct)
	{
		foreach (var reference in list)
			if (Path.GetFileName(reference.Value).Equals(name, StringComparison.OrdinalIgnoreCase))
				return await open(reference, ct);

		return null;
	}
}