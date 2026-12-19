# Phân tích phụ thuộc, quản lý phân tích cạnh và dẫn xuất ca kiểm thử tích hợp

Tài liệu này đi kèm Chương 5 của báo cáo (`.report/sections/05-integration.tex`). Nó tổng hợp kết quả phân tích đồ thị phụ thuộc giữa các module của osuBasil tại commit `d7e529fa4`, khung quản lý phân tích bên trong từng cạnh theo năm trục, và cách dẫn xuất trực tiếp toàn bộ 63 ca kiểm thử tích hợp hiện có từ các cạnh đã chọn.

## 1. Phân tích đồ thị phụ thuộc

Năm loại cạnh được thu thập từ mã nguồn: tham chiếu project lúc biên dịch (`C`), sự kiện (`E`), request Mediator (`R`), port qua DI (`P`) và khóa ngoại trong cơ sở dữ liệu (`D`), cùng các hệ thống ngoài.

- 12 module Application cùng 37 cạnh phụ thuộc (34 tham chiếu `ProjectReference` lúc biên dịch và 3 cạnh chỉ phát sinh lúc chạy: `Rulesets → Beatmaps`, `Scores → Multiplayer`, `Multiplayer → Bot`).
- Khi gộp mỗi nhóm chu trình thành một mức chung, 12 module xếp thành 5 mức (0 đến 4):
  - **Mức 0:** `Content`, `Rulesets`, `Beatmaps` (`Rulesets` và `Beatmaps` tạo chu trình qua `IBeatmapFiles` và `CalculateBeatmap`).
  - **Mức 1:** `Users` (fan-in cao nhất: 8).
  - **Mức 2:** `Sessions` (fan-in: 7).
  - **Mức 3:** `Anticheat`, `Diagnostics` (fan-in của `Diagnostics` là 0).
  - **Mức 4:** `Scores`, `Multiplayer`, `Chat`, `Servers`, `Bot` (nhóm chu trình năm module đóng bởi `IScoreBeatmapAcceptance` và bộ request đếm ngược `StartRoomCountdown` / `CancelRoomCountdown` / `HasRoomCountdown`).
- **Hệ thống ngoài:** một database PostgreSQL chung lược đồ `public` với 8 `DbContext` độc lập và 8 bảng lịch sử `__ef_migrations_<module>`, khóa ngoại liên module ánh xạ qua `ContextModel.MapUsersReference` / `MapScoresReference` kèm `ExcludeFromMigrations()`; thư mục `Data/` và `Cache/`; API GitHub Releases (`HttpClient` duy nhất trong `src/`); và `TimeProvider`.

## 2. Phân tầng 30 điểm tích hợp (IP-01 đến IP-30)

Quy tắc phân tầng kiểm thử:

- **Kiểm thử tích hợp (T1 đến T4 — 8 điểm):** rủi ro nằm ngay tại biên ghép hạ tầng và kiểm chứng được trực tiếp không cần client giao thức game hay IRC — gồm lược đồ/khóa ngoại/migration PostgreSQL (`T1`: IP-29, IP-14, IP-20, IP-21), repository EF Core (`T2`: IP-20, IP-21), biên HTTP GitHub Releases (`T3`: IP-30), và composition DI cùng hợp đồng REST/OpenAPI (`T4`: IP-28, IP-27, IP-24, IP-21).
- **Kiểm thử hệ thống (Chương 6 — 22 điểm còn lại):** rủi ro gắn với thứ tự sự kiện giữa các lane (`Presence`, `Chat`, `Multiplayer`, `General`), quyền lệnh BasilBot, giao thức osu! stable/IRC hoặc luồng đa client.

## 3. Khung quản lý phân tích bên trong mỗi cạnh (5 trục)

Để dẫn xuất ca kiểm thử một cách có hệ thống từ các cạnh đã chọn mà không liệt kê dàn trải toàn bộ 37 cạnh, mỗi cạnh tích hợp được phân tích theo năm trục chuẩn:

1. **Hợp đồng giao diện & truyền tải:** chữ ký port/repository, tuyến HTTP, header bắt buộc, envelope 7 trường và lược đồ OpenAPI.
2. **Lược đồ, khóa ngoại & chuẩn hóa dữ liệu:** ánh xạ `DbContext`, thứ tự topo migration, `__ef_migrations_<module>`, `ContextModel`, kiểu `citext` và chuẩn hóa tên.
3. **Chuỗi gọi liên module & ánh xạ từ chối:** luồng host → xác thực Bearer → Mediator → quyền `UserPrivileges` → ánh xạ refusal (`Denied`, `NameTaken`, `PasswordTooShort`, `NotFound`) sang mã HTTP và `errors.code`.
4. **Bất biến trạng thái, đồng hồ & cô lập:** cơ chế bảo vệ hai pha F-119 trong `DatabaseMigrator`, vòng đời phiên và hạn 8 giờ gắn `TimeProvider`, cô lập `TestDatabase` và `DataPaths`.
5. **Lỗi biên giao thức & hạ tầng ngoài:** phân hoạch mã HTTP 2xx/4xx/5xx, payload JSON hỏng/thiếu khóa/`null`, hủy tác vụ qua `CancellationToken` và lỗi kết nối TCP.

| Nhóm cạnh (Mục tiêu) | Trục phân tích trọng tâm | Kỹ thuật | Bộ ca dẫn xuất |
| --- | --- | --- | --- |
| Lược đồ đa `DbContext` & migration (`T1`: IP-29, 14, 20, 21) | Thứ tự topo khóa ngoại; 8 bảng lịch sử migration; hai pha bảo vệ F-119 | EP, ST | `MG-01`, `MG-02` (2 ca) |
| Repository EF Core & khóa ngoại `users` (`T2`: IP-20, 21) | Chuẩn hóa tên (`citext`, khoảng trắng ↔ gạch dưới), unique `ActiveName`; khóa ngoại `sessions.UserId`, `scores.UserId` | EP | `UR-01..05`, `SR-01..03`, `SC-01..02` (10 ca) |
| Biên HTTP ngoài (`T3`: IP-30) | Chuẩn hóa URI cấu hình; header GitHub; mã HTTP 2xx/4xx/5xx; JSON & `tag_name`; `LinkedTokenSource` & socket | EP, BVA, ST | `GH-01..08` (10 lần chạy) |
| Chuỗi pipeline REST, DI & OpenAPI (`T4`: IP-28, 27, 24, 21) | `AddBasil()` & `DataPaths`; xác thực Bearer & đồng hồ 8 giờ; biên query/path/body; bảng quyết định quyền; envelope 7 trường & `/openapi/v1.json` | EP, BVA, DT | `RH-00..20` (41 ca) |

## 4. Ba ví dụ phức tạp minh họa dẫn xuất ca từ phân tích cạnh

1. **Chuỗi cạnh đa tầng REST Host (`Host.Rest → Servers → Sessions / Users / Multiplayer`, PostgreSQL, `FakeTimeProvider`, OpenAPI — IP-28, IP-27, IP-24, IP-21):**
   Giải phẫu sáu điểm kiểm soát liên tiếp (lắp ráp DI & cô lập `DataPaths` → xác thực Bearer & hạn phiên 8 giờ → định tuyến & biên đầu vào → Mediator & ma trận phân quyền `UserPrivileges` → luật miền, chỉ mục DB & phân trang → bộ so khớp `ResponseSchema` & đối chiếu sống `/openapi/v1.json`) để dẫn xuất trọn vẹn 41 ca từ `RH-00` đến `RH-20`.
2. **Cạnh lược đồ đa `DbContext` và khóa ngoại PostgreSQL (`Infrastructure.Persistence → 8 DbContext`, `Sessions/Scores → Users`, `Multiplayer → Scores` — IP-29, IP-21, IP-20, IP-14):**
   Giải phẫu bốn cơ chế nội tại (thứ tự topo 8 `DbContext` dùng chung `public` schema, cơ chế bảo vệ hai pha F-119 trong `DatabaseMigrator.MigrateAsync()`, chuẩn hóa `citext` + chỉ mục duy nhất `ActiveName` trong `UsersDbContext`, và khóa ngoại liên `DbContext` tới bảng `users`) để dẫn xuất 12 ca `MG-01..02`, `UR-01..05`, `SR-01..03`, `SC-01..02`.
3. **Cạnh biên HTTP ra hệ thống ngoài (`Servers → GitHub Releases API` qua `IReleases`/`GitHubReleases` — IP-30):**
   Giải phẫu sáu công đoạn trong `GitHubReleases.LatestAsync` (cấu hình & `Trim('/')`, header `User-Agent`/`Accept` & socket TCP, `EnsureSuccessStatusCode`, `JsonDocument.ParseAsync`, trích `tag_name` với biên `null`/thiếu khóa, và `CreateLinkedTokenSource` hủy tác vụ) để dẫn xuất 8 ca / 10 lần chạy `GH-01..08`.

## 5. Truy vết kết quả thực đo (commit `d7e529fa4`)

| Mục tiêu | Điểm tích hợp | Project test | Bộ ca | Kết quả |
| --- | --- | --- | --- | --- |
| T1 (I2) | IP-29, IP-14, IP-20, IP-21 | `Basil.Infrastructure.Persistence.Tests` | `MG-01`, `MG-02` | 2/2 pass |
| T2 (I5) | IP-20, IP-21 | `Basil.Infrastructure.Persistence.Tests` | `UR-01..05`, `SR-01..03`, `SC-01..02` | 10/10 pass |
| T3 (I5) | IP-30 | `Basil.Infrastructure.Servers.Tests` | `GH-01..08` | 10/10 pass |
| T4 (I4) | IP-28, IP-27, IP-24, IP-21 | `Basil.Host.Rest.Tests` | `RH-00..20` | 41/41 pass |
| **Tổng** | **8 điểm T1–T4** | **3 project tích hợp** | **63 ca** | **63/63 pass (39 s)** |
