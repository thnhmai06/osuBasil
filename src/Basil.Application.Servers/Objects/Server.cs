using Basil.Application.Chat.Objects;
using Basil.Application.Servers.Capabilities;
using Basil.Application.Sessions.Objects;
using Basil.Application.Sessions.Objects.Events;
using Basil.Domain.Chat;
using Basil.Domain.Users;
using User = Basil.Application.Users.Objects.User;

namespace Basil.Application.Servers.Objects;

public sealed partial class Server
{
	internal Server(ServerContext context)
	{
		Context = context;
	}

	private volatile bool _acceptingLogins = true;

	internal ServerContext Context { get; }

	/// <summary>Gets whether the server takes new sign-ins; false once it has begun to shut down.</summary>
	public bool AcceptingLogins => _acceptingLogins;

	/// <summary>Stops the server from taking new sign-ins.</summary>
	public void StopAccepting()
	{
		_acceptingLogins = false;
	}

	public ScopedServer ScopeTo(Session actor)
	{
		return new ScopedServer(this, actor);
	}

	public async Task<ServerRecovery> RecoverAsync(CancellationToken ct = default)
	{
		var openedChannels = 0;
		foreach (var channel in await Context.Channels.ListAsync(ct))
			if (OpenChannel(channel) is not null)
				openedChannels++;

		var closedConnections = await Context.Maintenance.CloseStoppedAsync();
		await Context.Bot.EnsureBotAsync(ct);
		var botOnline = await Context.Bot.ConnectBotAsync(ct) is not null;

		var closedMatches = await Context.Lobby.CloseUnfinishedAsync();
		return new ServerRecovery(openedChannels, botOnline, closedMatches, closedConnections);
	}

	/// <summary>Brings the server's live state to rest before it stops, and reports how many rooms it closed.</summary>
	public int Shutdown()
	{
		return Context.Lobby.CloseAll();
	}

	public GeneralChannel? OpenChannel(GeneralChannelRecord record)
	{
		return Context.Chat.OpenGeneral(record);
	}

	public async Task<bool> SayAsync(Channel channel, string text, bool notice = false,
		CancellationToken ct = default)
	{
		if (channel.IsClosed || channel is PmChannel { Owner.IsOnline: false } || string.IsNullOrEmpty(text) ||
		    !Message.IsValidContent(text))
			return false;

		var bot = await Context.Users.GetAsync(BasilBot.Id, ct);
		if (bot is null || channel.IsClosed) return false;

		channel.PostMessage(bot, text, notice, Context.Connections.Clock.GetUtcNow(), null);
		return true;
	}

	public Task<bool> WhisperAsync(UserSessions to, string text, bool notice = false,
		CancellationToken ct = default)
	{
		if (!to.IsOnline) return Task.FromResult(false);
		return SayAsync(Context.PmChannels.Of(to), text, notice, ct);
	}

	/// <summary>Finds an open channel by name; a room channel the viewer may not read is answered as if it did not exist.</summary>
	public Channel? FindChannel(string name, Session viewer)
	{
		if (Context.Chat.Registry.All.TryGetValue(name, out var general))
			return general.IsClosed ? null : general;

		var room = RoomChannelRules.TryParse(name, out var matchId) ? Context.Lobby.Find(matchId)
			: RoomChannelRules.TryParseNormal(name, out var wireId) ? Context.Lobby.FindByWireId(wireId)
			: null;
		if (room is null || room.IsClosed || !room.CanBeViewedBy(viewer)) return null;

		var roomChannel = Context.RoomChannels.Of(room);
		return room.IsClosed || roomChannel.IsClosed ? null : roomChannel;
	}

	public int Notify(string text, UserRecord to)
	{
		return NotifyCore(text, [to]);
	}

	public int Notify(string text, IReadOnlyCollection<UserRecord> to)
	{
		return NotifyCore(text, to);
	}

	public async Task<(int Sent, IReadOnlyList<int> Missing)> NotifyAsync(string text, IReadOnlyCollection<int> userIds,
		CancellationToken ct = default)
	{
		var ids = userIds.Distinct().ToList();
		var found = await Context.Users.GetManyAsync(ids, ct);
		IReadOnlyList<int> missing = [.. ids.Where(id => found.All(user => user.Id != id))];
		return missing.Count > 0 ? (0, missing) : (NotifyCore(text, found), []);
	}

	/// <summary>Tells every open osu! client and posts the text in the announcement channel as BasilBot; returns how many osu! clients were told.</summary>
	public async Task<int> NotifyAllAsync(string text, CancellationToken ct = default)
	{
		var sent = NotifyCore(text, null);
		if (Context.Chat.Registry.All.TryGetValue(GeneralChannel.AnnounceName, out var announce))
			await SayAsync(announce, text, ct: ct);
		return sent;
	}

	private int NotifyCore(string text, IReadOnlyCollection<UserRecord>? to)
	{
		if (string.IsNullOrEmpty(text)) return 0;

		var context = Context.Connections;
		var recipients = (to is null
				? context.Registry.OpenStableClients()
				: to.Select(context.Registry.OpenStableClient).OfType<StableSession>())
			.ToList();
		if (recipients.Count == 0) return 0;

		context.Events.Publish(new SessionNotificationSent(recipients, text));
		return recipients.Count;
	}
}