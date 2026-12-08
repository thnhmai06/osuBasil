using Basil.Domain.Multiplayer.Room;
using Basil.Domain.Spectating;

namespace Basil.Application.Multiplayer.Capabilities.Rooms;

public readonly struct ScopedRoomRounds
{
	private readonly ScopedRoom _scoped;

	internal ScopedRoomRounds(ScopedRoom scoped)
	{
		_scoped = scoped;
	}

	public Task<RoomActionResult> StartAsync()
	{
		return Task.FromResult(_scoped.Require(_scoped.Managers) ??
		                       _scoped.Room.StartRound());
	}

	public RoomActionResult? RequireStart()
	{
		return _scoped.Require(_scoped.Managers);
	}

	public Task<RoomActionResult> AbortAsync()
	{
		return Task.FromResult(_scoped.Require(_scoped.Managers) ??
		                       _scoped.Room.AbortRound());
	}

	public bool RelayScore(ScoreFrame frame)
	{
		return _scoped.Room.RelayScore(_scoped.Actor, frame);
	}

	public Task<RoomActionResult> MarkLoadedAsync()
	{
		return Task.FromResult(_scoped.Room.MarkLoaded(_scoped.Actor));
	}

	public Task<RoomActionResult> SkipAsync()
	{
		return Task.FromResult(_scoped.Room.SkipIntro(_scoped.Actor));
	}

	public Task<RoomActionResult> FailAsync()
	{
		return Task.FromResult(_scoped.Room.ReportFailed(_scoped.Actor));
	}

	public Task<RoomActionResult> CompleteAsync()
	{
		return Task.FromResult(_scoped.Room.ReportCompleted(_scoped.Actor));
	}
}