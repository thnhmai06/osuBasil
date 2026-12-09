# Kế hoạch xây dựng test osuBasil

Mục tiêu: xong toàn bộ test trước **hết Thứ Hai 07/12/2026**; sau đó là báo cáo, slide.
Mỗi việc tối đa **24 giờ**. Thường 3 việc chạy cùng lúc; chỉ ngày 06/12 có 4.
Ưu tiên: **P0** thiếu là trượt yêu cầu, **P1** cần cho đủ điểm, **P2** nếu còn thời gian.

## Lịch

| Ngày | Việc 1 | Việc 2 | Việc 3 | Việc 4 |
|---|---|---|---|---|
| T4 02/12 | U1 Bảng case black-box | I1 Khung project test | S1 Kịch bản từ user story | |
| T5 03/12 | U2 Unit Shared + IRC | I2 PostgreSQL + migration | I3 CI chạy test | |
| T6 04/12 | U3 Protocol osu! từ bancho.py | I4 REST API | S2 Host + client giả lập | |
| T7 05/12 | U4 White-box IRC + PROXY | I5 Repository + WireMock | S3 Đăng nhập và session | |
| CN 06/12 | U5 White-box Login + Score | U6 Domain | S4 Quyền và chat | S5 Phòng thường + score |
| T2 07/12 | M1 Mutation testing | PF1 Performance NBomber | S6 Story chờ W-phase | |

Phần còn đang phát triển (W20–W23) có thể chưa merge tới 07/12: test viết theo story, story chưa chạy được thì ghi "chờ phát triển" trong ma trận, không ép.

Nếu còn thời gian (P2, ngoài lịch): Gateway (bảng quyết định `Admission`, BVA `LoginAttemptGuard`); shape event SSE `GET /v1/rooms/{id}`; `Data/` layout mới hơn thì từ chối khởi động; `tests/Architecture`.

## Quy ước chung

1. Nhánh `test/group`, rebase theo `develop`. Chỉ thêm file dưới `tests/` và `.github/workflows/tests.yml`. `Basil.slnx` và `Directory.Packages.props` chỉ sửa trong I1 (sau đó mỗi lần thêm gì báo cả nhóm).
2. Không sửa code production. Thấy lỗi → ghi finding.
3. **Expected value lấy từ spec** (`docs/user-stories.md`, bancho.py, protocol), không chạy code rồi dán kết quả. Story khác bancho.py thì story thắng. AI được nháp, người làm tự đối chiếu.
4. Tên test: `<CaseID|StoryID>_<Điều_kiện>_<Kết_quả>`. Trait: `Technique` (BVA/EP/DT/CFT/DFT), `Story` (TR-5), `Finding` (F-141, khi đỏ vì code lệch spec), `Source` (test bancho.py gốc).
5. Test đỏ không được sửa cho xanh. Flaky → trait `Quarantine`, sửa trong 1 ngày, không retry. Không `sleep`: dùng `FakeTimeProvider`.
6. Đưa `AGENTS.md` (rule 8) và `docs/for-developers/testing.md` cho AI trước khi viết.
7. Bảng thiết kế (case, CFG/DFG, kịch bản) lưu trong `tests/Design/`.
8. Minh chứng chỉ lấy từ artifact CI: TRX, coverage HTML, Stryker HTML, NBomber HTML.

## Tiêu chí đạt

| Loại | Đạt khi |
|---|---|
| Unit | 100% test không gắn `Finding` pass; line ≥ 80%, branch ≥ 70% trên project đích; mỗi hàm white-box phủ đủ V(G) path và all-uses; đủ 5 kỹ thuật BVA, EP, DT, CFT, DFT |
| Integration | 100% pass trên container sạch, mỗi test DB riêng; OpenAPI khớp response thật |
| System | mỗi story trong 95 story có ≥ 1 test hoặc lý do không tự động hóa được; story đỏ gắn đúng F-id |
| Performance | đạt `SloThresholds`; Smoke lỗi ≤ 1% |
| Mutation | mutation score ≥ 60% trên project đích |

---

## Unit

### U1 · Bảng case black-box
**P0 · 02/12 · Phụ thuộc: không**

- Đọc `docs/user-stories.md` ("Permission tables", "Capacity and limits", ACC, USR, TR, NR) và mã nguồn các đối tượng dưới đây.
- **BVA**: `IrcLines` 512 byte và cắt UTF-8 theo byte; `PasswordRules` ≥ 8; `RoomSlots` 1–16; referee ≤ 8; `SessionRules` 10 s / 300 s / 8 h; `PathValidation`.
- **EP**: `Md5Hash`/`Sha256Hash` parse; tên user/channel; `GameMods` theo mode; `OsuVersionExtensions`.
- **Bảng quyết định**: `UserAuthority.Covers` (quyền actor × quyền target, theo USR-*); `Room.Managers` (kiểu phòng × vai trò); `Grade` theo mode (osu! wiki).
- Mỗi case một ID `BB-xx`, ghi nguồn của expected value.
- **Xong khi**: bảng nằm trong `tests/Design/`, đủ ba kỹ thuật.

### U2 · Unit Shared và Protocol IRC
**P0 · 03/12 · Phụ thuộc: U1, I1**

- `tests/Shared`: `Md5Hash`, `Sha256Hash`, `PathValidation`, `StringExtensions`, `ConcurrentSet` theo case BB.
- `tests/Protocol/Irc`: `IrcLines` (CRLF, 512 byte, cắt UTF-8), `IrcText`, `IrcCapabilities`, `IrcIsupport`, `CtcpAction`, SASL `PLAIN`.
- `[Theory]` + `[InlineData]` cho bảng biên và phân hoạch.
- **Xong khi**: mọi case BB của hai vùng có test, chạy local.

### U3 · Protocol osu! từ bancho.py
**P0 · 04/12 · Phụ thuộc: I1**

- Chuyển `bancho.py/tests/unit/packets_test.py` (56 test, cặp byte) sang `tests/Protocol/Game.Stable` cho `PacketWriter`/`PacketReader`.
- Chuyển `tests/unit/api/domains/cho_test.py`: `LoginRequest` (dòng trống cuối), `OsuVersionExtensions`, `ClientFingerprintExtensions` (adapters, wine).
- `RoomPacket` round-trip, `RoomLink`. Bỏ qua `OsuWebWriter.DirectLine` (W20 đang sửa).
- **Xong khi**: mỗi test có trait `Source`; chạy xanh hoặc đỏ có finding.

### U4 · White-box IRC và PROXY
**P0 · 05/12 · Phụ thuộc: U2**

- Vẽ **CFG** (mermaid) cho `IrcWire` parse và `ProxyProtocol`; tính V(G); liệt kê path độc lập.
- Vẽ **DFG** cho `ProxyProtocol`; bảng def-use cho từng biến.
- Viết test phủ mọi path (CFT) và mọi cặp def-use (DFT). Chạy coverage, bổ sung nhánh còn thiếu.
- **Xong khi**: bảng path và def-use trong `tests/Design/`, mỗi dòng trỏ tới test phủ nó.

### U5 · White-box Login và Score
**P0 · 06/12 · Phụ thuộc: U3**

- CFG + V(G) cho `LoginRequest` parse và `ScoreSubmission`/`ScoreSubmissionCipher`; DFG + def-use cho `ScoreSubmission`.
- Viết test CFT và DFT. Chuyển phần parse của `bancho.py/tests/unit/objects/score_test.py` và `tests/unit/api/domains/osu_test.py`.
- **Xong khi**: như U4.

### U6 · Domain
**P0 · 06/12 · Phụ thuộc: U1**

- `tests/Domain`, dựa trên bảng của U1.
- Users/Sessions: bảng quyết định `UserAuthority.Covers` (Owner, Moderator, Developer, Tournament, Supporter, Player); `Player` không bao giờ bị gỡ; không quyền nào kéo theo quyền khác; `PasswordRules`; `SessionRules` (BVA với `FakeTimeProvider`). Tham khảo `bancho.py/tests/unit/services/bancho_authentication_test.py`.
- Room: `RoomKind`, `Room.Managers`, slot 1–16, khóa slot, round lock, tối đa 8 referee, phòng giải đấu luôn có password. Tham khảo `bancho.py/tests/unit/objects/match_test.py`; luật theo NR/TR của Basil.
- Game/Scores: `GameMods` theo mode (chuyển `bancho.py/tests/unit/constants/mods_test.py`); `Grade` và accuracy 4 mode (cặp input/output viết tay).
- Phần W20 còn đang sửa (mod) mà đỏ thì gắn finding, không chờ.
- **Xong khi**: mọi dòng bảng quyết định có test; luật NR-*, TR-* có test Domain hoặc ghi lý do để ở system test.

---

## Integration

### I1 · Khung project test
**P0 · 02/12 · Phụ thuộc: không**

- Tạo project: `tests/Shared`, `tests/Protocol/Irc`, `tests/Protocol/Game.Stable`, `tests/Domain`, `tests/Infrastructure`, `tests/Hosts/Rest`, `tests/Basil` (system), `tests/Support`.
- Thêm vào `Directory.Packages.props`: NSubstitute, FluentAssertions (v8 cần license thương mại; bài học dùng được hoặc ghim 7.x), coverlet.collector, Microsoft.AspNetCore.Mvc.Testing, WireMock.Net, Microsoft.Extensions.TimeProvider.Testing. xUnit v3 và Testcontainers.PostgreSql đã có.
- Thêm các project vào `Basil.slnx` (thư mục `/Tests/`).
- **Xong khi**: `dotnet build Basil.slnx -c Release` xanh, mỗi project có một test mẫu chạy được.

### I2 · PostgreSQL và migration
**P0 · 03/12 · Phụ thuộc: I1**

- `tests/Support`: `PostgresFixture` (Testcontainers; dùng `BASIL_TEST_POSTGRES` nếu có), mỗi test một database; thư mục `Data/` tạm.
- `tests/Infrastructure`: migration mọi module chạy được trên DB rỗng đúng thứ tự (Users, Sessions, Beatmaps, Content, Shared, Scores, Multiplayer, Chat).
- Khởi động bị từ chối khi DB có migration chương trình không biết (F-119).
- **Xong khi**: chạy xanh local.

### I3 · CI chạy test
**P0 · 03/12 · Phụ thuộc: I1**

- Tạo `.github/workflows/tests.yml` (file mới, không sửa `ci.yml`).
- Test chạy trên Microsoft.Testing.Platform (`global.json`), nên mỗi project một bước `dotnet test --project <thư mục> -c Release --report-xunit-trx --coverlet --coverlet-output-format cobertura --results-directory TestResults/<tên>`.
- ReportGenerator gộp coverage thành HTML; `upload-artifact` cho TRX và coverage.
- `workflow_dispatch` với lựa chọn chạy Stryker và NBomber.
- **Xong khi**: có một run trên GitHub kèm artifact tải về được.

### I4 · REST API
**P0 · 04/12 · Phụ thuộc: I2**

- `tests/Hosts/Rest` dùng `WebApplicationFactory` với PostgreSQL của I2.
- Envelope khi thành công và khi lỗi (`docs/for-client/api/response-envelope.md`).
- Shape của 401, 403, 404, 422; refusal `Denied` thành 403; không token bị từ chối.
- So tài liệu OpenAPI với response thật của các route chính.
- **Xong khi**: mỗi mã lỗi có ít nhất một test, OpenAPI khớp runtime.

### I5 · Repository và dịch vụ ngoài
**P1 · 05/12 · Phụ thuộc: I2**

- Repository users, sessions, scores: ghi rồi đọc lại, đọc ngay sau ghi, tên không phân biệt hoa thường (`citext`). Tham khảo `bancho.py/tests/integration/repositories/*` (bỏ phần xếp theo pp).
- WireMock.Net giả GitHub Releases (`Basil.Infrastructure.Servers/Adapters/GitHubReleases.cs`): bản mới, bản trùng, 500, timeout, JSON hỏng → `UpdateState` đúng, server vẫn chạy.
- **Xong khi**: chạy xanh trong CI.

---

## Mutation

### M1 · Mutation testing (Stryker.NET)
**P0 · 07/12 · Phụ thuộc: U2, U3, U4, U5, U6**

- Cài Stryker.NET (`dotnet tool`), `stryker-config.json` cho Protocol.Irc, Protocol.Game.Stable, Shared, Domain; ngưỡng high 80, low 60, break 50.
- Chạy baseline, lưu report. Thêm test diệt mutant còn sống, chạy lại; ghi bảng điểm trước và sau.
- **Xong khi**: report baseline và report cuối, score ≥ 60% trên mọi project đích.

---

## Performance

### PF1 · Performance NBomber
**P1 · 07/12 · Phụ thuộc: S2**

- Chạy Smoke và Load có sẵn (`Basil.Tests.LoadTests`, xem `plans/spec/load-testing.md`) trên docker compose, bản `develop` mới nhất.
- Lưu report HTML và số liệu diagnostics làm artifact.
- **Xong khi**: report đạt `SloThresholds`.

---

## System

### S1 · Kịch bản từ user story
**P0 · 02/12 · Phụ thuộc: không**

- Với 95 story trong `docs/user-stories.md`, viết Given/When/Then, chia theo loại người dùng: người chơi, moderator/admin, referee giải đấu, spectator/tourney client, tool API.
- Đánh dấu mỗi story: chạy được ngay, chờ W20/W21/W22, hoặc không tự động hóa được (kèm lý do).
- Viết script đọc TRX (trait `Story`, `Finding`) sinh ma trận story → test → kết quả → F-id.
- **Xong khi**: file kịch bản trong `tests/Design/`, script chạy được trên một TRX mẫu.

### S2 · Host và client giả lập
**P0 · 04/12 · Phụ thuộc: I1, I2**

- Sửa `Basil.Tests.Shared.Clients`, `Basil.Tests.Shared.Workload` theo `MatchId`/`WireId` (W18 bỏ `room.Id`).
- `tests/Support`: chạy server thật trong tiến trình test, composition thật, cổng HTTP và IRC ngẫu nhiên, `FakeTimeProvider`, PostgreSQL của I2, gửi PROXY header như nginx.
- **Xong khi**: một test mẫu đăng nhập bằng client osu! giả lập và nhận được packet login.

### S3 · Đăng nhập và session
**P0 · 05/12 · Phụ thuộc: S1, S2**

- Đăng nhập qua osu!, IRC, API; sai mật khẩu không mở session; logout gỡ session (chuyển kịch bản `bancho.py/tests/integration/domains/cho_test.py`); session bị thay sau 10 s, hết hạn sau 300 s và 8 h (ACC).
- **Xong khi**: mọi story ACC có test.

### S4 · Quyền và chat
**P0 · 06/12 · Phụ thuộc: S3**

- Moderator/Admin đổi quyền theo quy tắc "under"; silence thì đọc được, không gửi được (USR, CHAT-4); chat kênh và tin nhắn riêng (CHAT).
- **Xong khi**: mọi story USR, CHAT có test.

### S5 · Phòng thường và score
**P0 · 06/12 · Phụ thuộc: S3**

- Hai client osu! giả lập: tạo phòng, vào phòng, ready, start, gửi score, nhận kết quả; host rời thì chuyển host; phòng rỗng thì đóng (NR).
- Nộp score từ form đến leaderboard (chuyển kịch bản `bancho.py/tests/integration/domains/osu_test.py`, SCORE).
- **Xong khi**: mọi story NR, SCORE có test.

### S6 · Story chờ W-phase
**P1 · 07/12 · Phụ thuộc: S3**

- **Referee**: `!mp make` qua IRC, `POST /v1/rooms`, password luôn có, tối đa 8 referee, ai được quản lý phòng (TR, Room commands, Command chains, BOT, TC). Tham khảo `bancho.py/tests/unit/commands_test.py`.
- **Beatmap/spectate/API**: osu!direct (MAP), block không chặn spectate (SPEC), stream API (API), CONTENT, SYS.
- Story mà W-phase chưa merge: vẫn viết test theo story, đỏ thì gắn finding hoặc ghi "chờ phát triển".
- Chạy script ma trận của S1 trên TRX cuối.
- **Xong khi**: ma trận phủ đủ 95 story.

---

## Tham khảo bancho.py (`/mnt/shared/Development/bancho.py/tests`)

| bancho.py | osuBasil |
|---|---|
| `@pytest.mark.parametrize` | `[Theory]` + `[InlineData]` / `[MemberData]` |
| `respx_mock` (conftest.py) | WireMock.Net |
| `factories.py` | builder dữ liệu trong `tests/Support` |
| `asgi_lifespan` + httpx | `WebApplicationFactory` / host trong tiến trình |

| File | Số test | Đích bên Basil | Cách dùng | Việc |
|---|---|---|---|---|
| `unit/packets_test.py` | 56 | `PacketWriter`/`PacketReader` | chuyển nguyên cặp byte | U3 |
| `unit/api/domains/cho_test.py` | 9 | `LoginRequest`, `OsuVersionExtensions`, `ClientFingerprintExtensions` | chuyển nguyên | U3 |
| `unit/api/domains/osu_test.py` | ~11 | `ScoreSubmission`, `SubmissionReply`, `LeaderboardReply`, `BeatmapInfoRequest` | chuyển phần chuỗi wire, bỏ phần pp | U5 |
| `unit/objects/score_test.py` | 3 | `ScoreSubmission`, `Grade`/accuracy | chuyển nguyên | U5, U6 |
| `unit/constants/mods_test.py` | 3 | `GameMods` | chuyển nguyên | U6 |
| `unit/objects/match_test.py` | 3 | Domain `Room` | tham khảo, NR/TR thắng | U6 |
| `unit/services/bancho_authentication_test.py` | 9 | `Credentials`, đăng nhập | tham khảo | U6 |
| `unit/services/score_submission_test.py` | 53 | `Submission`, Scores | tham khảo phần checksum, beatmap hash, trùng; bỏ pp, first place, achievement | U6, S5 |
| `unit/services/relationships_test.py` | 11 | `RelationshipRegistry` | tham khảo | S4 |
| `unit/objects/player_test.py` | 2 | logout | tham khảo | S3 |
| `unit/commands_test.py` | 6 | BasilBot `!mp` | tham khảo | S6 |
| `unit/services/direct_search_test.py` | 1 | osu!direct | tham khảo | S6 |
| `integration/domains/cho_test.py` | 2 | login → dispatch → logout | chuyển kịch bản | S3 |
| `integration/domains/osu_test.py` | 1 | score form → leaderboard | chuyển kịch bản | S5 |
| `integration/repositories/*` | — | repository Basil | tham khảo, bỏ xếp theo pp | I5 |
| clans, `api/v1`, `api/v2`, tourney_pools, mail, captcha, favourites, comments, account_settings | — | ngoài phạm vi | không dùng | — |

pp chỉ để hiển thị trong Basil: không chuyển test nào xếp hạng theo pp. Số test đếm bằng grep; đọc test gốc trước khi chuyển.
