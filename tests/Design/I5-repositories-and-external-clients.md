# I5 - Thiết kế kiểm thử Repository PostgreSQL và External HTTP Client

Tài liệu thiết kế cho issue **I5: Repository PostgreSQL (`User`, `Session`, `Score`) và `GitHubReleases`**, lưu theo quy ước của [`README.md`](README.md) và [`docs/how-to/development/write-tests.md`](../../docs/how-to/development/write-tests.md).

## Quy tắc áp dụng

1. **Specification-first:** Expected value lấy từ đặc tả miền (`identity-and-privileges.md`), hợp đồng cổng/repository (`IUserRepository.cs`, `ISessionRepository.cs`, `IScoreRepository.cs`, `IReleases.cs`), các record tương ứng và mô tả issue I5. Không chạy code rồi dán kết quả vào test.
2. **ID và tên test:**
   - `UR-<số>`: `UserRepositoryTests`
   - `SR-<số>`: `SessionRepositoryTests`
   - `SC-<số>`: `ScoreRepositoryTests`
   - `GH-<số>`: `GitHubReleasesTests`
   Mỗi test gắn `[Trait("Technique", ...)]`, `[Trait("Story", "I5")]`, `[Trait("Source", ...)]`.
3. **Finding:** nếu code sai so với Expected value và thuộc lỗi chủ ý, giữ test đỏ và gắn `[Trait("Finding", "F-xxx")]`. Không sửa test cho xanh.
4. **Cô lập:** mỗi test repository dùng một database PostgreSQL rỗng đã migrate riêng; mỗi test `GitHubReleases` dựng một `WireMockServer` cục bộ riêng và chặn mọi outbound request ngoài `https://api.github.com`. Không dùng `Thread.Sleep`.

## Tiêu chí đạt (Pass criteria)

- Mọi case trong bảng có ít nhất một test tương ứng, chạy tự động qua `Basil.slnx` bằng:
  - `dotnet build Basil.slnx -c Release`
  - `dotnet test tests/Infrastructure/Persistence -c Release --no-build`
  - `dotnet test tests/Infrastructure/Servers -c Release --no-build`
- Tất cả test xanh, trừ test gắn `Finding` (nếu có).

## 1. `UserRepository` (`tests/Infrastructure/Persistence`)

| ID | Technique | Đầu vào | Expected (nguồn) |
| --- | --- | --- | --- |
| UR-01 | EP | `CreateAsync` user `"Alice"` rồi `GetAsync` theo `Id` | Trả về bản ghi có `Name = "Alice"`, `Country = Country.Xx`, `Privileges = Default` (`identity-and-privileges.md`) |
| UR-02 | EP | `CreateAsync` user `"Alice"` rồi `GetByNameAsync("Alice")` | Tìm thấy đúng user vừa tạo (`identity-and-privileges.md`) |
| UR-03 | EP | `CreateAsync` user `"Alice"` rồi `GetByNameAsync("alice")` và `GetByNameAsync("ALICE")` | Đều tìm thấy đúng user (không phân biệt hoa thường) (`identity-and-privileges.md`) |
| UR-04 | EP | `CreateAsync` user `"Test User"` rồi `GetByNameAsync("test_user")` | Tìm thấy đúng user (khoảng trắng tương đương gạch dưới) (`identity-and-privileges.md`) |
| UR-05 | EP | `CreateAsync` user `"Alice"` rồi `CreateAsync` user `"alice"` | Ném `AlreadyExistsException` (`identity-and-privileges.md`) |

## 2. `SessionRepository` (`tests/Infrastructure/Persistence`)

| ID | Technique | Đầu vào | Expected (nguồn) |
| --- | --- | --- | --- |
| SR-01 | EP | `CreateAsync` một `SessionRecord` API đang mở rồi `GetAsync` | Trả về đủ `TokenHash`, `Type`, `User.Id`, `Fingerprint.Ip`, `StartedAt`, `LastActiveAt`, `Ended = null` (`SessionRecord.cs`) |
| SR-02 | EP | `CreateAsync` phiên đang mở rồi `FindOpenByTokenAsync` theo `Type` và `TokenHash` | Tìm thấy ngay phiên vừa tạo (`ISessionRepository.cs`) |
| SR-03 | EP | `CreateAsync` phiên đang mở rồi `FindOpenAsync` theo `User` và `Type` | Tìm thấy ngay phiên vừa tạo (`ISessionRepository.cs`) |

## 3. `ScoreRepository` (`tests/Infrastructure/Persistence`)

| ID | Technique | Đầu vào | Expected (nguồn) |
| --- | --- | --- | --- |
| SC-01 | EP | `CreateAsync` một `ScoreData` rồi `GetAsync` theo `Id` | Trả về nguyên vẹn toàn bộ trường điểm, hit counts, combo, `Grade`, `IsPassed`, `Timestamp` (`ScoreRecord.cs`) |
| SC-02 | EP | `CreateAsync` 1 điểm cho user rồi `ListAsync(new ScoreQuery(user), page)` | Trả về đúng 1 phần tử có `Id` khớp điểm vừa tạo (`IScoreRepository.cs`) |

## 4. `GitHubReleases` (`tests/Infrastructure/Servers`, WireMock.Net)

| ID | Technique | Đầu vào | Expected (nguồn) |
| --- | --- | --- | --- |
| GH-01 | EP | WireMock trả `200` `{"tag_name":"v1.2.3"}` khi nhận đúng `GET /repos/thnhmai06/osuBasil/releases/latest` kèm header `User-Agent: Basil-update-check` và `Accept: application/vnd.github+json` | Trả về `"v1.2.3"` (`IReleases.cs`) |
| GH-02 | BVA | `UpdateOptions.Source` có dấu `/` cuối (`https://github.com/octocat/hello-world/`), WireMock trả `200` `{"tag_name":"v2.0.0"}` | Request tới `/repos/octocat/hello-world/releases/latest` và trả về `"v2.0.0"` (`UpdateOptions.cs`) |
| GH-03 | BVA | WireMock trả `200` `{"tag_name":null}` | Trả về chuỗi rỗng `""` (`GitHubReleases.cs`) |
| GH-04 | EP | WireMock trả `403`, `404` hoặc `500` | Ném `HttpRequestException` với `StatusCode` tương ứng (`IReleases.cs`) |
| GH-05 | EP | WireMock trả `200` với thân không phải JSON hợp lệ | Ném `JsonException` (`GitHubReleases.cs`) |
| GH-06 | EP | WireMock trả `200` với JSON thiếu thuộc tính `tag_name` (`{"name":"Release 1.0"}`) | Ném `KeyNotFoundException` (`GitHubReleases.cs`) |
| GH-07 | ST | WireMock trì hoãn phản hồi 5s, caller hủy `CancellationToken` sau 50ms | Ném `OperationCanceledException` (`IReleases.cs`) |
| GH-08 | EP | Endpoint đích không lắng nghe (`127.0.0.1:1`, kết nối bị từ chối) | Ném `HttpRequestException` (`IReleases.cs`) |
