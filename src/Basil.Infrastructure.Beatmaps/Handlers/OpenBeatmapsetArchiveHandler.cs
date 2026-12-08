using Basil.Application.Beatmaps.Messages;
using Basil.Application.Beatmaps.Persistence;
using Basil.Application.Beatmaps.Storage;
using Mediator;

namespace Basil.Infrastructure.Beatmaps.Handlers;

internal sealed class OpenBeatmapsetArchiveHandler(
	IBeatmapsetRepository sets,
	IBeatmapsetStorage storage)
	: IRequestHandler<OpenBeatmapsetArchive, Stream?>
{
	public async ValueTask<Stream?> Handle(OpenBeatmapsetArchive request, CancellationToken ct)
	{
		return await sets.GetAsync(request.SetId, ct) is { } set
			? await storage.OpenArchiveAsync(set, request.WithVideo, ct)
			: null;
	}
}