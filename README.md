# Báo cáo kiểm thử osuBasil (Project 16)

Tài liệu này là báo cáo tổng hợp toàn bộ công việc kiểm thử osuBasil của nhóm trong hai tuần, từ 30/11/2026 đến 13/12/2026, theo [GitHub Project 16 "osuBasil testing plan"](https://github.com/users/thnhmai06/projects/16). Nội dung gồm đối tượng kiểm thử, cách nhóm tổ chức công việc, phương pháp và cách xây dựng từng loại kiểm thử, kết quả đo được và nhận xét rút ra từ từng kết quả.

Mọi số liệu trong báo cáo đều lấy từ các file trong branch này. Mỗi bảng ghi rõ file nguồn, và nhận xét đặt ngay sau bảng sinh ra nó.

## 1. Thông tin chung

| Mục | Nội dung |
|---|---|
| Đề bài | Chọn một project, thực hiện toàn bộ quy trình kiểm thử: unit (đủ black-box và white-box), integration, system (đóng vai người dùng theo user story). Mọi bước tự động hóa hoàn toàn, có tiêu chí đạt cho từng loại, có minh chứng cho mọi kết luận |
| Dự án | osuBasil, server osu! stable viết bằng .NET 11 |
| Chủ đề | Game, backend, cơ sở dữ liệu, container, tải đồng thời cao, tính năng real-time |
| Thời gian | 30/11/2026 – 13/12/2026 |
| Quản lý công việc | GitHub Project 16, 19 công việc, mỗi công việc một issue và một pull request |
| Nhánh làm việc | `test/group`, pull request vào `develop` |
| Tài liệu nguồn | Kế hoạch kiểm thử: [`plan/basil-testing-plan.md`](plan/basil-testing-plan.md); bảng công việc: [GitHub Project 16](https://github.com/users/thnhmai06/projects/16); user story: [`docs/user-stories.md`](https://github.com/thnhmai06/osuBasil/blob/acbf9343de92ff7fc442db8508cf7b57b5cd0a77/docs/user-stories.md); hướng dẫn testing của dự án: [`docs/for-developers/testing.md`](https://github.com/thnhmai06/osuBasil/blob/acbf9343de92ff7fc442db8508cf7b57b5cd0a77/docs/for-developers/testing.md); quy tắc dự án: [`AGENTS.md`](https://github.com/thnhmai06/osuBasil/blob/main/AGENTS.md), [`CONTRIBUTING.md`](https://github.com/thnhmai06/osuBasil/blob/main/CONTRIBUTING.md); spec load test: [`plans/spec/load-testing.md`](https://github.com/thnhmai06/osuBasil/blob/main/plans/spec/load-testing.md) |
| Phiên bản đo | Test, coverage, Roslyn: `main` @ `d7e529fa4`, chạy 09/12/2026. Performance: commit `d83212dc4`, chạy 07–08/12/2026. Mutation: báo cáo của PR [#64](https://github.com/thnhmai06/osuBasil/issues/64) |

## 2. Đối tượng kiểm thử

### 2.1. osuBasil

osuBasil là server cho client osu! stable, tập trung vào chơi nhiều người và giải đấu. Server cung cấp tài khoản, phiên đăng nhập, quyền hạn, phòng chơi, chat, điểm số, beatmap và bot BasilBot. Mã nguồn chia thành các tầng:

| Tầng | Project | Vai trò |
|---|---|---|
| Shared | `Basil.Shared` | Tiện ích dùng chung: hash, kiểm tra đường dẫn, tập hợp đồng thời, chuỗi thời lượng |
| Protocol | `Basil.Protocol.Game.Stable`, `Basil.Protocol.Irc` | Đọc và ghi giao thức dây: packet Bancho của osu! stable, dòng IRC, PROXY header |
| Domain | `Basil.Domain` | Toàn bộ luật nghiệp vụ: quyền, phiên, phòng, slot, mod, điểm |
| Application | `Basil.Application.<Module>` (Users, Sessions, Chat, Multiplayer, Scores, Beatmaps, Bot, …) | Hợp đồng và điều phối các module |
| Infrastructure | `Basil.Infrastructure.<Module>`, `Basil.Infrastructure.Persistence` | Lưu trữ PostgreSQL qua EF Core, dịch vụ ngoài, xử lý lệnh bot |
| Gateway | `Basil.Gateway` | Chặn đăng nhập và kiểm soát truy cập trước khi vào host |
| Host | `Basil.Host.Stable`, `Basil.Host.Irc`, `Basil.Host.Rest`, `Basil.Host.Cli`, `Basil.Host.Shared` | Dịch giao thức từng loại client sang lời gọi Application |
| Ứng dụng | `Basil` | Ghép toàn bộ hệ thống và khởi động server |

### 2.2. Các đường vào (endpoint)

| Endpoint | Client sử dụng | Đặc điểm |
|---|---|---|
| HTTP polling (Bancho) | Client osu! stable | Client gửi packet nhị phân và nhận packet trả về qua các lần poll liên tục |
| osu!web | Client osu! stable | Leaderboard, nộp điểm, replay, avatar, osu!direct |
| REST | Tool, bot, overlay | API JSON với envelope phản hồi thống nhất, mô tả bằng OpenAPI |
| SSE | Overlay stream, tool | Luồng sự kiện real-time của phòng và trận |
| IRC | Client IRC, referee | IRC qua TLS, nginx gửi PROXY header kèm địa chỉ client |
| CLI | Quản trị viên trên server | Dashboard terminal (XenoAtom) |

### 2.3. Phạm vi

Phạm vi kiểm thử là toàn bộ dự án, trừ phần chỉ để hiển thị. Cụ thể:
- **Không kiểm thử phần hiển thị của CLI dashboard.** Đây là giao diện vẽ trên terminal, đúng với ngoại lệ "logic không thể test được như hiển thị" của đề bài.
- **Không kiểm thử pp.** Trong Basil, pp chỉ để hiển thị, nên nhóm không chuyển các test xếp hạng theo pp từ bancho.py.

## 3. Tổ chức và quy trình làm việc

### 3.1. Cách nhận và hoàn thành việc

1. **Nhận việc.**
   - Thành viên chọn một item đang ở Ready trên GitHub Project 16, tự gán mình và chuyển sang In progress.
   - Draft item được chuyển thành issue.
   - Mỗi người cầm một việc tại một thời điểm, mỗi việc tối đa 24 giờ theo Start date / Target date.
2. **Nộp sản phẩm.**
   - Mỗi sản phẩm là một pull request vào `develop`, được liên kết vào issue tương ứng.
   - Xong thì chuyển item sang In review để trưởng nhóm review.
3. **Trao đổi.** Tài liệu nội bộ để trao đổi giữa các thành viên được viết trong mục TESTING của nhóm.

### 3.2. Quy tắc chung

| # | Quy tắc | Mục đích |
|---|---|---|
| 1 | Chỉ thêm file dưới [`tests/`](https://github.com/thnhmai06/osuBasil/tree/main/tests), không sửa code server. Thấy lỗi thì báo, không tự sửa | Bộ test đo đúng code đang có |
| 2 | Expected value lấy từ spec: [`docs/user-stories.md`](https://github.com/thnhmai06/osuBasil/blob/acbf9343de92ff7fc442db8508cf7b57b5cd0a77/docs/user-stories.md), bancho.py, osu! wiki, RFC của giao thức. Không chạy code rồi chép kết quả vào test | Test phát hiện được chỗ code lệch spec |
| 3 | Test đỏ vì code sai spec thì giữ nguyên và gắn `[Trait("Finding", "F-xxx")]`. Không sửa test cho xanh | Trưởng nhóm cố ý cấy lỗi vào project để kiểm tra cách làm của nhóm |
| 4 | Tên test chứa mã case hoặc mã story (`BB_12_…`, `TR_5_…`). Gắn trait `Technique`, `Story`, `Source` | Truy vết test về bảng thiết kế, story và nguồn expected |
| 5 | Không `Thread.Sleep`; thời gian dùng `FakeTimeProvider`. Mỗi test có database riêng | Test tất định, không phụ thuộc thứ tự |
| 6 | Trước khi dùng AI phải đưa `AGENTS.md` và tài liệu testing của dự án cho AI. Người nhận việc chịu trách nhiệm kiểm tra lại | Code test theo đúng quy ước của dự án |
| 7 | Bảng thiết kế (case, CFG/DFG, kịch bản) lưu trong [`tests/Design/`](https://github.com/thnhmai06/osuBasil/tree/main/tests/Design) | Có minh chứng thiết kế cho từng test |
| 8 | Chỉ trưởng nhóm sửa `Basil.slnx` và `Directory.Packages.props` | Tránh xung đột phụ thuộc giữa các pull request |

### 3.3. Lịch thực hiện

Kế hoạch chia công việc thành các ngày, thường ba việc chạy song song. Mức ưu tiên: P0 thiếu là trượt yêu cầu, P1 cần cho đủ điểm.

| Ngày | Việc 1 | Việc 2 | Việc 3 | Việc 4 |
|---|---|---|---|---|
| T4 02/12 | U1 Bảng case black-box | I1 Khung project test | S1 Kịch bản từ user story | |
| T5 03/12 | U2 Unit Shared + IRC | I2 PostgreSQL + migration | I3 CI chạy test | |
| T6 04/12 | U3 Protocol osu! từ bancho.py | I4 REST API | S2 Host + client giả lập | |
| T7 05/12 | U4 White-box IRC + PROXY | I5 Repository + WireMock | S3 Đăng nhập và session | |
| CN 06/12 | U5 White-box Login + Score | U6 Domain | S4 Quyền và chat | S5 Phòng thường + score |
| T2 07/12 | M1 Mutation testing | PF1 Performance NBomber | S6 Story còn lại | |

| Nhóm | Công việc | Issue | Pull request | Tài liệu thiết kế |
|---|---|---|---|---|
| Unit | U1 Bảng case black-box | [#13](https://github.com/thnhmai06/osuBasil/issues/13) | [#15](https://github.com/thnhmai06/osuBasil/pull/15) | [`design/black-box.md`](design/black-box.md) |
| Unit | U2 Unit Shared + IRC | [#17](https://github.com/thnhmai06/osuBasil/issues/17) | [#21](https://github.com/thnhmai06/osuBasil/pull/21) | — |
| Unit | U3 Protocol osu! từ bancho.py | [#26](https://github.com/thnhmai06/osuBasil/issues/26) | [#27](https://github.com/thnhmai06/osuBasil/pull/27) | [`design/protocol-bancho.md`](design/protocol-bancho.md) |
| Unit | U4 White-box IRC + PROXY | [#24](https://github.com/thnhmai06/osuBasil/issues/24) | [#25](https://github.com/thnhmai06/osuBasil/pull/25) | [`design/U4-whitebox-irc-proxy.md`](design/U4-whitebox-irc-proxy.md) |
| Unit | U5 White-box Login + Score | [#30](https://github.com/thnhmai06/osuBasil/issues/30) | [#31](https://github.com/thnhmai06/osuBasil/pull/31) | [`design/U5-whitebox-login-score.md`](design/U5-whitebox-login-score.md) |
| Unit | U6 Domain | [#52](https://github.com/thnhmai06/osuBasil/issues/52) | [#50](https://github.com/thnhmai06/osuBasil/pull/50) | [`design/U6-domain-tests.md`](design/U6-domain-tests.md) |
| Integration | I1 Khung project test | [#12](https://github.com/thnhmai06/osuBasil/issues/12) | [#10](https://github.com/thnhmai06/osuBasil/pull/10) | — |
| Integration | I2 PostgreSQL + migration | [#18](https://github.com/thnhmai06/osuBasil/issues/18) | [#20](https://github.com/thnhmai06/osuBasil/pull/20) | [`design/I2-postgres-migration.md`](design/I2-postgres-migration.md) |
| Integration | I3 CI chạy test | [#22](https://github.com/thnhmai06/osuBasil/issues/22) | [#23](https://github.com/thnhmai06/osuBasil/pull/23) | — |
| Integration | I4 REST API | [#36](https://github.com/thnhmai06/osuBasil/issues/36) | [#40](https://github.com/thnhmai06/osuBasil/pull/40) | [`design/rest-host-envelope-openapi.md`](design/rest-host-envelope-openapi.md) |
| Integration | I5 Repository + dịch vụ ngoài | [#32](https://github.com/thnhmai06/osuBasil/issues/32) | [#33](https://github.com/thnhmai06/osuBasil/pull/33) | [`design/I5-repositories-and-external-clients.md`](design/I5-repositories-and-external-clients.md) |
| System | S1 Kịch bản từ user story | [#14](https://github.com/thnhmai06/osuBasil/issues/14) | [#19](https://github.com/thnhmai06/osuBasil/pull/19) | [`design/user-stories-scenarios.md`](design/user-stories-scenarios.md) |
| System | S2 Host + client giả lập | [#28](https://github.com/thnhmai06/osuBasil/issues/28) | [#29](https://github.com/thnhmai06/osuBasil/pull/29) | — |
| System | S3 Đăng nhập và session | [#35](https://github.com/thnhmai06/osuBasil/issues/35) | [#39](https://github.com/thnhmai06/osuBasil/pull/39) | [`design/account-stories.md`](design/account-stories.md) |
| System | S4 Quyền và chat | [#43](https://github.com/thnhmai06/osuBasil/issues/43) | [#46](https://github.com/thnhmai06/osuBasil/pull/46) | [`design/privileges-chat-stories.md`](design/privileges-chat-stories.md) |
| System | S5 Phòng thường + score | [#45](https://github.com/thnhmai06/osuBasil/issues/45) | [#47](https://github.com/thnhmai06/osuBasil/pull/47) | [`design/S5-normal-rooms-and-scores.md`](design/S5-normal-rooms-and-scores.md) |
| System | S6 Story còn lại | [#41](https://github.com/thnhmai06/osuBasil/issues/41) | [#42](https://github.com/thnhmai06/osuBasil/pull/42) | [`design/S6-remaining-stories.md`](design/S6-remaining-stories.md) |
| Chất lượng | M1 Mutation testing (Stryker.NET) | [#53](https://github.com/thnhmai06/osuBasil/issues/53) | [#64](https://github.com/thnhmai06/osuBasil/pull/64) | [`design/M1-mutation-testing.md`](design/M1-mutation-testing.md) |
| Chất lượng | PF1 Performance NBomber | [#37](https://github.com/thnhmai06/osuBasil/issues/37) | [#8](https://github.com/thnhmai06/osuBasil/pull/8) | — |

Pull request PF1 ban đầu ([#38](https://github.com/thnhmai06/osuBasil/pull/38)) được đóng; kết quả NBomber được đưa vào qua [#8](https://github.com/thnhmai06/osuBasil/pull/8). I4 cũng có một pull request đóng trước ([#34](https://github.com/thnhmai06/osuBasil/pull/34)) và bản được merge là [#40](https://github.com/thnhmai06/osuBasil/pull/40).

Nhận xét: cả 19 công việc đều ở trạng thái Done, nên mọi hạng mục của kế hoạch đều có sản phẩm, và kết quả của chúng nằm trong branch này.

### 3.4. Công cụ

| Mục đích | Công cụ |
|---|---|
| Khung test | xUnit v3 trên Microsoft.Testing.Platform |
| Giả lập và khẳng định | NSubstitute, FluentAssertions |
| Đồng hồ tất định | `FakeTimeProvider` (Microsoft.Extensions.TimeProvider.Testing) |
| Cơ sở dữ liệu thật trong test | Testcontainers (PostgreSQL) |
| Host REST trong process | Microsoft.AspNetCore.Mvc.Testing (`WebApplicationFactory`) |
| Giả lập dịch vụ HTTP bên ngoài | WireMock.Net |
| Coverage | coverlet + ReportGenerator (CI), dotCover trong Rider (chạy tay trên máy), công cụ Roslyn của nhóm |
| Mutation | Stryker.NET 5.2 |
| Performance | NBomber, chạy trên Docker Compose |
| CI | GitHub Actions ([`.github/workflows/development.yml`](https://github.com/thnhmai06/osuBasil/blob/main/.github/workflows/development.yml)) |

### 3.5. Tiêu chí đạt

| Loại | Đạt khi |
|---|---|
| Unit | 100% test không gắn `Finding` pass; line ≥ 80%, branch ≥ 70% trên project đích; mỗi hàm white-box phủ đủ V(G) path và all-uses; đủ 5 kỹ thuật BVA, EP, DT, CFT, DFT |
| Integration | 100% pass trên container sạch, mỗi test một database; OpenAPI khớp response thật |
| System | Mỗi story trong 95 story có ≥ 1 test hoặc lý do không tự động hóa được; story đỏ gắn đúng F-id |
| Performance | Đạt `SloThresholds`; Smoke lỗi ≤ 1% |
| Mutation | Mutation score ≥ 60% trên project đích |

## 4. Hạ tầng kiểm thử dùng chung

### 4.1. Các project test

| Project test | Thư mục | Loại kiểm thử | Đối tượng |
|---|---|---|---|
| `Basil.Shared.Tests` | [`tests/Shared`](https://github.com/thnhmai06/osuBasil/tree/main/tests/Shared) | Unit | `Basil.Shared` |
| `Basil.Protocol.Irc.Tests` | [`tests/Protocol/Irc`](https://github.com/thnhmai06/osuBasil/tree/main/tests/Protocol/Irc) | Unit | `Basil.Protocol.Irc` |
| `Basil.Protocol.Game.Stable.Tests` | [`tests/Protocol/Game.Stable`](https://github.com/thnhmai06/osuBasil/blob/main/tests/Protocol/Game.Stable) | Unit | `Basil.Protocol.Game.Stable` |
| `Basil.Domain.Tests` | [`tests/Domain`](https://github.com/thnhmai06/osuBasil/tree/main/tests/Domain) | Unit | `Basil.Domain` |
| `Basil.Infrastructure.Persistence.Tests` | [`tests/Infrastructure/Persistence`](https://github.com/thnhmai06/osuBasil/tree/main/tests/Infrastructure/Persistence) | Integration | Migration, repository trên PostgreSQL |
| `Basil.Infrastructure.Servers.Tests` | [`tests/Infrastructure/Servers`](https://github.com/thnhmai06/osuBasil/tree/main/tests/Infrastructure/Servers) | Integration | Client GitHub Releases qua WireMock.Net |
| `Basil.Host.Rest.Tests` | [`tests/Hosts/Rest`](https://github.com/thnhmai06/osuBasil/tree/main/tests/Hosts/Rest) | Integration | REST host đầy đủ qua `WebApplicationFactory` |
| `Basil.Tests` | [`tests/Basil`](https://github.com/thnhmai06/osuBasil/tree/main/tests/Basil) | System | Toàn bộ server, đóng vai người dùng |
| `Basil.Tests.LoadTests` | [`tests/Basil.Tests.LoadTests`](https://github.com/thnhmai06/osuBasil/blob/main/tests/Basil.Tests.LoadTests) | Performance | Chương trình NBomber, không phải project xUnit |
| `Basil.Tests.Support` | [`tests/Support`](https://github.com/thnhmai06/osuBasil/tree/main/tests/Support) | Thư viện | Fixture PostgreSQL, host trong process, edge giả lập |
| `Basil.Tests.Shared.Clients` | [`tests/Basil.Tests.Shared.Clients`](https://github.com/thnhmai06/osuBasil/blob/main/tests/Basil.Tests.Shared.Clients) | Thư viện | Client giả lập: Stable, IRC, REST, SSE, osu!web |
| `Basil.Tests.Shared.Workload` | [`tests/Basil.Tests.Shared.Workload`](https://github.com/thnhmai06/osuBasil/blob/main/tests/Basil.Tests.Shared.Workload) | Thư viện | Persona tải và dữ liệu thế giới cho NBomber |
| `Basil.Tests.Shared.Environment` | [`tests/Basil.Tests.Shared.Environment`](https://github.com/thnhmai06/osuBasil/blob/main/tests/Basil.Tests.Shared.Environment) | Thư viện | Seed dữ liệu, theo dõi server, kiểm tra sau run |

Mọi project tên `*.Tests` được [`tests/Directory.Build.props`](https://github.com/thnhmai06/osuBasil/blob/main/tests/Directory.Build.props) biến thành project xUnit v3 với sẵn coverlet, NSubstitute, FluentAssertions và `FakeTimeProvider`. Nhờ vậy project mới chỉ cần khai báo tham chiếu tới project đích.

### 4.2. PostgreSQL cho mỗi test (`PostgresFixture`)

- `PostgresFixture` khởi động một container PostgreSQL bằng Testcontainers cho cả collection test. Nếu biến môi trường `BASIL_TEST_POSTGRES` có giá trị, fixture dùng server đó thay vì tạo container.
- Mỗi test gọi `CreateDatabaseAsync` để nhận một database rỗng mới (`CREATE DATABASE` với tên riêng) và một thư mục `Data/` tạm.
- Khi test kết thúc, `TestDatabase` xóa cả database lẫn thư mục.

Cách làm này cho mỗi test một trạng thái sạch mà chỉ tốn một container cho cả bộ test, nên test không phụ thuộc thứ tự chạy và không để lại dữ liệu cho test sau.

### 4.3. Server thật trong process (`BasilHost`)

`BasilHost.StartAsync` dựng nguyên server Basil bên trong tiến trình test:
- composition thật của ứng dụng, không thay service nào bằng mock;
- cổng HTTP và IRC ngẫu nhiên, nên nhiều test chạy song song không đụng nhau;
- database riêng từ `PostgresFixture`;
- `FakeTimeProvider` làm đồng hồ, nên test điều khiển được thời gian (hết hạn session 300 s, 8 h, timeout 60 s) mà không phải chờ thật.

### 4.4. Edge giả lập (`SimulatedEdgeFront`)

Ở môi trường thật, nginx đứng trước Basil: kết thúc TLS, rồi chuyển tiếp HTTP kèm `X-Real-IP` và IRC kèm PROXY protocol v1. `SimulatedEdgeFront` làm đúng việc đó trên cổng loopback ngẫu nhiên. Nhờ vậy client giả lập đi qua cùng đường mà client thật đi: TLS, header địa chỉ, rồi mới tới host. Gateway và các luật dựa trên địa chỉ IP được kiểm thử như trong production.

### 4.5. Client giả lập (`Basil.Tests.Shared.Clients`)

| Client | Mô phỏng | Dùng ở |
|---|---|---|
| `StableClient` | Client osu! stable: đăng nhập, gửi và nhận packet Bancho qua polling | System, performance |
| `OsuWebClient`, `AssetClient` | Các route osu!web: leaderboard, nộp điểm kèm replay, osu!direct, asset | System, performance |
| `IrcClient` | Client IRC qua TLS, đăng ký, kênh, lệnh BasilBot | System, performance |
| `RestClient` | REST: đăng nhập lấy bearer token, gọi API | System, performance |
| `SseStream` | Đọc luồng SSE của phòng và trận | System, performance |

Cùng một bộ client phục vụ cả system test lẫn performance test. Vì vậy hai loại kiểm thử đi qua đúng những đường giao tiếp giống nhau, và kết quả performance phản ánh chính các luồng đã được system test xác nhận là đúng.

## 5. Unit testing

### 5.1. Hướng tiếp cận

Unit test kiểm tra từng lớp và hàm của bốn project không phụ thuộc hạ tầng (Shared, Protocol.Irc, Protocol.Game.Stable, Domain), cô lập khỏi cơ sở dữ liệu và mạng. Nhóm dùng cả hai họ phương pháp:
- **Black-box**: thiết kế case từ đặc tả, không nhìn code. Gồm phân tích giá trị biên (BVA), phân hoạch tương đương (EP), bảng quyết định (DT), và chuyển trạng thái cho các đối tượng có vòng đời.
- **White-box**: thiết kế case từ cấu trúc code. Gồm kiểm thử luồng điều khiển (CFT) dựa trên CFG và V(G), và kiểm thử luồng dữ liệu (DFT) dựa trên DFG và bảng def-use.

Thứ tự thực hiện:
1. Thiết kế black-box trước (U1), làm nền chung.
2. Viết test theo từng vùng (U2, U3, U6).
3. Phân tích white-box cho các hàm parse phức tạp nhất (U4, U5).
4. Bổ sung nhánh còn thiếu theo coverage.

### 5.2. Thiết kế black-box (U1)

Nguồn: [`design/black-box.md`](design/black-box.md).

U1 lập một bảng case duy nhất cho các công việc U2–U6. Mỗi case có ID từ `BB-01` đến `BB-281`, ghi đầu vào, expected value và nguồn của expected value.

| Mục | Kỹ thuật | Đối tượng | ID | Số case |
|---|---|---|---|--:|
| 1.1 | BVA | `IrcLines` 512 B / 8191 B tags, `IrcText` cắt UTF-8 400 B / giới hạn 450 ký tự | BB-01 – BB-20 | 20 |
| 1.2 | BVA | `PasswordRules` ≥ 8, tối đa 128 | BB-21 – BB-28 | 8 |
| 1.3 | BVA | `RoomSlots`: chỉ số slot 1–16, kích thước phòng 2–16 | BB-29 – BB-43 | 15 |
| 1.4 | BVA | `RoomMembers.AddReferee`, tối đa 8 referee | BB-44 – BB-50 | 7 |
| 1.5 | BVA | `SessionRules` tại ngưỡng 10 s / 300 s / 8 h | BB-51 – BB-66 | 16 |
| 1.6 | BVA | `PathValidation`: độ dài, ký tự điều khiển, tên thiết bị, traversal | BB-67 – BB-86 | 20 |
| 2.1 | EP | `Md5Hash` / `Sha256Hash` parse | BB-87 – BB-102 | 16 |
| 2.2 | EP | Tên user, tên channel | BB-103 – BB-133 | 31 |
| 2.3 | EP | `GameMods` theo 4 mode và parse chuỗi mod | BB-134 – BB-171 | 38 |
| 2.4 | EP | `OsuVersionExtensions` (`Parse`, `TryParse`, `ToText`) | BB-172 – BB-191 | 20 |
| 3.1 | DT | `UserAuthority.Covers` và ma trận quyền USR-1..12 | BB-192 – BB-217 | 26 |
| 3.2 | DT | `Room.Managers` theo kiểu phòng, vai trò, quyền tài khoản | BB-218 – BB-239 | 22 |
| 3.3 | DT | `Grade` theo 4 mode | BB-240 – BB-281 | 42 |
| | | **Tổng** | | **281** |

Cách xây dựng:
- **BVA**: với mỗi giới hạn trong spec, lấy giá trị ngay dưới, tại và ngay trên biên. Ví dụ dòng IRC: 512 byte gồm CRLF theo RFC 1459, kiểm tra 511, 512, 513 byte. Mật khẩu kiểm tra 7, 8, 128, 129 ký tự.
- **EP**: chia miền đầu vào thành các lớp hợp lệ và không hợp lệ theo spec, mỗi lớp lấy một đại diện. Ví dụ `Md5Hash`: đúng 32 ký tự hex, sai độ dài, ký tự ngoài hex, chữ hoa.
- **DT**: liệt kê các điều kiện (quyền của người thao tác × quyền của đối tượng, kiểu phòng × vai trò) và hành động mong đợi cho từng tổ hợp. Mỗi cột của bảng là một case.
- **Thứ tự ưu tiên spec**: [`docs/user-stories.md`](https://github.com/thnhmai06/osuBasil/blob/acbf9343de92ff7fc442db8508cf7b57b5cd0a77/docs/user-stories.md) và `AGENTS.md` trước. Phần chưa quy định thì theo osu! stable, bancho.py, osu! wiki, hoặc RFC 1459, RFC 2812, IRCv3, Microsoft Learn.
- **Cột "Đối chiếu"** ghi các chỗ code `develop` có thể lệch spec, để người viết test biết trước khả năng ra finding. Cột này không làm thay đổi expected value.

Ngay khi thiết kế, U1 đã chỉ ra 10 điểm code lệch spec. Ví dụ: `IrcText.Pack` thiếu một dấu cách khi cộng độ dài; `IrcText.Limit` cắt ngang ký tự 4 byte; `PathValidation` bỏ sót `COM¹`–`LPT³`; `Sha256Hash` thiếu `Parse`. Nhiều điểm trong số này sau đó thành finding chính thức ở mục 5.11.

Nhận xét: bảng phủ đủ ba kỹ thuật black-box bắt buộc trên 13 vùng đối tượng, và mọi expected value đều ghi nguồn. Đây là điều kiện để bộ test phát hiện được lỗi thay vì chép lại hành vi của code.

### 5.3. Các vùng unit black-box (U2, U3, U6)

| Công việc | Project | Cách làm |
|---|---|---|
| U2 | [`tests/Shared`](https://github.com/thnhmai06/osuBasil/tree/main/tests/Shared), [`tests/Protocol/Irc`](https://github.com/thnhmai06/osuBasil/tree/main/tests/Protocol/Irc) | Viết test cho `Md5Hash`, `Sha256Hash`, `PathValidation`, `StringExtensions`, `ConcurrentSet`, `IrcLines`, `IrcText`, `IrcCapabilities`, `IrcIsupport`, `CtcpAction`, SASL `PLAIN` theo các case BB. Bảng biên và bảng phân hoạch viết bằng `[Theory]` + `[InlineData]`, mỗi dòng dữ liệu là một case |
| U3 | [`tests/Protocol/Game.Stable`](https://github.com/thnhmai06/osuBasil/blob/main/tests/Protocol/Game.Stable) | Chuyển 56 test cặp byte của `bancho.py/tests/unit/packets_test.py` sang `PacketWriter`/`PacketReader`. Chuyển `cho_test.py` cho `LoginRequest`, `OsuVersionExtensions`, `ClientFingerprintExtensions`. Thêm round-trip `RoomPacket` và `RoomLink`. Mỗi test gắn trait `Source` chỉ file gốc ([`design/protocol-bancho.md`](design/protocol-bancho.md)) |
| U6 | [`tests/Domain`](https://github.com/thnhmai06/osuBasil/tree/main/tests/Domain) | Dựa trên bảng U1: bảng quyết định `UserAuthority.Covers` (ma trận đủ 6 × 6 cờ quyền), quyền độc lập và `Player` không bao giờ bị gỡ, BVA mật khẩu và ngưỡng phiên bằng `FakeTimeProvider`, `RoomKind`, `Room.Managers`, slot 1–16, khóa slot, round lock, tối đa 8 referee, mật khẩu phòng giải đấu, `GameMods` theo 4 mode (chuyển `mods_test.py`), độ chính xác và `Grade` 4 mode bằng cặp input/output viết tay ([`design/U6-domain-tests.md`](design/U6-domain-tests.md)) |

Cách chuyển test từ bancho.py: `@pytest.mark.parametrize` thành `[Theory]` + `[InlineData]`/`[MemberData]`; cặp byte mong đợi được giữ nguyên. Phần nào Basil khác bancho.py thì story của Basil thắng.

U6 còn đối chiếu toàn bộ luật NR-* và TR-* (phòng thường, phòng giải đấu): luật thuộc Domain có test Domain, luật cần nhiều client có lý do chuyển sang system test.

### 5.4. Thiết kế white-box (U4, U5)

Nguồn: [`design/U4-whitebox-irc-proxy.md`](design/U4-whitebox-irc-proxy.md), [`design/U5-whitebox-login-score.md`](design/U5-whitebox-login-score.md).

Đối tượng là các hàm parse dữ liệu từ mạng, nơi mọi nhánh đều nhận đầu vào không tin cậy:

| Công việc | Hàm |
|---|---|
| U4 | `ProxyProtocol.IsComplete`, `ProxyProtocol.TryParse`, `IrcMessage.TryParse`/`Parse`, `IrcTag.Parse`/`Unescape`, `IrcUserPrefix.TryParse`/`Parse` |
| U5 | `LoginRequest.Parse` (bản byte và bản chuỗi), `ScoreSubmission.Parse` và hàm cục bộ `Number(int)`, `ScoreSubmissionCipher.Decrypt` |

Quy trình cho mỗi hàm:
1. **Vẽ CFG bằng mermaid.** Mỗi điều kiện ghép (`a && b`) được tách thành các nút điều kiện đơn (`1c1`, `1c2`, …), để phủ được từng điều kiện con.
2. **Tính V(G) bằng hai công thức** `E − N + 2` và `P + 1`, đối chiếu cho khớp.
3. **Liệt kê path độc lập** (số path bằng V(G)), ghi rõ cạnh không khả thi. Ví dụ ở `IrcUserPrefix.TryParse`, nút `6c1` lặp lại điều kiện của `4c1` nên tổ hợp `4c2(F) → 6c1(F)` không xảy ra.
4. **Viết test CFT**: mỗi path khả thi có ít nhất một test, ID dạng `PP-IC-01`, `PP-TP-07`.
5. **Vẽ DFG và lập bảng def-use** cho `ProxyProtocol` và `ScoreSubmission`. Mỗi dòng là một cặp định nghĩa – sử dụng của một biến, ghi loại use (p-use, c-use, out-use) và test phủ cặp đó. Ví dụ `PP-DU-12`: biến `source` định nghĩa ở nút 1, dùng ở nút 3, phủ bởi `PP_TP_03_TryParse_HeaderOverMaxLength107_ReturnsFalseAndNone`.
6. **Chạy coverage, bổ sung nhánh còn thiếu** (mục 4 của U4, mục 4.2 của U5): `ToString`, `Escape`, `Equals`, factory method, guard tham số.

Nhận xét: bảng def-use nối từng cặp biến tới đúng một test, nên tiêu chí all-uses kiểm chứng được theo từng dòng chứ không chỉ theo tỷ lệ chung.

### 5.5. Cách chạy

```bash
dotnet test tests/<Project> -c Release --no-build --report-xunit-trx --coverlet --coverlet-output-format cobertura
```

Mỗi project chạy riêng và xuất TRX cùng Cobertura. ReportGenerator gộp Cobertura của các project thành báo cáo HTML. Trên máy cá nhân, nhóm chạy thêm dotCover trong Rider.

### 5.6. Kết quả chạy

Nguồn: [`raw-ci-local/trx/`](raw-ci-local/trx/), [`test-cases/testresults.testsession`](test-cases/testresults.testsession).

| Project test | Đối tượng | Tổng | Pass | Đỏ | Finding |
|---|---|--:|--:|--:|---|
| Basil.Shared.Tests | `Basil.Shared` | 152 | 145 | 7 | F-U2-01 (6 kết quả), F-U2-02 |
| Basil.Protocol.Irc.Tests | `Basil.Protocol.Irc` | 174 | 170 | 4 | F-U2-03, F-U2-04, F-U2-05, F-U2-06 |
| Basil.Protocol.Game.Stable.Tests | `Basil.Protocol.Game.Stable` | 224 | 222 | 2 | F-U3-01 (2 kết quả) |
| Basil.Domain.Tests | `Basil.Domain` | 409 | 407 | 2 | F-U6-01, F-U6-02 |
| **Tổng** | | **959** | **944** | **15** | |

Nhận xét:

- Cả 15 kết quả đỏ đều gắn `Finding`, và 944/944 test không gắn finding đều xanh. Tiêu chí "100% test không gắn `Finding` pass" **đạt**.
- Rider ([`test-cases/testresults.testsession`](test-cases/testresults.testsession)) cho đúng con số này: 959 test, 15 đỏ, phân bổ giống hệt theo project. Hai runner độc lập cho cùng kết quả, nên kết quả ổn định và không phụ thuộc runner.
- Bốn project unit chạy xong trong dưới 1 giây mỗi project (TRX `Times`). Bộ unit đủ nhanh để chạy ở mọi lần commit.

### 5.7. Kỹ thuật thiết kế test

Đếm theo trait `Technique` trong mã nguồn test:

| Kỹ thuật | Số lần gắn | Minh chứng thiết kế |
|---|--:|---|
| EP (phân hoạch tương đương) | 204 | [`design/black-box.md`](design/black-box.md) |
| BVA (giá trị biên) | 93 (+1 `Boundary`) | [`design/black-box.md`](design/black-box.md) |
| DT (bảng quyết định) | 37 | [`design/black-box.md`](design/black-box.md), [`design/U6-domain-tests.md`](design/U6-domain-tests.md) |
| CFT (kiểm thử luồng điều khiển) | 68 (+21 `Branch`) | [`design/U4-whitebox-irc-proxy.md`](design/U4-whitebox-irc-proxy.md), [`design/U5-whitebox-login-score.md`](design/U5-whitebox-login-score.md) |
| DFT (kiểm thử luồng dữ liệu) | 5 | bảng def-use trong [`design/U4-whitebox-irc-proxy.md`](design/U4-whitebox-irc-proxy.md), [`design/U5-whitebox-login-score.md`](design/U5-whitebox-login-score.md) |
| State transition | 8 (`ST`, `StateTransition`) | [`design/U6-domain-tests.md`](design/U6-domain-tests.md) |
| Diệt mutant | 43 (`Mutation`) | [`design/M1-mutation-testing.md`](design/M1-mutation-testing.md) |

Nhận xét:

- Cả 5 kỹ thuật bắt buộc đều có test và có bảng thiết kế đi kèm. Tiêu chí kỹ thuật **đạt**.
- EP và BVA chiếm phần lớn (297 lần gắn) vì phần lớn đối tượng unit là hàm parse và kiểm tra giới hạn (tên, độ dài dòng IRC, slot phòng, mod), đúng loại đối tượng mà hai kỹ thuật này phù hợp nhất.
- DFT ít (5) vì chỉ áp dụng cho các hàm white-box có biến được gán và dùng ở nhiều nhánh (`ProxyProtocol`, `ScoreSubmission`). Mỗi cặp def-use trong bảng của U4 và U5 đều có test phủ, nên tiêu chí all-uses đạt dù số test nhỏ.
- 468 test gắn trait `Source`, tức được chuyển từ test gốc của bancho.py (`packets_test.py`, `cho_test.py`, `score_test.py`, `mods_test.py`, `match_test.py`). Expected value của phần protocol vì vậy lấy từ implementation tham chiếu, không từ code đang kiểm thử.

### 5.8. White-box: V(G) và đường độc lập

Các hàm white-box được vẽ CFG bằng mermaid, tính V(G) theo hai cách (`E − N + 2` và `P + 1`), rồi liệt kê từng path độc lập kèm test phủ:

| Hàm | V(G) | Tài liệu |
|---|--:|---|
| `ProxyProtocol.IsComplete` | 4 | [`design/U4-whitebox-irc-proxy.md`](design/U4-whitebox-irc-proxy.md) |
| `ProxyProtocol.TryParse` | 14 | như trên |
| `IrcUserPrefix.TryParse` | 10 | như trên |
| `IrcMessage.TryParse` | 13 | như trên |
| `IrcTag.Unescape` | 8 | như trên |
| Các hàm `Parse` IRC | 2–3 | như trên |
| `LoginRequest` parse | 2 và 4 | [`design/U5-whitebox-login-score.md`](design/U5-whitebox-login-score.md) |
| `ScoreSubmission.Parse`, `Number(int)` | 2 và 2 | như trên |
| `ScoreSubmissionCipher` | 5 | như trên |

Nhận xét:

- Hai cách tính V(G) cho cùng kết quả ở mọi hàm, nên CFG được vẽ đúng số nút quyết định.
- `Basil.Protocol.Irc` đạt 100% branch (216/216) và `Basil.Protocol.Game.Stable` đạt 97.3% (148/152). Như vậy mọi path độc lập liệt kê cho IRC đều được test chạy qua. Tiêu chí "phủ đủ V(G) path" **đạt**.
- Tài liệu U4 ghi rõ các cạnh không khả thi (ví dụ `IrcUserPrefix.TryParse`: nút `6c1` lặp lại điều kiện của `4c1`). Nhóm đã loại các path không thể xảy ra thay vì ép test giả cho chúng.

### 5.9. Coverage của project đích

Nguồn: [`coverage-html/Summary.json`](coverage-html/Summary.json) (coverlet, gộp 8 project test), [`coverage-rider/coverresults.xml`](coverage-rider/coverresults.xml).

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

### 5.10. Phân tích Roslyn

[`coverage-roslyn/`](coverage-roslyn/) là kết quả của một công cụ dùng Roslyn (Microsoft.CodeAnalysis), phân tích cú pháp 3853 member trong [`src/`](https://github.com/thnhmai06/osuBasil/tree/main/src):

- Với mỗi member, công cụ đếm branch point (`if`, `?:`, `&&`, `||`, `??`, `?.`, vòng lặp, `case`, nhánh `switch`, `catch`) và tính V(G) = số branch point + 1.
- Sau đó ghép với dữ liệu chạy thật từ Cobertura theo file và dòng, ra line/branch coverage của từng member và danh sách dòng có nhánh chưa phủ.

| Project đích | Member | Σ V(G) | Branch point (Roslyn) | Line | Branch |
|---|--:|--:|--:|--:|--:|
| Basil.Domain | 372 | 984 | 612 | 79.1% | 69.8% |
| Basil.Protocol.Game.Stable | 117 | 198 | 81 | 99.5% | 97.4% |
| Basil.Protocol.Irc | 51 | 162 | 111 | 100% | 100% |
| Basil.Shared | 38 | 79 | 41 | 92.4% | 77.9% |

Nhận xét:

- Số liệu Roslyn trùng với ReportGenerator ở cả 4 project (chênh lệch tối đa 0.6 điểm line ở Domain, do Roslyn chỉ tính dòng nằm trong thân member). Hai phương pháp độc lập (phân tích cú pháp và đo IL) cho cùng kết quả, nên số coverage ở mục 5.9 đáng tin cậy.
- Domain chiếm 69% tổng V(G) của các project đích (984/1423). Đây là project nhiều logic rẽ nhánh nhất, nên cũng là nơi khó phủ nhất. Coverage thấp nhất rơi vào đúng project này là hợp lý.
- Báo cáo Roslyn chỉ ra hàm cụ thể cần thêm test, theo thứ tự số nhánh thiếu. Đó là cơ sở cho danh sách hàm ở mục 5.9.

### 5.11. Lỗi tìm được bằng unit test

| Finding | Test | Đối tượng | Hành vi sai so với spec | Nhận xét |
|---|---|---|---|---|
| F-U2-01 | `BB_86_WindowsSuperscriptDeviceNames_ReturnFalse` (6 input) | `PathValidation.IsValidPath` | Chấp nhận tên thiết bị Windows dạng số mũ (`COM¹`, `COM³`, `LPT¹`, `LPT³`, kể cả có phần mở rộng) | Tìm được nhờ BVA: lớp biên "tên thiết bị dạng số mũ" là lớp mà code bỏ sót. Lỗi bảo mật đường dẫn trên Windows |
| F-U2-02 | `SymmetricExceptWith_DuplicateElementsInOther_AreIgnored` | `ConcurrentSet.SymmetricExceptWith` | Phần tử lặp trong tập kia bị xử lý hai lần, kết quả thừa phần tử | Code lệch với hợp đồng `ISet<T>` của .NET |
| F-U2-03 | `BB_07_ReadAsync_LineTotal8704WireBytesIncludingCrLf_ReturnsNullOverflow` | `IrcLines.ReadAsync` | Dòng 8704 byte (vượt giới hạn 8703) không bị coi là tràn | Lỗi off-by-one, tìm được nhờ BVA đúng tại giá trị biên + 1 |
| F-U2-04 | `BB_19_Limit_SurrogatePairAtBoundary450_DoesNotLeaveUnpairedHighSurrogate` | `IrcText.Limit` | Cắt ngang cặp surrogate, để lại high surrogate lẻ (issue [#60](https://github.com/thnhmai06/osuBasil/issues/60)) | BVA đặt cặp surrogate đúng tại biên cắt; tin nhắn có emoji sẽ bị hỏng |
| F-U2-05 | `BB_20_Pack_EntriesTotal401WithSeparatingSpace_SplitsIntoTwoLines` | `IrcText.Pack` | Không tách dòng khi tổng độ dài vượt giới hạn do khoảng trắng phân cách | BVA tại biên tổng độ dài; code quên tính khoảng trắng phân cách |
| F-U2-06 | `TryDecodePlain_MismatchedAuthorizationIdentity_RejectsDelegation` | SASL `PLAIN` | Chấp nhận authorization identity khác authentication identity | Lỗi bảo mật: cho phép đăng nhập IRC dưới danh nghĩa người khác, trái quy tắc "không ủy quyền" của Basil |
| F-U3-01 | `BP_67_UserStats_PpAboveTheU16Cap_IsSentAsRankedScoreWithZeroPp` (pp 65536, 70000) | `PacketWriter` user stats | Ném `OverflowException` khi pp vượt 65535 thay vì gửi pp = 0 kèm ranked score (issue [#55](https://github.com/thnhmai06/osuBasil/issues/55)) | Expected value lấy từ bancho.py; người chơi pp cao làm hỏng packet gửi cho mọi client |
| F-U6-01 | `BB_147_DoubleTimeNightcoreHalfTime_ResolvesToNightcoreOnly` | `GameMods.RemoveInvalidMods` | Giữ cả HalfTime và Nightcore thay vì chỉ Nightcore | Tìm được nhờ EP: lớp tổ hợp mod tốc độ DT, NC, HT |
| F-U6-02 | `BB_165_UndefinedBitOutsideEnum_IsInvalid` | `GameMods.IsValid` | Coi bit mod không định nghĩa là hợp lệ | BVA: bit ngay ngoài miền enum đã định nghĩa; client có thể gửi mod không tồn tại |

Nhận xét chung cho bảng: cả 9 lỗi đều có expected value lấy từ spec, và mỗi lỗi gắn với đúng kỹ thuật đã tìm ra nó. Bộ unit test kiểm tra theo đặc tả chứ không chép lại hành vi hiện tại của code. Hai lỗi (F-U2-01, F-U2-06) là lỗi bảo mật.


## 6. Integration testing

### 6.1. Hướng tiếp cận: Bottom-up

Nhóm tích hợp theo hướng **bottom-up**: ghép và kiểm thử từ tầng thấp nhất (cơ sở dữ liệu) lên dần tới tầng host, rồi mới tới toàn hệ thống ở system test.

Trình tự tích hợp:

| Bước | Công việc | Thành phần được ghép | Phụ thuộc |
|--:|---|---|---|
| 1 | I1 | Khung project test, package, solution | — |
| 2 | I2 | `PostgresFixture` + migration của mọi module trên PostgreSQL thật | I1 |
| 3 | I5 | Repository EF Core (users, sessions, scores) trên database đã migrate; client GitHub Releases với HTTP thật tới WireMock.Net | I2 |
| 4 | I4 | Toàn bộ REST host (routing, xác thực, Application, Infrastructure, PostgreSQL) qua `WebApplicationFactory` | I2 |
| 5 | S2 (system) | Toàn server với mọi host, edge giả lập và client giả lập | I1, I2 |

Lý do chọn bottom-up:
- Tầng dưới cùng (schema PostgreSQL và migration) là nền của mọi tầng trên. Phải xác nhận nó trước thì lỗi ở tầng trên mới khoanh vùng được.
- Mọi thành phần đã có sẵn và chạy được. Bottom-up dùng thành phần thật thay vì stub, nên lỗi tích hợp thật (kiểu cột, `citext`, thứ tự migration) lộ ra ngay.
- Lịch phụ thuộc của kế hoạch (I2 trước I4, I5 và S2) chính là thứ tự bottom-up.

Chỉ hai thứ được thay thế: dịch vụ bên ngoài hệ thống (GitHub, thay bằng WireMock.Net) và đồng hồ (thay bằng `FakeTimeProvider`). Mọi thành phần bên trong Basil đều là thành phần thật.

### 6.2. I2: PostgreSQL và migration

Nguồn: [`design/I2-postgres-migration.md`](design/I2-postgres-migration.md).

- **`MG_01_MigrateAsync_CreatesEveryModuleTablesOnEmptyDatabase`**: chạy migration của mọi module (Users, Sessions, Beatmaps, Content, Shared, Scores, Multiplayer, Chat) trên database rỗng, rồi kiểm tra mọi bảng đã được tạo.
- **`MG_02_MigrateAsync_RefusesUnknownAppliedMigration`**: ghi vào database một migration mà chương trình không biết, rồi kiểm tra server từ chối khởi động (F-119). Server không được chạy trên schema mới hơn chính nó.

### 6.3. I5: Repository và dịch vụ ngoài

Nguồn: [`design/I5-repositories-and-external-clients.md`](design/I5-repositories-and-external-clients.md).

**Repository trên PostgreSQL** (tham khảo `bancho.py/tests/integration/repositories/*`, bỏ phần xếp theo pp):

| Nhóm | Test |
|---|---|
| `UserRepository` | `UR_01` ghi rồi đọc lại đúng dữ liệu; `UR_02` đọc theo tên ngay sau khi ghi; `UR_03` tên không phân biệt hoa thường (`citext`); `UR_04` khoảng trắng đọc như dấu gạch dưới; `UR_05` từ chối tên chỉ khác hoa thường |
| `SessionRepository` | `SR_01` ghi rồi đọc lại; `SR_02` tìm phiên mở theo token ngay sau khi ghi; `SR_03` tìm phiên mở theo người dùng |
| `ScoreRepository` | `SC_01` ghi rồi đọc lại; `SC_02` liệt kê điểm theo người chơi ngay sau khi ghi |

**Client GitHub Releases qua WireMock.Net**: WireMock.Net dựng một server HTTP thật, nên client đi qua toàn bộ ngăn xếp HTTP, header và giải mã JSON như khi gọi GitHub thật.

| ID | Kỹ thuật | Tình huống | Mong đợi |
|---|---|---|---|
| GH-01 | EP | `200` với `tag_name` | Trả về tag, gửi đúng `User-Agent` và `Accept` |
| GH-02 | BVA | Nguồn cấu hình có `/` ở cuối | Bỏ `/` thừa, gọi đúng đường dẫn |
| GH-03 | BVA | `tag_name` là `null` | Trả về chuỗi rỗng |
| GH-04 | EP | `403`, `404`, `500` | `HttpRequestException` đúng mã |
| GH-05 | EP | Thân không phải JSON | `JsonException` |
| GH-06 | EP | JSON thiếu `tag_name` | `KeyNotFoundException` |
| GH-07 | ST | Phản hồi trễ 5 s, caller hủy sau 50 ms | `OperationCanceledException` |
| GH-08 | EP | Endpoint không lắng nghe | `HttpRequestException` |

### 6.4. I4: REST host

Nguồn: [`design/rest-host-envelope-openapi.md`](design/rest-host-envelope-openapi.md).

`BasilRestFactory` kế thừa `WebApplicationFactory`, dựng toàn bộ pipeline REST và các service Application trên database riêng. Factory chỉ thay `TimeProvider` bằng `FakeTimeProvider` và thư mục dữ liệu bằng thư mục tạm. Các nhóm test:
- **Envelope** (`RestEnvelopeTests`): mọi phản hồi, thành công hay lỗi, có đủ 7 trường `success`, `code`, `message`, `data`, `meta`, `errors`, `timestamp`. Mỗi mã lỗi `400`, `401`, `403`, `404`, `409`, `422` có ít nhất một test. Refusal `Denied` thành `403 privilegeDenied`; không có hoặc sai token thành `401 unauthorized`.
- **Schema** (`ResponseSchemaTests`): kiểm tra kiểu dữ liệu, trường bắt buộc, không có trường lạ, định dạng `date-time`.
- **Hợp đồng OpenAPI** (`OpenApiContractTests`): lấy `GET /openapi/v1.json` của chính server, rồi so response thật của các route chính với schema khai báo: mã trạng thái, trường bắt buộc, kiểu, enum `errors.code`.

### 6.5. Kết quả

Nguồn: [`raw-ci-local/trx/Basil.Host.Rest.Tests.trx`](raw-ci-local/trx/Basil.Host.Rest.Tests.trx), `Basil.Infrastructure.Persistence.Tests.trx`, `Basil.Infrastructure.Servers.Tests.trx`; thiết kế ở [`design/I2-postgres-migration.md`](design/I2-postgres-migration.md), [`design/I5-repositories-and-external-clients.md`](design/I5-repositories-and-external-clients.md), [`design/rest-host-envelope-openapi.md`](design/rest-host-envelope-openapi.md).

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

### 6.6. Điểm tích hợp chưa có test

Nguồn: [`design/integration-dependencies.md`](design/integration-dependencies.md).

Phân tích phụ thuộc giữa các module tại commit `d7e529fa4` cho ra 30 điểm tích hợp: 7 có test tích hợp, 15 chỉ có test hệ thống và 8 chưa có test ở mức nào.

| Điểm | Chỗ ghép | Rủi ro chưa được kiểm |
|---|---|---|
| IP-04 | Sessions, lưu phiên | Lưu `SessionClosed` lỗi chỉ được ghi log, dòng phiên có thể vẫn mở |
| IP-06 | Multiplayer → Bot (sự kiện) | Thông báo của BasilBot và hủy đếm ngược; announcer lỗi bị nuốt |
| IP-09 | Multiplayer → Bot (request) | Request đếm ngược xử lý ở Bot; thiếu handler chỉ lỗi lúc chạy |
| IP-11 | Anticheat → Bot | Cờ anticheat được thông báo vào kênh staff |
| IP-12 | Host.Stable → Anticheat | `ReportClientFlags` từ client |
| IP-13 | Scores → Multiplayer (sự kiện) | Điểm đã lưu được áp vào vòng đấu đang chạy |
| IP-14 | Multiplayer → Scores (khóa ngoại) | `round_scores.ScoreId` tới `scores`, không có giao dịch chung; `MG_01` chỉ kiểm tra bảng tồn tại |
| IP-15 | Scores → Multiplayer (port) | Phòng nhận điểm của beatmap server không có |

IP-13, IP-15 được ghi là chưa tìm thấy test, chưa chứng minh là không có. Bốn test đề xuất bổ sung nằm ở mục 5 của ghi chú.


## 7. System testing

### 7.1. Hướng tiếp cận

System test kiểm tra toàn bộ server từ bên ngoài, theo phương pháp black-box đầu-cuối dựa trên user story:
- Mỗi test đóng vai một hoặc nhiều người dùng thật (người chơi, moderator, referee, spectator, tool).
- Người dùng điều khiển các client giả lập đi qua edge giả lập vào server thật, như phần mềm của họ làm ngoài đời.
- Test chỉ quan sát những gì người dùng thấy được: packet nhận về, dòng IRC, phản hồi REST, sự kiện SSE.

Kịch bản được chia theo **5 loại người dùng** như gợi ý của đề bài, và theo client mà loại người dùng đó dùng.

### 7.2. Xây dựng kịch bản (S1)

Nguồn: [`design/user-stories-scenarios.md`](design/user-stories-scenarios.md).

1. **Chuyển story thành kịch bản.** Cả 95 story trong [`docs/user-stories.md`](https://github.com/thnhmai06/osuBasil/blob/acbf9343de92ff7fc442db8508cf7b57b5cd0a77/docs/user-stories.md) được chuyển thành kịch bản Given / When / Then.
2. **Chia theo loại người dùng.**

| Loại người dùng | Số story | Story |
|---|--:|---|
| Người chơi | 36 | ACC-1, 4, 6, 7, 8; USR-1..5; NR-1..7, NR-9; TR-7, 10, 14; CHAT-2..5, 7; BOT-1, 4; MAP-4..7; SCORE-1, 2, 4; CONTENT-4 |
| Moderator / Admin | 22 | ACC-2, 3, 9; USR-6..11; CHAT-1; BOT-2, 3; MAP-1..3, 8; CONTENT-1..3; SYS-1, 3, 4 |
| Referee giải đấu | 9 | USR-12; TR-1, 2, 3, 6, 7a, 8, 9; SCORE-3 |
| Spectator / Tourney client | 13 | ACC-5; TC-1..3; TR-12, 13; SPEC-1..6; CHAT-6 |
| Tool API và quy tắc hệ thống | 15 | API-1..6; ACC-10; NR-8; TR-4, 5, 11; SPEC-7; SCORE-5; SYS-2, 5 |

3. **Đánh dấu trạng thái mỗi story**: "Chạy được ngay", "Chờ W20/W21/W22" (phụ thuộc phần đang phát triển), hoặc "Không tự động hóa được" kèm lý do.
4. **Viết script ma trận** [`design/trx-story-matrix.ps1`](design/trx-story-matrix.ps1). Script đọc TRX, lấy trait `Story` và `Finding`, rồi sinh ma trận story → test → kết quả → F-id (mẫu ở [`design/sample-matrix.md`](design/sample-matrix.md)).

### 7.3. Hạ tầng (S2)

S2 dựng `BasilHost`, `SimulatedEdgeFront` và bộ client giả lập (mục 4.3–4.5). Test kiểm tra hạ tầng (`HostClientsConnectivityTests`) xác nhận mỗi loại client đi qua edge giả lập tới server:
- osu!web chỉ dùng được khi có phiên Stable đang mở;
- client IRC kết nối qua TLS kèm PROXY header rồi vào kênh;
- REST đăng nhập nhận bearer token;
- SSE nhận sự kiện snapshot đầu tiên.

### 7.4. Các nhóm story (S3–S6)

| Công việc | File test ([`tests/Basil/Stories/`](https://github.com/thnhmai06/osuBasil/tree/main/tests/Basil/Stories)) | Nội dung |
|---|---|---|
| S3 Đăng nhập và session | `AccountTests.cs`, `SessionTests.cs` | Đăng nhập qua osu!, IRC, REST; sai mật khẩu không mở phiên; logout gỡ phiên (chuyển kịch bản `bancho.py/tests/integration/domains/cho_test.py`); phiên bị thay sau 10 s, hết hạn sau 300 s và 8 h, điều khiển bằng `FakeTimeProvider` |
| S4 Quyền và chat | `UserAuthorityTests.cs`, `ChatTests.cs` | Moderator/Admin đổi quyền theo luật "under"; bị silence thì đọc được nhưng không gửi được; chat kênh và tin nhắn riêng |
| S5 Phòng thường và điểm | `NormalRoomTests.cs`, `ScoreSubmissionStoryTests.cs` | Hai client osu! tạo phòng, vào, ready, start, nộp điểm, nhận kết quả; host rời thì chuyển host; phòng rỗng thì đóng; nộp điểm từ form tới leaderboard (chuyển `bancho.py/tests/integration/domains/osu_test.py`) |
| S6 Story còn lại | `TournamentRoomTests.cs`, `BotAndTourneyClientTests.cs`, `SpectateTests.cs`, `BeatmapAndDirectTests.cs`, `ApiStreamTests.cs`, `ContentAndSystemTests.cs`, `MenuBannerTests.cs` | Referee tạo phòng bằng `!mp make` qua IRC và `POST /v1/rooms`, mật khẩu luôn có, tối đa 8 referee; tourney client; spectate (block không chặn spectate); osu!direct; luồng API; nội dung và hệ thống |

Mỗi test mang tên theo mã story (ví dụ `TR_6_Referee_Empty_Password_Generates_Random`, `BOT_4_Bot_Commands_Execute_With_Typist_Privileges_Not_BasilBot`) và trait `Story`. Ma trận được sinh tự động từ TRX.

### 7.5. Độ phủ user story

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

### 7.6. Kết quả

| Tổng | Pass | Đỏ | Thời gian |
|--:|--:|--:|--:|
| 170 | 167 | 3 | 3 phút 45 giây |

Nhận xét:

- Cả 3 test đỏ là các trường hợp của `USR_10_Owner_Without_Moderator_Grants_And_Removes_Staff_Privileges` và gắn **F-S4-01**. Tiêu chí "story đỏ gắn đúng F-id" **đạt**.
- Theo story USR-10, Owner không có Moderator vẫn được cấp và gỡ quyền staff, nhưng server từ chối với `privilegeDenied` / `playerRequired`. Đây là lỗi phân quyền thật của server: Owner bị chặn ở thao tác mà story cho phép.
- 167 test còn lại xanh trên đủ các client (Stable, IRC, REST, SSE, osu!web). Mọi đường vào của server đều hoạt động đúng story khi dùng như người dùng thật.
- Toàn bộ 170 kịch bản end-to-end chạy trong chưa đến 4 phút, kể cả khởi động PostgreSQL. Bộ system test đủ nhanh để chạy trong CI ở mọi pull request.

| Project mà system test đi qua | Line | Branch |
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

Các số trên là coverage gộp của 8 test project từ [`coverage-html/Summary.json`](coverage-html/Summary.json), không chỉ của system test (ví dụ Basil.Host.Rest còn gồm 41 test tích hợp REST).

Nhận xét:

- Gateway (điểm chặn đăng nhập và phân quyền) phủ 87.6% branch, cao nhất trong các host. Phần kiểm soát truy cập được kiểm thử kỹ nhất.
- Host.Irc chỉ 51.8% line vì nhiều lệnh IRC ít dùng (ví dụ nhánh `IrcCommands.RegisteredAsync`, 15.6% branch) không thuộc story nào.
- Host.Cli thấp (15.8%) vì CLI dashboard là giao diện hiển thị trên terminal, nằm ngoài phạm vi kiểm thử của đề bài ("trừ logic không thể test được như hiển thị").


## 8. Performance testing (NBomber)

### 8.1. Hướng tiếp cận

Performance test đo server dưới tải giống một giải đấu thật đang diễn ra. Nhóm không bắn request đơn lẻ vào một route. Thay vào đó, NBomber chạy nhiều **persona**, mỗi persona là một vai người dùng làm đúng chuỗi thao tác của vai đó qua chính các client giả lập ở mục 4.5. Mỗi lần chạy:
- áp một hình dạng tải theo thời gian;
- chấm theo ngưỡng SLO cố định;
- theo dõi tài nguyên server song song.

### 8.2. Mô hình tải

`WorkloadMix` chia số session mục tiêu N thành số bản sao của từng persona, theo tỷ lệ của một giải đấu đang diễn ra.

| Persona | Kiểu | Hành vi mỗi lần lặp |
|---|---|---|
| `match_room` | Đóng | Phòng giải đấu 1v1 đến 4v4 (trung bình khoảng 12.8 session mỗi phòng gồm người chơi, referee qua IRC hoặc REST, spectator, tourney cluster, overlay), chơi một round |
| `free_player` | Đóng | Người chơi đơn: đọc leaderboard, chơi một beatmap, nộp điểm kèm replay, đọc replay, chat |
| `casual_room` | Đóng | Phòng thường trong game, chơi một round |
| `spectator` | Đóng | Xem một người chơi thật trong một round |
| `tourney_cluster` | Đóng | Client osu!tourney (một manager và các client con cùng tài khoản Tourney) xem phòng đang diễn ra |
| `overlay_viewer` | Đóng | Đọc SSE của `/v1/matches/{id}` và `/v1/rooms/{id}` trong một cửa sổ quan sát |
| `irc_chatter` | Đóng | Người dùng IRC: gửi một dòng, lần lượt `NAMES`, `TOPIC`, `LIST`, `WHO`, `WHOIS`, `AWAY` và một lệnh BasilBot |
| `background` | Mở | Tính năng phụ ở tần suất thấp: presence, bạn bè, tin nhắn riêng, kênh, tìm kiếm, tải beatmap, upload avatar và screenshot, BasilBot, đọc REST |
| `churn` | Mở | Đăng nhập và đăng xuất liên tục |
| `edge_cases` | Mở | Ca cố ý sai: sai mật khẩu, thiếu quyền, request bị edge từ chối |

- **Persona "đóng"** giữ số người dùng đồng thời cố định.
- **Persona "mở"** tạo phiên mới theo tốc độ mỗi phút.

Trước mỗi lần chạy, `Seeder` chuẩn bị dữ liệu hoàn toàn qua API công khai của Basil: kiểm tra health, tạo tài khoản, khôi phục rate limit, ghi `accounts.csv` và `world-data.json`. Mọi lần chạy dùng cùng seed `20261125`, nên lặp lại được.

### 8.3. Các loại chạy

| Loại | Mục tiêu | Hình dạng tải |
|---|---|---|
| Smoke | Xác nhận hệ thống chạy đúng dưới tải nhẹ, 0 lỗi | 2 phòng 2v2 (một referee IRC, một referee REST), 20 người chơi tự do, ca biên; khoảng 2 phút |
| Load | Kiểm tra SLO ở mức tải cố định | Giữ 500, 1000 hoặc 2000 session |
| Stress | Tìm điểm gãy và khả năng hồi phục | 1000 → 1250 → 1500 → 1750 → 2000 → giảm về 500 |
| Spike | Kiểm tra tải vọt đột ngột | Mọi phòng giải đấu bắt đầu cùng lúc theo đồng hồ giải, 1000 session, rồi về nền 250 |
| Capacity | Xác định năng lực tối đa | Tăng 8 bậc, mỗi bậc thêm 250, từ 250 tới 2000 |
| Scalability | Đo hiệu quả mở rộng theo CPU | Chạy profile capacity với server giới hạn 1, 2, 4 CPU |
| Soak | Kiểm tra độ bền và rò rỉ tài nguyên | Giữ 700 session trong 6 giờ |

### 8.4. Cách đánh giá

- **Ngưỡng SLO** (`SloThresholds.ForScenario`) gắn vào từng persona, theo kênh mà persona đó dùng (poll, submit, leaderboard, REST, login) và tỷ lệ lỗi. NBomber chấm từng ngưỡng sau run.
- **Ngưỡng CPU**: p95 CPU của server trong mỗi bậc tải ổn định không vượt 80%. Chỉ chấm khi tải đã giữ ổn định (sau ramp cộng thêm 5 giây), không chấm lúc đang tăng tải.
- **Theo dõi server**: `DiagnosticsMonitor` lấy mẫu mỗi giây, ghi vào `server-summary.json`:
  - CPU, bộ nhớ, GC heap, hàng đợi thread pool, số exception mỗi giây;
  - người online, phòng, round, stream;
  - p95 của Stable, IRC, cơ sở dữ liệu;
  - event đang chờ, event lỗi, server có khởi động lại không.
- **Kiểm tra sau run** (`SmokeChecks`, chỉ cho smoke): trận có round kết thúc; mỗi score được lưu đúng một lần; không còn phiên hay phòng sót lại.
- **Kết luận run** ghi vào `run-meta.json`: `sloMet`, `failedThresholds`, `cpuBroken`, `runBroken`.
- **Phân loại phản hồi**: request bị từ chối đúng luật (`refused`), bị giới hạn tốc độ (`throttled`) và bị server cắt khi quá tải (`shed`) được đếm riêng, không tính là lỗi (`error`).

### 8.5. Môi trường và ngưỡng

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

### 8.6. Smoke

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

### 8.7. Load (500, 1000, 2000 session)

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

### 8.8. Stress và spike

| Lần chạy | Các bậc | Online đỉnh | Request OK | Lỗi | Shed | Threshold hỏng | Người online cuối run | Khởi động lại |
|---|---|--:|--:|--:|--:|--:|--:|:-:|
| stress | 1000 → 1250 → 1500 → 1750 → 2000 → 500 | 1626 | 2,372,504 | 1,273 | 49,259 | 0 | 32 | Không |
| spike | ramp 1000 → spike 1000 → về 250 | 822 | 225,931 | 6 | 471 | 0 | 3 | Không |

Nhận xét:

- Cả hai đều **đạt SLO** (0 threshold hỏng) dù tải thay đổi đột ngột.
- Stress đẩy CPU tới 100.75% và p95 Stable lên 8.9 giây ở bậc cao nhất, nhưng server không sập. Khi tải giảm về 500, server tự hồi phục: người online về 32, phòng mở về 0, `restartDetected: false`.
- Stress có 1,273 lỗi, nhiều hơn hẳn các run khác. Lỗi xuất hiện ở các bậc vượt tải thiết kế; 57 request bị throttle là lần duy nhất có throttle, cho thấy cơ chế giới hạn tốc độ có hoạt động khi bị ép.
- Spike về lại đúng 3 người online như trước run, nên không có session nào bị kẹt sau đợt tăng đột biến.

### 8.9. Capacity (4 CPU)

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

### 8.10. Scalability (1, 2, 4 CPU)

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

### 8.11. Soak 6 giờ (700 session)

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

### 8.12. Điểm nghẽn độ trễ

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

Tiêu chí performance: Smoke lỗi 0% (**đạt**). Các lần chạy ngắn ở mức ≤ 1000 session (load-500, load-1000, spike) đều đạt `SloThresholds` (**đạt** ở tải thiết kế); stress cũng có 0 threshold hỏng. Load-2000, capacity và scalability trượt SLO về độ trễ. Soak (700 session, 6 giờ) trượt SLO về độ trễ (17 threshold hỏng) nhưng vẫn đạt về ổn định và tài nguyên.


## 9. Mutation testing (Stryker.NET)

### 9.1. Hướng tiếp cận

Coverage chỉ cho biết dòng nào được chạy, không cho biết test có phát hiện được khi dòng đó sai hay không. Mutation testing đo đúng điều này:
- Stryker.NET tạo ra các "mutant", mỗi mutant là một bản code bị sửa một chỗ nhỏ (đổi `<` thành `<=`, bỏ một câu lệnh, đổi chuỗi, bỏ `checked`, …).
- Với mỗi mutant, Stryker chạy lại bộ test. Mutant bị "diệt" khi có ít nhất một test đỏ.
- Mutation score là tỷ lệ mutant bị diệt. Score này đo chất lượng của chính bộ test.

### 9.2. Cấu hình

Mỗi project đích có một `stryker-config.json` đặt cạnh project test ([`tests/Domain`](https://github.com/thnhmai06/osuBasil/tree/main/tests/Domain), [`tests/Shared`](https://github.com/thnhmai06/osuBasil/tree/main/tests/Shared), [`tests/Protocol/Irc`](https://github.com/thnhmai06/osuBasil/tree/main/tests/Protocol/Irc), [`tests/Protocol/Game.Stable`](https://github.com/thnhmai06/osuBasil/blob/main/tests/Protocol/Game.Stable)):
- `test-runner: mtp`, chạy trên Microsoft.Testing.Platform như bộ test chính;
- ngưỡng `high 80`, `low 60`, `break 50`: dưới 50% thì lần chạy thất bại;
- reporter `html`, `json`, `progress`, `cleartext`.

Với Domain, phạm vi mutate tập trung vào các file chứa luật nghiệp vụ đã có thiết kế test: `UserAuthority`, `UserPrivileges`, `PasswordRules`, `UserRecord`, `SessionRules`, toàn bộ `Multiplayer/Room/`, `GameMods`, `Grade`, `HitCounts`.

### 9.3. Quy trình

1. **Chạy baseline** trên bộ test sau U2–U6, lưu báo cáo ([`mutation/baseline/`](mutation/baseline/)).
2. **Đọc từng mutant còn sống** trong báo cáo HTML, xác định hành vi mà test chưa khẳng định.
3. **Viết test diệt mutant**, gắn trait `Mutation`, tên dạng `M1_DOM_01_…`, `M1_GS_54_…`. Expected value vẫn lấy từ spec.
4. **Chạy lại**, lưu báo cáo cuối ([`mutation/final/`](mutation/final/)), lập bảng điểm trước và sau.
5. **Phân loại mutant còn sống** ([`design/M1-mutation-testing.md`](design/M1-mutation-testing.md)).
   - **Mutant tương đương**: thay đổi không làm đổi hành vi quan sát được. Ví dụ `|=` thành `^=` trên các nhóm 7 bit không chồng nhau; `RoomSlot.cs:50-69` khi mọi nơi gọi đã kiểm tra cùng điều kiện; `PacketWriter.cs:33` chỉ khác khi payload trên 2 GiB. Nhóm giữ chúng ở trạng thái Survived, không tắt trong code hay cấu hình.
   - **Mutant không đáng diệt**: đổi chuỗi message của exception, vì test không khẳng định message nội bộ.
   - Các mutant bỏ `checked` ở Protocol.Game.Stable và giá trị mặc định chưa có đặc tả ở `RoomSettingsChange.cs:36` cũng được để sống.

Lệnh chạy:

```bash
cd tests/<Project> && dotnet stryker --test-runner mtp
```

### 9.4. Trước và sau đợt M1

| Project | Baseline | Final | Thay đổi | NoCoverage (baseline → final) | Survived (baseline → final) |
|---|--:|--:|--:|--:|--:|
| Basil.Domain | 61.4% | 92.7% | +31.3 | 198 → 21 | 151 → 45 |
| Basil.Protocol.Game.Stable | 53.5% | 89.1% | +35.6 | 175 → 5 | 51 → 48 |
| Basil.Protocol.Irc | 93.3% | 93.3% | 0 | 0 → 0 | 22 → 22 |
| Basil.Shared | 78.4% | 78.4% | 0 | 31 → 31 | 9 → 9 |

Nhận xét:

- PR [#64](https://github.com/thnhmai06/osuBasil/issues/64) (M1) nâng Domain thêm 31.3 điểm và Protocol.Game.Stable thêm 35.6 điểm, đưa Game.Stable từ dưới ngưỡng (53.5%) lên 89.1%.
- Phần tăng của Game.Stable gần như hoàn toàn đến từ NoCoverage (175 → 5), còn Survived chỉ giảm 3. Baseline thấp do thiếu test cho một phần code, chứ không phải do assertion yếu.
- Domain giảm cả hai loại (NoCoverage −177, Survived −106). M1 vừa phủ thêm code vừa thêm assertion bắt được mutant cũ.
- Irc và Shared không đổi vì M1 không thêm test cho hai project này.

### 9.5. Kết quả cuối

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


## 10. Tự động hóa và CI

Mọi loại kiểm thử chạy bằng lệnh, không có thao tác tay. Trên GitHub Actions ([`.github/workflows/development.yml`](https://github.com/thnhmai06/osuBasil/blob/main/.github/workflows/development.yml)):

| Job | Kích hoạt | Việc làm | Artifact |
|---|---|---|---|
| Test | Mỗi push và pull request | Build Release; chạy từng project test với `--report-xunit-trx` và `--coverlet --coverlet-output-format cobertura`; ReportGenerator gộp coverage thành HTML và tóm tắt vào trang kết quả của run | `TestResults/*.trx`, `coverage/` |
| `stryker` | `workflow_dispatch` với tùy chọn `stryker` | Tìm mọi `stryker-config.json` dưới [`tests/`](https://github.com/thnhmai06/osuBasil/tree/main/tests), chạy `dotnet stryker --test-runner mtp` cho từng project | `stryker-reports` |
| `nbomber` | `workflow_dispatch` với tùy chọn `nbomber`, hoặc pull request chuyển sang ready for review khi có runner | Chạy `docker/loadtests/run-docker.sh run <test>` trên runner có bench | `nbomber-<test>` |

Nhận xét:
- Job test đỏ trên `main` là trạng thái mong đợi: 18 kết quả đỏ là 10 finding mà quy tắc [#3](https://github.com/thnhmai06/osuBasil/issues/3) yêu cầu giữ nguyên.
- Mutation và performance chạy theo yêu cầu vì tốn thời gian (soak 6 giờ) và performance cần máy bench riêng.

## 11. Minh chứng và cách tái lập

### 11.1. Cấu trúc branch

| Thư mục / file | Nội dung |
|---|---|
| [`test-results-summary.md`](test-results-summary.md) | Tổng hợp TRX từng project và danh sách test đỏ |
| [`raw-ci-local/trx/`](raw-ci-local/trx/) | TRX và console log của 8 project test |
| [`raw-ci-local/coverage/`](raw-ci-local/coverage/) | Cobertura (line + branch) của 8 project, từ coverlet |
| [`coverage-html/`](coverage-html/) | Báo cáo ReportGenerator gộp 8 project (`index.html`, `Summary.json`, `SummaryGithub.md`) |
| [`coverage-roslyn/`](coverage-roslyn/) | Phân tích Roslyn: branch point và V(G) của từng member, ghép với Cobertura (`branch-coverage-report.md`, `.csv`, `.json`) |
| [`coverage-rider/`](coverage-rider/) | dotCover trong Rider trên bộ unit test (`coverresults.html/.xml/.json`) |
| [`test-cases/`](test-cases/) | Phiên test của Rider (`testresults.testsession`, `testcases.testsession`) |
| [`mutation/`](mutation/) | Stryker.NET `baseline/` và `final/` của 4 project, HTML + JSON |
| [`performance/`](performance/) | NBomber 10 lần chạy: báo cáo `.md`, `run-meta.json`, `server-summary.json` |
| [`design/`](design/) | Bảng thiết kế: case black-box, CFG/DFG, def-use, kịch bản user story, ma trận story, tài liệu I2, I5, REST, M1 |

### 11.2. Lệnh tái lập

```bash
# Build
dotnet build Basil.slnx -c Release

# Unit, integration, system: từng project, xuất TRX và Cobertura (cần Docker cho PostgreSQL)
dotnet test tests/Domain -c Release --no-build --report-xunit-trx --coverlet --coverlet-output-format cobertura

# Gộp coverage
dotnet reportgenerator "-reports:TestResults/*cobertura*.xml" -targetdir:coverage/html

# Mutation
cd tests/Domain && dotnet stryker --test-runner mtp

# Performance (trên máy bench)
./docker/loadtests/run-docker.sh run smoke
```

## 12. Phần còn để mở

| Hạng mục | Hiện trạng | Hướng xử lý |
|---|---|---|
| 10 finding (F-U2-01 … F-U2-06, F-U3-01, F-U6-01, F-U6-02, F-S4-01) | Test đỏ giữ nguyên theo quy tắc [#3](https://github.com/thnhmai06/osuBasil/issues/3); hai finding đã có issue ([#55](https://github.com/thnhmai06/osuBasil/issues/55), [#60](https://github.com/thnhmai06/osuBasil/issues/60)) | Sửa code server theo spec; test tương ứng sẽ tự chuyển xanh |
| Coverage `Basil.Domain` | 79.7% line / 69.8% branch, thiếu 5 dòng và 3 nhánh để đạt 80/70 | Thêm test unit cho `TeamVersusResult.Decide`, `HeadToHeadResult.Decide` và các hàm chuyển đổi ở mục 5.9 |
| Độ trễ khi vượt tải thiết kế và trong soak | Trượt p95/p99 poll, submit, REST ở load-2000, capacity, scalability, soak | Tối ưu truy vấn cơ sở dữ liệu và xử lý hàng đợi event (mục 8.12) |
| Mutant còn sống của Shared và Irc | Chưa phân loại từng mutant | Phân loại như đã làm với Domain và Game.Stable, thêm test cho `DurationText`, `EnumExtensions`, `Comparisons` |
