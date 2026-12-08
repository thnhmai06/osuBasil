# S4 - Quyền trên tài khoản và chat (USR-1 đến USR-12, CHAT-1 đến CHAT-7)

Bảng case cho issue **S4 · Quyền và chat**. Test nằm ở `tests/Basil/Stories/UserAuthorityTests.cs` và
`tests/Basil/Stories/ChatTests.cs`, chạy trên server thật trong process (`BasilHost`), mỗi test một PostgreSQL riêng.
Phần dùng chung (đăng nhập, chờ tin nhắn, chờ lỗi IRC) ở `tests/Basil/Stories/StoryClients.cs`. Tên test bắt đầu bằng
mã story, mỗi test có trait `Story`, `Technique`, `Source`; test phủ hai story mang hai trait `Story`.

## Nguồn

- Story và bảng quyền "Actions on accounts" trong `docs/user-stories.md` (bản trước commit `d811eba05`, xem bằng
  `git show d811eba05^:docs/user-stories.md`).
- Quy tắc "under": một hành động lên tài khoản staff (`Moderator`, `Developer`, `Tournament`, `Owner`) cần quyền của
  hành động **và** `Owner`. Moderator kèm Owner tác động được lên mọi tài khoản, kể cả Owner.
- Tài khoản staff tạo bằng `BasilHost.CreateAccountAsync` (như console); lệnh console chạy bằng
  `BasilHost.RunConsoleAsync`.

## USR - quyền trên tài khoản

| Story | Test | Kỹ thuật | Input | Expected |
| --- | --- | --- | --- | --- |
| `USR-1` | `USR_1_Signed_In_User_Reads_Another_Public_Profile` | EP | Người chơi đọc hồ sơ người khác | `200`, đúng id, tên, có quốc gia |
| `USR-2` | `USR_2_Player_Changes_Own_Name_And_Country` | EP | Tự đổi tên và quốc gia `vn` | Thành công, hồ sơ đổi theo |
| `USR-2` | `USR_2_Profiles_Lock_Holds_The_Player_But_Not_A_Moderator` | DT | Developer bật khoá `profiles`; người chơi tự đổi tên, Moderator đổi tên người chơi | Người chơi `409 locked`; Moderator thành công |
| `USR-3` | `USR_3_Player_Sets_And_Removes_Own_Avatar` | EP | Tải PNG 1x1, đọc ở `a.<domain>/{id}`, rồi xoá | Thành công; ảnh trả `image/*` |
| `USR-3` | `USR_3_Avatar_Of_Another_Account_Is_Refused` | EP | Tải ảnh cho tài khoản khác | `403 privilegeDenied` |
| `USR-3` | `USR_3_Avatar_One_Byte_Over_The_Limit_Is_Refused` | BVA | Developer đặt giới hạn avatar 1000 byte; tải tệp 1001 byte | Bị từ chối (Basil cắt kết nối khi từ chối một upload đang đọc, `UploadRequest.GuardAsync`); avatar cũ giữ nguyên |
| `USR-4` | `USR_4_Away_Message_And_Friends_Only_Are_The_Users_Own` | EP | Tự đặt away và friends-only; Moderator đặt away của người khác; console đặt away | Thành công; `403 notSelf`; exit `0` |
| `USR-5` | `USR_5_Friends_And_Blocks_Are_Kept_And_Read_Only_By_The_User` | EP | Thêm bạn, chặn, đọc danh sách; Moderator đọc; console đọc; bỏ bạn | Danh sách đúng; Moderator `notSelf`; console in tên bạn; danh sách rỗng sau khi bỏ |
| `USR-6` | `USR_6_Staff_Changes_Name_Country_And_Password_Of_Another` | DT | 4 dòng, bảng dưới | Đổi được và đăng nhập bằng tên, mật khẩu mới; hoặc bị từ chối và tài khoản giữ nguyên |
| `USR-7` | `USR_7_Staff_Silences_And_Unsilences` | DT | 4 dòng, bảng dưới | `silencedUntil` có giá trị rồi trở về `null`; hoặc bị từ chối |
| `USR-7` | `CHAT_4_Silenced_User_Reads_But_Cannot_Send` (ở `ChatTests`) | Scenario | Xem CHAT-4 | Xem CHAT-4 |
| `USR-8` | `USR_8_Staff_Signs_A_User_Out_Of_The_Server` | DT | 3 dòng, bảng dưới | osu! client nhận `RestartServer`; hoặc bị từ chối và client vẫn online |
| `USR-9` | `USR_9_Moderator_Grants_And_Removes_Supporter` | DT | 4 dòng, bảng dưới | Quyền đổi đúng như yêu cầu; hoặc bị từ chối và quyền giữ nguyên |
| `USR-10` | `USR_10_Owner_Grants_And_Removes_Staff_Privileges` | DT | 4 dòng, bảng dưới | Như trên |
| `USR-10` | `USR_10_Owner_Without_Moderator_Grants_And_Removes_Staff_Privileges` | DT | 3 dòng, bảng dưới | Như trên; đỏ, `F-S4-01` |
| `USR-10` | `USR_10_Console_Grants_Owner` | EP | `users <id> set --privileges player,supporter,owner` | Exit `0`; tài khoản có `owner` |
| `USR-11`, `USR-12` | `USR_11_12_Developer_And_Tournament_Have_No_Power_Over_Users` | EP | Developer / Tournament: đổi tên, đổi mật khẩu, silence, đăng xuất, đổi quyền, xoá một người chơi | Cả 6 hành động `privilegeDenied`; người chơi giữ nguyên |

Bảng quyết định (actor → tài khoản bị tác động → kết quả). "Player" là `player` + `supporter`; "Tournament" là
`player` + `tournament` (staff).

| Story | Actor | Tài khoản | Yêu cầu | Expected |
| --- | --- | --- | --- | --- |
| `USR-6` | Moderator | Player | Tên, quốc gia, mật khẩu | Thành công |
| `USR-6` | Moderator | Tournament | như trên | `notOutranking` |
| `USR-6` | Moderator + Owner | Tournament | như trên | Thành công |
| `USR-6` | Player | Player | như trên | `privilegeDenied` |
| `USR-7` | Moderator | Player | Silence 1 giờ, rồi bỏ | Thành công |
| `USR-7` | Moderator | Tournament | Silence | `notOutranking` |
| `USR-7` | Moderator + Owner | Tournament | Silence, rồi bỏ | Thành công |
| `USR-7` | Player | Player | Silence | `privilegeDenied` |
| `USR-8` | Moderator | Player | Đăng xuất | Thành công |
| `USR-8` | Moderator | Tournament | Đăng xuất | `notOutranking` |
| `USR-8` | Moderator + Owner | Tournament | Đăng xuất | Thành công |
| `USR-9` | Moderator | Player + Supporter | Bỏ `supporter` | Thành công |
| `USR-9` | Moderator | Player | Thêm `supporter` | Thành công |
| `USR-9` | Moderator | Tournament + Supporter | Bỏ `supporter` | `notOutranking` |
| `USR-9` | Owner (không Moderator) | Player + Supporter | Bỏ `supporter` | `privilegeDenied` (Supporter là việc của Moderator) |
| `USR-10` | Moderator + Owner | Player + Supporter | Thêm `moderator`, `tournament` | Thành công |
| `USR-10` | Moderator + Owner | Owner | Bỏ `owner` | Thành công (Owner tác động lên cả Owner) |
| `USR-10` | Moderator + Owner | Player + Supporter | Bỏ `player`, thêm `moderator` | `playerRequired` (`Player` không bao giờ bị bỏ) |
| `USR-10` | Moderator | Player + Supporter | Thêm `tournament` | `privilegeDenied` |
| `USR-10` | Owner (không Moderator) | Player + Supporter | Thêm `moderator`, `tournament` | Thành công - **đỏ, `F-S4-01`** |
| `USR-10` | Owner (không Moderator) | Owner | Bỏ `owner` | Thành công - **đỏ, `F-S4-01`** |
| `USR-10` | Owner (không Moderator) | Player + Supporter | Bỏ `player`, thêm `moderator` | `playerRequired` - **đỏ, `F-S4-01`** |

## CHAT - chat

| Story | Test | Kỹ thuật | Input | Expected |
| --- | --- | --- | --- | --- |
| `CHAT-1` | `CHAT_1_Moderator_Creates_Configures_And_Deletes_A_Channel` | Scenario | Moderator tạo `#s4club` qua API; người chơi vào và nói; đổi quyền ghi sang Moderator; xoá kênh | `201`; tin nhắn tới IRC; người chơi bị `404`; sau khi xoá, `JOIN` nhận `403` |
| `CHAT-1` | `CHAT_1_Player_Cannot_Create_A_Channel` | EP | Người chơi tạo kênh | `403 privilegeDenied` |
| `CHAT-2` | `CHAT_2_Player_Is_In_The_Autojoin_Channels_From_Sign_In` | EP | Đăng nhập, không gửi `JOIN` | Welcome có `#osu`, `#announce`, không có `#lobby`; nhận tin trong `#osu` |
| `CHAT-2` | `CHAT_2_Only_A_Moderator_Writes_In_Announce` | DT | Người chơi (IRC) và Moderator (osu!) viết vào `#announce` | Người chơi `404`; tin của Moderator tới người đọc |
| `CHAT-2` | `CHAT_2_Api_Session_Holds_No_Chat_Presence` | EP | `NAMES #osu` khi có một tài khoản chỉ đăng nhập API | Có người dùng osu! client, không có người dùng API |
| `CHAT-3` | `CHAT_3_Private_Message_Reaches_The_Recipient` | EP | Tin riêng giữa hai osu! client | Tới đúng người, đúng người gửi |
| `CHAT-3` | `CHAT_3_Blocks_And_Friends_Only_Refuse_Private_Messages` | DT | 4 dòng: chặn; friends-only với người lạ; friends-only với bạn; chặn và friends-only | Bị chặn: người gửi nhận gói `UserDmBlocked`, người nhận không có gì; với bạn: tới nơi |
| `CHAT-3` | `CHAT_3_Moderator_Reaches_A_Recipient_Who_Blocks_Them` | EP | Người nhận chặn Moderator và bật friends-only | Vẫn tới nơi |
| `CHAT-3`, `CHAT-7` | `CHAT_7_Irc_Private_Messages_Follow_The_Same_Rules` | EP | Tin riêng từ IRC tới osu! client, rồi người nhận chặn | Tới nơi; sau khi chặn: `404` |
| `CHAT-4`, `USR-7` | `CHAT_4_Silenced_User_Reads_But_Cannot_Send` | Scenario | Người bị silence gửi ở `#osu` và tin riêng; người khác gửi ở `#osu` | Không tin nào của người bị silence tới nơi; người bị silence vẫn nhận được |
| `CHAT-4`, `CHAT-7` | `CHAT_4_Silenced_User_Is_Refused_Over_Irc` | EP | Người bị silence gửi qua IRC ở `#osu` và tin riêng | Cả hai `404` |
| `CHAT-5` | `CHAT_5_Late_Joiner_Sees_No_Earlier_Messages` | EP | Một tin trước khi người thứ hai đăng nhập (vào `#osu`), một tin sau | Chỉ nhận tin sau |
| `CHAT-6` | `CHAT_6_Spectator_Channel_Holds_Only_The_Player_And_Their_Spectators` | EP | Người chơi, người xem và người ngoài viết vào `#spectator` | Người xem nhận tin của người chơi; người ngoài không nhận; tin của người ngoài không tới người chơi |
| `CHAT-7` | `CHAT_2_Only_A_Moderator_Writes_In_Announce`, `CHAT_4_Silenced_User_Is_Refused_Over_Irc`, `CHAT_7_...` | | Các quy tắc trên qua IRC | Giống osu! client |

## Finding

| ID | Story | Đặc tả | Thực tế |
| --- | --- | --- | --- |
| `F-S4-01` | `USR-10` | `Owner` là "the only privilege that grants and removes staff privileges", không cần thêm quyền nào | `PATCH /v1/users/{id}` của một Owner không có Moderator bị từ chối `403 privilegeDenied` ngay ở bước kiểm `ScopedUser.MayUpdate` (chỉ nhận chính mình hoặc Moderator), trước khi tới quy tắc quyền (`GuardPrivilegesAsync` vốn cho Owner một mình). Lệnh console thì cấp được. |

## Không kiểm

- `CHAT-1` "`!channel`": story cho phép tạo kênh qua lệnh BasilBot hoặc API; test đi qua API. Lệnh BasilBot thuộc nhóm
  BOT.
- `CHAT-3` "BasilBot always accepts": thuộc nhóm BOT (BasilBot trả lời lệnh).
- `USR-1` "statistics, online": hồ sơ REST (`UserView`) không có hai trường này; test kiểm tên, quốc gia.
