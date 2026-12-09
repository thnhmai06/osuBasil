# Kịch bản kiểm thử System Testing cho 95 User Stories

Tài liệu này chuyển hóa toàn bộ **95 user stories** trong [docs/user-stories.md](../../docs/user-stories.md) thành kịch bản **Given / When / Then** phục vụ System Testing tự động, phân nhóm theo 5 loại người dùng và đánh dấu trạng thái sẵn sàng dựa trên mã nguồn hiện tại của nhánh `develop` (sau các đợt merge W18–W23).

## Quy ước đánh dấu trạng thái

- **`Chạy được ngay`**: Hành vi đã có trong mã nguồn `develop` (bao gồm các thay đổi từ W18, W19, W20, W21, W22, W23) và có thể kiểm thử tự động hoàn toàn qua `Basil.Tests.Shared.Clients` (`StableClient`, `OsuWebClient`, `AssetClient`, `IrcClient`, `RestClient`, `SseStream`), CLI hoặc xUnit in-process host (`tests/Hosts/*`, `tests/Basil`).
- **`Chờ W20/W21/W22`**: Phụ thuộc phần chưa hoàn thiện của W20/W21/W22. *(Ghi chú đối chiếu code: tại thời điểm kiểm tra trên `develop`, W20, W21, W22 đã được merge — tuy nhiên các story liên quan vẫn được ghi chú rõ nguồn W20/W21/W22 nếu thuộc phạm vi các đợt này hoặc có lưu ý/sai lệch cần theo dõi).*
- **`Không tự động hóa được`**: Không thể tự động hóa hoàn toàn từ phía test server/simulated client, kèm lý do cụ thể.

## Tổng hợp phân bổ 95 stories

| Loại người dùng | Số lượng | Danh sách ID |
| --- | ---: | --- |
| 1. Người chơi | 36 | ACC-1, ACC-4, ACC-6, ACC-7, ACC-8, USR-1..5, NR-1..7, NR-9, TR-7, TR-10, TR-14, CHAT-2..5, CHAT-7, BOT-1, BOT-4, MAP-4..7, SCORE-1, SCORE-2, SCORE-4, CONTENT-4 |
| 2. Moderator / Admin | 22 | ACC-2, ACC-3, ACC-9, USR-6..11, CHAT-1, BOT-2, BOT-3, MAP-1..3, MAP-8, CONTENT-1..3, SYS-1, SYS-3, SYS-4 |
| 3. Referee giải đấu | 9 | USR-12, TR-1, TR-2, TR-3, TR-6, TR-7a, TR-8, TR-9, SCORE-3 |
| 4. Spectator / Tourney client | 13 | ACC-5, TC-1..3, TR-12, TR-13, SPEC-1..6, CHAT-6 |
| 5. Tool API & Quy tắc hệ thống | 15 | API-1..6, ACC-10, NR-8, TR-4, TR-5, TR-11, SPEC-7, SCORE-5, SYS-2, SYS-5 |
| **Tổng** | **95** | |

---

## 1. Người chơi (36 stories)

### Tài khoản & Đăng nhập

- **ACC-1** *(Actor: Anyone | Source: owner, bancho)* — **Trạng thái:** `Chạy được ngay`
  - **Given:** Chế độ đăng ký tài khoản đang mở trong Settings và tên tài khoản hợp lệ chưa tồn tại.
  - **When:** Người dùng gửi yêu cầu đăng ký từ osu! client (`osu-register.php`).
  - **Then:** Tài khoản được tạo thành công với quyền mặc định `Player` và `Supporter`.

- **ACC-4** *(Actor: Player | Source: bancho)* — **Trạng thái:** `Chạy được ngay` *(W19 session times đã merge)*
  - **Given:** Tài khoản đang có một phiên osu! client hoạt động (`StableClient`).
  - **When:** Người chơi đăng nhập osu! client thứ hai bằng cùng tài khoản; sau đó thử lại khi phiên cũ im lặng > 10s, và kiểm tra phiên im lặng > 300s.
  - **Then:** Khi phiên cũ còn hoạt động, đăng nhập bị từ chối với `"User already logged in."`; sau 10s im lặng phiên cũ bị thay thế; sau 300s im lặng phiên tự hết hạn.

- **ACC-6** *(Actor: Player | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W19 đã merge)*
  - **Given:** Người chơi đã đăng nhập osu! client.
  - **When:** Người chơi đăng nhập đồng thời qua IRC (`IrcClient`) và REST API (`RestClient`), sau đó kiểm tra trạng thái im lặng.
  - **Then:** Mỗi loại phiên tồn tại độc lập; IRC thay thế được sau 10s im lặng và hết hạn sau 300s; mỗi lần đăng nhập API tạo phiên mới, không bị thay thế và hết hạn sau 8 giờ im lặng.

- **ACC-7** *(Actor: Player | Source: owner)* — **Trạng thái:** `Chạy được ngay`
  - **Given:** Người chơi đã đăng nhập và biết mật khẩu cũ.
  - **When:** Người chơi đổi mật khẩu mới có ít nhất 8 ký tự (và thử trường hợp < 8 ký tự hoặc sai mật khẩu cũ).
  - **Then:** Yêu cầu hợp lệ được chấp nhận; mật khẩu < 8 ký tự hoặc sai mật khẩu cũ bị từ chối; không có luồng email/recovery.

- **ACC-8** *(Actor: Player | Source: owner)* — **Trạng thái:** `Chạy được ngay`
  - **Given:** Người chơi đang mở đồng thời các phiên osu! client, IRC và API.
  - **When:** Người chơi thực hiện đăng xuất khỏi mọi nơi (sign out everywhere).
  - **Then:** Toàn bộ phiên hoạt động của tài khoản trên mọi kênh đều bị đóng.

### Hồ sơ & Quan hệ

- **USR-1** *(Actor: Signed in | Source: owner)* — **Trạng thái:** `Chạy được ngay`
  - **Given:** Người dùng đã đăng nhập (bất kỳ kênh nào).
  - **When:** Người dùng đọc hồ sơ công khai của một tài khoản qua `GET /v1/users/{id}`.
  - **Then:** Hệ thống trả về tên, quốc gia, avatar, thống kê và trạng thái online.

- **USR-2** *(Actor: Player | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W19 đã merge)*
  - **Given:** Người chơi đã đăng nhập; kiểm tra cả khi khóa `Profiles` đang tắt và đang bật.
  - **When:** Người chơi đổi tên và quốc gia của chính mình.
  - **Then:** Thành công khi khóa `Profiles` tắt; bị từ chối khi khóa `Profiles` bật.

- **USR-3** *(Actor: Player | Source: owner)* — **Trạng thái:** `Chạy được ngay`
  - **Given:** Người chơi đã đăng nhập.
  - **When:** Người chơi tải lên avatar hợp lệ (≤ 5 MiB, ≤ 4096 px), tải lên avatar vượt giới hạn, hoặc xóa avatar.
  - **Then:** Ảnh hợp lệ và thao tác xóa thành công; ảnh vượt giới hạn kích thước/độ phân giải bị từ chối.

- **USR-4** *(Actor: Player | Source: owner)* — **Trạng thái:** `Chạy được ngay`
  - **Given:** Người chơi A đã đăng nhập.
  - **When:** Người chơi A cài đặt thông điệp away và bật chế độ chỉ nhận tin nhắn từ bạn bè (và thử thay đổi cho người chơi B).
  - **Then:** Thay đổi cho chính mình thành công; thay đổi của người khác bị từ chối (`Denied`).

- **USR-5** *(Actor: Player | Source: owner)* — **Trạng thái:** `Chạy được ngay`
  - **Given:** Người chơi A đã đăng nhập.
  - **When:** Người chơi A thêm/xóa bạn bè, chặn/bỏ chặn người dùng và đọc danh sách bạn bè/chặn của mình.
  - **Then:** Chỉ chính người chơi A thao tác và đọc được danh sách của mình (trừ Console/Owner chỉ đọc).

### Phòng thường (Normal rooms)

- **NR-1** *(Actor: Player | Source: bancho)* — **Trạng thái:** `Chạy được ngay` *(W18 đã merge)*
  - **Given:** Người chơi đang ở màn hình lobby trong osu! client và khóa `Rooms` đang tắt.
  - **When:** Người chơi tạo một phòng thường mới từ osu! client.
  - **Then:** Người chơi được xếp vào làm Host của phòng; phòng xuất hiện trong danh sách lobby; mỗi người chơi chỉ ở tối đa 1 phòng tại một thời điểm.

- **NR-2** *(Actor: Player | Source: bancho)* — **Trạng thái:** `Chạy được ngay` *(W18 đã merge)*
  - **Given:** Có một phòng thường đang hiển thị ở lobby (có hoặc không có mật khẩu).
  - **When:** Người chơi gửi gói tin `MatchJoin` với mật khẩu đúng (hoặc sai).
  - **Then:** Mật khẩu đúng cho phép vào phòng; mật khẩu sai bị từ chối.

- **NR-3** *(Actor: Host | Source: bancho)* — **Trạng thái:** `Chạy được ngay` *(W20 host's mods đã merge)*
  - **Given:** Người chơi đang là Host của một phòng thường.
  - **When:** Host đổi beatmap, mods (khi freemod tắt và bật), team mode, win condition, size, tên phòng và mật khẩu từ osu! client.
  - **Then:** Cấu hình phòng được cập nhật; khi freemod tắt mods của host thành mods phòng, khi freemod bật thì speed-changing mods thuộc phòng còn các mods khác thuộc slot host.

- **NR-4** *(Actor: Player | Source: bancho)* — **Trạng thái:** `Chạy được ngay` *(W20 đã merge)*
  - **Given:** Người chơi đang ngồi trong một phòng thường với chế độ freemod đang bật (và so sánh khi freemod tắt).
  - **When:** Người chơi đổi mods của slot mình (bao gồm thử chọn speed-changing mods như DT/HT).
  - **Then:** Khi freemod bật, các mods hợp lệ của slot được cập nhật và speed-changing mods bị loại bỏ khỏi slot; khi freemod tắt, thay đổi từ người không phải host bị bỏ qua.

- **NR-5** *(Actor: Host | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W18 + W22 đã merge)*
  - **Given:** Người chơi đang là Host trong phòng thường.
  - **When:** Host gõ các lệnh `!mp` hợp lệ trong kênh `#multiplayer` của phòng và thử gõ `addref`/`removeref`/`listrefs`.
  - **Then:** Các lệnh quản lý phòng thường chạy thành công; `addref`/`removeref`/`listrefs` trả lời rằng phòng không có referee.

- **NR-6** *(Actor: Host | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W18 đã merge)*
  - **Given:** Host đang quản lý phòng thường có người chơi khác.
  - **When:** Host thực hiện kick, ban, move, chuyển host, invite, lock slot, hoặc `!mp close` từ client hoặc `#multiplayer`.
  - **Then:** Các thao tác có hiệu lực ngay; `!mp close` giải phóng phòng ngay lập tức kể cả khi đang có người chơi.

- **NR-7** *(Actor: Player | Source: bancho, owner)* — **Trạng thái:** `Chạy được ngay` *(W18 đã merge)*
  - **Given:** Người chơi A và B ở trong phòng thường, người chơi C ở ngoài phòng.
  - **When:** Người chơi A gửi tin nhắn vào `#multiplayer`.
  - **Then:** Chỉ người chơi A và B trong phòng nhận được tin nhắn; C không nhận được.

- **NR-9** *(Actor: Anyone outside | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W18 + W21 đã merge)*
  - **Given:** Có một phòng thường đang mở (chỉ có `RoomId`, không có `MatchId`).
  - **When:** Người ngoài xem danh sách lobby, truy vấn API `/v1/rooms/{id}`, `/v1/matches/{id}`, hoặc kết nối qua tourney client.
  - **Then:** Chỉ thấy thông tin niêm yết ở lobby; API và tourney client trả về không tìm thấy (404).

### Tham gia phòng giải đấu

- **TR-7** *(Actor: Player | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W18 đã merge)*
  - **Given:** Một phòng giải đấu đã được tạo và có invite link kèm mật khẩu.
  - **When:** Người chơi tham gia qua link (`RoomId` + mật khẩu) và thử tìm phòng ở lobby hoặc dùng `!mp join <MatchId>`.
  - **Then:** Vào được phòng bằng link + mật khẩu đúng; phòng không hiện ở lobby và `!mp join` bị từ chối với người chơi thường.

- **TR-10** *(Actor: Player | Source: bancho)* — **Trạng thái:** `Chạy được ngay`
  - **Given:** Người chơi đang ở một slot/team trong vòng đấu của phòng giải đấu.
  - **When:** Người chơi mất kết nối hoặc rời giữa vòng đấu rồi dùng invite link quay lại.
  - **Then:** Người chơi quay lại đúng phòng, trạng thái vòng đấu/slot/team được xử lý đúng theo hành vi `bancho.py`.

- **TR-14** *(Actor: Silenced player | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W18 + W22 đã merge)*
  - **Given:** Một người chơi đang bị silence.
  - **When:** Người chơi dùng invite link vào phòng giải đấu, sẵn sàng và chơi vòng đấu.
  - **Then:** Server cho phép người chơi vào phòng và thi đấu bình thường (chỉ chặn gửi tin nhắn chat).

### Chat & BasilBot cơ bản

- **CHAT-2** *(Actor: Player | Source: owner, bancho)* — **Trạng thái:** `Chạy được ngay`
  - **Given:** Hệ thống có các kênh autojoin mặc định (`#osu`, `#announce`, `#lobby`).
  - **When:** Người chơi đăng nhập bằng osu! client (và so sánh khi đăng nhập bằng REST API).
  - **Then:** Phiên osu! client tự động vào các kênh autojoin (`#osu` đọc/ghi, `#announce` chỉ đọc với Player, `#lobby`); phiên API không có hiện diện chat.

- **CHAT-3** *(Actor: Player | Source: bancho, owner)* — **Trạng thái:** `Chạy được ngay`
  - **Given:** Người chơi B đã chặn A hoặc bật chế độ chỉ nhận tin từ bạn bè (không kết bạn với A).
  - **When:** Người chơi A gửi tin nhắn riêng (PM) cho B, và A gửi PM cho `BasilBot`.
  - **Then:** PM tới B bị từ chối; PM tới `BasilBot` luôn được chấp nhận.

- **CHAT-4** *(Actor: Silenced user | Source: osu)* — **Trạng thái:** `Chạy được ngay` *(W22 đã merge)*
  - **Given:** Tài khoản đang trong thời gian bị silence.
  - **When:** Tài khoản gửi tin nhắn vào kênh công cộng, `#mp`, hoặc PM; đồng thời lắng nghe tin nhắn từ người khác.
  - **Then:** Mọi tin nhắn gửi đi đều bị từ chối; người dùng vẫn đọc được tin nhắn đến.

- **CHAT-5** *(Actor: Player | Source: owner)* — **Trạng thái:** `Chạy được ngay`
  - **Given:** Kênh `#osu` đã có các tin nhắn được gửi trước đó.
  - **When:** Người chơi mới đăng nhập và vào kênh `#osu`.
  - **Then:** Người chơi không nhận được lịch sử tin nhắn cũ trước thời điểm tham gia.

- **CHAT-7** *(Actor: IRC user | Source: owner)* — **Trạng thái:** `Chạy được ngay`
  - **Given:** Người chơi kết nối qua `IrcClient` hợp lệ.
  - **When:** Người chơi thực hiện vào kênh, gửi tin nhắn kênh/PM, hoặc bị silence trên IRC.
  - **Then:** Áp dụng đúng toàn bộ quy tắc quyền hạn và chặn giống như osu! client.

- **BOT-1** *(Actor: Signed in | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W22 đã merge)*
  - **Given:** Người chơi đã đăng nhập (osu! client hoặc IRC).
  - **When:** Người chơi gọi các lệnh `!help`, `!roll`, `!where`, `!faq`.
  - **Then:** BasilBot phản hồi kết quả hợp lệ theo cấu hình lời thoại cho mọi người dùng đã đăng nhập.

- **BOT-4** *(Actor: Signed in | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W22 đã merge)*
  - **Given:** Người chơi chỉ có quyền `Player`.
  - **When:** Người chơi gọi một lệnh yêu cầu quyền cao hơn (ví dụ `!silence` hoặc `!channel create`).
  - **Then:** Lệnh thực thi với quyền của chính người gõ (không mượn quyền của BasilBot) và bị từ chối.

### Beatmap, Score & Nội dung

- **MAP-4** *(Actor: Supporter | Source: bancho)* — **Trạng thái:** `Không tự động hóa được` *(một phần — xem ghi chú)*
  - **Given:** Tài khoản có quyền `Supporter` đăng nhập osu! client.
  - **When:** Kiểm tra gói tin đăng nhập từ server (có bit `Supporter`) và gọi endpoint `osu-search.php` / `osu-search-set.php`; riêng việc osu! client tự mở trình duyệt osu!direct là hành vi GUI nội bộ của client.
  - **Then:** Phần server (Supporter bit khi login và API search cho người chơi online) **chạy được ngay** (`W20` đã merge); phần trình duyệt UI bên trong osu! client thật **không tự động hóa được** từ backend vì không điều khiển được GUI của client osu! (stable) gốc.

- **MAP-5** *(Actor: Player | Source: bancho)* — **Trạng thái:** `Chạy được ngay` *(W20 đã merge)*
  - **Given:** Tài khoản chỉ có quyền `Player` (đã gỡ `Supporter`) và một beatmapset có sẵn trên server.
  - **When:** Người chơi tải beatmapset qua `/d/{setId}` (`OsuWebClient.DownloadSetAsync`).
  - **Then:** Tải thành công mà không cần quyền `Supporter`.

- **MAP-6** *(Actor: Supporter | Source: main, bancho)* — **Trạng thái:** `Chạy được ngay` *(W20 đã merge)*
  - **Given:** Beatmapset có nhiều độ khó thuộc các mode khác nhau và có trạng thái Ranked/Approved/Loved.
  - **When:** Người chơi gọi `osu-search.php` (`OsuWebClient.SearchAsync`).
  - **Then:** Dòng osu!direct trả về status theo chuẩn osu!api, số sao làm tròn 2 chữ số thập phân (invariant culture), và `@<mode>` đúng với từng độ khó.

- **MAP-7** *(Actor: Host | Source: bancho)* — **Trạng thái:** `Chạy được ngay` *(W20 đã merge)*
  - **Given:** Host chọn một beatmap theo MD5 hash mà server không lưu trữ.
  - **When:** Host đổi map phòng sang hash đó và người chơi khác báo trạng thái có/không có map.
  - **Then:** Server cho phép đặt map theo hash; người chơi không có map mang trạng thái "no map" và không thể bắt đầu cho họ.

- **SCORE-1** *(Actor: Player | Source: bancho, owner)* — **Trạng thái:** `Chạy được ngay`
  - **Given:** Người chơi hoàn thành một lượt chơi solo hoặc multiplayer trên beatmap có trên server.
  - **When:** Client gửi điểm kèm replay lên `osu-submit-modular-selector.php` (`OsuWebClient.SubmitScoreAsync`).
  - **Then:** Điểm và replay được lưu trữ; pp được tính chỉ để hiển thị.

- **SCORE-2** *(Actor: Player | Source: bancho)* — **Trạng thái:** `Chạy được ngay` *(W20 đã merge)*
  - **Given:** Beatmap có trạng thái Ranked, Approved hoặc Loved (và một beatmap Pending/WIP) kèm các điểm đã nộp.
  - **When:** Người chơi gọi `osu-osz2-getscores.php` với các tab Local, Top, Mods, Friends, Country.
  - **Then:** Map Ranked/Approved/Loved trả về bảng xếp hạng sắp xếp giảm dần theo score đúng bộ lọc từng tab; map không có leaderboard trả về `<status>|false`.

- **SCORE-4** *(Actor: Signed in | Source: owner)* — **Trạng thái:** `Chạy được ngay`
  - **Given:** Người chơi đã có điểm được nộp trên hệ thống.
  - **When:** Người dùng đọc thống kê người chơi (qua gói tin `UserStats` hoặc REST API).
  - **Then:** Trả về total score, ranked score, play count; không có xếp hạng pp.

- **CONTENT-4** *(Actor: Player | Source: bancho)* — **Trạng thái:** `Chạy được ngay`
  - **Given:** Người chơi đã đăng nhập.
  - **When:** Người chơi tải lên ảnh chụp màn hình qua `osu-screenshot.php` với ảnh hợp lệ và ảnh vượt quá giới hạn (10 MiB / 8192 px).
  - **Then:** Ảnh hợp lệ được lưu; ảnh vượt giới hạn bị từ chối.

---

## 2. Moderator / Admin (22 stories)

### Quản lý tài khoản & Quyền hạn

- **ACC-2** *(Actor: Moderator | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W19 đã merge)*
  - **Given:** Moderator đã đăng nhập vào API/Settings.
  - **When:** Moderator bật hoặc tắt công tắc cho phép đăng ký ở mục people settings.
  - **Then:** Trạng thái đăng ký thay đổi và ảnh hưởng ngay tới `ACC-1`.

- **ACC-3** *(Actor: Owner, console | Source: owner)* — **Trạng thái:** `Chạy được ngay`
  - **Given:** Owner (hoặc Console) đang thao tác tạo tài khoản.
  - **When:** Tạo tài khoản mới với các quyền được chọn (ví dụ `Tournament`, `Moderator`, `Developer`).
  - **Then:** Tài khoản được tạo thành công nếu chỉ chứa các quyền mà actor đang nắm giữ.

- **ACC-9** *(Actor: Owner, console | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W19 đã merge)*
  - **Given:** Một tài khoản người dùng đang tồn tại trên hệ thống.
  - **When:** Owner hoặc Console thực hiện xóa tài khoản đó (và thử bằng Moderator để đối chứng).
  - **Then:** Owner/Console xóa thành công; Moderator bị từ chối (`Denied`).

- **USR-6** *(Actor: Moderator | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W19 đã merge)*
  - **Given:** Moderator tác động lên tài khoản A (chỉ có `Player`/`Supporter`) và tài khoản B (có `Tournament` hoặc `Moderator`/`Developer`/`Owner`).
  - **When:** Moderator đổi tên, quốc gia, avatar hoặc mật khẩu của A và B.
  - **Then:** Thành công với A (dưới quyền); bị từ chối với B (không dưới quyền).

- **USR-7** *(Actor: Moderator | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W19 + W22 đã merge)*
  - **Given:** Moderator và một người chơi A dưới quyền.
  - **When:** Moderator thực hiện silence rồi unsilence A (và thử silence người có quyền `Tournament`/`Developer`/`Moderator`).
  - **Then:** A bị silence (chỉ đọc, không gửi chat được ở mọi nơi, vẫn chơi/vào phòng được) rồi được gỡ; target ngang/khác nhánh bị từ chối.

- **USR-8** *(Actor: Moderator | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W19 đã merge)*
  - **Given:** Người chơi A dưới quyền đang có nhiều phiên hoạt động (client, IRC, API).
  - **When:** Moderator buộc đăng xuất tài khoản A khỏi server.
  - **Then:** Toàn bộ phiên của A bị đóng ngay lập tức.

- **USR-9** *(Actor: Moderator | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W19 đã merge)*
  - **Given:** Người chơi A dưới quyền.
  - **When:** Moderator cấp hoặc gỡ quyền `Supporter` cho A (và thử cấp `Tournament`).
  - **Then:** Cấp/gỡ `Supporter` thành công; mọi quyền khác bị từ chối.

- **USR-10** *(Actor: Owner, console | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W19 đã merge)*
  - **Given:** Owner hoặc Console thao tác trên bất kỳ tài khoản nào.
  - **When:** Thực hiện các hành động quản trị và cấp/gỡ các quyền `Tournament`, `Moderator`, `Developer`, `Supporter`, đồng thời thử gỡ `Player`.
  - **Then:** Mọi quyền đều cấp/gỡ được ngoại trừ `Player` không bao giờ bị gỡ bỏ.

- **USR-11** *(Actor: Developer | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W19 đã merge)*
  - **Given:** Tài khoản chỉ có quyền `Developer` (+ `Player`/`Supporter`).
  - **When:** `Developer` thử thực hiện bất kỳ thao tác nào lên tài khoản người khác (đổi tên, silence, sign-out, cấp quyền).
  - **Then:** Tất cả đều bị từ chối (`Denied`).

### Quản lý kênh & Bot quản trị

- **CHAT-1** *(Actor: Moderator | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W22 + W23 đã merge)*
  - **Given:** Moderator đã đăng nhập.
  - **When:** Moderator tạo, cấu hình (quyền đọc, quyền ghi, autojoin, visibility) và xóa kênh chung qua API hoặc `!channel`.
  - **Then:** Kênh được tạo/cập nhật/xóa và áp dụng đúng quyền truy cập cho các người dùng.

- **BOT-2** *(Actor: Moderator | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W22 đã merge)*
  - **Given:** Moderator đã đăng nhập trên kênh chat hoặc PM với BasilBot.
  - **When:** Moderator thêm/sửa/xóa mục FAQ và chạy `!channel list/create/set/delete`.
  - **Then:** FAQ và cấu hình kênh được cập nhật; người chơi thường gọi các lệnh này bị từ chối.

- **BOT-3** *(Actor: Moderator | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W22 đã merge)*
  - **Given:** Moderator và người chơi A dưới quyền.
  - **When:** Moderator gõ `!silence <user> <duration> <reason>` và `!unsilence <user>`.
  - **Then:** Trạng thái silence của A được áp dụng đúng thời lượng/lý do và được gỡ bỏ khi chạy `!unsilence`.

### Quản lý Beatmap & Nội dung

- **MAP-1** *(Actor: Moderator | Source: owner, main)* — **Trạng thái:** `Chạy được ngay` *(W20 đã merge)*
  - **Given:** Moderator có một file `.osz` hợp lệ (≤ 100 MiB) và một file vượt giới hạn hoặc không phải Moderator.
  - **When:** Moderator tải `.osz` lên qua REST API (hoặc operator đặt vào `Data/` và scan).
  - **Then:** Beatmapset được import và lập chỉ mục cục bộ (không gọi mirror hay osu! API ngoài); người không có quyền `Moderator`/`Owner` bị từ chối.

- **MAP-2** *(Actor: Moderator | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W20 đã merge)*
  - **Given:** Beatmapset đang tồn tại trên server.
  - **When:** Moderator đổi trạng thái set (ví dụ Pending → Ranked / Loved).
  - **Then:** Chỉ bảng xếp hạng (leaderboard) bị ảnh hưởng; phòng multiplayer vẫn chọn và chơi được map ở mọi trạng thái.

- **MAP-3** *(Actor: Moderator | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W20 đã merge)*
  - **Given:** Moderator đánh dấu ẩn một beatmapset.
  - **When:** Người chơi thường và tài khoản `Tournament`/`Moderator` tìm kiếm hoặc xem trên osu!direct.
  - **Then:** Người chơi thường không thấy set bị ẩn; `Tournament`, `Moderator` và `Owner` vẫn thấy được.

- **MAP-8** *(Actor: Developer | Source: owner)* — **Trạng thái:** `Chạy được ngay`
  - **Given:** Beatmap đã có trên server và tài khoản có quyền `Developer`.
  - **When:** `Developer` kích hoạt tính lại số sao và pp cho beatmap.
  - **Then:** Giá trị sao và pp được tính lại; người không phải `Developer`/`Owner` bị từ chối.

- **CONTENT-1** *(Actor: Moderator | Source: owner)* — **Trạng thái:** `Chạy được ngay`
  - **Given:** Moderator đã đăng nhập và có các client đang online.
  - **When:** Moderator gửi thông báo tới toàn server hoặc tới danh sách người dùng chỉ định.
  - **Then:** Đúng nhóm người dùng nhận được gói tin thông báo.

- **CONTENT-2** *(Actor: Moderator | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(lưu ý về phần hiển thị UI client)*
  - **Given:** Moderator đã đăng nhập.
  - **When:** Moderator cập nhật banner, seasonal background hoặc icon menu qua API, sau đó client gọi endpoint lấy menu/seasonals (`OsuWebClient.GetSeasonalsAsync`, `AssetClient.GetMenuImageAsync`).
  - **Then:** API lưu và trả về đúng asset/URL cấu hình (phần kiểm tra hiển thị trực quan trên giao diện osu! client thật nằm ngoài phạm vi tự động hóa backend).

- **CONTENT-3** *(Actor: Moderator | Source: owner)* — **Trạng thái:** `Chạy được ngay`
  - **Given:** Hệ thống đã có screenshot do người chơi tải lên (`CONTENT-4`).
  - **When:** Moderator liệt kê danh sách screenshot và xóa một screenshot.
  - **Then:** Danh sách hiển thị đúng và screenshot bị xóa không còn truy cập được.

### Hệ thống & Vận hành

- **SYS-1** *(Actor: Developer | Source: owner)* — **Trạng thái:** `Chạy được ngay`
  - **Given:** Tài khoản có quyền `Developer` (và đối chứng với `Moderator`/`Player`).
  - **When:** `Developer` đọc diagnostics, kết nối live diagnostics SSE, gọi thu gom rác (GC), xóa cache hoặc reset bảng exception.
  - **Then:** Các thao tác diagnostics thành công với `Developer`/`Owner`; `Moderator` và `Player` bị từ chối.

- **SYS-3** *(Actor: Developer, Moderator | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W19 đã merge)*
  - **Given:** Tài khoản `Developer` và `Moderator`.
  - **When:** `Developer` sửa technical settings và thử sửa people settings; `Moderator` sửa people settings và thử sửa technical settings.
  - **Then:** Mỗi nhánh chỉ sửa được phân vùng của mình; sửa chéo phân vùng bị từ chối (`Denied`).

- **SYS-4** *(Actor: Owner, console | Source: owner)* — **Trạng thái:** `Không tự động hóa được` *(hoặc cần harness ngoài tiến trình)*
  - **Given:** Server Basil đang chạy với các client đang kết nối.
  - **When:** Owner hoặc Console kích hoạt tắt (shutdown) hoặc khởi động lại (restart) tiến trình server.
  - **Then:** Phần gửi thông báo tắt server có thể kiểm tra ở mức thông điệp/lifecycle, nhưng việc **tắt hẳn và khởi động lại tiến trình OS** không thể tự động hóa trọn vẹn trong một test xUnit in-process tiêu chuẩn (cần process manager/environment harness ngoài).

---

## 3. Referee giải đấu (9 stories)

- **USR-12** *(Actor: Tournament | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W18 + W19 đã merge)*
  - **Given:** Tài khoản có quyền `Tournament` (không có `Moderator`/`Owner`).
  - **When:** Tài khoản thử chỉnh sửa/silence tài khoản khác (bị từ chối) và thực hiện kick/ban/move/team/host trong một phòng giải đấu.
  - **Then:** Mọi tác động lên tài khoản bị từ chối; mọi thao tác trong phòng giải đấu thành công.

- **TR-1** *(Actor: Tournament | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W18 đã merge)*
  - **Given:** Tài khoản `Tournament` đang mở dưới 32 phòng giải đấu (và thử khi đạt giới hạn 32 phòng hoặc khi khóa `Rooms` bật).
  - **When:** Tạo phòng bằng `!mp make <name>` hoặc `POST /v1/rooms`.
  - **Then:** Trả về `MatchId`, tên kênh `#mp_<MatchId>` và invite link kèm mật khẩu; vượt 32 phòng hoặc khi khóa `Rooms` bật thì bị từ chối.

- **TR-2** *(Actor: Tournament | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W18 đã merge)*
  - **Given:** Tài khoản `Tournament` hợp lệ.
  - **When:** Tạo phòng bằng `!mp makeprivate <name>`.
  - **Then:** Phòng được tạo tương tự `TR-1` nhưng đánh dấu private, bị ẩn khỏi Viewer bên ngoài.

- **TR-3** *(Actor: Player without Tournament | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W18 đã merge)*
  - **Given:** Người chơi không có quyền `Tournament` (kể cả `Moderator` hoặc `Developer`).
  - **When:** Gọi `!mp make`, `!mp makeprivate` hoặc `POST /v1/rooms`.
  - **Then:** Yêu cầu bị từ chối (`Denied` / 403).

- **TR-6** *(Actor: Referee | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W18 đã merge)*
  - **Given:** Referee đang ở kênh `#mp_<MatchId>` của phòng giải đấu.
  - **When:** Referee gõ `!mp password <text>` và `!mp password` (không có tham số).
  - **Then:** Có `<text>` thì đổi mật khẩu thành `<text>`; không có tham số thì sinh mật khẩu ngẫu nhiên mới (không bao giờ rỗng) và gửi riêng cho người gõ.

- **TR-7a** *(Actor: Creator, Referee, Tournament | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W18 + W22 đã merge)*
  - **Given:** Creator, Referee hoặc tài khoản `Tournament` đã rời khỏi phòng giải đấu.
  - **When:** Gõ `!mp join <MatchId>` trong PM hoặc kênh chung (và thử với người chơi thường).
  - **Then:** Creator/Referee/`Tournament` vào lại phòng không cần mật khẩu; người chơi thường bị từ chối.

- **TR-8** *(Actor: Creator | Source: osu)* — **Trạng thái:** `Chạy được ngay` *(W18 + W22 đã merge)*
  - **Given:** Một phòng giải đấu đã mở với Creator và Referee R.
  - **When:** Creator chạy `!mp addref` / `!mp removeref` (tối đa 8 referee); Referee R thử chạy `!mp addref`.
  - **Then:** Creator thêm/xóa được tối đa 8 referee (thêm người thứ 9 bị từ chối); Referee R không có quyền sửa danh sách referee.

- **TR-9** *(Actor: Referee | Source: osu, owner)* — **Trạng thái:** `Chạy được ngay` *(W18 + W22 đã merge)*
  - **Given:** Tài khoản được thêm làm Referee trong phòng giải đấu.
  - **When:** Referee chạy các lệnh `!mp` (`start`, `abort`, `timer`, `map`, `mods`, `set`, `host`, `clearhost`, `kick`, `ban`, `move`, `team`, `lock`, `private`, `close`,...) trong `#mp_<MatchId>` hoặc qua API.
  - **Then:** Toàn bộ lệnh quản lý phòng hoạt động như Creator (trừ quản lý danh sách referee); khi vòng đấu đang chạy, lệnh thay đổi gameplay/slot bị khóa.

- **SCORE-3** *(Actor: Referee | Source: owner)* — **Trạng thái:** `Chạy được ngay`
  - **Given:** Một vòng đấu trong phòng giải đấu vừa kết thúc với các điểm số đã nộp.
  - **When:** Referee đọc kết quả vòng đấu theo từng `GameWinCondition` (Score, Accuracy, Combo, ScoreV2).
  - **Then:** Thứ hạng/kết quả vòng đấu được quyết định đúng theo win condition của phòng, không bao giờ dùng pp.

---

## 4. Spectator / Tourney client (13 stories)

- **ACC-5** *(Actor: Tournament | Source: owner, bancho)* — **Trạng thái:** `Chạy được ngay` *(W19 + W18 đã merge)*
  - **Given:** Tài khoản có quyền `Tournament` (và đối chứng với tài khoản chỉ có `Player`).
  - **When:** Mở nhiều phiên tourney client cùng lúc (1 manager + nhiều slot) và kiểm tra thời gian hết hạn sau 300s im lặng.
  - **Then:** Tài khoản `Tournament` mở được nhiều phiên tourney client song song (miễn trừ quy tắc 1 phiên); im lặng 300s tự hết hạn; `Player` thường bị từ chối.

- **TC-1** *(Actor: Tournament | Source: owner, bancho)* — **Trạng thái:** `Chạy được ngay` *(W18 đã merge)*
  - **Given:** Đang có phòng giải đấu `make` và phòng `makeprivate`.
  - **When:** Tài khoản `Tournament` dùng tourney client yêu cầu theo dõi phòng (`TourneyMatchJoinChannel` / `MatchId`).
  - **Then:** Vào xem được phòng `make` không cần mật khẩu và vào được phòng `makeprivate` theo quyền `Tournament`.

- **TC-2** *(Actor: Tournament | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W18 đã merge)*
  - **Given:** Đang có một phòng thường đang mở trong lobby.
  - **When:** Tourney client yêu cầu kết nối tới phòng thường đó.
  - **Then:** Server trả về không tìm thấy.

- **TC-3** *(Actor: Tournament | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(quyết định 2026-12-02 đã merge)*
  - **Given:** Tài khoản `Tournament` đang kết nối từ tourney client tới phòng giải đấu.
  - **When:** Đọc và gửi tin nhắn vào `#mp_<MatchId>` từ tourney client.
  - **Then:** Đọc và ghi được vào `#mp_<MatchId>` từ mọi client khi giữ quyền `Tournament`.

- **TR-12** *(Actor: Viewer | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W18 + W21 đã merge)*
  - **Given:** Một phòng giải đấu công khai (`!mp make`).
  - **When:** Viewer (người ngoài phòng) đọc room record, match report và nghe kênh `#mp_<MatchId>`.
  - **Then:** Đọc được đầy đủ thông tin ở chế độ chỉ đọc (không có quyền ghi/thay đổi phòng).

- **TR-13** *(Actor: Viewer | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W18 + W21 + commit `06209925` đã merge)*
  - **Given:** Một phòng giải đấu riêng tư (`!mp makeprivate`).
  - **When:** Viewer thường, người chơi trong phòng, Creator/Referee/`Tournament`, Moderator và Owner truy vấn room record, match report hoặc `#mp_<MatchId>`.
  - **Then:** Viewer thường nhận kết quả như phòng không tồn tại (404); người trong phòng, `Tournament`, Moderator và Owner xem được (Moderator và Owner chỉ đọc).

- **SPEC-1** *(Actor: Signed in | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W21 đã merge)*
  - **Given:** Người chơi A đang online trong osu! client (kể cả khi đang ở trong phòng `makeprivate`).
  - **When:** Người dùng B spectate A từ osu! client hoặc qua `GET /v1/users/{id}/spectate`.
  - **Then:** Phiên spectate được thiết lập thành công và nhận dữ liệu spectate.

- **SPEC-2** *(Actor: Player | Source: bancho, owner)* — **Trạng thái:** `Chạy được ngay` *(W21 đã merge)*
  - **Given:** Người chơi đang spectate mục tiêu X qua osu! client và đang mở một SSE stream `/v1/users/{Y}/spectate` qua API.
  - **When:** Người chơi chuyển sang spectate mục tiêu Z trong osu! client.
  - **Then:** Trong osu! client, spectator chuyển từ X sang Z; stream API đang mở trên Y vẫn giữ nguyên kết nối tới Y, không bị đổi hoặc đóng.

- **SPEC-3** *(Actor: Tournament | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W21 đã merge)*
  - **Given:** Tài khoản `Tournament` đã đăng nhập và có nhiều người chơi đang online.
  - **When:** Tài khoản mở nhiều SSE stream spectate đồng thời tới nhiều người chơi khác nhau.
  - **Then:** Mở thành công nhiều stream song song cho tới giới hạn stream mỗi user (`API-4`: 20 stream).

- **SPEC-4** *(Actor: Signed in | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W21 đã merge)*
  - **Given:** Người chơi X đang offline (không có phiên osu! client nào).
  - **When:** Người dùng gọi `GET /v1/users/{X}/spectate`.
  - **Then:** Server từ chối (409 Conflict).

- **SPEC-5** *(Actor: Player | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W21 đã merge)*
  - **Given:** Người chơi A đang online trong osu! client.
  - **When:** Người chơi A mở stream `/v1/users/{A}/spectate` cho chính mình.
  - **Then:** Stream API được phép mở và nhận bundle; osu! client của A được báo có spectator là chính A, vì client chỉ gửi replay frame khi đang được xem.

- **SPEC-6** *(Actor: Player | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W21 đã merge)*
  - **Given:** Người chơi B đã đưa người chơi A vào danh sách chặn (block).
  - **When:** Người chơi A spectate B (qua osu! client hoặc API).
  - **Then:** Server vẫn cho phép spectate bình thường; danh sách chặn không ảnh hưởng tới spectating.

- **CHAT-6** *(Actor: Player | Source: bancho)* — **Trạng thái:** `Chạy được ngay`
  - **Given:** Người chơi A đang được spectate bởi B, còn C không spectate A.
  - **When:** A hoặc B gửi tin nhắn vào kênh `#spectator`.
  - **Then:** Chỉ A và các spectator của A (B) nhận được tin nhắn; C không nhận được.

---

## 5. Tool API & Quy tắc hệ thống (15 stories)

### API & SSE

- **API-1** *(Actor: Viewer | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W21 đã merge)*
  - **Given:** Có một match giải đấu đã kết thúc và một match giải đấu đang chạy.
  - **When:** Viewer mở SSE tới `GET /v1/matches/{MatchId}`.
  - **Then:** Match đã kết thúc gửi 1 snapshot rồi đóng kết nối; match đang chạy gửi snapshot rồi stream các event cho đến khi nhận event `closed`; phòng `makeprivate` kiểm tra theo quyền.

- **API-2** *(Actor: Viewer | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W21 đã merge)*
  - **Given:** Có một phòng giải đấu đang mở và một phòng giải đấu đã đóng.
  - **When:** Viewer mở SSE tới `GET /v1/rooms/{MatchId}`.
  - **Then:** Phòng đang mở gửi snapshot rồi stream sự kiện live cho đến `closed`; phòng đã đóng trả về 404 (chỉ đọc báo cáo tại `/v1/matches/{MatchId}`).

- **API-3** *(Actor: Viewer | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W18 + W21 đã merge)*
  - **Given:** Đang có một phòng thường hoạt động (có `WireId`, không có `MatchId`).
  - **When:** Viewer gọi `GET /v1/rooms/{id}` hoặc `GET /v1/matches/{id}` với id của phòng thường.
  - **Then:** Cả hai route đều trả về 404 Not Found.

- **API-4** *(Actor: Signed in | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W21 đã merge)*
  - **Given:** Người dùng gọi các route SSE (kể cả spectate stream).
  - **When:** Gọi không có token, hoặc mở quá 20 stream đồng thời trên cùng một tài khoản.
  - **Then:** Thiếu token bị từ chối (401); vượt quá giới hạn stream/user bị từ chối.

- **API-5** *(Actor: System | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W21 đã merge)*
  - **Given:** Client đang mở stream SSE `/v1/matches/{MatchId}` hoặc `/v1/rooms/{MatchId}` của trận đang diễn ra.
  - **When:** Phòng có sự kiện mới (bắt đầu vòng, nộp điểm, đổi cài đặt, người chơi vào/ra).
  - **Then:** Stream đẩy sự kiện ngay lập tức theo event từ phòng (không chờ polling timer), và có thể kiểm tra bằng test hành vi độ trễ/tức thời hoặc qua kiến trúc event-driven.

- **API-6** *(Actor: Signed in | Source: owner)* — **Trạng thái:** `Chạy được ngay`
  - **Given:** Người dùng đã có token API hợp lệ.
  - **When:** Gọi `GET /v1/users/{id}`.
  - **Then:** Trả về JSON thuần (không phải SSE) đúng schema hồ sơ người dùng.

### Quy tắc hệ thống (System)

- **ACC-10** *(Actor: System | Source: owner, bancho)* — **Trạng thái:** `Chạy được ngay` *(W19 đã merge)*
  - **Given:** Tài khoản có mật khẩu đã băm bcrypt (cost 10) của chuỗi MD5 và Gateway đang bật giới hạn đăng nhập sai.
  - **When:** Đăng nhập đúng lần 1 rồi đăng nhập lại lần 2; và thử đăng nhập sai 5 lần liên tiếp trong 15 phút từ cùng địa chỉ/tài khoản.
  - **Then:** Lần đúng thứ 2 dùng lại kết quả ghi nhớ trong bộ nhớ cho tới khi đổi mật khẩu; 5 lần sai kích hoạt khóa 15 phút từ Gateway.

- **NR-8** *(Actor: System | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W18 đã merge)*
  - **Given:** Phòng thường chỉ còn 1 người chơi cuối cùng.
  - **When:** Người chơi cuối cùng rời phòng.
  - **Then:** Phòng được giải phóng ngay lập tức và không lưu match report.

- **TR-4** *(Actor: System | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W18 đã merge)*
  - **Given:** Creator đang online trên osu! client và chưa ở phòng nào (và trường hợp khác: Creator đang ngồi sẵn trong một phòng).
  - **When:** Creator tạo phòng giải đấu qua API hoặc `!mp make`.
  - **Then:** Nếu chưa ở phòng nào, Creator được tự động xếp vào làm Host phòng mới; nếu đang ở phòng khác thì giữ nguyên vị trí ở phòng cũ.

- **TR-5** *(Actor: System | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W18 đã merge)*
  - **Given:** Creator tạo phòng giải đấu mà không truyền mật khẩu.
  - **When:** Phòng được khởi tạo qua `!mp make` hoặc `POST /v1/rooms`.
  - **Then:** Hệ thống tự sinh mật khẩu ngẫu nhiên (không rỗng) và trả kèm invite link cho Creator.

- **TR-11** *(Actor: System | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(W18 đã merge — dùng `FakeTimeProvider`)*
  - **Given:** Một phòng giải đấu không còn người chơi nào bên trong.
  - **When:** Tua thời gian qua `FakeTimeProvider` tới ngưỡng cảnh báo và qua mốc 15 phút.
  - **Then:** Hệ thống phát cảnh báo trước khi đóng, sau 15 phút trống tự động đóng phòng và kết thúc match.

- **SPEC-7** *(Actor: System | Source: bancho)* — **Trạng thái:** `Chạy được ngay` *(W21 đã merge)*
  - **Given:** Người chơi A đang được spectate bởi B (client hoặc API).
  - **When:** A gửi các `SpectatorBundle` với mọi loại `SpectatorAction` (Start, CantSpectate, Frames, Pause, Unpause, End,...).
  - **Then:** Server chuyển tiếp đầy đủ mọi bundle tới các spectator của A.

- **SCORE-5** *(Actor: System | Source: owner)* — **Trạng thái:** `Chạy được ngay` *(commit `06209925` đã merge)*
  - **Given:** Có một điểm nộp bất thường (sai client hash hoặc dính cờ anticheat).
  - **When:** Hệ thống xử lý gói nộp điểm trong phòng giải đấu hoặc phòng thường/solo.
  - **Then:** Cảnh báo được gửi riêng tư tới staff phòng (Creator/Referee ở phòng giải đấu) và/hoặc Moderator; không bao giờ gửi công khai và không tự động khóa/restrict tài khoản.

- **SYS-2** *(Actor: — | Source: owner)* — **Trạng thái:** `Không tự động hóa được` *(quy định đóng gói/kiến trúc tĩnh, không có hành vi runtime của actor)*
  - **Given:** Phiên bản Basil được build từ mã nguồn hiện tại.
  - **When:** Kiểm tra cấu trúc ruleset đi kèm.
  - **Then:** Không có tính năng quản lý/tải động ruleset tại runtime (`Data/Rulesets/` đã bị gỡ); chỉ có thể kiểm tra bằng test kiến trúc/phụ thuộc tĩnh chứ không phải kịch bản người dùng runtime.

- **SYS-5** *(Actor: Any client of osu! stable | Source: bancho)* — **Trạng thái:** `Chạy được ngay`
  - **Given:** Client osu! (stable) đã đăng nhập.
  - **When:** Thực hiện các luồng phụ trợ: cập nhật presence, thống kê, danh sách bạn bè, error report, beatmap info, tải replay, menu.
  - **Then:** Server phản hồi đúng giao thức `bancho.py` trong phạm vi quy tắc của Basil.
