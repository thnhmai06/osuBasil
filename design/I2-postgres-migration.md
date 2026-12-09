# I2 - Thiết kế kiểm thử PostgreSQL và migration

Tài liệu thiết kế cho issue **#18 - I2: PostgreSQL và migration**, lưu theo quy ước của [`README.md`](README.md) và [`docs/for-developers/testing.md`](../../docs/for-developers/testing.md).

## Quy tắc áp dụng

1. **Specification-first:** Expected value lấy từ `docs/for-developers/database.md` (mục *What is stored*, *Migrations*, *Invariants*), mô tả issue #18 và `plans/review/release-1.0.md` (dòng `tests/Infrastructure/Shared`). Không chạy code rồi dán kết quả vào test.
2. **ID và tên test:** mỗi case có ID `MG-<số>` (migration). Tên hàm test theo mẫu `MG_<số>_<HànhVi>`, gắn `[Trait("Technique", ...)]`, `[Trait("Story", "I2")]`, `[Trait("Source", ...)]`.
3. **Finding:** nếu code sai so với Expected value và thuộc lỗi chủ ý, giữ test đỏ và gắn `[Trait("Finding", "F-xxx")]`. Không sửa test cho xanh.
4. **Cô lập:** mỗi test có database riêng và thư mục `Data/` tạm riêng. Không dùng `Thread.Sleep`.

## Tiêu chí đạt (Pass criteria)

- Mọi case trong bảng có ít nhất một test tương ứng, chạy tự động bằng `dotnet test tests/Infrastructure/Persistence`.
- Tất cả test xanh, trừ test gắn `Finding` (được phép đỏ, phải ghi lại trong báo cáo).
- Minh chứng: file kết quả chạy test (`.trx` hoặc log) lưu cho báo cáo.

## 1. Fixture PostgreSQL (`tests/Support`)

Fixture không có test riêng: nó được kiểm chứng gián tiếp qua mọi test ở mục 2 và 3, vì mỗi test tự tạo một database rỗng riêng và thư mục `Data/` tạm riêng (`testing.md`). Phạm vi của I2 chỉ gồm migration và F-119 theo mô tả issue #18.

## 2. Migration trên database rỗng (`tests/Infrastructure/Persistence`)

Thứ tự theo khóa ngoại (`database.md`): Users, Sessions, Rulesets (không có bảng), Beatmaps, Content, Shared, Scores, Multiplayer, Chat. Mỗi module ghi lịch sử vào `__ef_migrations_<module>`.

| ID | Technique | Đầu vào | Expected (nguồn) |
| --- | --- | --- | --- |
| MG-01 | EP | Migrate toàn bộ module theo đúng thứ tự trên database rỗng, rồi kiểm tra bảng của từng module | Hoàn tất không lỗi (issue #18); Users: `users`, `relationships`, `moderation_log`; Sessions: `credentials`, `sessions`; Beatmaps: `beatmapsets`, `beatmaps`; Content: `menu_banners`; Shared: `settings` (chỉ Shared tạo); Scores: `scores`, `user_stats`; Multiplayer: `matches`, `rounds`, `match_events`, `round_scores`; Chat: `channels` (`database.md`) |

## 3. Khởi động bị từ chối khi DB có migration lạ (F-119)

| ID | Technique | Đầu vào | Expected (nguồn) |
| --- | --- | --- | --- |
| MG-02 | ST | Database đã migrate đủ, thêm bản ghi migration có tên không tồn tại vào `__ef_migrations_users`, rồi chạy migrator | Bị từ chối (ném `InvalidOperationException`); nội dung message là chẩn đoán nội bộ nên không assert (issue #18, `release-1.0.md`) |

> Phạm vi chỉ gồm những gì issue #18 yêu cầu. Các case ngoài phạm vi (chạy lại lần hai, sai thứ tự, xóa dây chuyền, extension) đã bỏ.
