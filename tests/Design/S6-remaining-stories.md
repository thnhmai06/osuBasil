# S6 - 52 User Stories còn lại và ma trận truy vết 95 story

Tài liệu thiết kế và tổng hợp test hệ thống cho issue **S6 - Các User Stories còn lại** trên nhánh `test/s6-remaining-stories`, sử dụng host in-process `BasilHost`, PostgreSQL cô lập từng test, đồng hồ giả `FakeTimeProvider` và làm sạch thư mục dữ liệu giữa các test qua `StoryHelpers.StartCleanHostAsync`.

## 1. Phạm vi S6 - 52 story

S6 phủ toàn bộ 52 user story không thuộc S3 `ACC-1`..`ACC-10`, S4 `USR-1`..`USR-12` và `CHAT-1`..`CHAT-7`, và S5 `NR-1`..`NR-9` và `SCORE-1`..`SCORE-5`:

- **Phòng giải đấu và trọng tài - 15 story:** `TR-1`..`TR-14` và `TR-7a` trong `tests/Basil/Stories/TournamentRoomTests.cs`
- **BasilBot và tourney client - 7 story:** `BOT-1`..`BOT-4` và `TC-1`..`TC-3` trong `tests/Basil/Stories/BotAndTourneyClientTests.cs`
- **Beatmap và osu!direct - 8 story:** `MAP-1`..`MAP-8` trong `tests/Basil/Stories/BeatmapAndDirectTests.cs`
- **Spectate - 7 story:** `SPEC-1`..`SPEC-7` trong `tests/Basil/Stories/SpectateTests.cs`
- **REST API và luồng SSE - 6 story:** `API-1`..`API-6` trong `tests/Basil/Stories/ApiStreamTests.cs`
- **Nội dung và thông báo - 4 story:** `CONTENT-1`..`CONTENT-4` trong `tests/Basil/Stories/ContentAndSystemTests.cs`
- **Hệ thống, chẩn đoán và luồng phụ client - 5 story:** `SYS-1`..`SYS-5` trong `tests/Basil/Stories/ContentAndSystemTests.cs`

## 2. Nguồn đặc tả và tham chiếu bancho.py

- **Đặc tả gốc:** 52 mã story, tiền điều kiện và kết quả mong đợi lấy từ `git show d811eba05^:docs/user-stories.md` kết hợp `docs/explanation/multiplayer/multiplayer.md`, `docs/explanation/bot/basilbot.md`, `docs/explanation/users/identity-and-privileges.md` và `docs/reference/servers/osu-stable-wire.md`.
- **Tham chiếu `bancho.py/tests/unit/commands_test.py`:**
  - Kịch bản `test_multiplayer_abort_requires_a_referee_and_resets_match_state` được chuyển sang kiểm thử tích hợp end-to-end trong `TR_9_Referee_Runs_Room_Commands_And_Respects_InProgress_And_Placement_Rules`: người chơi thường gõ `!mp abort` bị từ chối và trận vẫn tiếp tục, còn trọng tài gõ `!mp abort` sẽ huỷ vòng đang chơi.
  - Kịch bản `test_command_dispatch_requires_the_commands_privilege` được kiểm chứng trong `BOT_4_Bot_Commands_Execute_With_Typist_Privileges_Not_BasilBot`: người chơi thường không thể lợi dụng `BasilBot` để chạy `!silence`, `!channel create` hay `!mp make`.
  - Lưu ý tên lệnh và phạm vi ở Basil: Basil không có `!mp in` hay `!mp out` nên gõ hai lệnh này không làm rơi phòng, và lệnh xem danh sách cấm trong Basil là `!mp listbans` thay cho `!mp banlist` của `bancho.py`.

### Khác biệt giữa đặc tả S1 và hành vi thực tế của Basil

| Story | S1 hoặc đặc tả cũ ghi | Hành vi thực tế trong mã nguồn Basil | Ghi nhận |
| --- | --- | --- | --- |
| `SYS-3` | Moderator thay đổi được cài đặt và khoá | `ScopedServerSettings` chỉ cấp quyền đọc và sửa cài đặt cho `Developer` | Test kiểm `Moderator` bị `403` và `Developer` thực hiện thành công |
| `TR-13` | Moderator và Owner xem được phòng private không cần làm trọng tài | `ScopedLobby.CanViewAsync` và `Room.CanBeViewedBy` chỉ cấp quyền `ReadsEveryTournamentMatch` cho tài khoản `Tournament` và người tham gia phòng; tài khoản `Tournament` cũng mang quyền `Creator` trên mọi phòng giải đấu qua `ManagesAnyRoom` | Test kiểm `Moderator` và `Owner` nhận `404`, tài khoản `Tournament` nhận `200`, còn người tham gia chỉ đọc nhận `403` khi sửa phòng |
| `MAP-2` | Beatmapset mới tải lên mặc định là Pending | `EfBeatmapsetRepository` đặt trạng thái mặc định cho beatmapset mới tạo là `BeatmapsetStatus.Ranked` | Test chuyển trạng thái về `"pending"` qua `PATCH` trước khi kiểm bảng điểm rỗng và chọn phòng |
| `SYS-5` | Client hỗ trợ gửi JSON tìm beatmap qua web endpoint | `OsuWebClient.GetBeatmapInfoAsync` mặc định serialize camelCase `filenames`, trong khi `OsuWebRoutes.BeatmapInfoBody` và `osu-stable-wire.md` yêu cầu PascalCase `Filenames` | Test gửi POST `/web/osu-getbeatmapinfo.php` với `{"Filenames":[...]}` đúng hợp đồng wire |
| `trx-story-matrix.ps1` | Đọc `[Trait]` từ file `.trx` | xUnit v3 `--report-xunit-trx` lược bỏ `<Properties>` và `<TestCategory>` khỏi `.trx`, chỉ giữ đủ `<traits><trait>` trong file `--report-xunit-xml` | Đã mở rộng `tests/Design/trx-story-matrix.ps1` đọc song song `.trx` và `<assemblies>` của `.xunit.xml` |

## 3. Bảng mapping 52 story S6

| Story | Test | Kỹ thuật | Nguồn |
| --- | --- | --- | --- |
| `TR-1` | `TR_1_Tournament_Creates_Room_Via_Irc_And_Api_And_Respects_Room_Limit` | BVA | `docs/user-stories.md` TR-1 |
| `TR-2` | `TR_2_Tournament_Creates_Private_Room_Via_Irc_And_Api` | EP | `docs/user-stories.md` TR-2 |
| `TR-3` | `TR_3_Non_Tournament_Users_Are_Refused_On_Api_And_Irc` | DT | `docs/user-stories.md` TR-3 |
| `TR-4` | `TR_4_Creator_Seated_As_Host_Only_When_Online_And_Not_In_Another_Room` | Scenario | `docs/user-stories.md` TR-4 |
| `TR-5` | `TR_5_Tournament_Room_Without_Password_Receives_Random_NonEmpty_Password` | EP | `docs/user-stories.md` TR-5 |
| `TR-6` | `TR_6_Referee_Changes_Password_And_Empty_Generates_New_Random_Password` | EP | `docs/user-stories.md` TR-6 |
| `TR-7` | `TR_7_Player_Joins_Only_With_Invite_Link_And_Not_Lobby_Or_MpJoin` | Scenario | `docs/user-stories.md` TR-7 |
| `TR-7a` | `TR_7a_Creator_Referee_And_Tournament_Reenter_Via_MpJoin_Without_Password` | DT | `docs/user-stories.md` TR-7a |
| `TR-8` | `TR_8_Creator_Manages_Up_To_Eight_Referees_And_Referee_Cannot_Edit_List` | BVA | `docs/user-stories.md` TR-8 |
| `TR-9` | `TR_9_Referee_Runs_Room_Commands_And_Respects_InProgress_And_Placement_Rules` | Scenario | `docs/user-stories.md` TR-9; `commands_test.py` |
| `TR-10` | `TR_10_Player_Parts_MidRound_And_Rejoins_With_Invite_Link` | Scenario | `docs/user-stories.md` TR-10 |
| `TR-11` | `TR_11_Empty_Tournament_Room_Warns_Then_Closes_After_Fifteen_Minutes` | BVA | `docs/user-stories.md` TR-11 |
| `TR-12` | `TR_12_Viewer_Reads_Public_Room_Report_And_Channel_ReadOnly` | EP | `docs/user-stories.md` TR-12 |
| `TR-13` | `TR_13_Private_Room_Visibility_And_Making_Room_Private_Cuts_Viewers` | DT | `docs/user-stories.md` TR-13 |
| `TR-14` | `TR_14_Silenced_Player_Can_Join_And_Play_In_Tournament_Room` | Scenario | `docs/user-stories.md` TR-14 |
| `BOT-1` | `BOT_1_SignedIn_Users_Run_Help_Roll_Where_And_Faq_Over_Osu_And_Irc` | Scenario | `docs/user-stories.md` BOT-1 |
| `BOT-2` | `BOT_2_Moderator_Manages_Faq_And_Channels_While_Player_Is_Refused` | EP | `docs/user-stories.md` BOT-2 |
| `BOT-3` | `BOT_3_Moderator_Silences_And_Unsilences_Player_Via_Bot_Not_Staff` | DT | `docs/user-stories.md` BOT-3 |
| `BOT-4` | `BOT_4_Bot_Commands_Execute_With_Typist_Privileges_Not_BasilBot` | EP | `docs/user-stories.md` BOT-4; `commands_test.py` |
| `TC-1` | `TC_1_Tourney_Client_Watches_Public_And_Private_Tournament_Rooms_Without_Password` | EP | `docs/user-stories.md` TC-1 |
| `TC-2` | `TC_2_Tourney_Client_Does_Not_See_Normal_Room` | EP | `docs/user-stories.md` TC-2 |
| `TC-3` | `TC_3_Tourney_Client_Reads_And_Writes_Tournament_Room_Channel` | Scenario | `docs/user-stories.md` TC-3 |
| `MAP-1` | `MAP_1_Moderator_Uploads_Osz_And_Player_Or_Invalid_Is_Refused` | EP | `docs/user-stories.md` MAP-1 |
| `MAP-2` | `MAP_2_Set_Status_Affects_Leaderboard_Not_Room_Selection` | DT | `docs/user-stories.md` MAP-2 |
| `MAP-3` | `MAP_3_Hidden_Set_Is_Invisible_To_Players_Visible_To_Tournament_And_Moderator` | DT | `docs/user-stories.md` MAP-3 |
| `MAP-4` | `MAP_4_Supporter_Receives_Supporter_Privilege_Bit_And_Browses_Direct` | EP | `docs/user-stories.md` MAP-4 |
| `MAP-5` | `MAP_5_Player_Without_Supporter_Can_Download_Beatmapset` | EP | `docs/user-stories.md` MAP-5 |
| `MAP-6` | `MAP_6_Direct_Line_Formats_OsuApi_Status_TwoDecimal_Stars_And_Modes` | EP | `docs/user-stories.md` MAP-6 |
| `MAP-7` | `MAP_7_Host_Selects_Unknown_Map_Hash_And_NoMap_Blocks_Start` | Scenario | `docs/user-stories.md` MAP-7 |
| `MAP-8` | `MAP_8_Developer_Reloads_Beatmaps_While_Others_Are_Refused` | EP | `docs/user-stories.md` MAP-8 |
| `SPEC-1` | `SPEC_1_SignedIn_User_Spectates_Player_Even_In_Private_Room` | Scenario | `docs/user-stories.md` SPEC-1 |
| `SPEC-2` | `SPEC_2_Client_Switch_Moves_Client_Spectator_Without_Touching_Api_Stream` | Scenario | `docs/user-stories.md` SPEC-2 |
| `SPEC-3` | `SPEC_3_Tournament_Opens_Multiple_Concurrent_Spectate_Streams` | EP | `docs/user-stories.md` SPEC-3 |
| `SPEC-4` | `SPEC_4_Spectate_Stream_For_Offline_Player_Is_Refused` | EP | `docs/user-stories.md` SPEC-4 |
| `SPEC-5` | `SPEC_5_Player_Spectates_Self_Via_Api_Without_Showing_Self_In_Client` | EP | `docs/user-stories.md` SPEC-5 |
| `SPEC-6` | `SPEC_6_Blocked_Player_Can_Still_Spectate_Via_Client_And_Api` | EP | `docs/user-stories.md` SPEC-6 |
| `SPEC-7` | `SPEC_7_All_Spectator_Bundle_Actions_Are_Forwarded` | EP | `docs/user-stories.md` SPEC-7 |
| `API-1` | `API_1_Match_Stream_Streams_Live_Then_Closes_On_End_And_Snapshot_Only_After_Finished` | Scenario | `docs/user-stories.md` API-1 |
| `API-2` | `API_2_Room_Stream_Streams_Live_And_Returns_404_Once_Closed` | Scenario | `docs/user-stories.md` API-2 |
| `API-3` | `API_3_Normal_Room_Is_Not_Found_On_Rooms_And_Matches_Routes` | EP | `docs/user-stories.md` API-3 |
| `API-4` | `API_4_Streams_Require_Token_And_Enforce_Concurrent_Limit` | BVA | `docs/user-stories.md` API-4 |
| `API-5` | `API_5_Live_Stream_Pushes_Event_Immediately_Upon_Room_Change` | Scenario | `docs/user-stories.md` API-5 |
| `API-6` | `API_6_Get_User_Returns_Plain_Json_Not_Sse` | EP | `docs/user-stories.md` API-6 |
| `CONTENT-1` | `CONTENT_1_Moderator_Announces_To_Everyone_And_To_Chosen_Users` | DT | `docs/user-stories.md` CONTENT-1 |
| `CONTENT-2` | `CONTENT_2_Moderator_Manages_Banners_Seasonals_And_Menu_Icon` | Scenario | `docs/user-stories.md` CONTENT-2 |
| `CONTENT-3` | `CONTENT_3_Moderator_Lists_And_Deletes_Screenshots` | Scenario | `docs/user-stories.md` CONTENT-3 |
| `CONTENT-4` | `CONTENT_4_Player_Uploads_Valid_Screenshot_And_Invalid_Or_Oversized_Is_Refused` | BVA | `docs/user-stories.md` CONTENT-4 |
| `SYS-1` | `SYS_1_Developer_Uses_Diagnostics_And_Maintenance_While_Others_Are_Refused` | EP | `docs/user-stories.md` SYS-1 |
| `SYS-2` | `SYS_2_Rulesets_Are_Fixed_With_No_Runtime_Ruleset_Management` | EP | `docs/user-stories.md` SYS-2 |
| `SYS-3` | `SYS_3_Developer_Changes_Settings_And_Locks_While_Moderator_Is_Refused` | DT | `docs/user-stories.md` SYS-3 |
| `SYS-4` | `SYS_4_Console_Shutdown_Requires_Now_And_Stops_Server_Cleanly` | Scenario | `docs/user-stories.md` SYS-4 |
| `SYS-5` | `SYS_5_Stable_Client_Auxiliary_Flows_Work_End_To_End` | Scenario | `docs/user-stories.md` SYS-5 |

## 4. Tổng hợp ma trận 95 story

Khi chạy `Basil.Tests` với `--report-xunit-xml` và `tests/Design/trx-story-matrix.ps1`:

- **S3 Đã có trên `develop` - 10 story:** `ACC-1`..`ACC-10`, gồm 28 test `Passed`.
- **S6 Hoàn tất trong PR này - 52 story:** `TR-1`..`TR-14`, `TR-7a`, `BOT-1`..`BOT-4`, `TC-1`..`TC-3`, `MAP-1`..`MAP-8`, `SPEC-1`..`SPEC-7`, `API-1`..`API-6`, `CONTENT-1`..`CONTENT-4`, `SYS-1`..`SYS-5`, gồm 52 test `Passed`.
- **S4 và S5 Chưa làm, đang ở trạng thái Ready trên board - 33 story:** `USR-1`..`USR-12`, `CHAT-1`..`CHAT-7`, `NR-1`..`NR-9`, `SCORE-1`..`SCORE-5`.
- **Tổng số story đã phủ test thực thi:** 62 / 95 story; sau khi S4 và S5 được ghép vào `develop`, chạy lại `pwsh tests/Design/trx-story-matrix.ps1` trên report `.xunit.xml` tổng sẽ phủ đủ 95 / 95 story.
