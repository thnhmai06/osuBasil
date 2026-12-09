# Phân công báo cáo và slide

Hạn chót: 12/12/2026. Mỗi người nhận trọn một số chương. Với mỗi chương, người đó viết cả phần báo cáo lẫn phần slide.

Tài liệu dùng chung:
- `OUTLINE.md`: dàn ý, các ý cần có và gợi ý viết cho từng mục.
- `README.md` trên branch `test-result`: nguồn duy nhất của số liệu, nhận xét và link minh chứng.

## Người làm

| Người | Đặc điểm | Chương | Số slide |
|---|---|---|--:|
| **A** | Làm tốt việc mô tả | 1. Tổng quan, 3. Tổ chức thực hiện, 5. Integration, slide tiêu đề, mẫu slide | 8 |
| **B** | Chịu đọc kỹ | 4. Unit | 5 |
| **C** | Làm đều tay | 6.1 – 6.3 System (chức năng), 7. Mutation | 5 |
| **D** | Ít thời gian, có model mạnh | 2. Bối cảnh, 6.4 System (phi chức năng), 8. Tổng kết | 7 |
| **Trưởng nhóm** | | Ghép bài, duyệt chéo, chốt bản cuối | — |

Lý do chia như vậy:
- A, B, C nhận những phần đã viết gần đủ trong README. Việc chính là chuyển sang văn báo cáo và dựng hình.
- D nhận những phần cần suy luận hoặc tổng hợp:
  - Bối cảnh: phải tóm tắt hai bài trước.
  - Phân tích điểm nghẽn hiệu năng.
  - Tổng kết: phải nối kết quả của cả 5 loại kiểm thử.

  Mỗi phần chỉ cần vài lượt prompt có ngữ cảnh tốt, nên hợp với người ít thời gian nhưng có model mạnh.

## Quy ước chung (cả 4 người)

1. **Số liệu.** Chỉ lấy số liệu từ README trên branch `test-result`. Không chạy lại, không làm tròn khác đi. Thấy số nào lệch thì báo trưởng nhóm, không tự sửa.
2. **Tiêu đề.** Mục chỉ có tên, không kèm giải thích trên cùng dòng (`Kết quả`, không viết `Kết quả: 959 test`).
3. **Nhận xét.** Đặt ngay dưới bảng hoặc hình sinh ra nó. Viết khẳng định, có số cụ thể.
4. **Minh chứng.** Mỗi kết luận có link tới issue, PR, file thiết kế hoặc file kết quả. Link đã có sẵn trong README, chép nguyên sang.
5. **Dùng AI.** Đưa cho model ba thứ: `OUTLINE.md`, mục README tương ứng và quy ước này. Bản model viết ra phải được đối chiếu lại số liệu từng dòng trước khi nộp.
6. **Slide.** Dùng mẫu của A. Mỗi slide một ý chính, có một bảng hoặc một hình. Chữ tối đa 6 dòng.
7. **Nộp bài.** Báo cáo nộp dạng `report/<số chương>-<tên>.md`, ví dụ `report/04-unit.md`. Slide làm thẳng trong file slide chung, đúng vị trí của chương mình.

## Lịch

| Ngày | Mốc |
|---|---|
| **09/12 (tối)** | Cả nhóm đọc `OUTLINE.md` và mục README của mình. A gửi mẫu slide. |
| **10/12 (trưa)** | A gửi sơ đồ kiến trúc và sơ đồ hạ tầng test. D gửi bảng tiêu chí đạt (mục 2.4). Đây là ba thứ người khác cần dùng lại. |
| **10/12 (tối)** | Mỗi người có bản nháp báo cáo phần mình. |
| **11/12 (trưa)** | Mỗi người có bản nháp slide phần mình. |
| **11/12 (tối)** | A, B, C nộp bản đủ. D bắt đầu viết chương 8 Tổng kết dựa trên các phần đã nộp. |
| **12/12 (sáng)** | D nộp chương 8. Trưởng nhóm ghép bài. Duyệt chéo: A ↔ B, C ↔ D. |
| **12/12 (chiều)** | Sửa theo góp ý, chốt bản cuối, tập trình bày. |

---

## A: Tổng quan, Tổ chức thực hiện, Integration

| Chương | Mục README | Hình phải làm |
|---|---|---|
| Slide tiêu đề, mẫu slide | — | Mẫu slide: màu, font, cách đặt bảng và hình |
| 1. Tổng quan | 2.1, 2.2 | Hình client osu! nối với Basil qua 6 endpoint; **sơ đồ kiến trúc các tầng** (dùng lại ở chương 4 và 5) |
| 3. Tổ chức thực hiện | 3.1 – 3.5, 4, 10 | Ảnh chụp Project 16 và một PR mẫu (thư mục `Testing/ Progress Screenshots/`); đồ thị phụ thuộc giữa các công việc; **sơ đồ hạ tầng test** (dùng lại ở chương 6) |
| 5. Integration | 6.1 – 6.5 | Sơ đồ bottom-up có đánh số thứ tự ghép |

Lưu ý:
- Hai sơ đồ in đậm ở trên có người khác chờ dùng. Phải gửi trước trưa 10/12.
- Ở mục 5.2, phải giải thích được vì sao chọn bottom-up mà không chọn top-down: không phải viết stub, và lịch phụ thuộc của kế hoạch đúng là thứ tự từ dưới lên.
- Ở mục 3.2, giải thích kỹ quy tắc #3: giữ test đỏ và gắn `Finding`. Đây là lý do CI trên `main` đỏ mà vẫn đúng.

## B: Unit

| Chương | Mục README | Hình phải làm |
|---|---|---|
| 4. Unit | 5.1 – 5.11 | Bảng 13 vùng black-box; một ví dụ cho mỗi kỹ thuật BVA, EP, DT; **CFG của `ProxyProtocol.TryParse`**; biểu đồ cột coverage của 4 project, có kẻ đường ngưỡng 80 và 70 |

Lưu ý:
- Phần khó nhất là ví dụ white-box. Đừng tự vẽ từ code. CFG, phép tính V(G), danh sách path và bảng def-use đã có sẵn trong [`design/U4-whitebox-irc-proxy.md`](design/U4-whitebox-irc-proxy.md), chỉ cần vẽ lại cho đẹp.
- Ví dụ black-box lấy trong [`design/black-box.md`](design/black-box.md):
  - BVA: dòng IRC dài 511, 512, 513 byte.
  - EP: `Md5Hash`.
  - DT: `UserAuthority.Covers`.
- Mục Finding kể kỹ 3 lỗi F-U2-06, F-U3-01, F-U2-03. Mỗi lỗi nói rõ kỹ thuật nào đã tìm ra nó.
- Domain thiếu 0.3 điểm line và 0.2 điểm branch so với ngưỡng. Ghi đúng như vậy, không làm tròn thành "đạt".

## C: System (chức năng) và Mutation

| Chương | Mục README | Hình phải làm |
|---|---|---|
| 6.1 – 6.3, phần chức năng của 6.5 – 6.8 | 7.1 – 7.6 | Sơ đồ 5 vai người dùng (dựa trên sơ đồ hạ tầng của A); một kịch bản Given/When/Then đặt cạnh test tương ứng; sequence diagram hai người chơi trong một phòng (S5) |
| 7. Mutation | 9.1 – 9.5 | Ví dụ một mutant (đổi `<` thành `<=`) và test diệt được nó; biểu đồ cột đôi baseline/final cho 4 project, kẻ đường 60% |

Lưu ý:
- Kịch bản mẫu lấy từ [`design/user-stories-scenarios.md`](design/user-stories-scenarios.md). Test tương ứng tìm trong `tests/Basil` theo trait `Story`.
- Mục 7.6 là điểm có giá trị nhất của chương Mutation: mutant còn sống tập trung đúng ở vùng có finding (`GameMods` ↔ F-U6-01/02; `PacketWriter` ↔ F-U3-01). Phải có mục này.
- Phần phi chức năng của chương 6 do D viết. C để chừa chỗ mục 6.4 và các dòng phi chức năng trong 6.5 – 6.8.

## D: Bối cảnh, System (phi chức năng), Tổng kết

| Chương | Mục README | Hình phải làm |
|---|---|---|
| 2. Bối cảnh | — (tài liệu bài LLM, `load-test-results.zip`) | Dòng thời gian ba bài; **bảng tiêu chí đạt** (gửi trước trưa 10/12) |
| 6.4, phần phi chức năng của 6.5 – 6.8 | 8.1 – 8.12 | Hình dạng tải theo thời gian của các loại chạy; biểu đồ CPU theo bậc (capacity); biểu đồ shed theo số CPU (scalability); biểu đồ CPU theo giờ (soak); so sánh p95 của DB với p95 của Stable |
| 8. Tổng kết | Tất cả | Bảng tiêu chí của 5 loại; bảng 10 finding; biểu đồ phân tán coverage–mutation |

Lưu ý:
- Chương 2: tóm tắt từ tài liệu thật của hai bài trước. Phần bài LLM cần tài liệu gốc, không để model tự nghĩ ra.
- Mục 8.4 Chuỗi ba bài phải trả lời lại câu hỏi đã đặt ở 2.1, và nói được bài học của bài LLM được áp dụng ở đây thế nào.
- Chương 8 chỉ viết sau khi A, B, C nộp bản đủ (tối 11/12). Số liệu tổng hợp phải khớp với các chương trước, không lấy thẳng từ README.

## Trưởng nhóm

- **09/12:** gửi file này, `OUTLINE.md` và link branch `test-result` cho cả nhóm. Tạo file slide chung, đánh sẵn vị trí cho từng chương.
- **10/12 – 11/12:** đôn đốc các mốc giao đồ (sơ đồ, bảng tiêu chí).
- **12/12:** ghép `report/*.md` thành một bản. Kiểm tra số liệu khớp giữa các chương, link mở được, tiêu đề đúng quy ước. Chốt slide.
