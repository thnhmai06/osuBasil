# Dàn ý báo cáo kiểm thử osuBasil

Đối tượng: báo cáo và slide của đợt kiểm thử toàn diện osuBasil (Project 16).

Mỗi mục trong dàn ý gồm bốn phần:
- **Mục đích**: mục này phải làm người đọc hiểu điều gì.
- **Nội dung**: các ý cần có, theo thứ tự.
- **Lấy số liệu ở đâu**: mục tương ứng trong `README.md` của branch `test-result` hoặc file minh chứng.
- **Gợi ý viết**: cách trình bày, bảng hoặc hình nên dùng, lỗi cần tránh.

Cuối mỗi chương có phần **Slide** để chuyển sang bản trình chiếu.

Quy ước chung cho cả bài:
- Mỗi kết luận đi kèm minh chứng: tên file, số liệu, hoặc link issue/PR. Đề bài yêu cầu "mỗi kết luận phải dựa trên cơ sở khách quan".
- Nhận xét đặt ngay sau bảng sinh ra nó. Không gom nhận xét về một chỗ, trừ chương Tổng kết.
- Viết khẳng định, dùng số cụ thể. Viết "944/944 test không gắn finding đều xanh", không viết "phần lớn test đều xanh".
- Thuật ngữ giữ tiếng Anh khi đó là tên kỹ thuật (BVA, EP, CFG, V(G), def-use, mutation score, p95). Lần đầu xuất hiện giải thích bằng tiếng Việt trong ngoặc.
- Mỗi chương kiểm thử dùng cùng một khung bảy mục (xem chương 4), để người đọc so sánh được giữa các loại.

---

## 1. Tổng quan

**Mục đích.** Người đọc không biết osu! vẫn hiểu Basil làm gì, gồm những phần nào, và vì sao kiểm thử nó là bài toán khó.

### 1.1. osuBasil
- **Nội dung:**
  - osu! là game nhịp điệu. Client osu! stable kết nối tới một server (Bancho) để đăng nhập, chơi nhiều người, chat và nộp điểm.
  - osuBasil là server thay thế cho Bancho, tập trung vào chơi nhiều người và giải đấu.
  - Basil khởi đầu từ bancho.py nhưng cố ý làm nhỏ hơn.
- **Gợi ý viết:**
  - Mở bằng một câu nói Basil là gì, không mở bằng lịch sử osu!.
  - Một hình minh họa client osu! kết nối tới Basil giúp người đọc hình dung ngay.

### 1.2. Chức năng
- **Nội dung:** tài khoản, phiên đăng nhập, quyền hạn (Owner, Moderator, Developer, Tournament, Supporter, Player), phòng thường và phòng giải đấu, chat và kênh, điểm và replay, beatmap và osu!direct, bot BasilBot (lệnh `!mp`).
- **Gợi ý viết:**
  - Dùng bảng hai cột "chức năng – ai dùng".
  - Bảng này là cầu nối sang 5 loại người dùng ở chương System. Nên giới thiệu luôn 5 loại người dùng ở đây: người chơi, moderator/admin, referee, spectator/tourney client, tool API.

### 1.3. Kiến trúc
- **Nội dung:** các tầng Shared → Protocol → Domain → Application → Infrastructure → Gateway → Host. Nêu vai trò từng tầng trong một dòng.
- **Lấy số liệu ở đâu:** README mục 2.1 (bảng tầng và project).
- **Gợi ý viết:**
  - Vẽ sơ đồ khối các tầng, mũi tên chỉ chiều phụ thuộc.
  - Sơ đồ này sẽ được dùng lại ở chương 4 (unit kiểm tra các tầng dưới cô lập) và chương 5 (integration ghép từ dưới lên). Nên vẽ một lần, tô màu khác nhau ở mỗi chương.

### 1.4. Endpoint
- **Nội dung:** Bancho HTTP polling, osu!web, REST, SSE, IRC (qua TLS và PROXY header từ nginx), CLI (XenoAtom).
- **Lấy số liệu ở đâu:** README mục 2.2.
- **Gợi ý viết:** bảng "endpoint – client dùng – đặc điểm". Nhấn mạnh một server phục vụ nhiều giao thức khác nhau cùng lúc, nên kiểm thử phải đi qua từng giao thức.

### 1.5. Thách thức kiểm thử
- **Nội dung:**
  - Năm đặc điểm: game (giao thức nhị phân riêng), backend, cơ sở dữ liệu PostgreSQL, container, tải đồng thời cao và real-time (SSE, polling).
  - Mỗi đặc điểm đòi hỏi một kỹ thuật kiểm thử riêng.
- **Gợi ý viết:** viết dạng "đặc điểm → thách thức kiểm thử → cách nhóm giải quyết (xem chương …)". Đoạn này cho thấy vì sao cần đủ unit, integration, system, performance và mutation.

**Slide (2):**
1. Basil là gì, kèm hình client ↔ server và 6 endpoint.
2. Sơ đồ kiến trúc các tầng, kèm 5 đặc điểm khó.

---

## 2. Bối cảnh

**Mục đích.** Đặt bài này vào chuỗi ba bài. Người đọc phải thấy vì sao sau hai bài trước, bước tiếp theo là kiểm thử toàn bộ một dự án lớn.

### 2.1. Vấn đề chung
- **Nội dung:**
  - Muốn biết code có đáp ứng đặc tả hay không thì cần test.
  - AI viết code ngày càng nhanh, nhưng test không theo kịp nên thường bị trì hoãn. Code càng nhiều mà test càng ít thì rủi ro càng lớn.
- **Gợi ý viết:**
  - Ngắn, hai đến ba câu. Đây là câu hỏi lớn xuyên suốt cả ba bài.
  - Nên kết thúc bằng một câu hỏi để dẫn sang 2.2.

### 2.2. Kiểm thử bằng LLM

Thời gian: 4 tuần trước. Câu hỏi: LLM có xây dựng test case tốt không?

- **Nội dung:** câu hỏi đặt ra, cách làm, kết luận chính của bài đó.
- **Lấy số liệu ở đâu:** báo cáo bài LLM của nhóm.
- **Gợi ý viết:**
  - Chỉ tóm tắt, không chép lại bài cũ.
  - Kết thúc bằng **bài học mang sang bài này**. LLM viết nháp được, nhưng expected value phải lấy từ đặc tả và người nhận việc phải tự đối chiếu.
  - Nói rõ bài học này đã thành quy tắc #2 ("expected value lấy từ spec, không chạy code rồi dán kết quả") và #6 ("dùng AI nhưng phải đưa `AGENTS.md` và tài liệu testing trước, người nhận việc chịu trách nhiệm kiểm tra lại") của bài này.

### 2.3. Kiểm thử phi chức năng

Thời gian: 3 tuần trước.

- **Nội dung:**
  - Nhóm chọn performance testing bằng NBomber.
  - Kết quả là bộ client giả lập, mô hình persona và ngưỡng SLO.
- **Lấy số liệu ở đâu:** `load-test-results.zip` (`.load/01-plan-and-environment.md`, `.load/02-results.md`, `.load/03-findings-and-hypotheses.md`), spec [`plans/spec/load-testing.md`](https://github.com/thnhmai06/osuBasil/blob/main/plans/spec/load-testing.md).
- **Gợi ý viết:**
  - Tóm tắt kết luận chính của bài trước.
  - Kết thúc bằng **những gì được tái sử dụng**: `Basil.Tests.Shared.Clients` (dùng lại cho system test), persona và `SloThresholds` (dùng lại cho PF1).
  - Ý quan trọng: bài này dùng chung client giữa system test và performance test, nên performance đo đúng những luồng đã được kiểm chứng là đúng chức năng.

### 2.4. Kiểm thử toàn diện

Thời gian: 30/11 – 13/12/2026 (bài này). Áp dụng toàn bộ quy trình kiểm thử cho một dự án lớn.

- **Nội dung:**
  - Đề bài: unit (đủ black-box và white-box), integration, system theo user story. Tự động hóa hoàn toàn, có tiêu chí đạt cho từng loại, có minh chứng. Thời gian 30/11 – 13/12/2026.
  - Phạm vi: toàn bộ Basil.
  - Loại trừ: phần hiển thị của CLI dashboard, và pp vì pp chỉ để hiển thị.
  - Mục tiêu đo chất lượng của chính bộ test bằng mutation testing.
- **Gợi ý viết:** kết thúc chương bằng bảng tiêu chí đạt của 5 loại (README mục 3.5). Mỗi chương sau sẽ quay lại đối chiếu với bảng này.

**Slide (2):**
1. Dòng thời gian ba bài: LLM → phi chức năng → toàn dự án, mỗi bài một câu hỏi và một bài học.
2. Đề bài, phạm vi và bảng tiêu chí đạt.

---

## 3. Tổ chức thực hiện

**Mục đích.** Người đọc thấy nhóm làm việc có quy trình, có kiểm soát, và mọi sản phẩm đều truy vết được.

### 3.1. Quản lý công việc
- **Nội dung:**
  - GitHub Project 16 với 19 công việc. Nhận item ở trạng thái Ready, tự gán, chuyển In progress, đổi draft thành issue.
  - Mỗi sản phẩm là một PR vào `develop`, liên kết với issue. Xong thì chuyển In review.
  - Mỗi người một việc tại một thời điểm, mỗi việc tối đa 24 giờ.
- **Lấy số liệu ở đâu:** README mục 3.1, bảng công việc có link issue/PR ở mục 3.3; ảnh chụp trong `Testing/ Progress Screenshots/`.
- **Gợi ý viết:**
  - Chèn ảnh chụp bảng Project 16 và một PR mẫu (ví dụ PR #27) làm minh chứng.
  - Vẽ sơ đồ trạng thái Ready → In progress → In review → Done.

### 3.2. Quy tắc chung
- **Nội dung:** 8 quy tắc (README mục 3.2). Nhấn mạnh quy tắc #3: test đỏ vì code sai spec thì giữ nguyên và gắn `Finding`, vì project đã được cố ý cấy lỗi.
- **Gợi ý viết:**
  - Bảng "quy tắc – mục đích".
  - Liên hệ ngược về bài LLM (quy tắc #2, #6).
  - Giải thích quy tắc #3 kỹ, vì nó là lý do CI trên `main` đỏ mà vẫn đúng.

### 3.3. Lịch thực hiện
- **Nội dung:** lịch theo ngày (02/12 – 07/12), ba việc chạy song song mỗi ngày, các phụ thuộc chính (I2 trước I4, I5, S2; U2–U6 trước M1).
- **Lấy số liệu ở đâu:** [`plan/basil-testing-plan.md`](plan/basil-testing-plan.md), README mục 3.3.
- **Gợi ý viết:**
  - Vẽ biểu đồ Gantt hoặc đồ thị phụ thuộc giữa các công việc.
  - Đồ thị này là bằng chứng cho hướng bottom-up ở chương 5, nên tô sẵn nhánh I1 → I2 → I4/I5 → S2.

### 3.4. Công cụ và hạ tầng
- **Nội dung:**
  - Bảng công cụ.
  - Các project test và loại kiểm thử tương ứng.
  - Bốn thành phần hạ tầng: `PostgresFixture` (mỗi test một database), `BasilHost` (server thật trong process, cổng ngẫu nhiên, `FakeTimeProvider`), `SimulatedEdgeFront` (thay nginx: TLS, `X-Real-IP`, PROXY), client giả lập.
- **Lấy số liệu ở đâu:** README mục 3.4, 4.1 – 4.5.
- **Gợi ý viết:** vẽ một sơ đồ: client giả lập → edge giả lập → BasilHost → PostgreSQL riêng. Sơ đồ này dùng lại ở chương 6 và 8.

### 3.5. Tự động hóa và CI
- **Nội dung:** job test (TRX, Cobertura, ReportGenerator), job `stryker`, job `nbomber`; kích hoạt khi nào; artifact gì.
- **Lấy số liệu ở đâu:** README mục 10, [`development.yml`](https://github.com/thnhmai06/osuBasil/blob/main/.github/workflows/development.yml).
- **Gợi ý viết:** đây là minh chứng cho yêu cầu "tự động hóa hoàn toàn". Nói rõ không bước nào cần thao tác tay. dotCover trong Rider chỉ là công cụ phụ để xem trên máy.

**Slide (2):**
1. Quy trình Project 16 → issue → PR, kèm ảnh chụp và 3 quy tắc quan trọng nhất (#2, #3, #6).
2. Lịch hoặc đồ thị phụ thuộc, kèm sơ đồ hạ tầng test.

---

## Khung chương kiểm thử

Áp dụng cho các chương 4 – 8, mỗi chương là trọn một loại kiểm thử.

| Mục | Câu hỏi mục này trả lời |
|---|---|
| x.1. Mục tiêu và tiêu chí đạt | Loại kiểm thử này kiểm tra gì? Thế nào là đạt? |
| x.2. Hướng tiếp cận | Dùng phương pháp nào? Vì sao chọn nó? |
| x.3. Quá trình thực hiện | Từng công việc làm gì, theo thứ tự thời gian (kèm issue, PR, tài liệu thiết kế)? |
| x.4. Cách chạy | Lệnh nào? Sinh ra artifact gì? |
| x.5. Kết quả | Số liệu là gì? Mỗi bảng nói lên điều gì? |
| x.6. Lỗi tìm được | Code sai spec ở đâu? |
| x.7. Đánh giá | Đạt hay chưa đạt? Minh chứng là gì? |

---

## 4. Unit testing

Thời gian: 02/12 – 06/12. Công việc: U1 → U6.


### 4.1. Mục tiêu và tiêu chí
- **Nội dung:**
  - Kiểm tra từng lớp và hàm của bốn project không phụ thuộc hạ tầng: Shared, Protocol.Irc, Protocol.Game.Stable, Domain.
  - Tiêu chí: 100% test không gắn finding pass; line ≥ 80% và branch ≥ 70% trên project đích; phủ đủ path theo V(G) và all-uses; đủ 5 kỹ thuật.
- **Gợi ý viết:** tô bốn project này trên sơ đồ kiến trúc ở chương 1.

### 4.2. Hướng tiếp cận
- **Nội dung:**
  - Black-box (BVA, EP, DT, chuyển trạng thái) thiết kế từ đặc tả.
  - White-box (CFT, DFT) thiết kế từ cấu trúc code.
  - Thứ tự: black-box làm nền chung → viết test theo vùng → white-box cho các hàm parse phức tạp → bổ sung nhánh theo coverage.
- **Lấy số liệu ở đâu:** README mục 5.1.
- **Gợi ý viết:** giải thích vì sao white-box chọn đúng các hàm parse dữ liệu mạng: mọi nhánh của chúng nhận đầu vào không tin cậy.

### 4.3. Quá trình thực hiện
Đi theo thứ tự công việc. Mỗi công việc ghi: làm gì, cách xây dựng, sản phẩm, link issue/PR/tài liệu.
- **U1 Bảng case black-box** ([#13](https://github.com/thnhmai06/osuBasil/issues/13), [PR #15](https://github.com/thnhmai06/osuBasil/pull/15), [`design/black-box.md`](design/black-box.md)):
  - 281 case BB trên 13 vùng; cách lấy biên, cách chia lớp, cách lập bảng quyết định; thứ tự ưu tiên nguồn spec.
  - Ngay khi thiết kế đã thấy 10 điểm code lệch spec.
  - **Gợi ý:** lấy một ví dụ đầy đủ cho mỗi kỹ thuật. BVA: dòng IRC 511/512/513 byte. EP: `Md5Hash`. DT: `UserAuthority.Covers` 6 × 6.
- **U2 Shared + IRC** ([#17](https://github.com/thnhmai06/osuBasil/issues/17), [PR #21](https://github.com/thnhmai06/osuBasil/pull/21)): `[Theory]` + `[InlineData]`, mỗi dòng dữ liệu là một case BB.
- **U3 Protocol osu! từ bancho.py** ([#26](https://github.com/thnhmai06/osuBasil/issues/26), [PR #27](https://github.com/thnhmai06/osuBasil/pull/27), [`design/protocol-bancho.md`](design/protocol-bancho.md)):
  - Chuyển 56 test cặp byte của `packets_test.py`, cùng `cho_test.py`.
  - **Gợi ý:** giải thích cách chuyển `parametrize` → `[Theory]`, và trait `Source` để truy vết về test gốc.
- **U4 White-box IRC + PROXY** ([#24](https://github.com/thnhmai06/osuBasil/issues/24), [PR #25](https://github.com/thnhmai06/osuBasil/pull/25), [`design/U4-whitebox-irc-proxy.md`](design/U4-whitebox-irc-proxy.md)) và **U5 White-box Login + Score** ([#30](https://github.com/thnhmai06/osuBasil/issues/30), [PR #31](https://github.com/thnhmai06/osuBasil/pull/31), [`design/U5-whitebox-login-score.md`](design/U5-whitebox-login-score.md)):
  - Quy trình 6 bước: CFG → V(G) hai công thức → path độc lập (ghi cạnh không khả thi) → test CFT → DFG và bảng def-use → bổ sung nhánh theo coverage.
  - **Gợi ý:** trình bày trọn một hàm làm ví dụ, nên chọn `ProxyProtocol.TryParse`. Gồm hình CFG, phép tính V(G), danh sách path, vài dòng def-use (`PP-DU-12`), test phủ tương ứng. Các hàm còn lại chỉ cần bảng V(G).
- **U6 Domain** ([#52](https://github.com/thnhmai06/osuBasil/issues/52), [PR #50](https://github.com/thnhmai06/osuBasil/pull/50), [`design/U6-domain-tests.md`](design/U6-domain-tests.md)): ma trận quyền, phiên với `FakeTimeProvider`, phòng, slot, referee, `GameMods` 4 mode, `Grade` và độ chính xác; đối chiếu luật NR-* và TR-* giữa Domain và system test.

### 4.4. Cách chạy
- **Nội dung:** lệnh `dotnet test` cho từng project, xuất TRX và Cobertura; ReportGenerator gộp; dotCover trong Rider để xem trên máy.
- **Gợi ý viết:** một khối lệnh ngắn là đủ.

### 4.5. Kết quả
- **Lấy số liệu ở đâu:** README mục 5.6 – 5.10.
- **Nội dung và gợi ý:**
  - **Kết quả chạy**: 959 test, 944 pass, 15 đỏ, cả 15 gắn finding. Rider cho cùng con số, là minh chứng chéo.
  - **Kỹ thuật**: bảng số lần gắn trait theo kỹ thuật. Giải thích vì sao EP và BVA chiếm đa số và vì sao DFT ít.
  - **V(G)**: bảng các hàm white-box. Liên hệ với Irc đạt 100% branch.
  - **Coverage**: bảng 4 project, ba thước đo (coverlet line, coverlet branch, dotCover). Nhận xét riêng từng project, đặc biệt Domain thiếu 0.3 và 0.2 điểm. Giải thích vì sao dotCover thấp hơn coverlet.
  - **Roslyn**: giải thích công cụ (đếm branch point theo cú pháp, ghép với Cobertura). Hai phương pháp độc lập cho cùng kết quả nên số liệu đáng tin.
  - Nên có biểu đồ cột coverage 4 project, kẻ đường ngưỡng 80/70.

### 4.6. Lỗi tìm được
- **Nội dung:** 9 finding (F-U2-01 … F-U6-02). Mỗi finding gồm hành vi sai, kỹ thuật đã tìm ra, mức ảnh hưởng.
- **Lấy số liệu ở đâu:** README mục 5.11; issue [#55](https://github.com/thnhmai06/osuBasil/issues/55), [#60](https://github.com/thnhmai06/osuBasil/issues/60).
- **Gợi ý viết:**
  - Chọn 2–3 finding tiêu biểu để kể kỹ: F-U2-06 (lỗi bảo mật SASL), F-U3-01 (pp > 65535 làm hỏng packet), F-U2-03 (off-by-one tìm nhờ BVA).
  - Nối mỗi finding với kỹ thuật đã tìm ra nó. Đây là bằng chứng rằng chọn kỹ thuật đúng thì tìm được lỗi thật.

### 4.7. Đánh giá
- **Nội dung:** bảng tiêu chí → đạt hay chưa → minh chứng. Đạt: tỷ lệ pass, 5 kỹ thuật, V(G), all-uses. Coverage đạt 3/4 project; Domain sát ngưỡng.

**Slide (5):**
1. Hướng tiếp cận: hình black-box / white-box, kèm 4 project đích.
2. U1: bảng 13 vùng (281 case), kèm một ví dụ BVA.
3. White-box: CFG của `ProxyProtocol.TryParse`, V(G), một đoạn bảng def-use.
4. Kết quả: 959/944/15, kèm biểu đồ coverage có ngưỡng.
5. Finding: 3 lỗi tiêu biểu, kèm kỹ thuật đã tìm ra.

---

## 5. Integration testing

Thời gian: 02/12 – 05/12. Công việc: I1 → I5.


### 5.1. Mục tiêu và tiêu chí
- **Nội dung:**
  - Kiểm tra các thành phần khi ghép với nhau và với PostgreSQL thật.
  - Tiêu chí: 100% pass trên container sạch, mỗi test một database, OpenAPI khớp response thật.

### 5.2. Hướng tiếp cận
- **Nội dung:**
  - Ghép từ tầng thấp nhất (schema, migration) → repository → REST host → toàn hệ thống.
  - Lý do: tầng dưới là nền của tầng trên; mọi thành phần đã có sẵn nên dùng thật, không cần stub; lịch phụ thuộc của kế hoạch chính là thứ tự bottom-up.
  - Chỉ thay hai thứ: dịch vụ ngoài (GitHub, thay bằng WireMock.Net) và đồng hồ (thay bằng `FakeTimeProvider`).
- **Lấy số liệu ở đâu:** README mục 6.1.
- **Gợi ý viết:**
  - Vẽ sơ đồ các tầng, đánh số thứ tự ghép.
  - So sánh ngắn với top-down (phải viết stub cho tầng dưới) để làm rõ vì sao không chọn.

### 5.3. Quá trình thực hiện
- **I1 Khung project test** ([#12](https://github.com/thnhmai06/osuBasil/issues/12), [PR #10](https://github.com/thnhmai06/osuBasil/pull/10)): các project test, package, `Directory.Build.props` biến mọi `*.Tests` thành project xUnit sẵn công cụ.
- **I2 PostgreSQL + migration** ([#18](https://github.com/thnhmai06/osuBasil/issues/18), [PR #20](https://github.com/thnhmai06/osuBasil/pull/20), [`design/I2-postgres-migration.md`](design/I2-postgres-migration.md)): `PostgresFixture`; MG_01 migrate mọi module trên database rỗng; MG_02 từ chối migration lạ (F-119).
- **I3 CI** ([#22](https://github.com/thnhmai06/osuBasil/issues/22), [PR #23](https://github.com/thnhmai06/osuBasil/pull/23)): workflow chạy từng project, xuất artifact.
- **I4 REST** ([#36](https://github.com/thnhmai06/osuBasil/issues/36), [PR #40](https://github.com/thnhmai06/osuBasil/pull/40), [`design/rest-host-envelope-openapi.md`](design/rest-host-envelope-openapi.md)): `BasilRestFactory`; envelope 7 trường; các mã lỗi; so OpenAPI với response thật.
- **I5 Repository + dịch vụ ngoài** ([#32](https://github.com/thnhmai06/osuBasil/issues/32), [PR #33](https://github.com/thnhmai06/osuBasil/pull/33), [`design/I5-repositories-and-external-clients.md`](design/I5-repositories-and-external-clients.md)): UR/SR/SC; GH-01..08 với WireMock.Net.
- **Gợi ý viết:** với I5, dùng bảng GH-01..08 để cho thấy integration cũng áp dụng BVA/EP/ST cho tình huống lỗi mạng.

### 5.4. Cách chạy
- **Nội dung:** cần Docker; Testcontainers tự khởi động PostgreSQL; biến `BASIL_TEST_POSTGRES` để dùng server có sẵn.

### 5.5. Kết quả
- **Nội dung:** 63/63 (REST 41, Persistence 12, Servers 10), thời gian chạy, coverage của Host.Rest, Persistence, Servers.
- **Lấy số liệu ở đâu:** README mục 6.5.
- **Gợi ý viết:** nhận xét về thời gian chạy (migration toàn bộ trong 9 giây; WireMock giúp không phụ thuộc mạng).

### 5.6. Lỗi tìm được
- **Nội dung:** không có test đỏ. Ghi rõ MG_02 xác nhận hành vi bảo vệ F-119 hoạt động đúng.

### 5.7. Đánh giá
- **Nội dung:** đạt cả ba tiêu chí, kèm minh chứng (TRX, test OpenAPI).

**Slide (3):**
1. Bottom-up: sơ đồ thứ tự ghép, kèm lý do.
2. Ba nhóm test: migration, repository + WireMock, REST + OpenAPI.
3. Kết quả 63/63, kèm coverage.

---

## 6. System testing

Thời gian: 02/12 – 07/12. Công việc: S1 → S6.

### 6.1. Mục tiêu và tiêu chí
- **Nội dung:** mỗi story trong 95 story có ít nhất một test, hoặc có lý do không tự động hóa được; story đỏ gắn đúng F-id.

### 6.2. Hướng tiếp cận
- **Nội dung:**
  - Black-box đầu-cuối theo user story.
  - Đóng vai 5 loại người dùng: client giả lập đi qua edge giả lập vào server thật.
  - Test chỉ quan sát những gì người dùng thấy được.
- **Gợi ý viết:** dùng lại sơ đồ hạ tầng ở chương 3, tô thêm các vai người dùng.

### 6.3. Quá trình thực hiện
- **S1 Kịch bản** ([#14](https://github.com/thnhmai06/osuBasil/issues/14), [PR #19](https://github.com/thnhmai06/osuBasil/pull/19), [`design/user-stories-scenarios.md`](design/user-stories-scenarios.md)): Given/When/Then cho 95 story; chia 5 loại người dùng; đánh dấu trạng thái; script ma trận đọc TRX.
  - **Gợi ý:** trích nguyên một kịch bản Given/When/Then mẫu, kèm test tương ứng.
- **S2 Hạ tầng** ([#28](https://github.com/thnhmai06/osuBasil/issues/28), [PR #29](https://github.com/thnhmai06/osuBasil/pull/29)): `BasilHost`, edge giả lập, client giả lập; test kết nối cho từng loại client.
- **S3 Đăng nhập và session** ([#35](https://github.com/thnhmai06/osuBasil/issues/35), [PR #39](https://github.com/thnhmai06/osuBasil/pull/39), [`design/account-stories.md`](design/account-stories.md)): đăng nhập qua 3 kênh; phiên bị thay sau 10 s, hết hạn sau 300 s và 8 h nhờ `FakeTimeProvider`.
- **S4 Quyền và chat** ([#43](https://github.com/thnhmai06/osuBasil/issues/43), [PR #46](https://github.com/thnhmai06/osuBasil/pull/46), [`design/privileges-chat-stories.md`](design/privileges-chat-stories.md)).
- **S5 Phòng thường và điểm** ([#45](https://github.com/thnhmai06/osuBasil/issues/45), [PR #47](https://github.com/thnhmai06/osuBasil/pull/47), [`design/S5-normal-rooms-and-scores.md`](design/S5-normal-rooms-and-scores.md)): hai client osu! chơi một round trọn vẹn.
- **S6 Story còn lại** ([#41](https://github.com/thnhmai06/osuBasil/issues/41), [PR #42](https://github.com/thnhmai06/osuBasil/pull/42), [`design/S6-remaining-stories.md`](design/S6-remaining-stories.md)): giải đấu, `!mp`, tourney client, spectate, osu!direct, API stream.
- **Gợi ý viết:** bảng "công việc – story – file test". Chọn một kịch bản nhiều người dùng (S5: hai người chơi, hoặc TR: referee + người chơi) và vẽ sequence diagram.

### 6.4. Cách chạy
- **Nội dung:** `dotnet test tests/Basil`; cần Docker cho PostgreSQL; script ma trận story đọc TRX.

### 6.5. Kết quả
- **Lấy số liệu ở đâu:** README mục 7.5 – 7.6.
- **Nội dung:**
  - Độ phủ 95/95 story theo 5 loại người dùng.
  - 170 test, 167 pass, 3 đỏ (F-S4-01).
  - Coverage các host.

### 6.6. Lỗi tìm được
- **Nội dung:** F-S4-01 (Owner không có Moderator bị chặn cấp quyền staff, trái với USR-10).

### 6.7. Đánh giá
- **Nội dung:** đạt: 95/95 story có test, 3 test đỏ đều gắn F-S4-01.

**Slide (3):**
1. Hướng tiếp cận: 5 loại người dùng, kèm sơ đồ đóng vai.
2. Từ story tới test: một kịch bản Given/When/Then mẫu và test tương ứng.
3. Kết quả: 95/95, 167/170, F-S4-01.

---

## 7. Mutation testing

Thời gian: 07/12. Công việc: M1.


### 7.1. Mục tiêu và tiêu chí
- **Nội dung:**
  - Đo chất lượng của chính bộ test unit: test có phát hiện được khi code sai không.
  - Tiêu chí: mutation score ≥ 60% trên project đích.
- **Gợi ý viết:** mở bằng câu hỏi "coverage cao có nghĩa là test tốt không?". Đây là cầu nối từ chương 4.

### 7.2. Hướng tiếp cận
- **Nội dung:** cơ chế mutant: đột biến code, chạy lại test, mutant bị diệt khi có test đỏ. Công thức score; covered score.
- **Gợi ý viết:** một ví dụ mutant cụ thể (đổi `<` thành `<=`) và test nào diệt được nó.

### 7.3. Quá trình thực hiện
M1: [#53](https://github.com/thnhmai06/osuBasil/issues/53), [PR #64](https://github.com/thnhmai06/osuBasil/pull/64), [`design/M1-mutation-testing.md`](design/M1-mutation-testing.md).
- **Nội dung:**
  - Cấu hình `stryker-config.json` (mtp; ngưỡng 80/60/50; phạm vi mutate của Domain).
  - Quy trình: baseline → đọc mutant còn sống → viết test `M1_*` (expected value vẫn lấy từ spec) → chạy lần cuối.
  - Phân loại mutant còn sống: tương đương (kèm ví dụ), không đáng diệt.

### 7.4. Cách chạy
- **Nội dung:** `dotnet stryker --test-runner mtp`; job `stryker` trên CI.

### 7.5. Kết quả
- **Nội dung:** bảng baseline → final; bảng cuối gồm Killed, Survived, NoCoverage và covered score.
- **Lấy số liệu ở đâu:** README mục 9.4 – 9.5.
- **Gợi ý viết:**
  - Biểu đồ cột đôi baseline/final cho 4 project, kẻ đường 60%.
  - Nhận xét: Game.Stable tăng nhờ phủ thêm code (NoCoverage 175 → 5); Domain tăng cả hai mặt; covered score ≥ 90% ở cả bốn project.

### 7.6. Liên hệ với finding
- **Nội dung:** mutant còn sống tập trung đúng ở vùng có finding (`GameMods` ↔ F-U6-01/02; `checked` ở `PacketWriter` ↔ F-U3-01).
- **Gợi ý viết:** đây là điểm phân tích có giá trị nhất của chương. Hai phương pháp độc lập cùng chỉ ra một vùng yếu.

### 7.7. Đánh giá
- **Nội dung:** đạt cả 4 project; thấp nhất là Shared 78.4%.

**Slide (2):**
1. Mutation hoạt động thế nào, kèm một ví dụ mutant.
2. Biểu đồ baseline → final, kèm liên hệ mutant còn sống ↔ finding.

---
## 8. Performance testing

Thời gian: 07/12 – 08/12. Công việc: PF1.

### 8.1. Mục tiêu và tiêu chí
- **Nội dung:** đạt `SloThresholds` (poll p95 ≤ 200 ms, submit p95 ≤ 1000 ms, getscores p95 ≤ 500 ms, REST p95 ≤ 300 ms, login p95 ≤ 2000 ms, CPU p95 ≤ 80%); smoke lỗi ≤ 1%.
- **Lấy số liệu ở đâu:** README mục 8.4.

### 8.2. Hướng tiếp cận
- **Nội dung:**
  - Kế thừa bộ NBomber từ bài phi chức năng 3 tuần trước.
  - Mô hình tải: 10 persona, đóng và mở; seed qua API công khai.
  - 7 loại chạy, mỗi loại có mục tiêu và hình dạng tải.
  - Cách chấm: SLO theo kênh, ngưỡng CPU, `DiagnosticsMonitor`, kiểm tra sau smoke, phân loại phản hồi refused/throttled/shed/error.
- **Lấy số liệu ở đâu:** README mục 8.1 – 8.4.
- **Gợi ý viết:** nói rõ phần nào mới so với bài trước: chạy trên phiên bản hiện tại, dùng chung client với system test.

### 8.3. Quá trình thực hiện
PF1: [#37](https://github.com/thnhmai06/osuBasil/issues/37), [PR #8](https://github.com/thnhmai06/osuBasil/pull/8) (PR đầu [#38](https://github.com/thnhmai06/osuBasil/pull/38) đóng).
- **Nội dung:** dựng persona và `WorkloadMix`; `Seeder`; chạy lần lượt smoke → load → stress/spike → capacity → scalability → soak; đọc `run-meta.json` để chấm.
- **Gợi ý viết:** biểu đồ hình dạng tải theo thời gian cho từng loại chạy.

### 8.4. Cách chạy
- **Nội dung:** `docker/loadtests/run-docker.sh run <test>` trên máy bench; môi trường máy đo; job `nbomber` trên CI.

### 8.5. Kết quả
- **Lấy số liệu ở đâu:** README mục 8.5 – 8.12.
- **Nội dung:** smoke → load → stress/spike → capacity → scalability → soak → điểm nghẽn. Mỗi nhóm một bảng và nhận xét riêng.
- **Gợi ý viết:**
  - Biểu đồ CPU theo bậc của capacity.
  - Biểu đồ shed theo số CPU của scalability.
  - Biểu đồ CPU theo giờ của soak.
  - Biểu đồ so sánh p95 DB với p95 Stable để chứng minh điểm nghẽn.

### 8.6. Lỗi tìm được
- **Nội dung:** độ trễ vượt SLO khi vượt tải thiết kế và trong soak; nguyên nhân là truy vấn cơ sở dữ liệu và hàng đợi event.

### 8.7. Đánh giá
- **Nội dung:** đạt ở tải thiết kế: smoke 0% lỗi, mọi lần chạy ≤ 1000 session đạt SLO. Trượt khi vượt tải thiết kế (load-2000, capacity, scalability) và trong soak.

**Slide (4):**
1. Mô hình tải: 10 persona và 7 loại chạy.
2. Kết quả: bảng các lần chạy, đánh dấu đạt hoặc trượt.
3. Capacity và scalability: hai biểu đồ.
4. Soak và điểm nghẽn: hai biểu đồ.

---


## 9. Tổng kết

**Mục đích.** Chương duy nhất được tổng hợp chéo giữa các loại kiểm thử.

### 9.1. Đối chiếu tiêu chí
- **Nội dung:** một bảng cho 5 loại: tiêu chí → kết quả → đạt hay chưa → mục minh chứng.

### 9.2. Finding
- **Nội dung:** bảng gộp 10 finding: loại kiểm thử, kỹ thuật, mức ảnh hưởng (bảo mật, dữ liệu, chức năng), issue nếu có.
- **Gợi ý viết:** nhóm theo mức ảnh hưởng. Nêu rằng cả 18 kết quả đỏ đều là lỗi thật của server.

### 9.3. Chất lượng bộ test
- **Nội dung:** ghép coverage với mutation. Coverage cho biết phần nào được chạy; mutation cho biết phần được chạy có được kiểm tra chặt hay không. Covered score ≥ 90% cho thấy assertion chặt.
- **Gợi ý viết:** biểu đồ phân tán, trục x là branch coverage, trục y là mutation score, mỗi điểm là một project.

### 9.4. Chuỗi ba bài
- **Nội dung:**
  - Bài LLM: quy tắc lấy expected value từ spec và con người kiểm tra lại là lý do 10 finding được giữ lại thay vì bị "sửa cho xanh".
  - Bài phi chức năng: hạ tầng được tái sử dụng thành system test.
  - Bài này: quy trình đầy đủ trên dự án thật.
- **Gợi ý viết:** quay lại câu hỏi ở mục 2.1 ("test không theo kịp code do AI viết") và trả lời bằng chính những gì nhóm đã làm.

### 9.5. Phần còn để mở
- **Nội dung:** 10 finding chờ sửa; coverage Domain; độ trễ ở tải cao và soak; mutant của Shared và Irc chưa phân loại.
- **Lấy số liệu ở đâu:** README mục 12.

### 9.6. Bài học
- **Nội dung:** thiết kế case trước khi viết test; tài liệu thiết kế làm minh chứng; trait để truy vết; một hạ tầng dùng chung cho system và performance; CI giữ đỏ có chủ đích.

**Slide (2):**
1. Bảng tiêu chí của 5 loại, kèm 10 finding.
2. Nhìn lại ba bài, kèm bài học.

---

## Phụ lục
- A. Cấu trúc branch `test-result` và ý nghĩa từng thư mục (README mục 11.1).
- B. Lệnh tái lập (README mục 11.2).
- C. Bảng 19 công việc kèm issue, PR, tài liệu thiết kế (README mục 3.3).
- D. Ma trận story → test → kết quả → F-id (chạy `design/trx-story-matrix.ps1` trên `raw-ci-local/trx/Basil.Tests.trx`).

## Tổng số slide

| Phần | Số slide |
|---|--:|
| Tiêu đề | 1 |
| 1. Tổng quan Basil | 2 |
| 2. Bối cảnh | 2 |
| 3. Tổ chức thực hiện | 2 |
| 4. Unit | 5 |
| 5. Integration | 3 |
| 6. System | 3 |
| 7. Mutation | 2 |
| 8. Performance | 4 |
| 9. Tổng kết | 2 |
| **Tổng** | **26** |
