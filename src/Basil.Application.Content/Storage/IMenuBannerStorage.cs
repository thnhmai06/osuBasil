using Basil.Domain.Content;

namespace Basil.Application.Content.Storage;

public interface IMenuBannerStorage
{
	Task<IEnumerable<ContentReference>> ListAsync(CancellationToken ct = default);

	/// <summary>
	/// Stores a high-resolution banner picture and returns the reference of its standard copy.
	/// </summary>
	Task<ContentReference> SaveAsync(string name, Stream content);

	Task<Stream?> OpenAsync(ContentReference image, CancellationToken ct = default);

	/// <summary>
	/// Deletes every copy of a banner picture.
	/// </summary>
	Task DeleteAsync(ContentReference image);
}
