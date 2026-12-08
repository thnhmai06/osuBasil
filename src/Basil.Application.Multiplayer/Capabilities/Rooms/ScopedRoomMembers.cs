using Basil.Application.Multiplayer.Objects;
using Basil.Application.Users;
using Basil.Application.Sessions.Objects;
using Basil.Domain.Multiplayer.Room;
using User = Basil.Application.Users.Objects.User;

namespace Basil.Application.Multiplayer.Capabilities.Rooms;

public readonly struct ScopedRoomMembers
{
	private readonly ScopedRoom _scoped;

	internal ScopedRoomMembers(ScopedRoom scoped)
	{
		_scoped = scoped;
	}

	public Task<RoomJoinResult> JoinAsync(string password)
	{
		return Task.FromResult(_scoped.Actor is StableSession actor
			? _scoped.RequireJoin() is null
				? _scoped.Room.JoinClaiming(actor, password, false)
				: RoomJoinResult.Denied
			: RoomJoinResult.NotInRoom);
	}

	/// <summary>Takes the caller's open osu! client back into a tournament room without its password; only its creator and referees may, and a normal room cannot be rejoined this way.</summary>
	public Task<RoomJoinResult> RejoinAsync()
	{
		var seat = _scoped.Actor as StableSession ?? _scoped.Actor.Siblings.Stable;
		return Task.FromResult(seat is { IsOpen: true } stable
			? _scoped.RequireJoin() is null && _scoped.Room.Kind is RoomKind.Tournament &&
			  _scoped.Require(RoomPrivileges.Moderators) is null
				? _scoped.Room.JoinClaiming(stable, string.Empty, true)
				: RoomJoinResult.Denied
			: RoomJoinResult.NotInRoom);
	}

	public Task<RoomActionResult> LeaveAsync()
	{
		return Task.FromResult(_scoped.Actor is StableSession actor
			? _scoped.Room.Leave(actor)
			: RoomActionResult.NotInRoom);
	}

	public async Task<RoomTargetResult> KickAsync(int playerId)
	{
		if (_scoped.Require(_scoped.Managers) is not null) return RoomTargetResult.Denied;
		return await _scoped.Room.Context.Users.FindAsync(playerId) is { } record
			? RoomTargetResults.Of(_scoped.Room.Kick(_scoped.Actor.Record, record))
			: RoomTargetResult.NotFound;
	}

	public async Task<RoomTargetResult> BanAsync(int playerId)
	{
		if (_scoped.Require(_scoped.Managers) is not null) return RoomTargetResult.Denied;
		return await _scoped.Room.Context.Users.FindAsync(playerId) is { } record
			? RoomTargetResults.Of(_scoped.Room.Ban(_scoped.Actor.Record, record))
			: RoomTargetResult.NotFound;
	}

	public async Task<RoomTargetResult> UnbanAsync(int playerId)
	{
		if (_scoped.Require(_scoped.Managers) is not null) return RoomTargetResult.Denied;
		return await _scoped.Room.Context.Users.FindAsync(playerId) is { } record
			? RoomTargetResults.Of(_scoped.Room.Unban(record))
			: RoomTargetResult.NotFound;
	}

	/// <summary>Refuses the invite unless the caller may give it: anyone seated or managing a normal room, only the staff of a tournament room, because the invite carries the room's password.</summary>
	public RoomInviteResult? RequireInvite()
	{
		return _scoped.MayAct(RoomPrivileges.Player | RoomPrivileges.Staff) is RoomActionResult.Ok
			? null
			: RoomInviteResult.Denied;
	}

	public async Task<RoomInviteResult> InviteAsync(UserSessions? target)
	{
		if (RequireInvite() is { } refusal) return refusal;
		if (target is not { IsOnline: true }) return RoomInviteResult.TargetOffline;
		if (!_scoped.ManagesAnyRoom &&
		    await _scoped.Room.Context.Users.BlocksAsync(target.Record, _scoped.Actor.Record))
			return RoomInviteResult.Blocked;

		return _scoped.Room.Invite(_scoped.Actor.Record, target);
	}

	public RoomJoinResult CheckObserver()
	{
		if (_scoped.Actor is not TourneySession) return RoomJoinResult.NotObserver;

		// A tourney client never finds a normal room.
		return _scoped.Room.Kind is RoomKind.Tournament ? RoomJoinResult.Ok : RoomJoinResult.Denied;
	}

	public Task<RoomJoinResult> ObserverJoinAsync()
	{
		return Task.FromResult(CheckObserver() is RoomJoinResult.Ok
			? _scoped.Room.ObserverJoin((TourneySession)_scoped.Actor)
			: CheckObserver());
	}

	public Task<RoomJoinResult> ObserverLeaveAsync()
	{
		return Task.FromResult(_scoped.Actor is TourneySession actor
			? _scoped.Room.ObserverLeave(actor)
			: RoomJoinResult.NotObserver);
	}
}