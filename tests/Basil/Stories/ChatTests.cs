using System.Net;
using System.Text;
using Basil.Domain.Users;
using Basil.Protocol.Irc;
using Basil.Protocol.Irc.Models;
using Basil.Tests.Shared.Clients.Irc;
using Basil.Tests.Shared.Clients.Rest;
using Basil.Tests.Shared.Clients.Stable;
using Basil.Tests.Support;
using static Basil.Tests.Stories.StoryClients;

namespace Basil.Tests.Stories;

/// <summary>
/// CHAT-1 to CHAT-7, and the chat half of USR-7 (a silenced user reads but cannot send). Chat goes through the osu! client
/// and IRC, staff accounts come from <see cref="BasilHost.CreateAccountAsync" />.
/// Cases: tests/Design/privileges-chat-stories.md.
/// </summary>
[Collection(BasilCollection.Name)]
public sealed class ChatTests(PostgresServer server)
{
	private const string Spec = "docs/user-stories.md (before d811eba05)";

	// Server packets the test client does not decode.
	private const int ChannelInfoPacket = 65;
	private const int UserDmBlockedPacket = 100;

	private const UserPrivileges Moderator = UserPrivileges.Player | UserPrivileges.Moderator;

	[Fact]
	[Trait("Story", "CHAT-1")]
	[Trait("Technique", "Scenario")]
	[Trait("Source", Spec + " CHAT-1")]
	public async Task CHAT_1_Moderator_Creates_Configures_And_Deletes_A_Channel()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var moderator = await StaffAsync(host, http, "chat1_mod", Moderator, ct);
		var speaker = StableIdentity.Create("chat1_speaker", Password);
		var listener = StableIdentity.Create("chat1_listener", Password);
		await host.RegisterAsync(http, speaker, ct);
		await host.RegisterAsync(http, listener, ct);
		var (osu, _) = await OnlineAsync(host, http, speaker, ct);
		await using var irc = await OnIrcAsync(host, listener, ct);

		var created = await moderator.PostAsync("/v1/channels", new { name = "#s4club", topic = "S4" }, ct);

		created.Status.Should().Be(HttpStatusCode.Created);
		var join = await osu.SendAsync(ct, ClientPackets.ChannelJoin("#s4club"));
		(await AnsweredAsync<ChannelJoined>(osu, join, joined => joined.Name == "#s4club", ct)).Should().NotBeNull();
		await irc.JoinAsync("#s4club", ct);
		await IsInChannelAsync(irc, "#s4club", ct);

		using (var heard = ExpectPrivmsg(irc, "hello club"))
		{
			await osu.SendAsync(ct, ClientPackets.SendPublicMessage("#s4club", "hello club"));
			var line = await heard.WaitAsync(Wait, ct);
			line.Should().NotBeNull();
			line!.Parameters[0].Should().Be("#s4club");
		}

		// Write limited to Moderators: the player is refused.
		(await moderator.PatchAsync("/v1/channels/%23s4club", new { writePrivileges = new[] { "moderator" } }, ct))
			.Success.Should().BeTrue();
		CannotSend(await PrivmsgRefusalAsync(irc, "#s4club", "still here?", ct, Wait));

		(await moderator.DeleteAsync("/v1/channels/%23s4club", null, ct)).Success.Should().BeTrue();
		var rejoin = await irc.RequestAsync(new IrcMessage(IrcVerb.Join, null, "#s4club"),
			line => line.Command == Numeric(IrcNumericReply.ErrNoSuchChannel), Wait, ct);
		rejoin.Should().NotBeNull("a deleted channel cannot be joined");
		rejoin!.Command.Should().Be(Numeric(IrcNumericReply.ErrNoSuchChannel));
	}

	[Fact]
	[Trait("Story", "CHAT-1")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " CHAT-1")]
	public async Task CHAT_1_Player_Cannot_Create_A_Channel()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var player = await StaffAsync(host, http, "chat1_player", UserPrivileges.Player | UserPrivileges.Supporter,
			ct);

		var created = await player.PostAsync("/v1/channels", new { name = "#s4mine" }, ct);

		created.Status.Should().Be(HttpStatusCode.Forbidden);
		created.ErrorCode.Should().Be("privilegeDenied");
	}

	[Fact]
	[Trait("Story", "CHAT-2")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " CHAT-2")]
	public async Task CHAT_2_Player_Is_In_The_Autojoin_Channels_From_Sign_In()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var speaker = StableIdentity.Create("chat2_speaker", Password);
		var listener = StableIdentity.Create("chat2_listener", Password);
		await host.RegisterAsync(http, speaker, ct);
		await host.RegisterAsync(http, listener, ct);

		var listenerClient = host.CreateStableClient(http, listener);
		var login = await listenerClient.LoginAsync(ct);
		var (speakerClient, _) = await OnlineAsync(host, http, speaker, ct);

		// The welcome lists #osu and #announce; #lobby is joined with the multiplayer lobby, not at sign-in.
		var shown = login.Packets.OfType<OtherPacket>().Where(packet => packet.Id == ChannelInfoPacket)
			.Select(packet => ChannelNameOf(packet.Payload)).ToList();
		shown.Should().Contain("#osu").And.Contain("#announce").And.NotContain("#lobby");

		// Neither client sent a join, yet both are members of #osu.
		await speakerClient.SendAsync(ct, ClientPackets.SendPublicMessage("#osu", "hi all"));
		var heard = await ReceivedAsync(listenerClient, "hi all", ct);
		heard.Should().NotBeNull();
		heard!.Recipient.Should().Be("#osu");
	}

	[Fact]
	[Trait("Story", "CHAT-2")]
	[Trait("Story", "CHAT-7")]
	[Trait("Technique", "DT")]
	[Trait("Source", Spec + " CHAT-2")]
	public async Task CHAT_2_Only_A_Moderator_Writes_In_Announce()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var moderator = StableIdentity.Create("chat2_mod", Password);
		await host.CreateAccountAsync(moderator, Moderator, ct);
		var player = StableIdentity.Create("chat2_player", Password);
		var reader = StableIdentity.Create("chat2_reader", Password);
		await host.RegisterAsync(http, player, ct);
		await host.RegisterAsync(http, reader, ct);
		var (readerClient, _) = await OnlineAsync(host, http, reader, ct);
		var (moderatorClient, _) = await OnlineAsync(host, http, moderator, ct);
		await using var playerIrc = await OnIrcAsync(host, player, ct);
		await playerIrc.JoinAsync("#announce", ct);
		await IsInChannelAsync(playerIrc, "#announce", ct);

		CannotSend(await PrivmsgRefusalAsync(playerIrc, "#announce", "player news", ct, Wait));
		await moderatorClient.SendAsync(ct, ClientPackets.SendPublicMessage("#announce", "staff news"));

		(await ReceivedAsync(readerClient, "staff news", ct)).Should().NotBeNull();
		(await ReceivedAsync(readerClient, "player news", ct, Quiet)).Should().BeNull();
	}

	[Fact]
	[Trait("Story", "CHAT-2")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " CHAT-2")]
	public async Task CHAT_2_Api_Session_Holds_No_Chat_Presence()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var apiOnly = StableIdentity.Create("chat2_api", Password);
		var player = StableIdentity.Create("chat2_osu", Password);
		var watcher = StableIdentity.Create("chat2_irc", Password);
		foreach (var identity in new[] { apiOnly, player, watcher }) await host.RegisterAsync(http, identity, ct);
		await SignInAsync(host, http, apiOnly, ct);
		await OnlineAsync(host, http, player, ct);
		await using var irc = await OnIrcAsync(host, watcher, ct);
		await irc.JoinAsync("#osu", ct);

		using var names = irc.Expect(line => line.Command == Numeric(IrcNumericReply.RplNamReply));
		await IsInChannelAsync(irc, "#osu", ct);
		var reply = await names.WaitAsync(Wait, ct);
		reply.Should().NotBeNull();
		var members = reply!.Parameters[^1].Split(' ', StringSplitOptions.RemoveEmptyEntries)
			.Select(nick => nick.TrimStart('@', '+', '%', '~', '&'));

		members.Should().Contain("chat2_osu").And.NotContain("chat2_api");
	}

	[Fact]
	[Trait("Story", "CHAT-3")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " CHAT-3")]
	public async Task CHAT_3_Private_Message_Reaches_The_Recipient()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var (sender, _, recipient, _) = await PairAsync(host, http, "chat3", ct);

		await sender.SendAsync(ct, ClientPackets.SendPrivateMessage("chat3_to", "psst"));

		var message = await ReceivedAsync(recipient, "psst", ct);
		message.Should().NotBeNull();
		message!.Sender.Should().Be("chat3_from");
	}

	// The recipient blocks the sender, or accepts friends only; a Moderator gets through both.
	[Theory]
	[Trait("Story", "CHAT-3")]
	[Trait("Technique", "DT")]
	[Trait("Source", Spec + " CHAT-3")]
	[InlineData(true, false, false, false)]
	[InlineData(false, true, false, false)]
	[InlineData(false, true, true, true)]
	[InlineData(true, true, false, false)]
	public async Task CHAT_3_Blocks_And_Friends_Only_Refuse_Private_Messages(bool blocks, bool friendsOnly,
		bool senderIsFriend, bool delivered)
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var (sender, senderId, recipient, _) = await PairAsync(host, http, "chat3", ct);
		var recipientRest = await SignInAsync(host, http, StableIdentity.Create("chat3_to", Password), ct);
		await SetUpRecipientAsync(recipientRest, senderId, blocks, friendsOnly, senderIsFriend, ct);

		var sent = await sender.SendAsync(ct, ClientPackets.SendPrivateMessage("chat3_to", "let me in"));

		if (delivered)
		{
			(await ReceivedAsync(recipient, "let me in", ct)).Should().NotBeNull();
		}
		else
		{
			(await AnsweredAsync<OtherPacket>(sender, sent, packet => packet.Id == UserDmBlockedPacket, ct))
				.Should().NotBeNull("the sender is told");
			(await ReceivedAsync(recipient, "let me in", ct, Quiet)).Should().BeNull();
		}
	}

	[Fact]
	[Trait("Story", "CHAT-3")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " CHAT-3")]
	public async Task CHAT_3_Moderator_Reaches_A_Recipient_Who_Blocks_Them()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var moderator = StableIdentity.Create("chat3_mod", Password);
		var moderatorId = await host.CreateAccountAsync(moderator, Moderator, ct);
		var recipient = StableIdentity.Create("chat3_to", Password);
		await host.RegisterAsync(http, recipient, ct);
		var (moderatorClient, _) = await OnlineAsync(host, http, moderator, ct);
		var (recipientClient, _) = await OnlineAsync(host, http, recipient, ct);
		var recipientRest = await SignInAsync(host, http, recipient, ct);
		await SetUpRecipientAsync(recipientRest, moderatorId, true, true, false, ct);

		await moderatorClient.SendAsync(ct, ClientPackets.SendPrivateMessage("chat3_to", "staff here"));

		(await ReceivedAsync(recipientClient, "staff here", ct)).Should().NotBeNull();
	}

	[Fact]
	[Trait("Story", "CHAT-3")]
	[Trait("Story", "CHAT-7")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " CHAT-3, CHAT-7")]
	public async Task CHAT_7_Irc_Private_Messages_Follow_The_Same_Rules()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var (_, senderId, recipient, _) = await PairAsync(host, http, "chat7", ct);
		await using var irc = await OnIrcAsync(host, StableIdentity.Create("chat7_from", Password), ct);

		// Delivered from IRC to the osu! client.
		(await PrivmsgRefusalAsync(irc, "chat7_to", "over irc", ct)).Should().BeNull();
		(await ReceivedAsync(recipient, "over irc", ct)).Should().NotBeNull();

		// Refused over IRC once the recipient blocks the sender.
		var recipientRest = await SignInAsync(host, http, StableIdentity.Create("chat7_to", Password), ct);
		await SetUpRecipientAsync(recipientRest, senderId, true, false, false, ct);
		CannotSend(await PrivmsgRefusalAsync(irc, "chat7_to", "blocked over irc", ct, Wait));
	}

	[Fact]
	[Trait("Story", "CHAT-4")]
	[Trait("Story", "USR-7")]
	[Trait("Technique", "Scenario")]
	[Trait("Source", Spec + " CHAT-4, USR-7")]
	public async Task CHAT_4_Silenced_User_Reads_But_Cannot_Send()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var moderator = await StaffAsync(host, http, "chat4_mod", Moderator, ct);
		var (silenced, silencedId, other, _) = await PairAsync(host, http, "chat4", ct);

		(await moderator.PutAsync($"/v1/users/{silencedId}/silence",
			new { endsAt = host.Clock.GetUtcNow().AddHours(1) }, ct)).Success.Should().BeTrue();

		await silenced.SendAsync(ct, ClientPackets.SendPublicMessage("#osu", "in public"),
			ClientPackets.SendPrivateMessage("chat4_to", "in private"));
		(await ReceivedAsync(other, "in public", ct, Quiet)).Should().BeNull();
		(await ReceivedAsync(other, "in private", ct, Quiet)).Should().BeNull();

		await other.SendAsync(ct, ClientPackets.SendPublicMessage("#osu", "can you read this"));
		(await ReceivedAsync(silenced, "can you read this", ct)).Should().NotBeNull();
	}

	[Fact]
	[Trait("Story", "CHAT-4")]
	[Trait("Story", "CHAT-7")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " CHAT-4, CHAT-7")]
	public async Task CHAT_4_Silenced_User_Is_Refused_Over_Irc()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var moderator = await StaffAsync(host, http, "chat4_mod", Moderator, ct);
		var (_, silencedId, _, _) = await PairAsync(host, http, "chat4", ct);
		await using var irc = await OnIrcAsync(host, StableIdentity.Create("chat4_from", Password), ct);
		await irc.JoinAsync("#osu", ct);
		await IsInChannelAsync(irc, "#osu", ct);

		(await moderator.PutAsync($"/v1/users/{silencedId}/silence",
			new { endsAt = host.Clock.GetUtcNow().AddHours(1) }, ct)).Success.Should().BeTrue();

		CannotSend(await PrivmsgRefusalAsync(irc, "#osu", "in public", ct, Wait));
		CannotSend(await PrivmsgRefusalAsync(irc, "chat4_to", "in private", ct, Wait));
	}

	[Fact]
	[Trait("Story", "CHAT-5")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " CHAT-5")]
	public async Task CHAT_5_Late_Joiner_Sees_No_Earlier_Messages()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var early = StableIdentity.Create("chat5_early", Password);
		var late = StableIdentity.Create("chat5_late", Password);
		await host.RegisterAsync(http, early, ct);
		await host.RegisterAsync(http, late, ct);
		var (earlyClient, _) = await OnlineAsync(host, http, early, ct);
		await earlyClient.SendAsync(ct, ClientPackets.SendPublicMessage("#osu", "before you came"));

		// Signing in joins #osu now, after the message.
		var lateClient = host.CreateStableClient(http, late);
		var login = await lateClient.LoginAsync(ct);
		await earlyClient.SendAsync(ct, ClientPackets.SendPublicMessage("#osu", "after you came"));

		var heard = await lateClient.PollUntilAsync<MessageReceived>(
			packet => packet.Message.Text == "after you came", TimeSpan.FromMilliseconds(50), Wait, ct);
		heard.Match.Should().NotBeNull();
		login.Packets.Concat(heard.Packets).OfType<MessageReceived>().Select(packet => packet.Message.Text)
			.Should().NotContain("before you came");
	}

	[Fact]
	[Trait("Story", "CHAT-6")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " CHAT-6")]
	public async Task CHAT_6_Spectator_Channel_Holds_Only_The_Player_And_Their_Spectators()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var player = StableIdentity.Create("chat6_player", Password);
		var spectator = StableIdentity.Create("chat6_watcher", Password);
		var outsider = StableIdentity.Create("chat6_outsider", Password);
		foreach (var identity in new[] { player, spectator, outsider }) await host.RegisterAsync(http, identity, ct);
		var (playerClient, playerId) = await OnlineAsync(host, http, player, ct);
		var (spectatorClient, _) = await OnlineAsync(host, http, spectator, ct);
		var (outsiderClient, _) = await OnlineAsync(host, http, outsider, ct);

		await spectatorClient.SendAsync(ct, ClientPackets.StartSpectating(playerId));
		(await playerClient.PollUntilAsync<SpectatorJoined>(null, TimeSpan.FromMilliseconds(50), Wait, ct)).Match
			.Should().NotBeNull();

		await playerClient.SendAsync(ct, ClientPackets.SendPublicMessage("#spectator", "thanks for watching"));
		await outsiderClient.SendAsync(ct, ClientPackets.SendPublicMessage("#spectator", "let me in"));

		var heard = await ReceivedAsync(spectatorClient, "thanks for watching", ct);
		heard.Should().NotBeNull();
		heard!.Recipient.Should().Be("#spectator");
		(await ReceivedAsync(outsiderClient, "thanks for watching", ct, Quiet)).Should().BeNull();
		(await ReceivedAsync(playerClient, "let me in", ct, Quiet)).Should().BeNull();
	}

	// A sender ("<prefix>_from") and a recipient ("<prefix>_to"), both on the osu! client.
	private static async Task<(StableClient Sender, int SenderId, StableClient Recipient, int RecipientId)> PairAsync(
		BasilHost host, HttpClient http, string prefix, CancellationToken ct)
	{
		var from = StableIdentity.Create($"{prefix}_from", Password);
		var to = StableIdentity.Create($"{prefix}_to", Password);
		await host.RegisterAsync(http, from, ct);
		await host.RegisterAsync(http, to, ct);
		var (sender, senderId) = await OnlineAsync(host, http, from, ct);
		var (recipient, recipientId) = await OnlineAsync(host, http, to, ct);
		return (sender, senderId, recipient, recipientId);
	}

	private static async Task SetUpRecipientAsync(RestClient recipient, int senderId, bool blocks, bool friendsOnly,
		bool senderIsFriend, CancellationToken ct)
	{
		if (blocks)
			(await recipient.PutAsync($"/v1/users/{recipient.UserId}/blocks/{senderId}", null, ct)).Success
				.Should().BeTrue();
		if (senderIsFriend)
			(await recipient.PutAsync($"/v1/users/{recipient.UserId}/friends/{senderId}", null, ct)).Success
				.Should().BeTrue();
		if (friendsOnly)
			(await recipient.PatchAsync($"/v1/users/{recipient.UserId}", new { pmPrivate = true }, ct)).Success
				.Should().BeTrue();
	}

	private static async Task<RestClient> StaffAsync(BasilHost host, HttpClient http, string name,
		UserPrivileges privileges, CancellationToken ct)
	{
		var identity = StableIdentity.Create(name, Password);
		await host.CreateAccountAsync(identity, privileges, ct);
		return await SignInAsync(host, http, identity, ct);
	}

	private static async Task IsInChannelAsync(IrcClient irc, string channel, CancellationToken ct)
	{
		var end = await irc.NamesAsync(channel, Wait, ct);

		end.Should().NotBeNull();
		end!.Command.Should().Be(Numeric(IrcNumericReply.RplEndOfNames));
	}

	private static void CannotSend(IrcMessage? refusal)
	{
		refusal.Should().NotBeNull("the server refuses the message");
		refusal!.Command.Should().Be(Numeric(IrcNumericReply.ErrCannotSendToChannel));
	}

	private static string Numeric(IrcNumericReply reply)
	{
		return ((int)reply).ToString("D3");
	}

	// ChannelInfo starts with the channel name as an osu! string: 0x0B, a ULEB128 length, then UTF-8.
	private static string ChannelNameOf(byte[] payload)
	{
		var length = 0;
		var shift = 0;
		var index = 1;
		byte part;
		do
		{
			part = payload[index++];
			length |= (part & 0x7F) << shift;
			shift += 7;
		} while ((part & 0x80) != 0);

		return Encoding.UTF8.GetString(payload, index, length);
	}
}
