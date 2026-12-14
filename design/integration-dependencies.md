# Phụ thuộc giữa các module và độ phủ tích hợp

Ghi chú này đi kèm chương 5 của báo cáo (`.report/sections/05-integration.tex`). Nó ghi lại kết quả phân tích phụ thuộc giữa
các module của osuBasil tại commit `d7e529fa4` và chỉ ra những điểm tích hợp chưa có test. Mọi kết luận đến từ việc đọc mã
nguồn và mã test; không có test nào được chạy thêm để lập ghi chú này.

## 1. Phân tích phụ thuộc

Năm loại cạnh được thu thập: tham chiếu project lúc biên dịch (C), sự kiện (E), request Mediator (R), port qua DI (P) và
khóa ngoại trong cơ sở dữ liệu (D), cùng các hệ thống ngoài.

- 12 module Application xếp thành 8 mức. Mức 0: Content, Rulesets. Mức 1: Users, Beatmaps. Mức 2: Sessions. Mức 3: Scores,
  Anticheat, Diagnostics. Mức 4: Multiplayer. Mức 5: Chat. Mức 6: Servers. Mức 7: Bot.
- 34 cạnh lúc biên dịch, không có chu trình. Users có fan-in lớn nhất (8), Sessions 7. Servers và Bot có fan-out lớn nhất (8).
- Lúc chạy có năm cặp gọi ngược chiều với đồ thị biên dịch: Multiplayer và Scores, Beatmaps và Rulesets, Scores và Rulesets,
  Multiplayer và Bot, Sessions và Users. Ví dụ `StartRoomCountdown`, `CancelRoomCountdown`, `HasRoomCountdown` khai báo ở
  Multiplayer nhưng xử lý ở `Infrastructure.Bot`; thiếu đăng ký Bot thì chỉ lỗi lúc chạy.
- Hệ thống ngoài: một database PostgreSQL, mỗi module một `DbContext`, khóa ngoại liên module từ Sessions, Scores, Multiplayer
  tới `users` và từ Multiplayer tới `scores`, không có giao dịch liên module; thư mục `Data/` và `Cache/`; API GitHub
  releases (HTTP ra ngoài duy nhất); `TimeProvider`.

Hình và bảng chi tiết nằm ở mục 5.2 của báo cáo.

## 2. Điểm tích hợp và mức kiểm thử

Phân tích cho ra 30 điểm tích hợp (IP-01 đến IP-30). Quy tắc chọn mức: rủi ro nằm ở chỗ ghép và kiểm được không cần client
giả lập (schema, khóa ngoại, migration, repository, HTTP ra ngoài, lắp ráp DI, hợp đồng REST) thì kiểm thử tích hợp; rủi ro ở
thứ tự sự kiện, quyền của bot, luồng chat và phòng chơi thì kiểm thử hệ thống.

| Mức | Số điểm | Điểm |
|---|--:|---|
| Có test tích hợp | 7 | IP-20, 21, 24, 27, 28, 29, 30 |
| Chỉ có test hệ thống | 15 | IP-01, 02, 03, 05, 07, 08, 10, 16, 17, 18, 19, 22, 23, 25, 26 |
| Chưa có test | 8 | IP-04, 06, 09, 11, 12, 13, 14, 15 |

IP-24 và IP-27 chỉ được phủ tích hợp qua REST host (Sessions, Users, Multiplayer); các host Stable, IRC, CLI và các nhánh
còn lại của Servers chỉ có test hệ thống.

## 3. Điểm tích hợp chưa có test

| Điểm | Chỗ ghép | Loại | Rủi ro chưa được kiểm | Bằng chứng trong mã nguồn |
|---|---|---|---|---|
| IP-04 | Sessions, lưu phiên | E | `SessionClosed` được `SessionEndHandler` lưu; lỗi chỉ được ghi log và đếm (`UpdateFailures`), dòng phiên có thể vẫn mở | `Infrastructure.Sessions/Handlers/SessionEndHandler.cs` |
| IP-06 | Multiplayer → Bot | E | Sự kiện phòng sinh thông báo của BasilBot và hủy đếm ngược; announcer lỗi bị nuốt | `Infrastructure.Bot/Handlers/AnnounceRoundDecided.cs`, `CancelCountdownOnRoundStarted.cs` |
| IP-09 | Multiplayer → Bot | R | Request đếm ngược khai báo ở Multiplayer, xử lý ở Bot; thiếu handler chỉ lỗi lúc chạy | `Infrastructure.Bot/Handlers/StartRoomCountdownHandler.cs` |
| IP-11 | Anticheat → Bot | E | `AnticheatPlayerFlagged` được thông báo vào kênh staff | `Infrastructure.Bot/Handlers/AnticheatAnnouncer.cs` |
| IP-12 | Host.Stable → Anticheat | R | `ReportClientFlags` từ route web của client | `Host.Stable/Web/OsuWebRoutes.cs` |
| IP-13 | Scores → Multiplayer | E | `ScoreSubmitted` (điểm đã lưu) được áp vào vòng đấu đang chạy | `Infrastructure.Multiplayer/Handlers/ScoreHandler.cs` |
| IP-14 | Multiplayer → Scores | D | `round_scores.ScoreId` là khóa ngoại tới `scores` qua hai `DbContext`, không có giao dịch chung; `MG_01` chỉ kiểm tra bảng tồn tại | `Infrastructure.Multiplayer/Persistence/EfRoundScoreRepository.cs`, `RoundScoreRow.cs` |
| IP-15 | Scores → Multiplayer | P | `IScoreBeatmapAcceptance` do `Lobby` cài đặt cho phép phòng nhận điểm của beatmap server không có | `Application.Scores/Objects/ScoreSubmitter.cs`, `Application.Multiplayer/Registry/Lobby.cs` |

Theo cạnh lúc biên dịch: Anticheat → Sessions, Anticheat → Users, Bot → Anticheat, Bot → Scores và Servers → Anticheat không
có test nào ở mức nào. Multiplayer → Scores, Bot → Beatmaps và Bot → Servers chưa tìm thấy test.

## 4. Phủ mỏng

- `RH_18_OpenApi_MatchesRuntimeResponsesForPrimaryRoutes` gọi khoảng 40 route nhưng phần lớn trả danh sách rỗng, nên các cạnh
  Servers → Beatmaps, Chat, Scores chỉ được kiểm hình dạng phản hồi.
- `MG_01_MigrateAsync_CreatesEveryModuleTablesOnEmptyDatabase` chỉ kiểm tra bảng của Beatmaps, Chat, Content và Multiplayer
  tồn tại; các module này không có test repository.
- `NR_6_Full_Match_Lifecycle_Ready_Start_Score_And_Complete` gửi score frame trong trận nhưng không kiểm tra điểm được lưu thành
  round score.

## 5. Test đề xuất bổ sung

1. Test repository cho `round_scores` (IP-14): tạo điểm bằng `ScoreRepository`, ghi dòng round bằng `EfRoundScoreRepository`,
   đọc lại bằng `GetManyAsync` và khẳng định việc xóa điểm bị khóa ngoại chặn.
2. Test hệ thống cho Anticheat (IP-11, IP-12): `ReportClientFlags` dẫn tới `AnticheatPlayerFlagged` và thông báo của bot trong
   kênh staff.
3. Test lắp ráp container (IP-09, IP-28): mọi request đã khai báo đều có handler được đăng ký, để bắt lỗi thiếu
   `Add<Module>Infrastructure()` lúc test thay vì lúc chạy.
4. Chạy lại `RH_18` trên dữ liệu đã seed cho Servers → Beatmaps và Scores, để chuyển từ kiểm tra hình dạng sang kiểm tra phụ
   thuộc vào dữ liệu.

## 6. Giới hạn

- Mức của từng điểm được xếp bằng cách đọc mã test, không chạy test.
- IP-13, IP-15, Bot → Beatmaps và Bot → Servers được ghi là chưa tìm thấy test sau khi tìm trong `tests/Basil`; chưa chứng minh
  là không có.
- Quét request chỉ bắt `Send(new X(...))` trên cùng một dòng; các feed sự kiện generic `TEvent` của Host.Rest và Host.Stable
  chưa được phân giải thành sự kiện cụ thể.
