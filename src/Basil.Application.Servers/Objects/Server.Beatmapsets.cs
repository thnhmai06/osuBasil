using Basil.Application.Shared.Diagnostics;
using Basil.Application.Beatmaps.Persistence;
using Basil.Application.Shared.Settings;
using Basil.Domain.Content;
using Basil.Domain.Users;

namespace Basil.Application.Servers.Objects;

public sealed partial class Server
{
	public ServerBeatmapsets Beatmapsets => new(this);
}

public readonly struct ServerBeatmapsets
{
	private readonly Server _server;

	internal ServerBeatmapsets(Server server)
	{
		_server = server;
	}

	internal async Task<bool> IsLockedAsync(Locks area, UserPrivileges actor, CancellationToken ct)
	{
		return (await _server.Context.Settings.GetAsync(ct)).Locks.LocksOut(area, actor);
	}

	internal async Task<(ServerActionResult Outcome, BeatmapsetImportResult? Import)> UploadAsync(Stream archive,
		CancellationToken ct)
	{
		var limit = (await _server.Context.Settings.GetAsync(ct)).Uploads.OszMaxSize;
		try
		{
			return (ServerActionResult.Ok,
				await _server.Context.Beatmapsets.ImportAsync(new CappedStream(archive, limit), false, ct));
		}
		catch (ArchiveTooLargeException)
		{
			throw UploadMetrics.Refuse(new UploadTooLargeException(limit));
		}
	}
}