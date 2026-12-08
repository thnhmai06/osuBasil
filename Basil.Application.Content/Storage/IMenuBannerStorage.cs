using Basil.Domain.Content;

namespace Basil.Application.Content.Storage;

public interface IMenuBannerStorage
{
	Task<IEnumerable<ContentReference>> ListAsync(CancellationToken ct = default);

	/// <summary>
	/// Stores a high-resolution banner picture. A picture that gets a half-size copy is stored as that copy and its
	/// double-resolution original; any other picture is stored alone.
	/// </summary>
	Task<(ContentReference Image, ContentReference? HighImage)> SaveAsync(string name, Stream content);

	Task<Stream?> OpenAsync(ContentReference image, CancellationToken ct = default);

	Task DeleteAsync(ContentReference image);
}
