using System.Net;
using Basil.Domain.Client;
using Basil.Domain.Sessions;
using Basil.Domain.Users;
using Basil.Shared.Structures.Cryptography;
using Microsoft.Extensions.Time.Testing;

namespace Basil.Domain.Tests.Sessions;

public sealed class SessionRulesTests
{
	private static readonly DateTimeOffset BaseTime = new(2026, 12, 8, 0, 0, 0, TimeSpan.Zero);

	private static Session StartSession(SessionType type, FakeTimeProvider clock)
	{
		var user = new UserRecord { Id = 2, Value = new UserData { Name = "alice" } };
		ClientBuild? client = type is SessionType.Stable or SessionType.StableTourney
			? new ClientBuild(
				new OsuVersion(new DateOnly(2026, 1, 1), null,
					type == SessionType.StableTourney ? OsuVersionStream.Tourney : OsuVersionStream.Stable),
				new ClientFingerprint(
					Md5Hash.Parse("0123456789abcdef0123456789abcdef"),
					Md5Hash.Parse("abcdef0123456789abcdef0123456789"),
					Md5Hash.Parse("fedcba9876543210fedcba9876543210"),
					new NetworkAdapters { Adapters = "runningunderwine", Hash = Md5Hash.Parse("00112233445566778899aabbccddeeff") }))
			: null;
		var fingerprint = new SessionFingerprint(IPAddress.Loopback, client);
		return Session.Start(1, user, type, fingerprint, new Sha256Hash("token-1"u8.ToArray()), clock.GetUtcNow());
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Story", "ACC-4")]
	[Trait("Source", "sessions.md")]
	[InlineData(SessionType.Stable, 300, true)]
	[InlineData(SessionType.Irc, 300, true)]
	[InlineData(SessionType.StableTourney, 300, false)]
	[InlineData(SessionType.Api, 28_800, false)]
	public void SessionRules_TypeLimitsAndExclusivity(SessionType type, int expectedExpirySeconds, bool expectedExclusive)
	{
		SessionRules.ReplaceableAfter.Should().Be(TimeSpan.FromSeconds(10));
		type.ExpiresAfter.Should().Be(TimeSpan.FromSeconds(expectedExpirySeconds));
		type.IsExclusive.Should().Be(expectedExclusive);
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Story", "ACC-4")]
	[Trait("Source", "tests/Design/black-box.md")]
	[InlineData("BB-51", 0)]
	[InlineData("BB-52", 9_000)]
	[InlineData("BB-53", 9_999)]
	public void BB_51_To_53_Stable_Before10s_IsActiveAndRefusesGiveWay(string caseId, int elapsedMs)
	{
		var clock = new FakeTimeProvider(BaseTime);
		var session = StartSession(SessionType.Stable, clock);
		clock.Advance(TimeSpan.FromMilliseconds(elapsedMs));

		session.StatusAt(clock.GetUtcNow()).Should().Be(SessionStatus.Active, caseId);
		session.GiveWay(clock.GetUtcNow()).Should().Be(SessionActionResult.Active, caseId);
		session.Heartbeat(clock.GetUtcNow()).Should().Be(SessionActionResult.Ok, caseId);
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Story", "ACC-4")]
	[Trait("Source", "tests/Design/black-box.md")]
	[InlineData("BB-54", SessionType.Stable, 10_000)]
	[InlineData("BB-55", SessionType.Irc, 10_001)]
	public void BB_54_To_55_Exclusive_AtOrPast10s_IsReplaceableAndGiveWayReplaces(string caseId, SessionType type,
		int elapsedMs)
	{
		var clock = new FakeTimeProvider(BaseTime);
		var session = StartSession(type, clock);
		clock.Advance(TimeSpan.FromMilliseconds(elapsedMs));

		session.StatusAt(clock.GetUtcNow()).Should().Be(SessionStatus.Replaceable, caseId);
		session.GiveWay(clock.GetUtcNow()).Should().Be(SessionActionResult.Ok, caseId);
		session.Record.Value.Ended.Should().NotBeNull(caseId);
		session.Record.Value.Ended.Value.Reason.Should().Be(SessionEndReason.Replaced, caseId);
	}

	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Story", "ACC-4")]
	[Trait("Source", "tests/Design/black-box.md")]
	public void BB_56_Stable_At299_999s_HeartbeatExtendsLastActiveAt()
	{
		var clock = new FakeTimeProvider(BaseTime);
		var session = StartSession(SessionType.Stable, clock);
		clock.Advance(TimeSpan.FromMilliseconds(299_999));

		session.StatusAt(clock.GetUtcNow()).Should().Be(SessionStatus.Replaceable);
		session.Heartbeat(clock.GetUtcNow()).Should().Be(SessionActionResult.Ok);
		session.Record.Value.LastActiveAt.Should().Be(clock.GetUtcNow());
		session.StatusAt(clock.GetUtcNow()).Should().Be(SessionStatus.Active);
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Story", "ACC-4")]
	[Trait("Source", "tests/Design/black-box.md")]
	[InlineData("BB-57", SessionType.Stable)]
	[InlineData("BB-58", SessionType.Irc)]
	[InlineData("BB-60", SessionType.StableTourney)]
	public void BB_57_58_60_ClientSessions_At300s_ExpireAndTimeOut(string caseId, SessionType type)
	{
		var clock = new FakeTimeProvider(BaseTime);
		var session = StartSession(type, clock);
		clock.Advance(TimeSpan.FromSeconds(300));

		session.StatusAt(clock.GetUtcNow()).Should().Be(SessionStatus.Expired, caseId);
		session.Heartbeat(clock.GetUtcNow()).Should().Be(SessionActionResult.Expired, caseId);
		session.Record.Value.Ended!.Value.Reason.Should().Be(SessionEndReason.TimedOut, caseId);
	}

	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Story", "ACC-4")]
	[Trait("Source", "tests/Design/black-box.md")]
	public void BB_57_Stable_At300s_GiveWayEndsWithTimedOut()
	{
		var clock = new FakeTimeProvider(BaseTime);
		var session = StartSession(SessionType.Stable, clock);
		clock.Advance(TimeSpan.FromSeconds(300));

		session.GiveWay(clock.GetUtcNow()).Should().Be(SessionActionResult.Ok);
		session.Record.Value.Ended!.Value.Reason.Should().Be(SessionEndReason.TimedOut);
	}

	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Story", "ACC-5")]
	[Trait("Source", "tests/Design/black-box.md")]
	public void BB_59_StableTourney_IsNotExclusiveAndAliveBefore300s()
	{
		var clock = new FakeTimeProvider(BaseTime);
		var session = StartSession(SessionType.StableTourney, clock);

		SessionType.StableTourney.IsExclusive.Should().BeFalse();
		clock.Advance(TimeSpan.FromSeconds(10));
		session.StatusAt(clock.GetUtcNow()).Should().Be(SessionStatus.Replaceable);
		clock.Advance(TimeSpan.FromMilliseconds(289_999));
		session.StatusAt(clock.GetUtcNow()).Should().Be(SessionStatus.Replaceable);
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Story", "ACC-6")]
	[Trait("Source", "tests/Design/black-box.md")]
	[InlineData("BB-61", 300_000)]
	[InlineData("BB-62", 28_799_999)]
	public void BB_61_To_62_ApiSession_Before8Hours_RemainsAlive(string caseId, int elapsedMs)
	{
		var clock = new FakeTimeProvider(BaseTime);
		var session = StartSession(SessionType.Api, clock);
		clock.Advance(TimeSpan.FromMilliseconds(elapsedMs));

		session.StatusAt(clock.GetUtcNow()).Should().Be(SessionStatus.Replaceable, caseId);
		session.Heartbeat(clock.GetUtcNow()).Should().Be(SessionActionResult.Ok, caseId);
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Story", "ACC-6")]
	[Trait("Source", "tests/Design/black-box.md")]
	[InlineData("BB-63", 28_800_000)]
	[InlineData("BB-64", 28_800_001)]
	public void BB_63_To_64_ApiSession_AtOrPast8Hours_Expires(string caseId, int elapsedMs)
	{
		var clock = new FakeTimeProvider(BaseTime);
		var session = StartSession(SessionType.Api, clock);
		clock.Advance(TimeSpan.FromMilliseconds(elapsedMs));

		SessionType.Api.IsExclusive.Should().BeFalse(caseId);
		session.StatusAt(clock.GetUtcNow()).Should().Be(SessionStatus.Expired, caseId);
		session.Heartbeat(clock.GetUtcNow()).Should().Be(SessionActionResult.Expired, caseId);
		session.Record.Value.Ended!.Value.Reason.Should().Be(SessionEndReason.TimedOut, caseId);
	}

	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Story", "ACC-8")]
	[Trait("Source", "tests/Design/black-box.md")]
	public void BB_65_EndedSession_RemainsEndedAcrossTimeAdvances()
	{
		var clock = new FakeTimeProvider(BaseTime);
		var session = StartSession(SessionType.Stable, clock);
		clock.Advance(TimeSpan.FromSeconds(5));
		var endedAt = clock.GetUtcNow();

		session.End(endedAt, SessionEndReason.LoggedOut).Should().Be(SessionActionResult.Ok);
		clock.Advance(TimeSpan.FromSeconds(395));

		session.StatusAt(clock.GetUtcNow()).Should().Be(SessionStatus.Ended);
		session.Heartbeat(clock.GetUtcNow()).Should().Be(SessionActionResult.Ended);
		session.GiveWay(clock.GetUtcNow()).Should().Be(SessionActionResult.Ended);
		session.End(clock.GetUtcNow(), SessionEndReason.TimedOut).Should().Be(SessionActionResult.Ended);
		session.Record.Value.Ended!.Value.At.Should().Be(endedAt);
		session.Record.Value.Ended!.Value.Reason.Should().Be(SessionEndReason.LoggedOut);
	}

	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Story", "ACC-4")]
	[Trait("Source", "tests/Design/black-box.md")]
	public void BB_66_Stable_ExpirySlidesAfterHeartbeat()
	{
		var clock = new FakeTimeProvider(BaseTime);
		var session = StartSession(SessionType.Stable, clock);

		clock.Advance(TimeSpan.FromSeconds(250));
		session.Heartbeat(clock.GetUtcNow()).Should().Be(SessionActionResult.Ok);

		clock.Advance(TimeSpan.FromMilliseconds(299_999)); // t = 549.999s
		session.StatusAt(clock.GetUtcNow()).Should().Be(SessionStatus.Replaceable);

		clock.Advance(TimeSpan.FromMilliseconds(1)); // t = 550.000s
		session.StatusAt(clock.GetUtcNow()).Should().Be(SessionStatus.Expired);
	}
}
