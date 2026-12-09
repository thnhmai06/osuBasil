# Kết quả kiểm thử osuBasil (Project 16)

Branch này chứa bộ kết quả cuối cùng dùng để đánh giá đợt kiểm thử osuBasil theo [GitHub Project 16 "osuBasil testing plan"](https://github.com/users/thnhmai06/projects/16), thực hiện từ 30/11/2026 đến 13/12/2026. Mỗi bảng số liệu dưới đây ghi rõ file làm minh chứng, và nhận xét nằm ngay sau bảng đã sinh ra nó.

## 1. Phạm vi và cách làm

- **Dự án**: osuBasil, server osu! stable viết bằng .NET 11 (game, backend, PostgreSQL, container, tải đồng thời cao, real-time).
- **Endpoint được kiểm thử**: HTTP polling của client osu! (Bancho), osu!web, REST, SSE, IRC.
- **Công cụ**: xUnit v3 + NSubstitute + FluentAssertions; Testcontainers (PostgreSQL), Microsoft.AspNetCore.Mvc.Testing, WireMock.Net; coverlet + ReportGenerator (CI), dotCover (Rider); Stryker.NET; NBomber.
- **Tự động hóa**: mọi loại kiểm thử chạy bằng lệnh, không có thao tác tay.
  - Unit, integration, system: `dotnet test` trên từng project, xuất TRX và Cobertura (job test của `.github/workflows/development.yml`).
  - Mutation: `dotnet stryker` (job `stryker`).
  - Performance: `docker/loadtests/run-docker.sh` (job `nbomber`).
  - System test đóng vai người dùng qua client giả lập (`tests/Basil.Tests.Shared.Clients`: Stable, IRC, REST, osu!web), chạy với host thật trong process và nối qua edge giả lập.
- **Quy tắc**:
  - Expected value lấy từ spec (user stories, bancho.py, protocol), không lấy từ kết quả chạy code.
  - Test đỏ vì code sai spec được giữ nguyên và gắn `Trait("Finding", "F-xxx")`.
  - Mỗi test integration có database riêng.
  - Thời gian dùng `FakeTimeProvider`, không `Thread.Sleep`.

### Các công việc trong Project 16

| Nhóm | Công việc (issue) |
|---|---|
| Unit | U1 Bảng case black-box (#13), U2 Shared + IRC (#17), U3 Protocol osu! từ bancho.py (#26), U4 White-box IRC + PROXY (#24), U5 White-box Login + Score (#30), U6 Domain (#52) |
| Integration | I1 Khung project test (#12), I2 PostgreSQL + migration (#18), I3 CI (#22), I4 REST API (#36), I5 Repository + dịch vụ ngoài (#32) |
| System | S1 Kịch bản từ user story (#14), S2 Host + client giả lập (#28), S3 Đăng nhập và session (#35), S4 Quyền và chat (#43), S5 Phòng thường + score (#45), S6 Story còn lại (#41) |
| Chất lượng | M1 Mutation testing (#53), PF1 Performance NBomber (#37) |

Nhận xét: cả 19 công việc đều ở trạng thái Done, nên mọi hạng mục của kế hoạch đều có sản phẩm và kết quả nằm trong branch này.

### Tiêu chí đạt (theo kế hoạch)

| Loại | Đạt khi |
|---|---|
| Unit | 100% test không gắn `Finding` pass; line ≥ 80%, branch ≥ 70% trên project đích; mỗi hàm white-box phủ đủ V(G) path và all-uses; đủ 5 kỹ thuật BVA, EP, DT, CFT, DFT |
| Integration | 100% pass trên container sạch, mỗi test DB riêng; OpenAPI khớp response thật |
| System | Mỗi story trong 95 story có ≥ 1 test; story đỏ gắn đúng F-id |
| Performance | Đạt `SloThresholds`; Smoke lỗi ≤ 1% |
| Mutation | Mutation score ≥ 60% trên project đích |

## 2. Cấu trúc branch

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

## 3. Unit testing

### 3.1. Kết quả chạy

Nguồn: `raw-ci-local/trx/`, `test-cases/testresults.testsession`.

| Project test | Đối tượng | Tổng | Pass | Đỏ | Finding |
|---|---|--:|--:|--:|---|
| Basil.Shared.Tests | `Basil.Shared` | 152 | 145 | 7 | F-U2-01 (6 kết quả), F-U2-02 |
| Basil.Protocol.Irc.Tests | `Basil.Protocol.Irc` | 174 | 170 | 4 | F-U2-03, F-U2-04, F-U2-05, F-U2-06 |
| Basil.Protocol.Game.Stable.Tests | `Basil.Protocol.Game.Stable` | 224 | 222 | 2 | F-U3-01 (2 kết quả) |
| Basil.Domain.Tests | `Basil.Domain` | 409 | 407 | 2 | F-U6-01, F-U6-02 |
| **Tổng** | | **959** | **944** | **15** | |

Nhận xét:

- Cả 15 kết quả đỏ đều gắn `Finding`, và 944/944 test không gắn finding đều xanh. Tiêu chí "100% test không gắn `Finding` pass" **đạt**.
- Rider (`test-cases/testresults.testsession`) cho đúng con số này: 959 test, 15 đỏ, phân bổ giống hệt theo project. Hai runner độc lập cho cùng kết quả, nên kết quả ổn định và không phụ thuộc runner.
- Bốn project unit chạy xong trong dưới 1 giây mỗi project (TRX `Times`). Bộ unit đủ nhanh để chạy ở mọi lần commit.

### 3.2. Kỹ thuật thiết kế test

Đếm theo trait `Technique` trong mã nguồn test:

| Kỹ thuật | Số lần gắn | Minh chứng thiết kế |
|---|--:|---|
| EP (phân hoạch tương đương) | 204 | `design/black-box.md` |
| BVA (giá trị biên) | 93 (+1 `Boundary`) | `design/black-box.md` |
| DT (bảng quyết định) | 37 | `design/black-box.md`, `design/U6-domain-tests.md` |
| CFT (kiểm thử luồng điều khiển) | 68 (+21 `Branch`) | `design/U4-whitebox-irc-proxy.md`, `design/U5-whitebox-login-score.md` |
| DFT (kiểm thử luồng dữ liệu) | 5 | bảng def-use trong `design/U4-…`, `design/U5-…` |
| State transition | 8 (`ST`, `StateTransition`) | `design/U6-domain-tests.md` |
| Diệt mutant | 43 (`Mutation`) | `design/M1-mutation-testing.md` |

Nhận xét:

- Cả 5 kỹ thuật bắt buộc đều có test và có bảng thiết kế đi kèm. Tiêu chí kỹ thuật **đạt**.
- EP và BVA chiếm phần lớn (297 lần gắn) vì phần lớn đối tượng unit là hàm parse và kiểm tra giới hạn (tên, độ dài dòng IRC, slot phòng, mod), đúng loại đối tượng mà hai kỹ thuật này phù hợp nhất.
- DFT ít (5) vì chỉ áp dụng cho các hàm white-box có biến được gán và dùng ở nhiều nhánh (`ProxyProtocol`, `ScoreSubmission`). Mỗi cặp def-use trong bảng của U4 và U5 đều có test phủ, nên tiêu chí all-uses đạt dù số test nhỏ.
- 468 test gắn trait `Source`, tức được chuyển từ test gốc của bancho.py (`packets_test.py`, `cho_test.py`, `score_test.py`, `mods_test.py`, `match_test.py`). Expected value của phần protocol vì vậy lấy từ implementation tham chiếu, không từ code đang kiểm thử.

### 3.3. White-box: V(G) và đường độc lập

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

Nhận xét:

- Hai cách tính V(G) cho cùng kết quả ở mọi hàm, nên CFG được vẽ đúng số nút quyết định.
- `Basil.Protocol.Irc` đạt 100% branch (216/216) và `Basil.Protocol.Game.Stable` đạt 97.3% (148/152). Như vậy mọi path độc lập liệt kê cho IRC đều được test chạy qua. Tiêu chí "phủ đủ V(G) path" **đạt**.
- Tài liệu U4 ghi rõ các cạnh không khả thi (ví dụ `IrcUserPrefix.TryParse`: nút `6c1` lặp lại điều kiện của `4c1`). Nhóm đã loại các path không thể xảy ra thay vì ép test giả cho chúng.

### 3.4. Coverage của project đích

Nguồn: `coverage-html/Summary.json` (coverlet, gộp 8 project test), `coverage-rider/coverresults.xml`.

| Project đích | Line (coverlet) | Branch (coverlet) | Statement (dotCover, chỉ unit) | Line ≥ 80% | Branch ≥ 70% |
|---|--:|--:|--:|:-:|:-:|
| Basil.Protocol.Irc | 100% (250/250) | 100% (216/216) | 100% (413/413) | ✅ | ✅ |
| Basil.Protocol.Game.Stable | 99.5% (682/685) | 97.3% (148/152) | 99% (806/813) | ✅ | ✅ |
| Basil.Shared | 92.4% (98/106) | 77.9% (67/86) | 90% (189/211) | ✅ | ✅ |
| Basil.Domain | 79.7% (1214/1522) | 69.8% (875/1252) | 57% (1408/2450) | ❌ | ❌ |

Nhận xét theo từng project:

- **Protocol.Irc** phủ tuyệt đối ở cả ba thước đo. Đây là kết quả trực tiếp của U2 (black-box) cộng U4 (white-box) trên cùng một project.
- **Protocol.Game.Stable** chỉ thiếu 3 dòng và 4 nhánh, nằm ở ba hàm: `OsuVersionExtensions.TryParse` (2 nhánh), `PacketWriter.WriteMatchPayload` (1 nhánh) và `OsuWebWriter.Submission` (1 nhánh). Kế hoạch U3 bỏ qua `OsuWebWriter` vì phần này đang được sửa ở W20.
- **Shared** vượt ngưỡng line 12.4 điểm và branch 7.9 điểm. Trong 19 nhánh chưa phủ, 12 nhánh thuộc `DurationText.TryParse` (6/18 nhánh) và 4 thuộc `Comparisons.NearlyEqual` (0/4). Cả hai là tiện ích không nằm trong bảng case U1.
- **Domain** thiếu 0.3 điểm line (5 dòng) và 0.2 điểm branch (3 nhánh). Tiêu chí coverage của Domain **chưa đạt**, nhưng chỉ cách ngưỡng một lượng rất nhỏ. Phần thiếu tập trung ở:
  - `TeamVersusResult.Decide` và `HeadToHeadResult.Decide` (tính kết quả round);
  - `CountryExtensions.Describe`, `BeatmapsetStatusExtensions.FromOsuDirect`, `GeneralChannelChange.IsValid`.
  Đây là các hàm tính kết quả trận và chuyển đổi dữ liệu, được system test đi qua một phần nhưng chưa có test unit riêng.
- **dotCover và coverlet lệch nhau ở Domain** (57% so với 79.7%) vì dotCover chỉ chạy 4 project unit, còn coverlet gộp thêm system test (`Basil.Tests` cũng đi qua Domain). Riêng bộ unit phủ Domain 57% statement; phần còn lại do system test phủ. Con số 8% toàn solution của dotCover có cùng nguyên nhân: phiên Rider chỉ chạy unit, nên Application, Host và Infrastructure hiện 0%.

Tiêu chí coverage unit **đạt ở 3/4 project đích**.

### 3.5. Phân tích Roslyn

`coverage-roslyn/` là kết quả của một công cụ dùng Roslyn (Microsoft.CodeAnalysis), phân tích cú pháp 3853 member trong `src/`:

- Với mỗi member, công cụ đếm branch point (`if`, `?:`, `&&`, `||`, `??`, `?.`, vòng lặp, `case`, nhánh `switch`, `catch`) và tính V(G) = số branch point + 1.
- Sau đó ghép với dữ liệu chạy thật từ Cobertura theo file và dòng, ra line/branch coverage của từng member và danh sách dòng có nhánh chưa phủ.

| Project đích | Member | Σ V(G) | Branch point (Roslyn) | Line | Branch |
|---|--:|--:|--:|--:|--:|
| Basil.Domain | 372 | 984 | 612 | 79.1% | 69.8% |
| Basil.Protocol.Game.Stable | 117 | 198 | 81 | 99.5% | 97.4% |
| Basil.Protocol.Irc | 51 | 162 | 111 | 100% | 100% |
| Basil.Shared | 38 | 79 | 41 | 92.4% | 77.9% |

Nhận xét:

- Số liệu Roslyn trùng với ReportGenerator ở cả 4 project (chênh lệch tối đa 0.6 điểm line ở Domain, do Roslyn chỉ tính dòng nằm trong thân member). Hai phương pháp độc lập (phân tích cú pháp và đo IL) cho cùng kết quả, nên số coverage ở mục 3.4 đáng tin cậy.
- Domain chiếm 69% tổng V(G) của các project đích (984/1423). Đây là project nhiều logic rẽ nhánh nhất, nên cũng là nơi khó phủ nhất. Coverage thấp nhất rơi vào đúng project này là hợp lý.
- Báo cáo Roslyn chỉ ra hàm cụ thể cần thêm test, theo thứ tự số nhánh thiếu. Đó là cơ sở cho danh sách hàm ở mục 3.4.

### 3.6. Lỗi tìm được bằng unit test

| Finding | Test | Đối tượng | Hành vi sai so với spec | Nhận xét |
|---|---|---|---|---|
| F-U2-01 | `BB_86_WindowsSuperscriptDeviceNames_ReturnFalse` (6 input) | `PathValidation.IsValidPath` | Chấp nhận tên thiết bị Windows dạng số mũ (`COM¹`, `COM³`, `LPT¹`, `LPT³`, kể cả có phần mở rộng) | Tìm được nhờ EP: lớp "tên thiết bị dạng số mũ" là lớp riêng mà code bỏ sót. Lỗi bảo mật đường dẫn trên Windows |
| F-U2-02 | `SymmetricExceptWith_DuplicateElementsInOther_AreIgnored` | `ConcurrentSet.SymmetricExceptWith` | Phần tử lặp trong tập kia bị xử lý hai lần, kết quả thừa phần tử | Code lệch với hợp đồng `ISet<T>` của .NET |
| F-U2-03 | `BB_07_ReadAsync_LineTotal8704WireBytesIncludingCrLf_ReturnsNullOverflow` | `IrcLines.ReadAsync` | Dòng 8704 byte (vượt giới hạn 8703) không bị coi là tràn | Lỗi off-by-one, tìm được nhờ BVA đúng tại giá trị biên + 1 |
| F-U2-04 | `BB_19_Limit_SurrogatePairAtBoundary450_DoesNotLeaveUnpairedHighSurrogate` | `IrcText.Limit` | Cắt ngang cặp surrogate, để lại high surrogate lẻ (issue #60) | BVA đặt cặp surrogate đúng tại biên cắt; tin nhắn có emoji sẽ bị hỏng |
| F-U2-05 | `BB_20_Pack_EntriesTotal401WithSeparatingSpace_SplitsIntoTwoLines` | `IrcText.Pack` | Không tách dòng khi tổng độ dài vượt giới hạn do khoảng trắng phân cách | BVA tại biên tổng độ dài; code quên tính khoảng trắng phân cách |
| F-U2-06 | `TryDecodePlain_MismatchedAuthorizationIdentity_RejectsDelegation` | SASL `PLAIN` | Chấp nhận authorization identity khác authentication identity | Lỗi bảo mật: cho phép đăng nhập IRC dưới danh nghĩa người khác, trái quy tắc "không ủy quyền" của Basil |
| F-U3-01 | `BP_67_UserStats_PpAboveTheU16Cap_IsSentAsRankedScoreWithZeroPp` (pp 65536, 70000) | `PacketWriter` user stats | Ném `OverflowException` khi pp vượt 65535 thay vì gửi pp = 0 kèm ranked score (issue #55) | Expected value lấy từ bancho.py; người chơi pp cao làm hỏng packet gửi cho mọi client |
| F-U6-01 | `BB_147_DoubleTimeNightcoreHalfTime_ResolvesToNightcoreOnly` | `GameMods.RemoveInvalidMods` | Giữ cả HalfTime và Nightcore thay vì chỉ Nightcore | Tìm được nhờ bảng quyết định tổ hợp mod tốc độ |
| F-U6-02 | `BB_165_UndefinedBitOutsideEnum_IsInvalid` | `GameMods.IsValid` | Coi bit mod không định nghĩa là hợp lệ | EP lớp "bit ngoài enum"; client có thể gửi mod không tồn tại |

Nhận xét chung cho bảng: cả 9 lỗi đều có expected value lấy từ spec, và mỗi lỗi gắn với đúng kỹ thuật đã tìm ra nó. Bộ unit test kiểm tra theo đặc tả chứ không chép lại hành vi hiện tại của code. Hai lỗi (F-U2-01, F-U2-06) là lỗi bảo mật.

## 4. Integration testing

Nguồn: `raw-ci-local/trx/Basil.Host.Rest.Tests.trx`, `Basil.Infrastructure.Persistence.Tests.trx`, `Basil.Infrastructure.Servers.Tests.trx`; thiết kế ở `design/I2-postgres-migration.md`, `design/I5-repositories-and-external-clients.md`, `design/rest-host-envelope-openapi.md`.

| Project test | Phạm vi | Tổng | Pass | Thời gian |
|---|---|--:|--:|--:|
| Basil.Host.Rest.Tests | REST host qua `WebApplicationFactory`: envelope phản hồi, mã lỗi, khớp OpenAPI | 41 | 41 | 29 s |
| Basil.Infrastructure.Persistence.Tests | Migration mọi module trên DB rỗng, repository EF Core trên PostgreSQL (Testcontainers), mỗi test một DB | 12 | 12 | 9 s |
| Basil.Infrastructure.Servers.Tests | Client dịch vụ ngoài (GitHub releases) giả lập bằng WireMock.Net | 10 | 10 | 1 s |
| **Tổng** | | **63** | **63** | |

Nhận xét:

- 63/63 test pass trên container PostgreSQL sạch, mỗi test có database riêng, và response thật của REST khớp hợp đồng OpenAPI. Tiêu chí integration **đạt**.
- Persistence chạy toàn bộ migration trên DB rỗng trong 9 giây. Mọi module khởi tạo được schema từ đầu theo đúng thứ tự.
- Servers chỉ mất 1 giây nhờ WireMock.Net thay cho GitHub thật. Test không phụ thuộc mạng ngoài, nên kết quả lặp lại được.

| Project được phủ | Line | Branch |
|---|--:|--:|
| Basil.Host.Rest | 92.3% | 71.5% |
| Basil.Infrastructure.Persistence | 97.7% | — |
| Basil.Infrastructure.Servers | 94.6% | 43.7% |

Nhận xét: Persistence không có nhánh (toàn bộ là cấu hình EF Core và migration), nên line 97.7% là thước đo đầy đủ. Servers có branch 43.7% (7/16) vì các nhánh còn lại là xử lý lỗi mạng mà bộ test chưa giả lập.

## 5. System testing

Nguồn: `raw-ci-local/trx/Basil.Tests.trx`; kịch bản ở `design/user-stories-scenarios.md`, `design/account-stories.md`, `design/privileges-chat-stories.md`, `design/S5-normal-rooms-and-scores.md`, `design/S6-remaining-stories.md`.

### 5.1. Cách đóng vai người dùng

Mỗi test khởi động một host Basil thật cùng PostgreSQL, rồi điều khiển các client giả lập đúng như phần mềm của người dùng: client osu! stable (polling Bancho), client IRC (TLS + PROXY header), REST, SSE và osu!web. Kịch bản viết theo Given/When/Then từ user story và chia theo 5 loại người dùng.

### 5.2. Độ phủ user story

| Loại người dùng | Số story | Có test | Tỷ lệ |
|---|--:|--:|--:|
| Người chơi | 36 | 36 | 100% |
| Moderator / Admin | 22 | 22 | 100% |
| Referee giải đấu | 9 | 9 | 100% |
| Spectator / Tourney client | 13 | 13 | 100% |
| Tool API và quy tắc hệ thống | 15 | 15 | 100% |
| **Tổng** | **95** | **95** | **100%** |

Nhận xét:

- Mọi story của cả 5 loại người dùng đều có ít nhất một test tự động, truy vết qua trait `Story`. Tiêu chí "mỗi story có ≥ 1 test" **đạt** mà không cần dùng tới ngoại lệ "lý do không tự động hóa được".
- Ngoài 95 story chính còn có các trait `RH-*` (REST host), `S2`, `I2`, `I5`, `U4`–`U6` để truy vết theo công việc.

### 5.3. Kết quả

| Tổng | Pass | Đỏ | Thời gian |
|--:|--:|--:|--:|
| 170 | 167 | 3 | 3 phút 45 giây |

Nhận xét:

- Cả 3 test đỏ là các trường hợp của `USR_10_Owner_Without_Moderator_Grants_And_Removes_Staff_Privileges` và gắn **F-S4-01**. Tiêu chí "story đỏ gắn đúng F-id" **đạt**.
- Theo story USR-10, Owner không có Moderator vẫn được cấp và gỡ quyền staff, nhưng server từ chối với `privilegeDenied` / `playerRequired`. Đây là lỗi phân quyền thật của server: Owner bị chặn ở thao tác mà story cho phép.
- 167 test còn lại xanh trên đủ các client (Stable, IRC, REST, SSE, osu!web). Mọi đường vào của server đều hoạt động đúng story khi dùng như người dùng thật.
- Toàn bộ 170 kịch bản end-to-end chạy trong chưa đến 4 phút, kể cả khởi động PostgreSQL. Bộ system test đủ nhanh để chạy trong CI ở mọi pull request.

| Project được system test phủ | Line | Branch |
|---|--:|--:|
| Basil.Gateway | 90.8% | 87.6% |
| Basil.Host.Rest | 92.3% | 71.5% |
| Basil.Host.Stable | 79.4% | 64.4% |
| Basil.Host.Shared | 76.5% | 70.0% |
| Basil.Host.Irc | 51.8% | 44.8% |
| Basil.Application.Chat | 91.8% | 67.8% |
| Basil.Application.Sessions | 83.5% | 67.2% |
| Basil.Application.Multiplayer | 82.4% | 56.6% |
| Basil.Host.Cli | 15.8% | 7.4% |

Nhận xét:

- Gateway (điểm chặn đăng nhập và phân quyền) phủ 87.6% branch, cao nhất trong các host. Phần kiểm soát truy cập được kiểm thử kỹ nhất.
- Host.Irc chỉ 51.8% line vì nhiều lệnh IRC ít dùng (ví dụ nhánh `IrcCommands.RegisteredAsync`, 15.6% branch) không thuộc story nào.
- Host.Cli thấp (15.8%) vì CLI dashboard là giao diện hiển thị trên terminal, nằm ngoài phạm vi kiểm thử của đề bài ("trừ logic không thể test được như hiển thị").

## 6. Performance testing (NBomber)

Nguồn: `performance/<run>/run-meta.json`, `server-summary.json`, báo cáo `.md`.

### 6.1. Môi trường và ngưỡng

- Server và load generator chạy chung một máy trong Docker: i7-11370H, 4 core / 8 thread, 15 GiB RAM, tắt turbo.
- Cùng seed `20261125` cho mọi lần chạy.
- Server giới hạn 4 CPU, trừ hai lần scalability (1 và 2 CPU).

| Chỉ số (`SloThresholds`) | Ngưỡng |
|---|---|
| p95 poll | ≤ 200 ms |
| p99 poll | ≤ 500 ms |
| p95 submit | ≤ 1000 ms |
| p95 REST | ≤ 300 ms |
| p95 login | ≤ 2000 ms |
| Tỷ lệ lỗi request | < `maxErrorPercent` |
| CPU p95 ở trạng thái ổn định | ≤ 80% |

"Shed" là request mà server chủ động từ chối khi quá tải (load shedding), khác với lỗi.

### 6.2. Smoke

| Session | Request OK | Bị từ chối | Lỗi | Shed | Threshold hỏng | CPU p95 |
|--:|--:|--:|--:|--:|--:|--:|
| 33 | 5,348 | 25 | 0 | 0 | 0 | 7.4% |

| Kiểm tra phía server | Kết quả |
|---|---|
| Trận có round kết thúc | 2/2 trận |
| Mỗi score lưu đúng một lần | 261 score gửi, 261 score lưu, 0 trùng |
| Không còn session hay phòng sót lại | 0 phòng, người online về đúng 3 như trước run |

Nhận xét:

- Smoke có 0 lỗi, nên tiêu chí "Smoke lỗi ≤ 1%" **đạt** với tỷ lệ 0%, và không có threshold nào hỏng.
- 25 request bị từ chối là các ca cố ý sai trong kịch bản (đăng nhập sai, gọi REST không đủ quyền, edge từ chối). Server từ chối đúng.
- Ba kiểm tra phía server xác nhận chức năng đúng dưới tải nhẹ: score không mất, không trùng, và server dọn sạch session, phòng khi người dùng rời đi.

### 6.3. Load (500, 1000, 2000 session)

| Lần chạy | Online đỉnh | Request OK | Lỗi | Tỷ lệ lỗi | Shed | Threshold hỏng | CPU p95 ổn định | Working set tối đa |
|---|--:|--:|--:|--:|--:|--:|--:|--:|
| load-500 | 432 | 314,509 | 8 | 0.003% | 1,427 | 0 | 14.5% | 507 MB |
| load-1000 | 819 | 646,080 | 15 | 0.002% | 1,502 | 0 | 32.2% | 502 MB |
| load-2000 | 1595 | 1,351,418 | 35 | 0.003% | 22,060 | 4 | 80.1% | 825 MB |

Nhận xét:

- Ở 500 và 1000 session, server **đạt toàn bộ SLO**, tỷ lệ lỗi dưới 0.003%. CPU ở 1000 session chỉ 32%, còn dư nhiều tài nguyên. Mức tải thiết kế 1000 session được đáp ứng.
- Tăng gấp đôi từ 500 lên 1000 session thì CPU tăng khoảng 2.2 lần (14.5% → 32.2%), còn bộ nhớ gần như không đổi (~500 MB). Chi phí theo session gần tuyến tính, không có thành phần tăng đột biến.
- Ở 2000 session, CPU p95 vượt ngưỡng 80% (`cpuBroken: true`), và 4 threshold hỏng đều là độ trễ hoặc lỗi:
  - p95 poll > 200 ms ở `free_player`, `match_room`, `spectator`;
  - tỷ lệ lỗi ở `churn`.
- Ở 2000 session, shed tăng gần 15 lần (1,502 → 22,060), còn lỗi chỉ tăng 2.3 lần. Server bảo vệ mình bằng load shedding thay vì để request lỗi: tỷ lệ lỗi vẫn giữ 0.003%.
- Giới hạn năng lực của server với 4 CPU nằm giữa 1000 và 2000 session.

### 6.4. Stress và spike

| Lần chạy | Các bậc | Online đỉnh | Request OK | Lỗi | Shed | Threshold hỏng | Người online cuối run | Khởi động lại |
|---|---|--:|--:|--:|--:|--:|--:|:-:|
| stress | 1000 → 1250 → 1500 → 1750 → 2000 → 500 | 1626 | 2,372,504 | 1,273 | 49,259 | 0 | 32 | Không |
| spike | ramp 1000 → spike 1000 → về 250 | 822 | 225,931 | 6 | 471 | 0 | 3 | Không |

Nhận xét:

- Cả hai đều **đạt SLO** (0 threshold hỏng) dù tải thay đổi đột ngột.
- Stress đẩy CPU tới 100.75% và p95 Stable lên 8.9 giây ở bậc cao nhất, nhưng server không sập. Khi tải giảm về 500, server tự hồi phục: người online về 32, phòng mở về 0, `restartDetected: false`.
- Stress có 1,273 lỗi, nhiều hơn hẳn các run khác. Lỗi xuất hiện ở các bậc vượt tải thiết kế; 57 request bị throttle là lần duy nhất có throttle, cho thấy cơ chế giới hạn tốc độ có hoạt động khi bị ép.
- Spike về lại đúng 3 người online như trước run, nên không có session nào bị kẹt sau đợt tăng đột biến.

### 6.5. Capacity (4 CPU)

| Bậc | Session | CPU p95 |
|--:|--:|--:|
| 1 | 250 | 10.7% |
| 2 | 500 | 14.0% |
| 3 | 750 | 22.5% |
| 4 | 1000 | 34.7% |
| 5 | 1250 | 54.6% |
| 6 | 1500 | 66.2% |
| 7 | 1750 | 66.9% |
| 8 | 2000 | 71.6% |

Tổng: 2,671,522 request OK, 4 lỗi, 50,205 shed, 8 threshold hỏng.

Nhận xét:

- CPU tăng đều theo bậc tới 1500 session, rồi gần như đi ngang từ 1500 đến 2000 (66.2% → 71.6%). Từ đó trở đi, server không xử lý thêm mà chuyển sang shed. Đây là điểm bão hòa ở khoảng 1500 session.
- 8 threshold hỏng đều là độ trễ (p95 poll, p95 submit) ở `casual_room`, `free_player`, `match_room`, cộng tỷ lệ lỗi ở `churn` và `irc_chatter`. Không có threshold nào về CPU, nên ở 4 CPU nút thắt là độ trễ chứ không phải CPU.
- Chỉ 4 lỗi trên 2.67 triệu request. Ngay cả khi vượt năng lực, server gần như không trả lỗi.

### 6.6. Scalability (1, 2, 4 CPU)

Cùng kịch bản 250 → 2000 session:

| Số CPU | Online đỉnh | Request OK | Shed | Lỗi | Threshold hỏng | CPU p95 ổn định | Phòng còn mở cuối run |
|--:|--:|--:|--:|--:|--:|--:|--:|
| 1 | 1733 | 1,482,765 | 1,301,138 | 1,339 | 20 | 97.3% | 317 |
| 2 | 1868 | 2,214,255 | 624,143 | 202 | 17 | 94.6% | 7 |
| 4 (capacity) | 1599 | 2,671,522 | 50,205 | 4 | 8 | 71.6% | 0 |

Nhận xét:

- Thêm CPU thì throughput tăng và shed giảm rõ rệt: request OK tăng 1.5 lần (1→2 CPU) rồi 1.2 lần (2→4 CPU); shed giảm 2.1 lần rồi 12.4 lần.
- Bước 2→4 CPU cải thiện shed mạnh hơn bước 1→2 vì lần 2 CPU là hai thread của cùng một core: hai thread này dùng chung tài nguyên vật lý, nên không mạnh gấp đôi một CPU.
- Với 1 CPU, server bão hòa ngay từ bậc 1000 (CPU p95 95.5%) và để lại 317 phòng chưa dọn cuối run. Với 1 core, việc dọn dẹp không theo kịp tải. Từ 2 CPU trở lên, số phòng sót lại về gần 0.
- Server mở rộng tốt theo số CPU được cấp.

### 6.7. Soak 6 giờ (700 session)

| Giờ | CPU p95 |
|--:|--:|
| 1 | 40.3% |
| 2 | 45.5% |
| 3 | 45.1% |
| 4 | 43.8% |
| 5 | 43.5% |
| 6 | 43.0% |

| Chỉ số | Giá trị |
|---|--:|
| Request OK | 13,293,337 |
| Lỗi | 19 |
| Shed | 315,306 |
| Working set tối đa | 448 MB |
| GC heap tối đa | 281 MB |
| `totalEventFailures` | 0 |
| Người online / phòng mở cuối run | 12 / 0 |
| Khởi động lại | Không |
| Threshold hỏng | 17 |

Nhận xét:

- CPU p95 ổn định trong khoảng 40–46% suốt 6 giờ và giảm nhẹ ở các giờ cuối. Bộ nhớ tối đa 448 MB, thấp hơn cả load-500. Server **không rò rỉ tài nguyên** trong 6 giờ.
- 19 lỗi trên 13.3 triệu request, 0 event lỗi, không khởi động lại. Server bền vững khi chạy liên tục.
- Cả 17 threshold hỏng đều là độ trễ: p95/p99 poll, p95 submit, p95 REST ở `free_player`, `casual_room`, `background`, `churn`. Ở 700 session, mức thấp hơn tải thiết kế, độ trễ vẫn vượt ngưỡng khi kéo dài. Lý do: chạy càng lâu càng gặp nhiều đỉnh độ trễ ngắn, và NBomber tính p95/p99 trên toàn bộ 6 giờ.
- Soak **trượt SLO về độ trễ**, nhưng đạt về độ ổn định và tài nguyên.

### 6.8. Điểm nghẽn độ trễ

| Lần chạy | p95 DB tối đa | Event chờ tối đa | p95 Stable tối đa | p95 IRC tối đa |
|---|--:|--:|--:|--:|
| smoke | 2.8 ms | 1 | 43 ms | 142 ms |
| load-500 | 698 ms | 348 | 1,531 ms | 4,045 ms |
| load-1000 | 273 ms | 944 | 419 ms | 1,374 ms |
| load-2000 | 658 ms | 1,372 | 1,292 ms | 1,724 ms |
| capacity | 212 ms | 1,740 | 303 ms | 895 ms |
| scalability-2cpu | 126 ms | 10,605 | 395 ms | 606 ms |
| soak | 497 ms | 529 | 1,050 ms | 1,407 ms |

Nhận xét:

- p95 truy vấn DB tăng từ 2.8 ms (smoke) lên hàng trăm ms ở mọi lần chạy có tải, cùng lúc với p95 của Stable và IRC. Các lần có đỉnh DB cao nhất (load-500 698 ms, load-2000 658 ms, soak 497 ms) cũng là các lần có đỉnh Stable cao nhất. Độ trễ của endpoint đi theo độ trễ của cơ sở dữ liệu.
- Hàng đợi event tăng theo tải và cao nhất khi CPU thiếu (10,605 ở 2 CPU). Xử lý event bị dồn khi CPU bận, kéo theo độ trễ của các thông báo real-time.
- Đây là điểm nghẽn cần tối ưu đầu tiên để kéo độ trễ về trong SLO ở tải cao và tải kéo dài.

Tiêu chí performance: Smoke lỗi 0% (**đạt**), và mọi lần chạy ở mức ≤ 1000 session đều đạt `SloThresholds` (**đạt** ở tải thiết kế). Load-2000, capacity, scalability và soak trượt SLO về độ trễ.

## 7. Mutation testing (Stryker.NET)

Nguồn: `mutation/baseline/`, `mutation/final/`, thiết kế ở `design/M1-mutation-testing.md`.

Mutation score = (Killed + Timeout) / (Killed + Timeout + Survived + NoCoverage). Covered score chỉ tính các mutant có test chạy qua.

### 7.1. Trước và sau đợt M1

| Project | Baseline | Final | Thay đổi | NoCoverage (baseline → final) | Survived (baseline → final) |
|---|--:|--:|--:|--:|--:|
| Basil.Domain | 61.4% | 92.7% | +31.3 | 198 → 21 | 151 → 45 |
| Basil.Protocol.Game.Stable | 53.5% | 89.1% | +35.6 | 175 → 5 | 51 → 48 |
| Basil.Protocol.Irc | 93.3% | 93.3% | 0 | 0 → 0 | 22 → 22 |
| Basil.Shared | 78.4% | 78.4% | 0 | 31 → 31 | 9 → 9 |

Nhận xét:

- PR #64 (M1) nâng Domain thêm 31.3 điểm và Protocol.Game.Stable thêm 35.6 điểm, đưa Game.Stable từ dưới ngưỡng (53.5%) lên 89.1%.
- Phần tăng của Game.Stable gần như hoàn toàn đến từ NoCoverage (175 → 5), còn Survived chỉ giảm 3. Baseline thấp do thiếu test cho một phần code, chứ không phải do assertion yếu.
- Domain giảm cả hai loại (NoCoverage −177, Survived −106). M1 vừa phủ thêm code vừa thêm assertion bắt được mutant cũ.
- Irc và Shared không đổi vì M1 không thêm test cho hai project này.

### 7.2. Kết quả cuối

| Project | Score | Covered score | Killed | Timeout | Survived | NoCoverage | Đạt ≥ 60% |
|---|--:|--:|--:|--:|--:|--:|:-:|
| Basil.Domain | 92.7% | 94.9% | 839 | 0 | 45 | 21 | ✅ |
| Basil.Protocol.Game.Stable | 89.1% | 90.0% | 433 | 0 | 48 | 5 | ✅ |
| Basil.Protocol.Irc | 93.3% | 93.3% | 306 | 2 | 22 | 0 | ✅ |
| Basil.Shared | 78.4% | 94.2% | 145 | 0 | 9 | 31 | ✅ |

Nhận xét theo từng project:

- **Domain (92.7%)**: mutant chưa bị diệt (Survived + NoCoverage) tập trung ở `GameMods` (18), `RoomSlot` (13), `UserRecord` (10). `GameMods` cũng là chỗ có F-U6-01 và F-U6-02, nên logic mod là vùng yếu nhất của Domain cả về độ đúng lẫn độ chặt của test.
- **Protocol.Game.Stable (89.1%)**: 25/53 mutant chưa bị diệt là "Remove checked expression", tập trung ở `PacketWriter.Payload` (20). Bỏ `checked` chỉ đổi hành vi khi tràn số, và F-U3-01 cho thấy chính chỗ này đang có lỗi tràn chưa xử lý.
- **Protocol.Irc (93.3%)**: cao nhất, không có NoCoverage, khớp với 100% branch coverage. 22 mutant còn sống chủ yếu là "Equality mutation" ở `IrcMessage` (11), tức các so sánh biên mà kết quả không đổi khi đổi `<` thành `<=`.
- **Shared (78.4%)**: điểm thấp nhất do 31 mutant NoCoverage. Covered score lại là 94.2%, nghĩa là phần có test thì test rất chặt; phần thấp là do chưa có test. Mutant chưa bị diệt tập trung ở `DurationText` (11), `EnumExtensions` (9), `Comparisons` (7), đúng các tiện ích chưa có trong bảng case U1.
- Covered score của cả 4 project đều ≥ 90%. Khi một dòng code có test chạy qua, test gần như luôn bắt được thay đổi ở dòng đó.

Tiêu chí mutation **đạt** ở cả 4 project; project thấp nhất (Shared) vẫn vượt ngưỡng 60% đến 18.4 điểm.
