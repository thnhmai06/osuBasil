# S3 - Đăng nhập, phiên và tài khoản (ACC-1 đến ACC-10)

Bảng case cho issue **S3 · Đăng nhập và session**. Test nằm ở `tests/Basil/Stories/AccountTests.cs` và
`tests/Basil/Stories/SessionTests.cs`, chạy trên server thật trong process (`BasilHost` của S2), có PostgreSQL riêng cho
mỗi test và đồng hồ giả. Tên test bắt đầu bằng mã story (`ACC_4_...`), mỗi test có trait `Story`, `Technique` và
`Source`.

## Nguồn của expected value

- Mã story `ACC-x` và quy tắc lấy từ bản đặc tả gốc `docs/user-stories.md`, đã bị xoá ở commit `d811eba05`. Xem lại
  bằng `git show d811eba05^:docs/user-stories.md`, mục "Accounts and sign-in".
- Quy tắc quyền lấy từ `docs/explanation/users/identity-and-privileges.md`, khớp với bản đặc tả gốc.
- Hai kịch bản tích hợp port từ bancho.py `tests/integration/domains/cho_test.py`.

### Chỗ khác với `tests/Design/user-stories-scenarios.md` (S1)

Bảng kịch bản của S1 ghi sai actor ở ba story. Test theo bản đặc tả gốc:

| Story | S1 ghi | Đặc tả gốc |
| --- | --- | --- |
| `ACC-2` | Moderator bật/tắt đăng ký | **Developer** bật/tắt đăng ký (settings chỉ Developer đổi được) |
| `ACC-3` | Thành công nếu chỉ chứa quyền actor đang giữ | **Moderator** tạo tài khoản; quyền staff trên tài khoản mới cần thêm **Owner** |
| `ACC-9` | Moderator bị từ chối | **Moderator** xoá được tài khoản thường; tài khoản staff cần thêm **Owner** |

## Tài khoản staff trong test

Đăng ký chỉ cho `Player` và `Supporter`, còn quyền staff đầu tiên chỉ console cấp được. S3 thêm
`BasilHost.CreateAccountAsync(identity, privileges)`: tạo tài khoản qua `CreateAccount` với actor là phiên operator của
console (`BotSessions.OperateAsync`), giống lệnh `user create --privileges`.

## Thời gian

Các mốc lấy từ đặc tả: thay được sau 10 s im lặng, hết hạn sau 300 s (osu!, tourney, IRC) và 8 h (API); khoá đăng nhập
sau 5 lần sai trong 15 phút. Test tua `BasilHost.Clock` tới `mốc - 1 ms` (chưa đổi) rồi `mốc` (đã đổi).

## Bảng case

| Story | Test | Kỹ thuật | Input | Expected |
| --- | --- | --- | --- | --- |
| `ACC-1` | `ACC_1_Register_From_Client_Grants_Player_And_Supporter` | Scenario | Đăng ký qua form `/users` của osu! client | `200`; quyền `player`, `supporter` |
| `ACC-1` | `ACC_1_Registration_Is_Refused` | EP | Đăng ký với tên có ký tự cấm, tên đã dùng, mật khẩu 7 ký tự | `400` (`InvalidName`, `NameTaken`, lỗi mật khẩu); không đăng nhập được |
| `ACC-2` | `ACC_2_Developer_Closes_And_Reopens_Registration` | Scenario | Developer đặt khoá `accounts` = `true` rồi `false` | Khi khoá: đăng ký `400`, lỗi `Locked`; khi mở: `200` |
| `ACC-2` | `ACC_2_Moderator_Cannot_Close_Registration` | EP | Moderator đặt khoá `accounts` | `403 privilegeDenied`; đăng ký vẫn mở |
| `ACC-3` | `ACC_3_Staff_Creates_Account_With_Chosen_Privileges` | DT | 7 dòng, bảng dưới | `201` với đúng quyền, hoặc `403 privilegeDenied` |
| `ACC-4` | `ACC_4_Second_Client_Is_Refused_Until_The_First_Is_Silent_For_10_Seconds` | BVA | Client thứ hai ở 9,999 s và 10 s | 9,999 s: từ chối, "User already logged in."; 10 s: nhận, client cũ bị restart |
| `ACC-4` | `ACC_4_Client_Expires_After_300_Seconds_Silent` | BVA | Poll ở 299,999 s, rồi im lặng 300 s | Còn sống; rồi nhận `RestartServer` |
| `ACC-4` | `ACC_4_Login_Dispatches_Packets_And_Logout_Frees_The_Session` | Scenario | Port `test_bancho_login_packet_dispatch_and_logout_lifecycle` | `REQUEST_STATUS_UPDATE` trả stats của chính mình; token lạ nhận `RestartServer`; logout xong đăng nhập lại được ngay |
| `ACC-4` | `ACC_4_Wrong_Password_Opens_No_Session` | EP | Port `test_bancho_login_rejects_incorrect_credentials_without_a_session` | `LoginReply` âm, không có phiên: mật khẩu đúng vào được ngay |
| `ACC-5` | `ACC_5_Tournament_Account_Opens_Many_Tourney_Clients_At_Once` | EP | 3 tourney client cùng tài khoản `Tournament` | Cả 3 được nhận, token khác nhau |
| `ACC-5` | `ACC_5_Player_Without_Tournament_Is_Refused_On_The_Tourney_Client` | EP | Tourney client của tài khoản thường | Bị từ chối |
| `ACC-5` | `ACC_5_Tourney_Client_Expires_After_300_Seconds_Silent` | BVA | Poll ở 299,999 s, rồi im lặng 300 s | Còn sống; rồi nhận `RestartServer` |
| `ACC-6` | `ACC_6_Irc_And_Api_Sign_In_Alongside_The_Osu_Client` | EP | osu! client, IRC, API cùng tài khoản | Cả ba mở được và không thay nhau |
| `ACC-6` | `ACC_6_Irc_Is_Refused_Until_The_First_Connection_Is_Silent_For_10_Seconds` | BVA | Kết nối IRC thứ hai ở 9,999 s và 10 s | 9,999 s: `464`; 10 s: welcome, kết nối cũ nhận `ERROR` |
| `ACC-6` | `ACC_6_Irc_Expires_After_300_Seconds_Silent` | BVA | Lệnh ở 299,999 s, rồi im lặng 300 s | Còn trả lời; rồi nhận `ERROR` |
| `ACC-6` | `ACC_6_Every_Api_Sign_In_Is_A_New_Session_And_None_Is_Replaced` | EP | Đăng nhập API lần hai sau 10 s | Hai phiên khác id, cả hai còn dùng được |
| `ACC-6` | `ACC_6_Api_Session_Expires_After_8_Hours_Silent` | BVA | Gọi ở 7:59:59,999, rồi im lặng 8 h | `200`; rồi `401` |
| `ACC-6` | `ACC_6_Wrong_Password_Opens_No_Irc_Or_Api_Session` | EP | Sai mật khẩu qua IRC / API | IRC `464`, API `401`; không có phiên sót lại |
| `ACC-3` | `ACC_3_Console_Creates_Owner_Account_Without_Holding_Owner` | EP | Lệnh console `users create --privileges ...` tạo tài khoản có `owner`, `developer`, `tournament` | Exit `0`; đăng nhập được; đủ quyền đã yêu cầu |
| `ACC-7` | `ACC_7_Player_Changes_Password_To_Eight_Characters` | BVA | Mật khẩu mới 8 ký tự, đúng mật khẩu cũ | Thành công; mật khẩu mới vào được, mật khẩu cũ không |
| `ACC-7` | `ACC_7_Password_Change_Is_Refused` | BVA | Mật khẩu mới 7 ký tự; sai mật khẩu cũ | `422 passwordTooShort`; `403 wrongPassword`; mật khẩu cũ vẫn dùng được |
| `ACC-8` | `ACC_8_Sign_Out_Everywhere_Closes_Every_Session_Of_The_Account` | Scenario | `DELETE /v1/users/{id}/sessions` với `keepCurrent = false` | osu! client nhận `RestartServer`, IRC nhận `ERROR`, cả hai token API nhận `401` |
| `ACC-9` | `ACC_9_Staff_Deletes_Account` | DT | 4 dòng, bảng dưới | Xoá được (`GET` thành `404`), hoặc `403` và tài khoản còn |
| `ACC-9` | `ACC_9_Deleted_Account_Is_Signed_Out_And_Its_Name_Is_Free_Again` | Scenario | Moderator xoá người chơi đang online | Client nhận `RestartServer`, không đăng nhập lại được, tên đăng ký lại được |
| `ACC-9` | `ACC_9_Console_Deletes_An_Owner_Account` | EP | Lệnh console `users <tên> delete` xoá tài khoản Owner | Exit `0`; tài khoản không còn (`404`) |
| `ACC-10` | `ACC_10_Five_Failures_Lock_The_Account_Out_For_15_Minutes` | BVA | 5 lần sai, rồi mật khẩu đúng ở 0 s, 14:59,999 và 15:00 | Bị khoá tới 15:00, rồi vào được |
| `ACC-10` | `ACC_10_Lockout_Of_One_Account_Leaves_Others_From_The_Same_Address` | EP | Khoá một tài khoản, tài khoản khác cùng địa chỉ | Tài khoản khác vẫn vào được |
| `ACC-10` | `ACC_10_Repeated_Sign_In_Works_Until_The_Password_Changes` | Scenario | Đăng nhập 2 lần, đổi mật khẩu, thử mật khẩu cũ | Mật khẩu cũ bị từ chối, mật khẩu mới vào được |

### ACC-3: tạo tài khoản (DT)

| Actor | Quyền yêu cầu | Expected |
| --- | --- | --- |
| Moderator | `player` | `201` |
| Moderator | `player`, `supporter` | `201` |
| Moderator | `player`, `tournament` | `403 privilegeDenied` |
| Moderator + Owner | `player`, `tournament` | `201` |
| Moderator + Owner | `player`, `tournament`, `moderator`, `developer` | `201` |
| Owner, không Moderator | `player` | `403 privilegeDenied` |
| Player + Supporter | `player` | `403 privilegeDenied` |

### ACC-9: xoá tài khoản (DT)

| Actor | Tài khoản bị xoá | Expected |
| --- | --- | --- |
| Moderator | Player + Supporter | Xoá được |
| Moderator | Player + Tournament (staff) | `403 notOutranking` |
| Moderator + Owner | Player + Tournament (staff) | Xoá được |
| Player + Supporter | Player | `403 privilegeDenied` |

## Không kiểm được từ bên ngoài

- `ACC-7` "không có email, không có luồng khôi phục": là việc không tồn tại, không có hành vi để gọi.
- `ACC-10` "bcrypt cost 10" và "kết quả đúng được nhớ trong bộ nhớ": không thấy được qua giao thức. Test kiểm phần thấy
  được: đăng nhập lặp lại vẫn đúng, và sau khi đổi mật khẩu thì mật khẩu cũ hết tác dụng.
