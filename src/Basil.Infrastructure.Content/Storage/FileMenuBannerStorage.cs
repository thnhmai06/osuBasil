using Basil.Application.Content.Storage;
using Basil.Domain.Content;
using Basil.Infrastructure.Shared.Storage;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Processing;

namespace Basil.Infrastructure.Content.Storage;

internal sealed class FileMenuBannerStorage(DataPaths paths) : IMenuBannerStorage
{
	private const int MaxSourceSide = 8192;
	private const long MaxSourcePixels = 4096L * 4096;

	// Only PNG and JPEG are decoded, after size and pixels are capped (see the ImageSharp note in Directory.Build.props).
	private static readonly DecoderOptions Decoding = new()
	{
		Configuration = new Configuration(new PngConfigurationModule(), new JpegConfigurationModule()), MaxFrames = 1
	};

	private DataStorage Files => paths.MenuBanners;

	public Task<IEnumerable<ContentReference>> ListAsync(CancellationToken ct = default)
	{
		return Task.FromResult(
			Files.Keys.Order(StringComparer.OrdinalIgnoreCase).Select(Files.ReferenceOf));
	}

	public async Task<ContentReference> SaveAsync(string name, Stream content)
	{
		var stem = Path.GetFileNameWithoutExtension(name);
		if (stem.EndsWith("@2x", StringComparison.OrdinalIgnoreCase)) stem = stem[..^3];
		var extension = Path.GetExtension(name);

		using var original = new MemoryStream();
		await content.CopyToAsync(original);
		using var half = await TryHalveAsync(original);
		original.Position = 0;

		var standard = stem + extension;
		await Files.SaveAsync(standard, half ?? original, CancellationToken.None);
		if (half is null) Files.Delete(HighName(standard));
		else await Files.SaveAsync(HighName(standard), original, CancellationToken.None);
		return Files.ReferenceOf(standard);
	}

	private static string HighName(string standard)
	{
		return Path.GetFileNameWithoutExtension(standard) + "@2x" + Path.GetExtension(standard);
	}

	private static async Task<MemoryStream?> TryHalveAsync(MemoryStream source)
	{
		try
		{
			source.Position = 0;
			var info = await Image.IdentifyAsync(Decoding, source);
			if (info.Width > MaxSourceSide || info.Height > MaxSourceSide ||
			    (long)info.Width * info.Height > MaxSourcePixels) return null;

			source.Position = 0;
			using var image = await Image.LoadAsync(Decoding, source);
			image.Mutate(operation => operation.Resize((image.Width + 1) / 2, (image.Height + 1) / 2));
			var half = new MemoryStream();
			await image.SaveAsync(half, image.Metadata.DecodedImageFormat!);
			half.Position = 0;
			return half;
		}
		catch (Exception exception) when (exception is UnknownImageFormatException or InvalidImageContentException)
		{
			return null;
		}
	}

	public Task<Stream?> OpenAsync(ContentReference image, CancellationToken ct = default)
	{
		return Task.FromResult<Stream?>(Files.TryGetName(image, out var name) ? Files.Open(name) : null);
	}

	public Task DeleteAsync(ContentReference image)
	{
		if (!Files.TryGetName(image, out var name)) return Task.CompletedTask;

		Files.Delete(name);
		Files.Delete(HighName(name));
		return Task.CompletedTask;
	}
}