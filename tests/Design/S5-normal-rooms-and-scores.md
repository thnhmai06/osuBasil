# Thiết kế kiểm thử S5 — Phòng thường (`NR`) & Nộp điểm / Leaderboard (`SCORE`)

- **Nhánh:** `test/s5-normal-rooms-and-scores`
- **Phạm vi story:** `NR-1`..`NR-9` (Phòng thường multiplayer) và `SCORE-1`..`SCORE-5` (Nộp điểm, replay, leaderboard, thống kê)
- **Nguồn đặc tả:**
  - `docs/user-stories.md` (trước commit `d811eba05`, đối chiếu qua `git show d811eba05^:docs/user-stories.md`)
  - `tests/Design/user-stories-scenarios.md`
  - Giao thức osu! stable (`Basil.Protocol.Game.Stable`, `Basil.Host.Stable`)
  - Kịch bản tích hợp `bancho.py/tests/integration/domains/osu_test.py`
- **Tệp kiểm thử mục tiêu:**
  - `tests/Basil/Stories/NormalRoomTests.cs`
  - `tests/Basil/Stories/ScoreSubmissionStoryTests.cs`

---

## 1. Ma trận ca kiểm thử — Nhóm Phòng thường (`NR-1` .. `NR-9`)

| Story | Tên ca kiểm thử | Kỹ thuật | Kịch bản (Given / When / Then) |
| --- | --- | --- | --- |
| `NR-1` | `NR_1_Player_Creates_Normal_Room_And_Is_Seated_As_Host` | Scenario | Player A vào lobby (`JoinLobby`), gửi `CreateMatch`; nhận `MatchJoined` với A là `HostId`, phòng xuất hiện trong danh sách lobby (`RoomUpdated`). |
| `NR-1` | `NR_1_Player_Cannot_Hold_Two_Rooms_At_Once` | EP | Player A đã ở trong một phòng, tiếp tục gửi `CreateMatch` tạo phòng thứ hai; bị từ chối (`MatchJoinFailed`) và vẫn giữ nguyên phòng cũ. |
| `NR-2` | `NR_2_Player_Joins_Public_And_Password_Protected_Room` | EP | Phòng có mật khẩu: Player B gửi `JoinMatch` sai mật khẩu -> `MatchJoinFailed`; gửi đúng mật khẩu -> `MatchJoined` và A nhận `RoomUpdated` có B trong slot. |
| `NR-3` | `NR_3_Host_Changes_Settings_Map_Size_And_Mods_With_Freemod_Off_And_On` | DT | Host đổi tên phòng, beatmap, kích thước phòng (`size`), team mode, win condition, mật khẩu, lock slot (`MatchLock`). Khi `FreeMods = false`, mods host áp cho cả phòng; khi `FreeMods = true`, speed-changing mods (`DT`/`HT`) thuộc phòng, mods khác thuộc slot host. |
| `NR-4` | `NR_4_Player_Changes_Own_Mods_Respects_Freemod_And_Blocks_Speed_Mods` | EP | Khi `FreeMods = true`: Player B đổi mods hợp lệ (`HD`/`HR`) -> cập nhật slot B; gửi kèm `DT`/`HT` -> speed mod bị loại khỏi slot B. Khi `FreeMods = false`: B gửi `MatchChangeMods` -> bị bỏ qua. |
| `NR-5` | `NR_5_Host_Runs_Mp_Commands_In_Multiplayer_And_Refuses_Ref_Commands` | EP | Host gửi các lệnh `!mp` hợp lệ (`!mp settings`, `!mp map`, `!mp mods`, `!mp size`, ...) trong `#multiplayer` -> thực thi và `BasilBot` phản hồi; gửi `!mp addref` / `!mp listrefs` -> bị từ chối vì là phòng thường. |
| `NR-6` | `NR_6_Full_Match_Lifecycle_And_Host_Room_Management` | StateTransition | Hai client A (Host) và B: cùng `MatchReady` -> A gửi `MatchStart` (`MatchStarted`) -> cả hai gửi `MatchLoadComplete` (`MatchAllPlayersLoaded`) -> gửi `MatchScoreUpdate` -> `MatchComplete` (`MatchCompleted`). Kiểm tra các thao tác quản lý phòng của Host: move slot, kick, ban, invite, lock, chuyển host (`MatchTransferHost`) và đóng phòng (`!mp close` -> `RoomDisposed`). |
| `NR-7` | `NR_7_Multiplayer_Chat_Is_Delivered_Only_To_Room_Members` | EP | A và B ở trong phòng, C ở ngoài phòng (trong `#lobby`). A gửi tin nhắn vào `#multiplayer` -> chỉ A và B nhận `MessageReceived`, C không nhận được. |
| `NR-8` | `NR_8_Room_Is_Disposed_Immediately_When_Last_Player_Leaves` | StateTransition | Phòng có A và B: A rời trước -> phòng chuyển host sang B và vẫn mở; B rời nốt -> phòng đóng ngay lập tức (`RoomDisposed`) và biến mất khỏi lobby. |
| `NR-9` | `NR_9_Normal_Room_Is_Invisible_To_Rest_Api_And_Tourney_Client` | EP | Phòng thường đang mở với `RoomId`: gọi REST `GET /v1/rooms/{id}` và `GET /v1/matches/{id}` -> trả về `404 Not Found`; tài khoản `Tournament` dùng `TournamentMatchInfoRequest(roomId)` -> không tìm thấy. |

---

## 2. Ma trận ca kiểm thử — Nhóm Nộp điểm & Leaderboard (`SCORE-1` .. `SCORE-5`)

| Story | Tên ca kiểm thử | Kỹ thuật | Kịch bản (Given / When / Then) |
| --- | --- | --- | --- |
| `SCORE-1` | `SCORE_1_Player_Submits_Solo_Score_With_Replay_And_Downloads_Replay` | Scenario | Nạp beatmap Ranked vào server -> Player đăng nhập `StableClient`, nộp `PlayedScore` + dữ liệu replay qua `osu-submit-modular-selector.php` -> phản hồi chứa chart hợp lệ; tải lại replay qua `osu-getreplay.php` -> khớp dữ liệu đã nộp. |
| `SCORE-1` | `SCORE_1_Multiplayer_Round_Players_Submit_Scores_And_Persist` | Scenario | Hai người chơi hoàn thành ván trong phòng thường và cùng nộp `PlayedScore` lên `osu-submit-modular-selector.php` -> cả hai điểm đều được lưu. |
| `SCORE-2` | `SCORE_2_Leaderboard_Orders_By_Score_And_Filters_Tabs` | DT | Nhiều người chơi nộp điểm trên cùng beatmap Ranked/Approved/Loved (và thử trên map Pending/WIP). Gọi `osu-osz2-getscores.php` với `rankedType`: Top (`1`), Mods (`2`), Friends (`3`), Country (`4`) -> sắp xếp giảm dần theo `TotalScore` (không xếp theo pp), lọc đúng từng tab; map Pending trả về không có leaderboard. |
| `SCORE-3` | `SCORE_3_Match_Round_Decides_Outcome_By_Win_Condition_Not_Pp` | DT | Chạy vòng đấu multiplayer với các `GameWinCondition` (`Score`, `Accuracy`, `Combo`, `ScoreV2`) -> kết quả/thứ hạng vòng đấu tính theo đúng điều kiện thắng của phòng, không dùng pp. |
| `SCORE-4` | `SCORE_4_User_Stats_Reflect_Total_Score_Ranked_Score_And_Play_Count` | Scenario | Sau khi nộp điểm Ranked và Unranked/Loved -> kiểm tra qua gói tin `UserStatsRequest` và REST `GET /v1/users/{id}` -> `TotalScore`, `RankedScore`, `PlayCount` tăng chính xác, không có xếp hạng pp. |
| `SCORE-5` | `SCORE_5_Suspicious_Submission_Reports_Privately_To_Moderators` | EP | Nộp score có client hash bất thường hoặc anticheat flag -> điểm không tự động khóa tài khoản người chơi, đồng thời hệ thống gửi báo cáo riêng cho Moderator/staff (không công khai). |

---

## 3. Ghi nhận lỗi đặc tả (`Finding`)

*(Sẽ cập nhật sau khi chạy kiểm thử thực tế trên `Basil.Tests`.)*
