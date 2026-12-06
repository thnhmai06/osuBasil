# Thiết kế kiểm thử `Basil.Host.Rest.Tests`: Envelope, Error Shapes & OpenAPI

Tài liệu thiết kế test tích hợp cho `tests/Hosts/Rest`, lưu theo quy ước của [`README.md`](README.md) và [`docs/how-to/development/write-tests.md`](../../docs/how-to/development/write-tests.md).

## Quy tắc áp dụng

1. **Specification-first:** Toàn bộ Expected value suy diễn từ [Response envelope](../../docs/reference/servers/response-envelope.md), [Add an endpoint](../../docs/how-to/development/add-an-endpoint.md), [Sessions](../../docs/explanation/sessions/sessions.md) và hợp đồng OpenAPI sinh tại `GET /openapi/v1.json`.
2. **Cô lập môi trường:** Sử dụng `WebApplicationFactory<ServerOptions>` kết hợp `PostgresFixture` (`Testcontainers.PostgreSql` hoặc `BASIL_TEST_POSTGRES`). Mỗi test tạo một database PostgreSQL riêng, một `DataDirectory` tạm riêng và dùng `FakeTimeProvider` (không dùng `Thread.Sleep`).
3. **Đặt tên và trait:** Mỗi case có ID `RH-<số>`, hàm test mang mã `RH_<số>_<HànhVi>` và gắn `[Trait("Technique", ...)]`, `[Trait("Story", ...)]`, `[Trait("Source", ...)]`.
4. **Kiểm chứng dương (Positive control):** Các test từ chối quyền (`Denied` → `403`) đi kèm case người dùng có đủ quyền (`RH-15`); bộ so khớp schema OpenAPI (`ResponseSchema`) đi kèm các test dương/âm với dữ liệu viết tay (`RH-16`, `RH-17`).

## Tiêu chí đạt (Pass criteria)

- Mỗi mã lỗi HTTP (`400`, `401`, `403`, `404`, `409`, `422`) có ít nhất một test kiểm tra đầy đủ 7 trường của envelope (`success`, `code`, `message`, `data`, `meta`, `errors`, `timestamp`) và cấu trúc `errors: { code }`.
- Refusal `Denied` ánh xạ thành `403` (`privilegeDenied`); request không token hoặc token không hợp lệ trên route bảo vệ trả `401` (`unauthorized`).
- Response thực tế của các route chính khớp hoàn toàn với schema khai báo trong `GET /openapi/v1.json` (status, required fields, kiểu dữ liệu, không dư trường lạ, enum `errors.code`, định dạng `date-time`).
- Toàn bộ test chạy tự động bằng `dotnet test tests/Hosts/Rest -c Release --no-build --nologo -v q`.

## Bảng Test Cases

| ID | Nhóm | Đối tượng / Route | Đầu vào / Điều kiện | Expected value (nguồn spec) | Trait |
| --- | --- | --- | --- | --- | --- |
| `RH-00` | Isolation | `BasilRestFactory` | Khởi tạo host với `TestDatabase` | `DataPaths` trỏ vào `db.DataDirectory` và `AppContext.BaseDirectory` được khôi phục nguyên trạng (`write-tests.md`) | `Technique=EP`, `Story=RH-00`, `Source=write-tests.md` |
| `RH-01` | Envelope Success | `GET /health` | Host `api.basil.local`, không token | `200`, `success: true`, `code: 200`, `data: "healthy"`, `meta: null`, `errors: null`, `timestamp == Clock` (`response-envelope.md`) | `Technique=EP`, `Story=RH-01`, `Source=response-envelope.md` |
| `RH-02` | Envelope Created | `POST /v1/auth/login` | Tài khoản hợp lệ | `201`, `success: true`, `code: 201`, `data` có `token`, `userId`, `sessionId`, `expiresAt == Clock + 8h`; `meta: null`, `errors: null` (`response-envelope.md`, `sessions.md`) | `Technique=EP`, `Story=ACC-6`, `Source=response-envelope.md` |
| `RH-03` | Envelope Paged | `GET /v1/users?offset=0&limit=10` | Có Bearer token | `200`, `data` là mảng JSON, `meta: { offset: 0, limit: 10, hasNext: false }`, `errors: null` (`response-envelope.md`) | `Technique=EP`, `Story=RH-03`, `Source=response-envelope.md` |
| `RH-04` | Envelope Done | `POST /v1/auth/logout` | Có Bearer token hợp lệ | `200`, `data: null`, `meta: null`, `errors: null` (`response-envelope.md`) | `Technique=EP`, `Story=RH-04`, `Source=response-envelope.md` |
| `RH-05` | 401 No Token | `GET /v1/auth/session`, `GET /v1/users/1`, `POST /v1/rooms` | Không có header `Authorization` | `401`, `success: false`, `code: 401`, `data: null`, `meta: null`, `errors: { code: "unauthorized" }` (`response-envelope.md`) | `Technique=EP`, `Story=API-4`, `Source=response-envelope.md` |
| `RH-06` | 401 Bad Token | `GET /v1/auth/session` | `Bearer not-a-valid-token`, `Bearer `, `Basic ...` | `401`, `errors: { code: "unauthorized" }` (`response-envelope.md`) | `Technique=EP`, `Story=API-4`, `Source=response-envelope.md` |
| `RH-07` | 403 `Denied` | `POST /v1/rooms` | Caller chỉ có `Player \| Supporter` | `LobbyResult.Denied` → `403`, `errors: { code: "privilegeDenied" }` (`response-envelope.md`) | `Technique=DT`, `Story=TR-3`, `Source=response-envelope.md` |
| `RH-08` | 403 `Denied` | `POST /v1/users` | Caller chỉ có `Player \| Supporter` | `UserActionResult.Denied` → `403`, `errors: { code: "privilegeDenied" }` (`response-envelope.md`) | `Technique=DT`, `Story=RH-08`, `Source=response-envelope.md` |
| `RH-09` | 404 Not Found | `/v1/does-not-exist`, `/v1/users/999999`, `/v1/rooms/999999`, `/v1/matches/999999` | Route hoặc tài nguyên không tồn tại | `404`, `errors: { code: "notFound" }` (`response-envelope.md`) | `Technique=EP`, `Story=API-2`, `Source=response-envelope.md` |
| `RH-10` | 422 Path / Paging | `/v1/users/99999999999999`, `/v1/users?offset=-1`, `/v1/users?limit=101` | Tràn `int` hoặc biên paging không hợp lệ | `422`, `errors: { code: "invalid" }` (`response-envelope.md`) | `Technique=BVA`, `Story=RH-10`, `Source=response-envelope.md` |
| `RH-11` | 422 Body | `POST /v1/auth/login` | Body `{}` thiếu `username`/`password` | `422`, `errors: { code: "invalid" }` (`response-envelope.md`) | `Technique=EP`, `Story=RH-11`, `Source=response-envelope.md` |
| `RH-12` | 422 Domain Rule | `POST /v1/users` | Moderator tạo user với mật khẩu `< 8` ký tự | `422`, `errors: { code: "passwordTooShort" }` (`response-envelope.md`) | `Technique=BVA`, `Story=ACC-7`, `Source=response-envelope.md` |
| `RH-13` | 400 Malformed | `GET /v1/users?offset=notanint` | Tham số query sai kiểu | `400`, `errors: { code: "invalid" }` (`response-envelope.md`) | `Technique=EP`, `Story=RH-13`, `Source=response-envelope.md` |
| `RH-14` | 409 Conflict | `POST /v1/users` | Moderator tạo user trùng tên đã tồn tại | `409`, `errors: { code: "nameTaken" }` (`response-envelope.md`) | `Technique=EP`, `Story=RH-14`, `Source=response-envelope.md` |
| `RH-15` | Positive Control | `POST /v1/rooms`, `POST /v1/users` | Caller có quyền `Tournament` / `Moderator` | `201`, envelope thành công với `data` object (`add-an-endpoint.md`) | `Technique=DT`, `Story=RH-15`, `Source=add-an-endpoint.md` |
| `RH-16` | Schema Control | `ResponseSchema` | Payload hợp lệ vs thiếu field, sai kiểu, enum lạ, field thừa | Hợp lệ trả rỗng; mọi sai lệch cấu trúc đều báo lỗi (`response-envelope.md`) | `Technique=EP`, `Story=RH-16`, `Source=response-envelope.md` |
| `RH-17` | Schema Control | `ResponseSchema` | `anyOf` nullable, `allOf`, `format: date-time` | Hợp lệ trả rỗng; sai kiểu hoặc sai `date-time` báo lỗi (`response-envelope.md`) | `Technique=EP`, `Story=RH-17`, `Source=response-envelope.md` |
| `RH-18` | OpenAPI vs Runtime | `GET /openapi/v1.json` + các route chính (`/v1/auth/*`, `/v1/users`, `/v1/users/{id}`, `/v1/rooms`, `/v1/rooms/{id}`, `/v1/matches`, `/v1/matches/{id}`, `/v1/channels`, `/v1/beatmapsets`, `/v1/scores`, `/v1/version`) | Gọi runtime cả trường hợp thành công và lỗi (`200`, `201`, `401`, `403`, `404`, `409`, `422`) | Tài liệu OpenAPI khai báo đầy đủ status, `SuccessEnvelope`/`ErrorEnvelope`/`PageMeta`, và toàn bộ payload runtime khớp schema không có lỗi (`response-envelope.md`) | `Technique=EP`, `Story=RH-18`, `Source=response-envelope.md` |
| `RH-19` | Schema validator | `ResponseSchema.Errors` | Schema `allOf` gộp `$ref` và nhánh thêm `properties` | Property khai báo ở bất kỳ nhánh nào đều hợp lệ; property không khai báo hoặc sai kiểu bị báo | `Technique=EP`, `Story=RH-19`, `Source=response-envelope.md` |
| `RH-20` | Schema validator | `ResponseSchema.Errors` | `$ref` ngoài tài liệu hoặc không tìm thấy | Trả lỗi so sánh rõ ràng, không ném `NotSupportedException` | `Technique=EP`, `Story=RH-20`, `Source=response-envelope.md` |
