using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Basil.Domain.Users;
using Basil.Tests.Shared.Clients.OsuWeb;
using Basil.Tests.Shared.Clients.Stable;
using Basil.Tests.Support;

namespace Basil.Tests.Stories;

/// <summary>
/// SCORE-1 through SCORE-5: submitting plays, personal bests on the leaderboard, failed/unknown beatmaps,
/// admission &amp; checksum rejection, and replay retrieval.
/// </summary>
[Collection(BasilCollection.Name)]
public sealed class ScoreSubmissionStoryTests(PostgresServer server)
{
        private const string Password = "SecretPass123!";
        private const string Spec = "docs/user-stories.md (before d811eba05)";
        private static readonly byte[] DummyReplay =
        [
        	0x5D, 0x00, 0x00, 0x80, 0x00, 0x00, 0x00, 0x00, 0x01, 0x02, 0x03, 0x04,
        	0x05, 0x06, 0x07, 0x08, 0x09, 0x0A, 0x0B, 0x0C, 0x0D, 0x0E, 0x0F, 0x10
        ];

        [Fact]
        [Trait("Story", "SCORE-1")]
        [Trait("Technique", "Scenario")]
        [Trait("Source", Spec + " SCORE-1")]
        public async Task SCORE_1_Submit_Passing_Score_Updates_Leaderboard_And_Stores_Replay()
        {
                var ct = TestContext.Current.CancellationToken;
                await using var host = await BasilHost.StartAsync(server.Postgres, ct);
                using var http = host.CreateHttpClient();

                var beatmapMd5 = await SeedRankedBeatmapAsync(host, ct);
                var identity = StableIdentity.Create("score1_player", Password);
                await host.CreateAccountAsync(identity, UserPrivileges.Player, ct);

                var stable = host.CreateStableClient(http, identity);
                await stable.LoginAsync(ct);

                var web = host.CreateOsuWebClient(http, identity);
                var play = PlayedScore.Generate(new Random(101), beatmapMd5, passed: true, at: host.Clock.GetUtcNow());

                var submit = await web.SubmitScoreAsync(play, DummyReplay, ct);
                submit.Status.Should().Be(HttpStatusCode.OK);
                submit.Body.Should().NotBe("error: no");
                submit.Body.Should().Contain("chartId:overall");

                var board = await web.GetScoresAsync(beatmapMd5, mode: 0, mods: 0, rankedType: 1, ct);
                board.Status.Should().Be(HttpStatusCode.OK);
                board.Body.Should().NotBeNull();
                board.Body!.Rows.Should().ContainSingle(s => s.PlayerName == identity.Name && s.TotalScore == play.TotalScore);

                var scoreId = board.Body.Rows.Single(s => s.PlayerName == identity.Name).ScoreId;
                var replay = await web.GetReplayAsync(scoreId, ct);
                replay.Status.Should().Be(HttpStatusCode.OK);
                replay.Body.Should().Be(DummyReplay.Length);
        }

        [Fact]
        [Trait("Story", "SCORE-2")]
        [Trait("Technique", "Scenario")]
        [Trait("Source", Spec + " SCORE-2")]
        public async Task SCORE_2_Higher_Score_Replaces_Personal_Best_And_Lower_Does_Not()
        {
                var ct = TestContext.Current.CancellationToken;
                await using var host = await BasilHost.StartAsync(server.Postgres, ct);
                using var http = host.CreateHttpClient();

                var beatmapMd5 = await SeedRankedBeatmapAsync(host, ct);
                var identity = StableIdentity.Create("score2_player", Password);
                await host.CreateAccountAsync(identity, UserPrivileges.Player, ct);

                var stable = host.CreateStableClient(http, identity);
                await stable.LoginAsync(ct);

                var web = host.CreateOsuWebClient(http, identity);
                var basePlay = PlayedScore.Generate(new Random(202), beatmapMd5, passed: true, at: host.Clock.GetUtcNow());
                var higherPlay = basePlay with { TotalScore = basePlay.TotalScore + 50_000, Timestamp = host.Clock.GetUtcNow().AddSeconds(10) };
                var lowerPlay = basePlay with { TotalScore = Math.Max(100, basePlay.TotalScore - 10_000), Timestamp = host.Clock.GetUtcNow().AddSeconds(20) };

                (await web.SubmitScoreAsync(basePlay, DummyReplay, ct)).Body.Should().NotBe("error: no");
                (await web.SubmitScoreAsync(higherPlay, DummyReplay, ct)).Body.Should().NotBe("error: no");
                (await web.SubmitScoreAsync(lowerPlay, DummyReplay, ct)).Body.Should().NotBe("error: no");

                var board = await web.GetScoresAsync(beatmapMd5, mode: 0, mods: 0, rankedType: 1, ct);
                board.Body.Should().NotBeNull();
                board.Body!.Rows.Should().ContainSingle(s => s.PlayerName == identity.Name);
                board.Body.Rows.Single(s => s.PlayerName == identity.Name).TotalScore.Should().Be(higherPlay.TotalScore);
        }

        [Fact]
        [Trait("Story", "SCORE-3")]
        [Trait("Technique", "Scenario")]
        [Trait("Source", Spec + " SCORE-3")]
        public async Task SCORE_3_Failed_Play_Is_Not_Placed_On_Leaderboard()
        {
                var ct = TestContext.Current.CancellationToken;
                await using var host = await BasilHost.StartAsync(server.Postgres, ct);
                using var http = host.CreateHttpClient();

                var beatmapMd5 = await SeedRankedBeatmapAsync(host, ct);
                var identity = StableIdentity.Create("score3_player", Password);
                await host.CreateAccountAsync(identity, UserPrivileges.Player, ct);

                var stable = host.CreateStableClient(http, identity);
                await stable.LoginAsync(ct);

                var web = host.CreateOsuWebClient(http, identity);
                var failed = PlayedScore.Generate(new Random(303), beatmapMd5, passed: false, at: host.Clock.GetUtcNow());

                var submit = await web.SubmitScoreAsync(failed, DummyReplay, ct);
                submit.Status.Should().Be(HttpStatusCode.OK);
                submit.Body.Should().Be("error: no");

                var board = await web.GetScoresAsync(beatmapMd5, mode: 0, mods: 0, rankedType: 1, ct);
                board.Body.Should().NotBeNull();
                board.Body!.Rows.Should().BeEmpty();
        }

        [Fact]
        [Trait("Story", "SCORE-4")]
        [Trait("Technique", "Boundary")]
        [Trait("Source", Spec + " SCORE-4")]
        public async Task SCORE_4_Submission_Without_Open_Stable_Session_Is_Refused()
        {
                var ct = TestContext.Current.CancellationToken;
                await using var host = await BasilHost.StartAsync(server.Postgres, ct);
                using var http = host.CreateHttpClient();

                var beatmapMd5 = await SeedRankedBeatmapAsync(host, ct);
                var identity = StableIdentity.Create("score4_player", Password);
                await host.CreateAccountAsync(identity, UserPrivileges.Player, ct);

                // Deliberately skip StableClient.SignInAsync so admission.HasOpenClient is false.
                var web = host.CreateOsuWebClient(http, identity);
                var play = PlayedScore.Generate(new Random(404), beatmapMd5, passed: true, at: host.Clock.GetUtcNow());

                var submit = await web.SubmitScoreAsync(play, DummyReplay, ct);
                submit.Status.Should().Be(HttpStatusCode.OK);
                submit.Body.Should().Be("error: no");
        }

        [Fact]
        [Trait("Story", "SCORE-5")]
        [Trait("Technique", "Scenario")]
        [Trait("Source", Spec + " SCORE-5")]
        public async Task SCORE_5_Tampered_Submission_Checksum_Is_Refused()
        {
                var ct = TestContext.Current.CancellationToken;
                await using var host = await BasilHost.StartAsync(server.Postgres, ct);
                using var http = host.CreateHttpClient();

                var beatmapMd5 = await SeedRankedBeatmapAsync(host, ct);
                var identity = StableIdentity.Create("score5_player", Password);
                await host.CreateAccountAsync(identity, UserPrivileges.Player, ct);

                var stable = host.CreateStableClient(http, identity);
                await stable.LoginAsync(ct);

                var play = PlayedScore.Generate(new Random(505), beatmapMd5, passed: true, at: host.Clock.GetUtcNow());
                var wrongIdentity = identity with { Name = "someone_else" };
                using var form = ScoreSubmissionForm.Build(play, wrongIdentity, DummyReplay);

                using var request = host.Endpoint.Request(HttpMethod.Post, "osu", "/web/osu-submit-modular-selector.php");
                request.Content = form;
                using var response = await http.SendAsync(request, ct);
                var body = await response.Content.ReadAsStringAsync(ct);

                response.StatusCode.Should().Be(HttpStatusCode.OK);
                body.Should().Be("error: no");
        }

        private static async Task<string> SeedRankedBeatmapAsync(BasilHost host, CancellationToken ct)
        {
                const string osuContent = """
                        osu file format v14

                        [General]
                        AudioFilename: audio.mp3
                        Mode: 0

                        [Metadata]
                        Title:Basil Story Map
                        Artist:Basil Test
                        Creator:Mapper
                        Version:Normal
                        BeatmapID:100001
                        BeatmapSetID:200001

                        [Difficulty]
                        HPDrainRate:5
                        CircleSize:4
                        OverallDifficulty:5
                        ApproachRate:5
                        SliderMultiplier:1.4
                        SliderTickRate:1

                        [TimingPoints]
                        0,500,4,1,0,100,1,0

                        [HitObjects]
                        256,192,1000,1,0,0:0:0:0:
                        320,192,1500,1,0,0:0:0:0:
                        """;

                var osuBytes = Encoding.UTF8.GetBytes(osuContent);
                var md5 = Convert.ToHexStringLower(MD5.HashData(osuBytes));

                var oszPath = Path.Combine(Path.GetTempPath(), $"basil-seed-{Guid.NewGuid():N}.osz");
                try
                {
                        using (var zip = ZipFile.Open(oszPath, ZipArchiveMode.Create))
                        {
                                var entry = zip.CreateEntry("Basil Test - Basil Story Map (Mapper) [Normal].osu");
                                await using var stream = entry.Open();
                                await stream.WriteAsync(osuBytes, ct);
                        }

                        var (createCode, createOut) = await host.RunConsoleAsync(["beatmapsets", "create", "--file", oszPath], ct);
                        createCode.Should().Be(0, createOut);
                }
                finally
                {
                        if (File.Exists(oszPath)) File.Delete(oszPath);
                }

                var (rankCode, rankOut) = await host.RunConsoleAsync(["beatmapsets", "200001", "set", "--status", "ranked"], ct);
                rankCode.Should().Be(0, rankOut);

                return md5;
        }
}
