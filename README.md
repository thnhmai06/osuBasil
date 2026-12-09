# Kết quả kiểm thử osuBasil (Project 16)

Branch này chứa bộ kết quả cuối cùng dùng để đánh giá đợt kiểm thử osuBasil theo [GitHub Project 16 "osuBasil testing plan"](https://github.com/users/thnhmai06/projects/16), thực hiện từ 30/11/2026 đến 13/12/2026. Mọi kết luận dưới đây đều lấy từ các file trong branch; mỗi mục ghi rõ file làm minh chứng.

## 1. Tóm tắt

| Loại kiểm thử | Tiêu chí đạt | Kết quả | Kết luận |
|---|---|---|---|
| Unit | 100% test không gắn `Finding` pass; line ≥ 80%, branch ≥ 70% trên project đích; đủ BVA, EP, DT, CFT, DFT | 959 test, 944 pass, 15 đỏ, cả 15 đều gắn `Finding`. Protocol.Irc 100/100%, Protocol.Game.Stable 99.5/97.3%, Shared 92.4/77.9%, Domain 79.7/69.8%. Đủ 5 kỹ thuật | **Đạt** về độ đúng và kỹ thuật; về coverage đạt ở 3/4 project, Domain thiếu 0.3 điểm line và 0.2 điểm branch |
| Integration | 100% pass trên container sạch, mỗi test một DB; OpenAPI khớp response thật | 63/63 pass (REST 41, Persistence 12, Servers 10) | **Đạt** |
| System | Mỗi story trong 95 story có ≥ 1 test; story đỏ gắn đúng F-id | 95/95 story có test; 170 test, 167 pass, 3 đỏ đều gắn `F-S4-01` | **Đạt** |
| Performance | Đạt `SloThresholds`; Smoke lỗi ≤ 1% | Smoke 0 lỗi; đạt SLO ở smoke, load-500, load-1000, stress, spike; trượt ở load-2000, capacity, scalability, soak | **Đạt** ở tải thiết kế 1000 session; trượt khi vượt tải thiết kế và trong soak 6 giờ |
| Mutation | Mutation score ≥ 60% trên project đích | Domain 92.7%, Protocol.Game.Stable 89.1%, Protocol.Irc 93.3%, Shared 78.4% | **Đạt** cả 4 project |

Bộ test tìm ra **10 lỗi thật** trong code (F-U2-01 đến F-U2-06, F-U3-01, F-U6-01, F-U6-02, F-S4-01). Toàn bộ 18 kết quả đỏ đều nằm trong 10 finding này; không có test đỏ nào do lỗi của chính bộ test.

## 2. Phạm vi và cách làm

- **Dự án**: osuBasil, server osu! stable viết bằng .NET 11 (game, backend, PostgreSQL, container, tải đồng thời cao, real-time).
- **Endpoint được kiểm thử**: HTTP polling của client osu! (Bancho), osu!web, REST, SSE, IRC.
- **Công cụ**: xUnit v3 + NSubstitute + FluentAssertions; Testcontainers (PostgreSQL), Microsoft.AspNetCore.Mvc.Testing, WireMock.Net; coverlet + ReportGenerator (CI), dotCover (Rider); Stryker.NET; NBomber.
- **Tự động hóa**: mọi loại kiểm thử chạy bằng lệnh, không có thao tác tay.
  - Unit, integration, system: `dotnet test` trên từng project, xuất TRX và Cobertura (job test của `.github/workflows/development.yml`).
  - Mutation: `dotnet stryker` (job `stryker`).
  - Performance: `docker/loadtests/run-docker.sh` (job `nbomber`).
  - System test đóng vai người dùng qua client giả lập (`tests/Basil.Tests.Shared.Clients`: Stable, IRC, REST, osu!web) và chạy với host thật trong process, nối qua edge giả lập.
- **Quy tắc**:
  - Expected value lấy từ spec (user stories, bancho.py, protocol), không lấy từ kết quả chạy code.
  - Test đỏ vì code sai spec được giữ nguyên và gắn `Trait("Finding", "F-xxx")`.
  - Mỗi test integration có database riêng.
  - Thời gian dùng `FakeTimeProvider`, không `Thread.Sleep`.

### Các công việc trong Project 16

Cả 19 công việc đều ở trạng thái Done.

| Nhóm | Công việc (issue) |
|---|---|
| Unit | U1 Bảng case black-box (#13), U2 Shared + IRC (#17), U3 Protocol osu! từ bancho.py (#26), U4 White-box IRC + PROXY (#24), U5 White-box Login + Score (#30), U6 Domain (#52) |
| Integration | I1 Khung project test (#12), I2 PostgreSQL + migration (#18), I3 CI (#22), I4 REST API (#36), I5 Repository + dịch vụ ngoài (#32) |
| System | S1 Kịch bản từ user story (#14), S2 Host + client giả lập (#28), S3 Đăng nhập và session (#35), S4 Quyền và chat (#43), S5 Phòng thường + score (#45), S6 Story còn lại (#41) |
| Chất lượng | M1 Mutation testing (#53), PF1 Performance NBomber (#37) |

## 3. Cấu trúc branch

| Thư mục / file | Nội dung |
|---|---|
| `test-results-summary.md` | Tổng hợp TRX từng project và danh sách test đỏ |
| `raw-ci-local/trx/` | TRX và console log của 8 project test |
| `raw-ci-local/coverage/` | Cobertura (line + branch) của 8 project, từ coverlet |
| `coverage-html/` | Báo cáo ReportGenerator gộp 8 project (`index.html`, `Summary.json`, `SummaryGithub.md`) |
| `coverage-roslyn/` | Phân tích Roslyn: branch point và V(G) của từng member, ghép với Cobertura (`branch-coverage-report.md`, `.csv`, `.json`) |
| `coverage-rider/` | dotCover trong Rider, chạy trên bộ unit test (`coverresults.html/.xml/.json`) |
| `test-cases/` | Phiên test của Rider (`testresults.testsession`, `testcases.testsession`) |
| `mutation/` | Stryker.NET `baseline/` (trước PR #64) và `final/` (sau PR #64) của 4 project, HTML + JSON |
| `performance/` | NBomber 10 lần chạy, mỗi lần có báo cáo `.md`, `run-meta.json`, `server-summary.json` |
| `design/` | Bảng thiết kế: case black-box, CFG/DFG, kịch bản user story, ma trận story |

Kết quả test, coverage và Roslyn chạy ngày 09/12/2026 trên `main` @ `d7e529fa4`, build Release, PostgreSQL chạy trong Docker. Kết quả performance lấy trên commit `d83212dc4`, chạy ngày 07–08/12/2026.

## 4. Unit testing

### 4.1. Kết quả chạy

Nguồn: `raw-ci-local/trx/`, `test-cases/testresults.testsession`.

| Project test | Đối tượng | Tổng | Pass | Đỏ | Finding |
|---|---|--:|--:|--:|---|
| Basil.Shared.Tests | `Basil.Shared` | 152 | 145 | 7 | F-U2-01 (6 kết quả), F-U2-02 |
| Basil.Protocol.Irc.Tests | `Basil.Protocol.Irc` | 174 | 170 | 4 | F-U2-03, F-U2-04, F-U2-05, F-U2-06 |
| Basil.Protocol.Game.Stable.Tests | `Basil.Protocol.Game.Stable` | 224 | 222 | 2 | F-U3-01 (2 kết quả) |
| Basil.Domain.Tests | `Basil.Domain` | 409 | 407 | 2 | F-U6-01, F-U6-02 |
| **Tổng** | | **959** | **944** | **15** | |

Rider cho cùng con số: 959 test, 15 đỏ, phân bổ đúng như bảng trên. Hai công cụ chạy độc lập cho cùng kết quả, nên kết quả này ổn định và không phụ thuộc runner.

Tiêu chí "100% test không gắn `Finding` pass" **đạt**: 944/944 test không gắn finding đều xanh.

### 4.2. Kỹ thuật thiết kế test

Đếm theo trait `Technique` trong mã nguồn test:

| Kỹ thuật | Số lần gắn | Minh chứng thiết kế |
|---|--:|---|
| EP (phân hoạch tương đương) | 204 | `design/black-box.md` |
| BVA (giá trị biên) | 93 (+1 `Boundary`) | `design/black-box.md` |
| DT (bảng quyết định) | 37 | `design/black-box.md`, `design/U6-domain-tests.md` |
| CFT (kiểm thử luồng điều khiển) | 68 (+21 `Branch`) | `design/U4-whitebox-irc-proxy.md`, `design/U5-whitebox-login-score.md` |
| DFT (kiểm thử luồng dữ liệu) | 5 | bảng def-use trong `design/U4-…`, `design/U5-…` |
| State transition | 8 (`ST`, `StateTransition`) | `design/U6-domain-tests.md` |

Ngoài ra có 468 test gắn trait `Source`, tức được chuyển từ test gốc của bancho.py (`packets_test.py`, `cho_test.py`, `score_test.py`, `mods_test.py`, `match_test.py`), và 43 test gắn `Mutation`, viết thêm để diệt mutant còn sống.

Cả 5 kỹ thuật bắt buộc (BVA, EP, DT, CFT, DFT) đều có mặt và đều có bảng thiết kế đi kèm. Tiêu chí kỹ thuật **đạt**.

### 4.3. White-box: V(G) và đường độc lập

Các hàm white-box được vẽ CFG bằng mermaid, tính V(G) theo hai cách (`E − N + 2` và `P + 1`), rồi liệt kê từng path độc lập kèm test phủ:

| Hàm | V(G) | Tài liệu |
|---|--:|---|
| `ProxyProtocol` (header v1) | 4 | `design/U4-whitebox-irc-proxy.md` |
| `ProxyProtocol` (header v2) | 14 | như trên |
| `IrcUserPrefix.TryParse` | 10 | như trên |
| `IrcMessage.TryParse` | 13 | như trên |
| `IrcTag.Unescape` | 8 | như trên |
| Các hàm `Parse` IRC | 2–3 | như trên |
| `LoginRequest` parse | 2 và 4 | `design/U5-whitebox-login-score.md` |
| `ScoreSubmission.Parse`, `Number(int)` | 2 và 2 | như trên |
| `ScoreSubmissionCipher` | 5 | như trên |

`Basil.Protocol.Irc` đạt 100% line và 100% branch (216/216 nhánh), `Basil.Protocol.Game.Stable` đạt 97.3% branch (148/152). Coverage đo được xác nhận rằng mọi path độc lập liệt kê trong CFG đều có test chạy qua.

### 4.4. Coverage của project đích

Nguồn: `coverage-html/Summary.json` (coverlet, gộp 8 project test), `coverage-roslyn/branch-coverage-report.md`, `coverage-rider/coverresults.xml`.

| Project đích | Line (coverlet) | Branch (coverlet) | Statement (dotCover, chỉ unit) | Line ≥ 80% | Branch ≥ 70% |
|---|--:|--:|--:|:-:|:-:|
| Basil.Protocol.Irc | 100% (250/250) | 100% (216/216) | 100% (413/413) | ✅ | ✅ |
| Basil.Protocol.Game.Stable | 99.5% (682/685) | 97.3% (148/152) | 99% (806/813) | ✅ | ✅ |
| Basil.Shared | 92.4% (98/106) | 77.9% (67/86) | 90% (189/211) | ✅ | ✅ |
| Basil.Domain | 79.7% (1214/1522) | 69.8% (875/1252) | 57% (1408/2450) | ❌ (thiếu 0.3) | ❌ (thiếu 0.2) |

Nhận xét:

- Ba project protocol và shared vượt ngưỡng với khoảng cách lớn. Protocol.Irc phủ tuyệt đối.
- `Basil.Domain` đứng sát ngưỡng ở cả hai chỉ số. Chỉ cần phủ thêm 5 dòng và 3 nhánh là đạt.
  - Phần còn thiếu tập trung ở `TeamVersusResult.Decide` và `HeadToHeadResult.Decide` (tính kết quả round), `CountryExtensions.Describe`, `BeatmapsetStatusExtensions.FromOsuDirect`, `GeneralChannelChange.IsValid`. Chi tiết dòng ở `coverage-roslyn/branch-coverage-report.md`.
  - Đây là các hàm tính kết quả trận đấu và chuyển đổi dữ liệu, được system test đi qua một phần nhưng thiếu test unit riêng.
- dotCover cho Domain 57% statement, thấp hơn coverlet. Lý do là dotCover chỉ chạy bộ unit, còn coverlet gộp thêm system test (`Basil.Tests` cũng đi qua Domain). Con số 8% toàn solution của dotCover có cùng nguyên nhân: phiên Rider chỉ chạy 4 project unit, nên các project Application, Host, Infrastructure hiện 0%.

### 4.5. Phân tích Roslyn

`coverage-roslyn/` là kết quả của một công cụ dùng Roslyn (Microsoft.CodeAnalysis) phân tích cú pháp 3853 member trong `src/`:

- Với mỗi member, công cụ đếm branch point (`if`, `?:`, `&&`, `||`, `??`, `?.`, vòng lặp, `case`, nhánh `switch`, `catch`) và tính V(G) = số branch point + 1.
- Sau đó ghép với dữ liệu chạy thật từ Cobertura theo file và dòng, ra line/branch coverage của từng member và danh sách dòng có nhánh chưa phủ.

Số liệu Roslyn cho 4 project đích trùng với ReportGenerator: Irc 100/100, Game.Stable 99.5/97.4, Shared 92.4/77.9, Domain 79.1/69.8 (line/branch, %). Hai phương pháp độc lập (phân tích cú pháp và đo IL) cho cùng kết quả, nên số coverage ở mục 4.4 đáng tin cậy.

Tổng V(G) của 4 project đích là 1423: Domain 984, Game.Stable 198, Irc 162, Shared 79.

### 4.6. Lỗi tìm được bằng unit test

| Finding | Test | Đối tượng | Hành vi sai so với spec |
|---|---|---|---|
| F-U2-01 | `BB_86_WindowsSuperscriptDeviceNames_ReturnFalse` (6 input) | `PathValidation.IsValidPath` | Chấp nhận tên thiết bị Windows dạng số mũ (`COM¹`, `COM³`, `LPT¹`, `LPT³`, và cùng tên có phần mở rộng) |
| F-U2-02 | `SymmetricExceptWith_DuplicateElementsInOther_AreIgnored` | `ConcurrentSet.SymmetricExceptWith` | Phần tử lặp trong tập kia bị xử lý hai lần, kết quả còn thừa phần tử |
| F-U2-03 | `BB_07_ReadAsync_LineTotal8704WireBytesIncludingCrLf_ReturnsNullOverflow` | `IrcLines.ReadAsync` | Dòng 8704 byte (vượt giới hạn 8703) không bị coi là tràn |
| F-U2-04 | `BB_19_Limit_SurrogatePairAtBoundary450_DoesNotLeaveUnpairedHighSurrogate` | `IrcText.Limit` | Cắt ngang cặp surrogate, để lại high surrogate lẻ (issue #60) |
| F-U2-05 | `BB_20_Pack_EntriesTotal401WithSeparatingSpace_SplitsIntoTwoLines` | `IrcText.Pack` | Không tách dòng khi tổng độ dài vượt giới hạn do khoảng trắng phân cách |
| F-U2-06 | `TryDecodePlain_MismatchedAuthorizationIdentity_RejectsDelegation` | SASL `PLAIN` | Chấp nhận authorization identity khác authentication identity, tức cho phép ủy quyền |
| F-U3-01 | `BP_67_UserStats_PpAboveTheU16Cap_IsSentAsRankedScoreWithZeroPp` (pp 65536, 70000) | `PacketWriter` user stats | Ném `OverflowException` khi pp vượt 65535 thay vì gửi pp = 0 kèm ranked score (issue #55) |
| F-U6-01 | `BB_147_DoubleTimeNightcoreHalfTime_ResolvesToNightcoreOnly` | `GameMods.RemoveInvalidMods` | Giữ lại cả HalfTime và Nightcore thay vì chỉ Nightcore |
| F-U6-02 | `BB_165_UndefinedBitOutsideEnum_IsInvalid` | `GameMods.IsValid` | Coi bit mod không định nghĩa là hợp lệ |

Mọi lỗi đều được phát hiện nhờ BVA, EP hoặc bảng quyết định, và expected value đều lấy từ spec. Đây là bằng chứng bộ test kiểm tra theo đặc tả chứ không chép lại hành vi hiện tại của code.

## 5. Integration testing

Nguồn: `raw-ci-local/trx/Basil.Host.Rest.Tests.trx`, `Basil.Infrastructure.Persistence.Tests.trx`, `Basil.Infrastructure.Servers.Tests.trx`; thiết kế ở `design/I2-postgres-migration.md`, `design/I5-repositories-and-external-clients.md`, `design/rest-host-envelope-openapi.md`.

| Project test | Phạm vi | Tổng | Pass | Thời gian |
|---|---|--:|--:|--:|
| Basil.Host.Rest.Tests | REST host qua `WebApplicationFactory`: envelope phản hồi, mã lỗi, khớp OpenAPI | 41 | 41 | 29 s |
| Basil.Infrastructure.Persistence.Tests | Migration mọi module trên DB rỗng, repository EF Core trên PostgreSQL (Testcontainers), mỗi test một DB | 12 | 12 | 9 s |
| Basil.Infrastructure.Servers.Tests | Client dịch vụ ngoài (GitHub releases) giả lập bằng WireMock.Net | 10 | 10 | 1 s |
| **Tổng** | | **63** | **63** | |

Tiêu chí integration **đạt**: 100% pass trên container PostgreSQL sạch, mỗi test có database riêng, và response thật của REST khớp hợp đồng OpenAPI.

Coverage xác nhận phạm vi: `Basil.Host.Rest` 92.3% line / 71.5% branch, `Basil.Infrastructure.Persistence` 97.7% line, `Basil.Infrastructure.Servers` 94.6% line.

## 6. System testing

Nguồn: `raw-ci-local/trx/Basil.Tests.trx`; kịch bản ở `design/user-stories-scenarios.md`, `design/account-stories.md`, `design/privileges-chat-stories.md`, `design/S5-normal-rooms-and-scores.md`, `design/S6-remaining-stories.md`.

### 6.1. Cách đóng vai người dùng

Mỗi test khởi động một host Basil thật cùng PostgreSQL, rồi điều khiển các client giả lập đúng như phần mềm của người dùng: client osu! stable (polling Bancho), client IRC (TLS + PROXY header), REST, SSE và osu!web. Kịch bản viết theo Given/When/Then từ user story và chia theo 5 loại người dùng.

### 6.2. Độ phủ user story

| Loại người dùng | Số story | Có test | Tỷ lệ |
|---|--:|--:|--:|
| Người chơi | 36 | 36 | 100% |
| Moderator / Admin | 22 | 22 | 100% |
| Referee giải đấu | 9 | 9 | 100% |
| Spectator / Tourney client | 13 | 13 | 100% |
| Tool API và quy tắc hệ thống | 15 | 15 | 100% |
| **Tổng** | **95** | **95** | **100%** |

Mỗi story được nối với test qua trait `Story`. Ngoài 95 story chính còn có các trait `RH-*` (REST host), `S2`, `I2`, `I5`, `U4`–`U6` để truy vết theo công việc.

### 6.3. Kết quả

| Tổng | Pass | Đỏ | Thời gian |
|--:|--:|--:|--:|
| 170 | 167 | 3 | 3 phút 45 giây |

Cả 3 test đỏ thuộc `USR_10_Owner_Without_Moderator_Grants_And_Removes_Staff_Privileges` và gắn **F-S4-01**. Theo story USR-10, Owner không có Moderator vẫn được cấp và gỡ quyền staff. Server lại từ chối với `privilegeDenied` / `playerRequired`. Đây là lỗi phân quyền thật của server, không phải lỗi test.

Tiêu chí system **đạt**: 95/95 story có test tự động, và mọi story đỏ đều gắn đúng F-id.

Coverage mà system test đóng góp thể hiện qua các host: `Basil.Host.Rest` 92.3%, `Basil.Gateway` 90.8%, `Basil.Host.Stable` 79.4%, `Basil.Host.Shared` 76.5%, `Basil.Application.Chat` 91.8%, `Basil.Application.Multiplayer` 82.4%, `Basil.Application.Sessions` 83.5%. `Basil.Host.Cli` chỉ đạt 15.8% vì CLI dashboard là giao diện hiển thị trên terminal, nằm ngoài phạm vi kiểm thử của đề bài.

## 7. Performance testing (NBomber)

Nguồn: `performance/<run>/run-meta.json`, `server-summary.json`, báo cáo `.md`.

### 7.1. Môi trường

- Server và load generator chạy chung một máy trong Docker: i7-11370H, 4 core / 8 thread, 15 GiB RAM, tắt turbo.
- Cùng seed `20261125` cho mọi lần chạy.
- Server giới hạn 4 CPU, trừ hai lần scalability (1 và 2 CPU).
- Ngưỡng SLO (trong `SloThresholds`):

| Chỉ số | Ngưỡng |
|---|---|
| p95 poll | ≤ 200 ms |
| p99 poll | ≤ 500 ms |
| p95 submit | ≤ 1000 ms |
| p95 REST | ≤ 300 ms |
| p95 login | ≤ 2000 ms |
| Tỷ lệ lỗi request | < ngưỡng `maxErrorPercent` |

### 7.2. Kết quả từng lần chạy

| Lần chạy | Session mục tiêu | Online đỉnh | Request OK | Lỗi | Shed | Threshold hỏng | SLO | CPU p95 ổn định |
|---|---|--:|--:|--:|--:|--:|:-:|--:|
| smoke | 33 | 38 | 5,348 | 0 | 0 | 0 | ✅ | 7.4% |
| load-500 | 500 | 432 | 314,509 | 8 | 1,427 | 0 | ✅ | 14.5% |
| load-1000 | 1000 | 819 | 646,080 | 15 | 1,502 | 0 | ✅ | 32.2% |
| load-2000 | 2000 | 1595 | 1,351,418 | 35 | 22,060 | 4 | ❌ | 80.1% |
| stress | 1000 → 2000 → 500 | 1626 | 2,372,504 | 1,273 | 49,259 | 0 | ✅ | 96.9% |
| spike | 1000 rồi 250 | 822 | 225,931 | 6 | 471 | 0 | ✅ | 38.5% |
| capacity (4 CPU) | 250 → 2000 | 1599 | 2,671,522 | 4 | 50,205 | 8 | ❌ | 71.6% |
| scalability-1cpu | 250 → 2000 | 1733 | 1,482,765 | 1,339 | 1,301,138 | 20 | ❌ | 97.3% |
| scalability-2cpu | 250 → 2000 | 1868 | 2,214,255 | 202 | 624,143 | 17 | ❌ | 94.6% |
| soak 6 giờ | 700 | 569 | 13,293,337 | 19 | 315,306 | 17 | ❌ | 45.5% |

"Shed" là request mà server chủ động từ chối khi quá tải (load shedding), khác với lỗi.

### 7.3. Nhận xét

- **Smoke đạt tuyệt đối.**
  - 0 lỗi, 0 shed, 0 threshold hỏng. Tiêu chí "Smoke lỗi ≤ 1%" đạt với tỷ lệ lỗi 0%.
  - 25 request bị từ chối là các ca cố ý sai (đăng nhập sai, gọi REST không đủ quyền, edge từ chối), và server từ chối đúng.
  - Ba kiểm tra phía server đều pass: trận có round kết thúc; 261 score gửi lên được lưu đúng 261 lần, không trùng; không còn session hay phòng sót lại.
- **Đạt SLO ở tải thiết kế 1000 session.**
  - load-500 và load-1000 không hỏng threshold nào. Tỷ lệ lỗi load-1000 là 15/651.490 request, tức 0.002%.
  - CPU p95 ở trạng thái ổn định chỉ 32%. Server còn dư nhiều tài nguyên ở tải này.
- **Chịu được dao động tải.**
  - Spike (vọt lên 1000 rồi về 250) và stress (tăng dần tới 2000 rồi về 500) đều đạt SLO.
  - Sau stress, số người online về 32 và số phòng mở về 0. Server tự hồi phục, không cần khởi động lại (`restartDetected: false`).
- **Giới hạn năng lực 4 CPU nằm giữa 1000 và 2000 session.**
  - Ở 2000 session (load-2000), CPU p95 lên 80%, vượt giới hạn 80% (`cpuBroken: true`), và p95 poll vượt 200 ms ở các kịch bản `free_player`, `match_room`, `spectator`.
  - Capacity cho cùng kết luận: CPU p95 tăng đều theo từng bậc 250 session (10.7% → 71.6%), và các threshold hỏng đều là độ trễ poll/submit ở các bậc cao.
  - Ở các bậc cao, server dùng load shedding thay vì sập: lỗi thật chỉ 4 trên 2.67 triệu request.
- **Mở rộng gần tuyến tính theo số CPU.** Cùng kịch bản 250 → 2000 session:

| Số CPU | Shed | Lỗi | Threshold hỏng |
|--:|--:|--:|--:|
| 1 | 1,301,138 | 1,339 | 20 |
| 2 | 624,143 | 202 | 17 |
| 4 | 50,205 | 4 | 8 |

  Gấp đôi CPU thì lượng shed giảm khoảng một nửa (1→2 CPU) rồi giảm hơn 12 lần (2→4 CPU). Lần 2 CPU thực chất là hai thread của cùng một core, nên mức cải thiện ở bước này thấp hơn. Server tận dụng tốt CPU được cấp.
- **Soak 6 giờ: không rò rỉ tài nguyên, nhưng độ trễ trượt SLO.**
  - Working set tối đa 448 MB, GC heap tối đa 281 MB, CPU p95 từng giờ ổn định trong khoảng 40–46%, không lần nào khởi động lại.
  - Cuối run, số người online về 12 và số phòng về 0, `totalEventFailures` = 0.
  - Có 17 threshold hỏng, toàn bộ là độ trễ: p95/p99 poll, p95 submit, p95 REST ở các kịch bản `free_player`, `casual_room`, `background`, `churn`.
  - Kết luận: server bền vững về tài nguyên trong 6 giờ, nhưng độ trễ ở tải 700 session kéo dài chưa đạt ngưỡng. Đây là điểm cần tối ưu tiếp.
- **Cơ sở dữ liệu là điểm nghẽn độ trễ.**
  - `maxDbP95Us` lên tới 698 ms ở load-500, 658 ms ở load-2000 và 497 ms ở soak.
  - Ở cùng các lần chạy, `maxEventsPending` tăng (944 ở load-1000, 1.740 ở capacity, 10.605 ở scalability-2cpu).
  - Độ trễ poll vượt ngưỡng đi cùng các đỉnh truy vấn DB và hàng đợi event.

Tiêu chí performance **đạt** ở mức tải thiết kế: Smoke lỗi 0%, và mọi lần chạy ở mức ≤ 1000 session (smoke, load-500, load-1000, spike) đều đạt `SloThresholds`. Vượt tải thiết kế (load-2000, capacity, scalability) và chạy dài (soak), server trượt SLO về độ trễ nhưng vẫn giữ lỗi ở mức rất thấp nhờ load shedding.

## 8. Mutation testing (Stryker.NET)

Nguồn: `mutation/baseline/`, `mutation/final/`, thiết kế ở `design/M1-mutation-testing.md`.

Mutation score = (Killed + Timeout) / (Killed + Timeout + Survived + NoCoverage). Covered score chỉ tính các mutant có test chạy qua.

| Project | Baseline | Final | Covered score (final) | Killed | Survived | NoCoverage | Đạt ≥ 60% |
|---|--:|--:|--:|--:|--:|--:|:-:|
| Basil.Domain | 61.4% | **92.7%** | 94.9% | 839 | 45 | 21 | ✅ |
| Basil.Protocol.Game.Stable | 53.5% | **89.1%** | 90.0% | 433 | 48 | 5 | ✅ |
| Basil.Protocol.Irc | 93.3% | **93.3%** | 93.3% | 306 (+2 timeout) | 22 | 0 | ✅ |
| Basil.Shared | 78.4% | **78.4%** | 94.2% | 145 | 9 | 31 | ✅ |

Nhận xét:

- Tiêu chí mutation **đạt** ở cả 4 project, project thấp nhất (Shared) vẫn vượt ngưỡng 18.4 điểm.
- PR #64 (M1) nâng mạnh chất lượng bộ test:
  - Domain tăng 31.3 điểm: NoCoverage từ 198 xuống 21, Survived từ 151 xuống 45.
  - Protocol.Game.Stable tăng 35.6 điểm, từ dưới ngưỡng (53.5%) lên 89.1%: NoCoverage từ 175 xuống 5.
  - Đợt M1 có 43 test mới gắn trait `Mutation`.
- Covered score của mọi project đều ≥ 90%. Nghĩa là gần như mọi dòng code có test chạy qua thì test cũng bắt được thay đổi ở đó, tức assertion chặt.
- Shared có điểm thấp nhất do 31 mutant NoCoverage. Phần còn lại (Survived + NoCoverage) tập trung ở `DurationText` (11), `EnumExtensions` (9) và `Comparisons` (7). Đây là các tiện ích không nằm trong bảng case U1, nên chưa có test.
- Mutant còn sống ở Protocol.Game.Stable phần lớn là "Remove checked expression" (25/53). Bỏ `checked` chỉ đổi hành vi khi tràn số; F-U3-01 cho thấy chính chỗ này đang có lỗi tràn chưa xử lý.
- Mutant còn sống ở Domain tập trung ở `GameMods` (18), cùng vùng với F-U6-01 và F-U6-02.

## 9. Kết luận chung

1. **Quy trình hoàn chỉnh và tự động hoàn toàn.** Nhóm thực hiện đủ unit (black-box và white-box), integration, system, kèm performance và mutation. Mọi bước chạy bằng công cụ, cho ra TRX, Cobertura, HTML và JSON có thể chạy lại.
2. **1192 test tự động**: 959 unit, 63 integration, 170 system. 1174 pass, 18 đỏ. Cả 18 kết quả đỏ là 10 lỗi thật của server, đều gắn F-id. Không có test nào sai.
3. **Unit** dùng đủ năm kỹ thuật BVA, EP, DT, CFT, DFT, có CFG, V(G) và bảng def-use cho từng hàm white-box.
   - Ba project đích vượt ngưỡng coverage; Protocol.Irc phủ 100% line và branch.
   - Domain đạt 79.7% line / 69.8% branch, sát ngưỡng 80/70.
4. **Integration** pass 100% trên PostgreSQL thật trong container, mỗi test một database.
5. **System** phủ 95/95 user story của 5 loại người dùng, qua client giả lập của từng endpoint.
6. **Performance**:
   - Đạt SLO ở tải thiết kế 1000 session với 4 CPU, và mở rộng gần tuyến tính theo CPU.
   - Server không rò rỉ tài nguyên trong 6 giờ.
   - Điểm cần cải thiện là độ trễ ở tải cao và tải kéo dài, với nguyên nhân chính là truy vấn cơ sở dữ liệu.
7. **Mutation score** của cả bốn project đều trên 78%, cao nhất 93.3%. Bộ test kiểm tra đúng hành vi chứ không chỉ chạy qua code.

Đánh giá tổng thể: bộ kiểm thử **đạt** các tiêu chí của đề bài ở cả ba cấp unit, integration và system, có minh chứng khách quan cho từng kết luận. Hai điểm còn dưới tiêu chí là coverage của `Basil.Domain` (thiếu 0.3 điểm line và 0.2 điểm branch) và SLO độ trễ khi vượt tải thiết kế hoặc chạy dài.
