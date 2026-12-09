# Kết quả test Project 16 (osuBasil testing plan)

Chạy lại ngày 09/12/2026 trên `main` @ d7e529fa4 (Release, local, Docker cho PostgreSQL). `coverage-rider/` và `test-cases/` là kết quả Rider/dotCover có sẵn (bạn đã đổi tên), giữ nguyên.

| Thư mục / file | Nội dung |
|---|---|
| `test-results-summary.md` | Tổng/pass/fail từng project + danh sách test đỏ (đỏ = finding, không sửa cho xanh) |
| `raw-ci-local/trx/` | TRX + console log từng project test |
| `raw-ci-local/coverage/` | Cobertura (line + branch) từng project, từ coverlet |
| `coverage-html/` | ReportGenerator: HTML gộp 8 project, `SummaryGithub.md`, `Summary.json` |
| `coverage-roslyn/` | **Roslyn**: branch point cú pháp + V(G) từng member, ghép với Cobertura. `branch-coverage-report.md`, `.csv`, `.json` (kèm dòng nhánh chưa phủ) |
| `mutation/` | Stryker.NET mới nhất từ branch `origin/mutation-results` (3a5ac21e0): `baseline/` và `final/` của Domain, Game.Stable, Irc, Shared (PR #64), HTML + JSON |
| `performance/` | NBomber mới nhất từ branch `origin/perf-results` (b1f94f527, commit d83212dc4): smoke, load-500/1000/2000, stress, spike, capacity, scalability-1cpu/2cpu, soak 6h; mỗi folder có `.md`, `run-meta.json`, `server-summary.json` |
| `design/` | Bảng thiết kế trong `tests/Design/` (case BB, CFG/DFG, ma trận story) |

## Số liệu chính
- Test: 1192 chạy, 18 đỏ (Domain 2, Game.Stable 2, Irc 4, Shared 7, Basil.Tests 3). Chi tiết ở `test-results-summary.md`.
- Coverage gộp 8 project (coverlet): line 44.7% (21666/48364), branch 27.4% (6125/22277). Mẫu số là toàn bộ `src/`, nên thấp hơn nhiều so với project đích.
- Mutation score (từ branch `mutation-results`, bản final): Domain 92.7%, Game.Stable 89.1%, Irc 93.3%, Shared 78.4%. Tiêu chí ≥ 60%.
- Roslyn, số đã gộp mọi project test: Domain line 61.2% / branch 45.9%; Shared 65.7% / 38.4%; Protocol.Irc 51.6% / 43.5%; Protocol.Game.Stable 77.1% / 63.8%.

## Lưu ý
- Tiêu chí Unit của plan: branch ≥ 70% trên project đích. Theo số trên, Domain, Shared, Irc đang dưới ngưỡng; chi tiết nhánh thiếu ở `coverage-roslyn/branch-coverage-report.md`.
- "Roslyn" ở đây = phân tích cú pháp bằng Microsoft.CodeAnalysis, còn hit/miss lấy từ coverlet (IL). Branch point cú pháp không bằng 1-1 với branch của IL nên hai số có thể lệch. Không đếm nhánh trong lambda.
- Cobertura gộp theo max hits giữa các project; file Migrations bị bỏ.
- NBomber không chạy lại; dữ liệu performance lấy từ branch `perf-results`.
- Công cụ Roslyn nằm ở scratchpad phiên này, chưa đưa vào repo.

## Dữ liệu mutation và performance
Đã thay bản cũ bằng dữ liệu mới nhất từ hai branch kết quả. Nguồn cũ vẫn còn ở `Testing/load-test-results.zip`, `~/basil-load` và `tests/*/StrykerOutput`.

Mutation score (Killed+Timeout / hợp lệ), baseline → final: Domain 61.4 → 92.7; Game.Stable 53.5 → 89.1; Irc 93.3 → 93.3; Shared 78.4 → 78.4. Đạt ≥ 60%.

Performance (máy i7-11370H, 4 core, server và load generator cùng máy Docker): smoke, load-500, load-1000 đạt 0 threshold hỏng; load-2000 (4), capacity (8), scalability-1cpu (20), scalability-2cpu (17), soak 6h (17) có threshold hỏng. Không có log thô server/nginx trong branch này.
