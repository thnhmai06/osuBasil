# U1 - Thiết kế kiểm thử hộp đen

Tài liệu thiết kế test case hộp đen cho issue **#13 - U1: Bảng case black-box**, lưu theo quy ước của [`tests/Design/README.md`](README.md) và [`docs/how-to/development/write-tests.md`](../../docs/how-to/development/write-tests.md).

> Các mã story (`ACC-4`, `TR-8`, `CHAT-2`, ...) và mục được trích bên dưới thuộc bản đặc tả cũ `docs/user-stories.md`, xem ở
> [commit acbf9343d](https://github.com/thnhmai06/osuBasil/blob/acbf9343d/docs/user-stories.md). Đặc tả đó nay nằm trong
> các trang `docs/explanation/` và mô tả hành vi theo code; khi hai bên khác nhau thì trang `docs/explanation/` thắng.

## Quy tắc áp dụng

1. **Specification-first - Quy tắc #2 và #3:** Toàn bộ Expected value được suy diễn độc lập từ spec gốc gồm `docs/user-stories.md`, `osuAkatsuki/bancho.py`, `osu! wiki`, `RFC 1459`, `RFC 2812`, `IRCv3 message-tags`, và `Microsoft Learn - Naming Files, Paths, and Namespaces`. Tuyệt đối không chạy code dưới test để lấy kết quả.
2. **Thứ tự ưu tiên spec:** `docs/user-stories.md` và `AGENTS.md` thắng tài liệu hoặc code cũ. Phần nào chưa quy định thì dùng hành vi `osu! stable`, `bancho.py`, `osu! wiki`, hoặc chuẩn giao thức tương ứng.
3. **Quy ước ID và ánh xạ sang mã test C#:**
   - Mỗi case mang một ID duy nhất từ `BB-01` đến `BB-281`.
   - Khi viết unit test ở các task `U3-U6`, đặt tên hàm theo mẫu `BB_<Số>_<HànhVi>`, gắn trait `[Trait("Technique", "BVA" | "EP" | "DT")]` và `[Trait("Source", "<nguồn>")]`.
   - Nếu code sai so với Expected value trong bảng và thuộc diện lỗi chủ ý, giữ test đỏ và gắn `[Trait("Finding", "F-xxx")]`.
4. **Cột Đối chiếu:** Chỉ ghi chú các điểm khác biệt tiềm ẩn giữa spec gốc và code hiện tại trên nhánh `develop` để người viết test nhận diện khả năng phát sinh `Finding`. Cột này không làm thay đổi Expected value.

## Mục lục phân vùng ID

| Mục | Kỹ thuật | Đối tượng kiểm thử | Phạm vi ID | Số case |
| --- | --- | --- | --- | --- |
| 1.1 | BVA | `IrcLines` 512 B / 8191 B tags và `IrcText` UTF-8 chunk 400 B / limit 450 char | `BB-01` - `BB-20` | 20 |
| 1.2 | BVA | `PasswordRules` >= 8, tối đa 128 | `BB-21` - `BB-28` | 8 |
| 1.3 | BVA | `RoomSlots` 1-16 chỉ số slot, 2-16 size phòng | `BB-29` - `BB-43` | 15 |
| 1.4 | BVA | `RoomMembers.AddReferee` với giới hạn < 8 trọng tài | `BB-44` - `BB-50` | 7 |
| 1.5 | BVA | `SessionRules` và `Session` tại ngưỡng 10 s / 300 s / 8 h | `BB-51` - `BB-66` | 16 |
| 1.6 | BVA | `PathValidation` biên độ dài, control char, device name, traversal | `BB-67` - `BB-86` | 20 |
| 2.1 | DT | `Md5Hash` / `Sha256Hash` parse | `BB-87` - `BB-102` | 16 |
| 2.2 | DT | Tên user `UserData.Name` và tên channel `GeneralChannelRecord`, `RoomChannelRules` | `BB-103` - `BB-133` | 31 |
| 2.3 | DT | `GameMods` theo mode `Standard`, `Taiko`, `Catch`, `Mania` và parse chuỗi mod | `BB-134` - `BB-171` | 38 |
| 2.4 | DT | `OsuVersionExtensions` gồm `Parse`, `TryParse`, `ToText` | `BB-172` - `BB-191` | 20 |
| 3.1 | DT | `UserAuthority.Covers` và ma trận quyền `USR-1..12` (mô hình privilege độc lập, 2026-12-03) | `BB-192` - `BB-217` | 26 |
| 3.2 | DT | `Room.Managers` theo kiểu phòng, vai trò phòng và quyền tài khoản | `BB-218` - `BB-239` | 22 |
| 3.3 | DT | `Grade` theo mode `osu!standard`, `osu!taiko`, `osu!catch`, `osu!mania` | `BB-240` - `BB-281` | 42 |

---

## 1. Boundary Value Analysis - BVA

### 1.1 `IrcLines` 512 byte và `IrcText` cắt UTF-8 theo byte

Quy ước biên từ spec:
- **RFC 1459 Mục 2.3 và RFC 2812 Mục 2.3:** Thông điệp IRC không tag dài tối đa 512 byte bao gồm `\r\n`, tức phần body trước `\r\n` tối đa 510 byte.
- **IRCv3 `message-tags`:** Phần tag `@tags ` dài tối đa 8191 byte gồm cả `@` mở đầu và `' '` kết thúc; phần còn lại giữ nguyên trần 512 byte gồm `\r\n`, nên tổng giới hạn wire là `8191 + 512 = 8703` byte kèm `\r\n`. Dòng vượt giới hạn bị từ chối bằng mã `417 ERR_INPUTTOOLONG`.
- **Basil `IrcWire` / `IrcText` và `docs/user-stories.md` mục `Capacity and limits`:** Tin nhắn chat osu! wire giới hạn 450 ký tự; khi chia mảnh gửi ra ngoài thì mỗi dòng tối đa 400 byte UTF-8 và không được cắt đôi một Unicode scalar value.

| ID | Thành phần / API | Điểm biên và đầu vào | Expected value | Nguồn spec | Đối chiếu |
| --- | --- | --- | --- | --- | --- |
| `BB-01` | `IrcLines.ReadAsync`, `BodyBytes` | Dòng ASCII không tag, body 509 B + `\r\n`, tổng 511 B wire | Đọc được chuỗi 509 B; hợp lệ vì <= 512 B wire | RFC 1459 Mục 2.3; IRCv3 `message-tags` | Biên dưới `max - 1` |
| `BB-02` | `IrcLines.ReadAsync`, `IrcListener` | Dòng ASCII không tag, body 510 B + `\r\n`, tổng 512 B wire | Đọc được chuỗi 510 B; hợp lệ đúng trần 512 B wire | RFC 1459 Mục 2.3; IRCv3 `message-tags` | Biên trên hợp lệ theo RFC |
| `BB-03` | `IrcLines.ReadAsync`, `IrcListener` | Dòng ASCII không tag, body 511 B + `\r\n`, tổng 513 B wire | Vượt trần 512 B wire; từ chối bằng `417 ERR_INPUTTOOLONG` | RFC 1459 Mục 2.3; IRCv3 `message-tags` | `IrcListener` đang check `BodyBytes > 512` sau khi cắt `\r\n`, nên có thể lọt 511-512 B |
| `BB-04` | `IrcLines.ReadAsync`, `IrcListener` | Dòng ASCII không tag, body 512 B + `\r\n`, tổng 514 B wire | Từ chối bằng `417 ERR_INPUTTOOLONG` | RFC 1459 Mục 2.3; `docs/user-stories.md` | Kiểm tra `BodyBytes == 512` kèm `\r\n` bị từ chối |
| `BB-05` | `IrcLines.ReadAsync`, `IrcListener` | Dòng ASCII không tag, body 513 B + `\r\n`, tổng 515 B wire | Từ chối bằng `417 ERR_INPUTTOOLONG` | RFC 1459 Mục 2.3; IRCv3 `message-tags` | Biên trên `max + 1` |
| `BB-06` | `IrcLines.BodyBytes` | Dòng có `@a=b ` dài 5 B gồm `@` và `' '`, cộng body 510 B | `BodyBytes = 510`, chỉ đếm phần sau `@tags ` | IRCv3 `message-tags` | Tag không cộng vào trần 512 B body |
| `BB-07` | `IrcLines.ReadAsync` | Tag tối đa 8191 B `@... ` + body 510 B + `\r\n`, tổng 8703 B wire | Hợp lệ, đọc đủ phần tag và body | IRCv3 `message-tags`; `IrcWire` | `ReadAsync` check `pending.Count >= 8703`: tag 8191 + body 512 = 8703 khiến byte `\r` kích overflow trả `null`, còn bare `\n` lại lọt |
| `BB-08` | `IrcLines.ReadAsync` | Tổng dòng wire 8704 B trước `\n`, vượt `MaxLineBytes = 8703` | Trả về `null` báo dòng quá dài | IRCv3 `message-tags`; `IrcWire.MaxLineBytes` | Stream vẫn phải đọc tiếp được dòng kế sau |
| `BB-09` | `IrcLines.ReadAsync` | 170 ký tự tiếng Việt 3-byte = 510 B UTF-8 + `\r\n` | `BodyBytes = 510`; hợp lệ | RFC 1459; UTF-8 IRCv3 | 170 chars tương ứng 510 UTF-8 bytes |
| `BB-10` | `IrcLines.ReadAsync` | 171 ký tự 3-byte = 513 B UTF-8 + `\r\n`, dù `string.Length = 171 < 512` | Vượt trần 512 B UTF-8; từ chối | RFC 1459; UTF-8 IRCv3 | Phân biệt số byte UTF-8 với số ký tự |
| `BB-11` | `IrcText.Lines` | Chuỗi ASCII dài 399 B | Trả 1 chunk độ dài 399 B | `IrcWire.MaxChunkBytes = 400` | Biên `max - 1` |
| `BB-12` | `IrcText.Lines` | Chuỗi ASCII dài 400 B | Trả 1 chunk độ dài 400 B | `IrcWire.MaxChunkBytes = 400` | Biên `max` |
| `BB-13` | `IrcText.Lines` | Chuỗi ASCII dài 401 B | Trả 2 chunks gồm 400 B và 1 B | `IrcWire.MaxChunkBytes = 400` | Biên `max + 1` |
| `BB-14` | `IrcText.Lines` | 397 B ASCII + 1 ký tự UTF-8 3-byte `'ệ'` = 400 B | Trả 1 chunk đủ 400 B, ký tự `'ệ'` nguyên vẹn | `IrcText` contract; UTF-8 safety | Cắt khít 400 B không vỡ rune |
| `BB-15` | `IrcText.Lines` | 398 B ASCII + 1 ký tự UTF-8 3-byte `'ệ'` = 401 B | Trả 2 chunks gồm 398 B ASCII và 3 B `'ệ'`, không cắt giữa rune | `IrcText` contract; UTF-8 safety | Vượt 400 B đúng 1 byte bởi rune 3 B |
| `BB-16` | `IrcText.Lines` | 399 B ASCII + ký tự 4-byte `U+1F600` + `'x'` = 404 B | Trả 2 chunks gồm 399 B ASCII và 5 B `U+1F600` + `'x'`, không sinh `U+FFFD` | `IrcText` contract; UTF-8 safety | Kiểm tra surrogate pair UTF-16 qua `EnumerateRunes` |
| `BB-17` | `IrcText.Lines` | Chuỗi có dòng rỗng xen giữa, mẫu `"a\r\n\nb"` | Bỏ dòng rỗng, trả `["a", "b"]` | `IrcText.Lines` contract | Ranh giới xuống dòng `\r`, `\n`, `\r\n` |
| `BB-18` | `IrcText.Limit` | Chuỗi ASCII dài 449, 450, 451 ký tự | 449 giữ nguyên; 450 giữ nguyên; 451 cắt còn 450 ký tự | `docs/user-stories.md` mục `Capacity`: osu! wire 450 | Tách thành 3 test method khi hiện thực |
| `BB-19` | `IrcText.Limit` | 449 ký tự `'a'` + 1 ký tự 4-byte `U+1F600` chiếm 2 char UTF-16, tổng `Length = 451` | Không được tạo chuỗi UTF-16 khuyết nửa surrogate gây `U+FFFD` khi encode UTF-8 | UTF-16 / Unicode safety | `text[..450]` hiện cắt thẳng theo `char`, có thể tách đôi surrogate pair `U+1F600` |
| `BB-20` | `IrcText.Pack` | Ghép các tên kênh sao cho tổng có dấu `' '` là 400 vs 401 ký tự | Độ dài tối đa sau khi ghép `' '` là 400; `395 + 1 + 4 = 400` gộp 1 dòng; `395 + 1 + 5 = 401` tách 2 dòng | `IrcWire.MaxChunkBytes = 400` | `IrcText.Pack` check `line.Length + entry.Length > 400` quên cộng 1 dấu `' '`, có thể ra 401 |

---

### 1.2 `PasswordRules` >= 8 ký tự

Quy ước biên từ spec:
- `docs/user-stories.md` mục `ACC-7` và `Capacity and limits`: Mật khẩu có ít nhất 8 ký tự, kiểm tra lúc đăng ký và đổi mật khẩu. Đây là quyết định `owner` cho Basil.
- `src/Basil.Domain/Users/PasswordRules.cs`: `MinLength = 8`, `MaxLength = 128`.
- So sánh với `bancho.py` `validate_password`: `bancho.py` đòi `8 <= len <= 32` và `len(set(password)) > 3`. Vì `docs/user-stories.md` mục `ACC-7` quy định độ dài từ 8 trở lên và không áp trần 32 hay yêu cầu ký tự phân biệt, chuẩn Basil lấy `>= 8` và `<= 128`.

| ID | API | Điểm biên và đầu vào | Expected value | Nguồn spec | Đối chiếu |
| --- | --- | --- | --- | --- | --- |
| `BB-21` | `PasswordRules.IsValid` | `""`, độ dài 0 | `false` | `docs/user-stories.md` mục `ACC-7` | Biên dưới cực trị |
| `BB-22` | `PasswordRules.IsValid` | `"aB3$eF7"`, độ dài 7, `Min - 1` | `false` | `docs/user-stories.md` mục `ACC-7` | Off-point dưới |
| `BB-23` | `PasswordRules.IsValid` | `"aB3$eF78"`, độ dài 8, `Min` | `true` | `docs/user-stories.md` mục `ACC-7` | On-point min |
| `BB-24` | `PasswordRules.IsValid` | `"aB3$eF789"`, độ dài 9, `Min + 1` | `true` | `docs/user-stories.md` mục `ACC-7` | In-point `Min + 1` |
| `BB-25` | `PasswordRules.IsValid` | Chuỗi 127 ký tự, `Max - 1` | `true` | `PasswordRules.MaxLength = 128` | In-point `Max - 1` |
| `BB-26` | `PasswordRules.IsValid` | Chuỗi 128 ký tự, `Max` | `true` | `PasswordRules.MaxLength = 128` | On-point max |
| `BB-27` | `PasswordRules.IsValid` | Chuỗi 129 ký tự, `Max + 1` | `false` | `PasswordRules.MaxLength = 128` | Off-point trên |
| `BB-28` | `PasswordRules.IsValid` | `"aaaaaaaa"` hoặc `"        "`, 8 ký tự lặp lại | `true` theo rule thuần độ dài >= 8 ở `ACC-7` | `docs/user-stories.md` `ACC-7` vs `bancho.py` | Lưu ý `bancho.py` đòi > 3 ký tự phân biệt; xác nhận policy với owner nếu cần chặn toàn khoảng trắng |

---

### 1.3 `RoomSlots` 1-16

Quy ước biên từ `docs/user-stories.md` mục `Glossary: Slot number`, `Capacity and limits`, `Quyết định #16`, `RoomRules`, và `RoomSlots`:
- Phòng luôn có 16 vị trí slot đánh số 1 đến 16 ở mọi tầng trừ osu! wire, nơi client dùng 0-15.
- Kích thước phòng khi dùng `Resize` hoặc `!mp size`: từ 2 đến 16 theo `MinPlayers = 2`, `MaxPlayers = 16`. Size giới hạn số slot mở khả dụng, không cắt số hiệu slot đang ngồi. Một người chơi vẫn có thể giữ slot 16 dù size phòng là 2.

| ID | Thao tác / API | Điểm biên và điều kiện | Expected value | Nguồn spec | Đối chiếu |
| --- | --- | --- | --- | --- | --- |
| `BB-29` | `RoomSlots[index]`, `ChangeSlot(p, index)` | `index = 0`, `MinSlot - 1` | `RoomSlots[0]` ném `ArgumentOutOfRangeException`; `ChangeSlot` và `MovePlayer` trả `SlotNotOpen` | `docs/user-stories.md` `Slot number`, Q#16 | Chặn wire index 0 rò vào Domain |
| `BB-30` | `RoomSlots[index]`, `ChangeSlot(p, index)` | `index = -1`, số âm | Ném `ArgumentOutOfRangeException` hoặc trả `SlotNotOpen` | `docs/user-stories.md` `Slot number` | Ngoài biên dưới |
| `BB-31` | `RoomSlots[index]`, `ChangeSlot(p, index)` | `index = 1`, `MinSlot`, slot trống | Lấy được `Slot.Index == 1`; chuyển slot trả `Ok, To = 1` | `docs/user-stories.md` `Slot number` | On-point min |
| `BB-32` | `RoomSlots[index]`, `ChangeSlot(p, index)` | `index = 2`, `MinSlot + 1`, slot trống | Thành công `Ok, To = 2` | `docs/user-stories.md` `Slot number` | Biên `Min + 1` |
| `BB-33` | `RoomSlots[index]`, `ChangeSlot(p, index)` | `index = 15`, `MaxSlot - 1`, slot trống | Thành công `Ok, To = 15` | `docs/user-stories.md` `Slot number` | Biên `Max - 1` |
| `BB-34` | `RoomSlots[index]`, `ChangeSlot(p, index)` | `index = 16`, `MaxSlot`, slot trống và mở | Lấy được `Slot.Index == 16`; chuyển slot trả `Ok, To = 16` | `docs/user-stories.md` `Slot number` | On-point max |
| `BB-35` | `RoomSlots[index]`, `ChangeSlot(p, index)` | `index = 17`, `MaxSlot + 1` | `RoomSlots[17]` ném `ArgumentOutOfRangeException`; `ChangeSlot` và `MovePlayer` trả `SlotNotOpen` | `docs/user-stories.md` `Slot number` | Off-point trên |
| `BB-36` | `RoomSlots.Resize(size)` | `size = 1`, `MinPlayers - 1` | Ném `ArgumentOutOfRangeException` hoặc từ chối setting | `docs/user-stories.md` `Capacity`: 2 to 16 | Phòng tối thiểu 2 chỗ |
| `BB-37` | `RoomSlots.Resize(size)` | `size = 2`, `MinPlayers`, phòng trống | Mở đúng 2 slot, khoá 14 slot trống còn lại | `docs/user-stories.md` `Capacity`: 2 to 16 | On-point min size |
| `BB-38` | `RoomSlots.Resize(size)` | `size = 16`, `MaxPlayers` | Mở toàn bộ 16 slot | `docs/user-stories.md` `Capacity`: 2 to 16 | On-point max size |
| `BB-39` | `RoomSlots.Resize(size)` | `size = 17`, `MaxPlayers + 1` | Ném `ArgumentOutOfRangeException` | `docs/user-stories.md` `Capacity`: 2 to 16 | Off-point trên size |
| `BB-40` | `RoomSlots.Seat(player)` | 15/16 slot có người, còn đúng 1 slot mở tại vị trí 16 | `Ok`, xếp người thứ 16 vào slot 16 | `docs/user-stories.md` `Capacity` | Sức chứa từ `Max - 1` lên `Max` |
| `BB-41` | `RoomSlots.Seat(player)` | Đủ 16/16 người, hoặc đủ `size` và slot trống đều đang khoá | Từ chối bằng `RoomActionResult.Full` | `docs/user-stories.md` `Capacity` | Vượt sức chứa tối đa |
| `BB-42` | `RoomSlots.Resize` + `Seat` | Người A ngồi ở slot 16, hạ `size = 2` rồi nhận thêm người B | Người A giữ nguyên slot 16 không bị đuổi; còn 1 slot trống mở cho người B | `docs/explanation/multiplayer/multiplayer.md`; `docs/user-stories.md` | Size đếm slot khả dụng chứ không giới hạn chỉ số slot |
| `BB-43` | `RoomSlots.LockSlot(actor, index)` | `actor` tự khoá slot mình, khoá slot `0`/`17`, khoá slot `1..16` người khác | Slot `0`/`17` -> `SlotNotOpen`; slot mình -> `OwnSlot`; slot người khác -> `Ok` và đuổi người đó ra | `RoomSlots.LockSlot`; `NR-6`, `TR-9` | Phủ biên chỉ số và quy tắc tự tác động |

---

### 1.4 `RoomMembers.AddReferee` với giới hạn < 8

Quy ước biên từ `docs/user-stories.md` mục `The two kinds of room`, `TR-8`, `Quyết định #4`:
- Chỉ phòng giải đấu `Tournament` mới có trọng tài, tối đa 8 trọng tài theo `MaxReferees = 8`, không tính Creator vì Creator tách riêng khỏi danh sách trọng tài. Phòng thường không có trọng tài.

| ID | Thao tác | Điểm biên và trạng thái ban đầu | Expected value | Nguồn spec | Đối chiếu |
| --- | --- | --- | --- | --- | --- |
| `BB-44` | `AddReferee(u1)` | Phòng giải đấu có 0 trọng tài | `RoomActionResult.Ok`; tổng trọng tài = 1 | `docs/user-stories.md` `TR-8` | Biên dưới `0 -> 1` |
| `BB-45` | `AddReferee(u8)` | Phòng giải đấu có 7 trọng tài, `u8` là người mới | `RoomActionResult.Ok`; tổng trọng tài = 8 | `docs/user-stories.md` `TR-8` | Biên hợp lệ đạt trần 8 |
| `BB-46` | `AddReferee(u9)` | Phòng giải đấu đã có 8 trọng tài, `u9` là người mới | `RoomActionResult.TooManyReferees`; tổng trọng tài giữ nguyên 8 | `docs/user-stories.md` `TR-8` | Off-point vượt trần |
| `BB-47` | `AddReferee(creator)` | Phòng giải đấu có 0 hoặc 7 trọng tài, truyền `Creator` | `RoomActionResult.IsCreator` | `docs/explanation/multiplayer/multiplayer.md` | Creator tách biệt khỏi suất 8 |
| `BB-48` | `AddReferee(u8)` | Phòng đã có 8 trọng tài, thêm lại chính `u8` đã là trọng tài | `RoomActionResult.AlreadyReferee`, không thêm trùng và không báo nhầm `TooManyReferees` | `RoomMembers.AddReferee` | Kiểm tra thứ tự guard |
| `BB-49` | `RemoveReferee` + `AddReferee(u9)` | Đang có 8 trọng tài -> xoá 1 người còn 7 -> thêm `u9` | Xoá -> `Ok`; thêm `u9` -> `Ok`, trở lại 8 | `docs/user-stories.md` `TR-8` | Giải phóng suất trọng tài |
| `BB-50` | `AddReferee(u1)` | Phòng thường `Normal`, số trọng tài = 0 | `RoomActionResult.NotTournament` | `docs/user-stories.md` `The two kinds of room` | Phòng thường trần = 0 |

---

### 1.5 `SessionRules` 10 s / 300 s / 8 h

Quy ước biên từ `docs/user-stories.md` `ACC-4`, `ACC-5`, `ACC-6`, `Capacity and limits`, và `docs/explanation/users/identity-and-privileges.md`:
- Trạng thái theo thời gian im lặng `elapsed = now - LastActiveAt`, dùng `FakeTimeProvider` và tuyệt đối không dùng `Thread.Sleep`:
  - `< 10 s`: `Active`, từ chối đăng nhập mới cùng loại exclusive bằng `Active` / `AlreadyOnline`.
  - `>= 10 s` và `< ExpiresAfter`: `Replaceable`, `GiveWay` đóng phiên cũ với lý do `Replaced` và trả `Ok`.
  - `>= ExpiresAfter`: `Expired`. Thời hạn `ExpiresAfter` là `300 s` cho `Stable`, `StableTourney`, `Irc`; và `8 h = 28 800 s` cho `Api`. Gọi `Heartbeat` khi `Expired` sẽ đóng phiên với `TimedOut` và trả `Expired`.
- Tính độc quyền `IsExclusive`: `Stable` và `Irc` chỉ tối đa 1 phiên mở mỗi tài khoản; `StableTourney` và `Api` cho phép nhiều phiên song song.

| ID | Loại phiên | Điểm biên `elapsed = now - LastActiveAt` | Expected cho `StatusAt`, `GiveWay`, `Heartbeat` | Nguồn spec | Đối chiếu |
| --- | --- | --- | --- | --- | --- |
| `BB-51` | `Stable` | `0 s`, vừa hoạt động | `StatusAt = Active`; `GiveWay -> Active`; `Heartbeat -> Ok` | `docs/user-stories.md` `ACC-4`; `SessionRules` | Biên 0 |
| `BB-52` | `Stable` | `9 s` | `StatusAt = Active`; `GiveWay -> Active` | `docs/user-stories.md` `ACC-4` | Biên `10 s - 1 s` |
| `BB-53` | `Stable` | `9.999 s` | `StatusAt = Active`; `GiveWay -> Active` | `docs/explanation/users/identity-and-privileges.md` | Sub-second off-point dưới 10 s |
| `BB-54` | `Stable` | `10.000 s` | `StatusAt = Replaceable`; `GiveWay -> Ok`, đóng phiên cũ với `Replaced` | `docs/explanation/users/identity-and-privileges.md` | On-point đúng 10 s |
| `BB-55` | `Irc` | `10.001 s` | `StatusAt = Replaceable`; `GiveWay -> Ok` với `Replaced` | `docs/user-stories.md` `ACC-6` | Áp dụng cho `Irc` |
| `BB-56` | `Stable` | `299.999 s` | `StatusAt = Replaceable`; `Heartbeat -> Ok` và gia hạn `LastActiveAt` | `docs/user-stories.md` `ACC-4`; `SessionRules` | Biên `300 s - 1 ms` |
| `BB-57` | `Stable` | `300.000 s` | `StatusAt = Expired`; `Heartbeat -> Expired` với `TimedOut`; `GiveWay -> Ok` với `TimedOut` | `docs/explanation/users/identity-and-privileges.md` | On-point đúng 300 s |
| `BB-58` | `Irc` | `300.000 s` | `StatusAt = Expired`; `Heartbeat -> Expired` với `TimedOut` | `docs/user-stories.md` `ACC-6` | Hạn `Irc` = 300 s |
| `BB-59` | `StableTourney` | `10.000 s` và `299.999 s` | `IsExclusive = false`; ở 10 s là `Replaceable` nhưng không bị phiên Tourney khác thay thế; ở 299.999 s chưa hết hạn | `docs/user-stories.md` `ACC-5` | Không giới hạn 1 phiên |
| `BB-60` | `StableTourney` | `300.000 s` | `StatusAt = Expired`; `Heartbeat -> Expired` với `TimedOut` | `docs/user-stories.md` `ACC-5` | Hạn `StableTourney` = 300 s |
| `BB-61` | `Api` | `300.000 s` | Vẫn còn hạn: `StatusAt = Replaceable`; `Heartbeat -> Ok` | `docs/user-stories.md` `ACC-6` | Không nhầm ngưỡng 300 s |
| `BB-62` | `Api` | `7 h 59 m 59.999 s` hay `28 799.999 s` | Chưa hết hạn: `StatusAt = Replaceable`; `Heartbeat -> Ok`; resume được bằng token | `docs/user-stories.md` `ACC-6` | Biên `8 h - 1 ms` |
| `BB-63` | `Api` | `8 h 00 m 00.000 s` hay `28 800 s` | `StatusAt = Expired`; `Heartbeat -> Expired` với `TimedOut` | `docs/explanation/users/identity-and-privileges.md` | On-point đúng 8 h |
| `BB-64` | `Api` | `8 h + 1 ms`, kiểm tra `IsExclusive` | `IsExclusive = false`; `StatusAt = Expired` | `docs/user-stories.md` `ACC-6` | Biên `8 h + 1 ms` |
| `BB-65` | Bất kỳ | Phiên đã `Ended` ở `t = 5 s`, kiểm tra lại ở `t = 12 s` và `t = 400 s` | Giữ nguyên `Ended`, không chuyển sang `Replaceable`/`Expired`, giữ nguyên `EndedAt` và `Reason` | `Session.cs` contract | Trạng thái kết thúc là bất biến |
| `BB-66` | `Stable` | `Heartbeat` tại `t = 250 s`, sau đó check ở `t = 549.999 s` vs `t = 550.000 s` | `549.999 s` -> `Replaceable`; `550.000 s` -> `Expired` | `docs/explanation/users/identity-and-privileges.md` | Mốc hết hạn trượt theo `LastActiveAt` |

---

### 1.6 `PathValidation`

Quy ước biên từ `src/Basil.Shared/Utilities/PathValidation.cs` và tài liệu Microsoft Learn `Naming Files, Paths, and Namespaces`:
- Đường dẫn tương đối an toàn: không rỗng, không `\0` hoặc control char `0x01-0x1F`, không dẫn xuất tuyệt đối `/` hay ký tự ổ đĩa `:`, không `..`, không kết thúc segment bằng `.` hoặc `' '`, không chứa `< > : " | ? *`, không trùng Windows reserved device names `CON`, `PRN`, `AUX`, `NUL`, `COM1-COM9`, `LPT1-LPT9` bất kể hoa/thường và phần mở rộng.

| ID | API | Điểm biên và đầu vào | Expected value | Nguồn spec | Đối chiếu |
| --- | --- | --- | --- | --- | --- |
| `BB-67` | `IsValidPath`, `TryNormalizePath` | `null` | `IsValidPath = false` | C# Null contract | Rỗng tuyệt đối |
| `BB-68` | `TryNormalizePath` | `""` và `"   "` | `false`, `canonical = null` | `PathValidation` contract | Độ dài trimmed = 0 |
| `BB-69` | `IsValidPath`, `TryNormalizePath` | `"a"` | `true`, `canonical = "a"` | Biên độ dài tối thiểu | Min valid path |
| `BB-70` | `TryNormalizePath` | Ký tự điều khiển `\x00` mẫu `"a\0b"` và `\x1F` mẫu `"a\x1fb"` | `false` | Windows Naming Files: control chars 0-31 | Biên trên ký tự điều khiển `0x1F` |
| `BB-71` | `IsValidPath`, `TryNormalizePath` | Ký tự in đầu tiên `\x20` ở giữa tên mẫu `"my map.osz"` | `true`, `canonical = "my map.osz"` | Windows Naming Files: `0x20` hợp lệ giữa tên | On-point biên `0x20` |
| `BB-72` | `IsValidPath`, `TryNormalizePath` | Khoảng trắng bao ngoài mẫu `" a/b.txt "` | `IsValidPath = false`; `TryNormalizePath = true`, ra `"a/b.txt"` | `PathValidation` contract | Phân biệt kiểm tra nguyên trạng với chuẩn hoá |
| `BB-73` | `TryNormalizePath` | Khoảng trắng cuối segment trung gian `"dir /file.txt"` hoặc dấu chấm cuối `"file."`, `"dir./a"` | `false` | Windows Naming Files | Cấm kết thúc tên bằng `' '` hoặc `'.'` |
| `BB-74` | `IsValidPath`, `TryNormalizePath` | Dấu chấm đầu tên `".gitignore"`, `".osu"` và `..` trong tên `"a..b.txt"` | `true`, `IsValidPath = true` | POSIX/Win32 dotfiles | Phân biệt segment `..` đứng riêng với chuỗi `..` nằm trong tên |
| `BB-75` | `TryNormalizePath` | Segment `"."`, `"./a/./b"`, `"a//b"` | `"." -> false`; `"./a/./b"` và `"a//b"` -> `TryNormalizePath = true` ra `"a/b"`, `IsValidPath = false` | `PathValidation` normalization | Lọc segment rỗng và `.` |
| `BB-76` | `TryNormalizePath` | Path traversal: `".."`, `"../a"`, `"a/../b"`, `"a/.."` | Tất cả trả `false` | OWASP Path Traversal; `PathValidation` | Cấm hoàn toàn `..` |
| `BB-77` | `TryNormalizePath` | Đường dẫn tuyệt đối hoặc ổ đĩa: `"/a/b"`, `"C:/a"`, `"C:a"` | `false` | Relative path constraint | Khởi đầu `/` hoặc chứa `:` |
| `BB-78` | `TryNormalizePath` | Dấu `\` mẫu `"dir\\sub\\map.osu"` | `TryNormalizePath = true` ra `"dir/sub/map.osu"`; `IsValidPath = false` | `PathValidation` | Chuẩn hoá `\` thành `/` |
| `BB-79` | `TryNormalizePath` | Từng ký tự cấm Windows: `<`, `>`, `:`, `"`, `\|`, `?`, `*` | Tất cả trả `false` | Windows Naming Files | Kiểm từng ký tự bằng `[Theory]` |
| `BB-80` | `TryNormalizePath` | Device name 3 ký tự: `"CON"`, `"con"`, `"PRN.txt"`, `"sub/AUX.osz"`, `"NUL"` | `false` | Microsoft Learn: Reserved names | Bỏ qua hoa/thường và phần mở rộng |
| `BB-81` | `TryNormalizePath` | Hàng xóm của device name 3 ký tự: `"CO"`, `"CONN"`, `"NUL1"`, `"mycon.txt"` | `true` | Microsoft Learn | Tránh chặn nhầm tên hợp lệ |
| `BB-82` | `TryNormalizePath` | Biên cổng `COM0`, `LPT0` | `true` | Microsoft Learn: chỉ cấm `COM1-9`, `LPT1-9` | Biên dưới `1 - 1` |
| `BB-83` | `TryNormalizePath` | Biên cổng `COM1`, `LPT1`, `COM1.txt` | `false` | Microsoft Learn: `COM1-COM9`, `LPT1-LPT9` | On-point min `1` |
| `BB-84` | `TryNormalizePath` | Biên cổng `COM9`, `LPT9`, `com9.osu` | `false` | Microsoft Learn: `COM1-COM9`, `LPT1-LPT9` | On-point max `9` |
| `BB-85` | `TryNormalizePath` | Biên cổng `COM10`, `LPT10` | `true` | Microsoft Learn: `COM1-COM9`, `LPT1-LPT9` | Biên trên `9 + 1` |
| `BB-86` | `TryNormalizePath` | Device name có chỉ số trên `COM¹`, `LPT²` | Theo Microsoft Learn: bị Win32 cấm nên trả `false` | Microsoft Learn: liệt kê thêm `COM¹-COM³`, `LPT¹-LPT³` | `IsWindowsDeviceName` hiện chỉ check `'1'..'9'` ASCII |

---

## 2. Decision Tables - Bảng quyết định cho parse và kiểm tra đầu vào

Mỗi bảng ở mục này liệt kê điều kiện lấy từ đặc tả thành các cột, mỗi dòng là một luật (rule) kết hợp giá trị điều kiện với hành động mong đợi.

Quy ước ô điều kiện: `Có` = điều kiện đúng; `Không` = điều kiện sai; `*` = không ảnh hưởng tới kết quả; `-` = không áp dụng, vì case kiểm tra một API khác (round-trip, vector chuẩn, so sánh bằng, chuỗi mod) và điều kiện của bảng không mô tả được đầu vào đó.

### 2.1 `Md5Hash` / `Sha256Hash` parse

Quy tắc spec:
- **MD5 hex:** Đúng 32 ký tự hex `[0-9a-fA-F]`, chuẩn hoá chữ thường vào `HashValue`.
- **SHA-256 hex:** Đúng 64 ký tự hex `[0-9a-fA-F]`, chuẩn hoá chữ thường vào `HashValue`.
- **Khoảng trống API hiện tại:** `Md5Hash` đã cài `IParsable<Md5Hash>` với `Parse`/`TryParse`, còn `Sha256Hash` trên nhánh `develop` mới có constructor `Sha256Hash(string)`. Bảng dưới kiểm thử cả hợp đồng parse lẫn constructor.

Điều kiện: C1 đầu vào là `null`; C2 độ dài so với độ dài chuẩn (32 cho MD5, 64 cho SHA-256); C3 mọi ký tự thuộc `[0-9a-fA-F]`; C4 có chữ hoa.

| ID | Đối tượng | C1 `null` | C2 Độ dài | C3 Toàn hex | C4 Có chữ hoa | Đầu vào mẫu | Expected value | Nguồn spec | Đối chiếu |
| --- | --- | :---: | :---: | :---: | :---: | --- | --- | --- | --- |
| `BB-87` | `Md5Hash.TryParse`, `Parse` | `Không` | `= 32` | `Có` | `Không` | `"d41d8cd98f00b204e9800998ecf8427e"` | `TryParse = true`; `HashValue` khớp nguyên vẹn | RFC 1321; `IParsable<Md5Hash>` | Luật chữ thường |
| `BB-88` | `Md5Hash.TryParse`, `Parse` | `Không` | `= 32` | `Có` | `Có` | `"D41D8CD98F00B204E9800998ECF8427E"` | `TryParse = true`; `HashValue` chuẩn hoá thành chữ thường | RFC 1321; `Md5Hash` contract | Case-insensitive, lưu lowercase |
| `BB-89` | `Md5Hash.TryParse`, `Parse` | `Có` | `*` | `*` | `*` | `null` | `TryParse = false`; `Parse(null!)` ném `FormatException` | `IParsable` / `Md5Hash` contract | Constructor `new Md5Hash((string)null!)` ném `ArgumentNullException` |
| `BB-90` | `Md5Hash.TryParse`, `Parse` | `Không` | `< 32` | `*` | `*` | `""`, chuỗi 31 ký tự hex | `TryParse = false`; `Parse` ném `FormatException` | RFC 1321: 128-bit = 32 hex | Biên dưới |
| `BB-91` | `Md5Hash.TryParse`, `Parse` | `Không` | `> 32` | `*` | `*` | Chuỗi 33 hex và chuỗi 64 hex | `TryParse = false`; `Parse` ném `FormatException` | RFC 1321: 128-bit = 32 hex | Biên trên |
| `BB-92` | `Md5Hash.TryParse`, `Parse` | `Không` | `*` | `Không` | `*` | Chuỗi chứa `'g'`, `'-'`, `'_'`, tiền tố `"0x"`, hoặc dấu cách bao ngoài | `TryParse = false`; `Parse` ném `FormatException` | Hex grammar | Kiểm ký tự lỗi ở đầu, giữa, cuối |
| `BB-93` | `Md5Hash` | `-` | `-` | `-` | `-` | Round-trip từ `byte[]`: `[0x01, 0x02, 0x03]` và `[]` | Sinh 32 hex lowercase; `Md5Hash.Parse(h.ToString()) == h` | RFC 1321 | `Md5HashTests.cs` mới có 1 test `[]` |
| `BB-94` | `Sha256Hash` `Parse` / ctor | `Không` | `= 64` | `Có` | `Không` | `"e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855"` | Hợp lệ; `HashValue` khớp nguyên vẹn | FIPS 180-4 SHA-256 | `Sha256Hash` chưa có `Parse`/`TryParse` như `Md5Hash` |
| `BB-95` | `Sha256Hash` `Parse` / ctor | `Không` | `= 64` | `Có` | `Có` | Chuỗi 64 hex in hoa `"E3B0C442..."` | Hợp lệ; chuẩn hoá thành chữ thường `"e3b0c442..."` | FIPS 180-4; `Sha256Hash` contract | Case-insensitive |
| `BB-96` | `Sha256Hash` `Parse` / ctor | `Có` | `*` | `*` | `*` | `null` | `TryParse = false` hoặc ctor ném `ArgumentNullException` | C# contract | Thiếu `TryParse` cần đánh dấu nếu test parse |
| `BB-97` | `Sha256Hash` `Parse` / ctor | `Không` | `< 64` | `*` | `*` | `""`, chuỗi 32 hex MD5, chuỗi 63 hex | Từ chối bằng `FormatException`, `ArgumentException` hoặc `TryParse = false` | FIPS 180-4: 256-bit = 64 hex | Không chấp nhận độ dài MD5 |
| `BB-98` | `Sha256Hash` `Parse` / ctor | `Không` | `> 64` | `*` | `*` | Chuỗi 65 hex | Từ chối | FIPS 180-4: 256-bit = 64 hex | Biên trên |
| `BB-99` | `Sha256Hash` `Parse` / ctor | `Không` | `= 64` | `Không` | `*` | Chuỗi 64 ký tự chứa `'z'`, khoảng trắng, `'-'` | Từ chối | Hex grammar | |
| `BB-100` | `Sha256Hash(byte[])` | `-` | `-` | `-` | `-` | Vector chuẩn FIPS 180-4 cho input rỗng `[]` | `"e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855"` | NIST FIPS 180-4 / RFC 6234 | Vector chuẩn kiểm chứng hàm băm |
| `BB-101` | `Md5Hash`, `Sha256Hash` | `-` | `-` | `-` | `-` | Equality hai instance khác hoa/thường: `new Md5Hash(lower) == new Md5Hash(upper)` và tương tự với `Sha256Hash` | `Equals = true` và `GetHashCode` bằng nhau | Value equality | Kiểm tra `readonly record struct` |
| `BB-102` | `Md5Hash`, `Sha256Hash` | `-` | `-` | `-` | `-` | `ComputeAsync` trên `MemoryStream([])` | Khớp vector RFC 1321 / FIPS 180-4; round-trip lại hợp lệ | RFC 1321 / FIPS 180-4 | |

---

### 2.2 Tên user và tên channel

#### Phần A - Tên user: `UserData.Name`, `NormalizedName`, `TryNormalize`

Quy tắc spec từ `docs/user-stories.md` `ACC-1`, `docs/explanation/users/identity-and-privileges.md`, `bancho.py` `USERNAME` & `validate_username`, và `osu! wiki`:
- Ký tự hợp lệ: `a-z`, `A-Z`, `0-9`, `_`, `-`, `[`, `]`, và dấu cách `' '` đơn ở bên trong.
- So sánh danh tính qua `NormalizedName`: không phân biệt hoa/thường và dấu cách `' '` tương đương `_`.
- Các điểm cần đối chiếu giữa `bancho.py` và `Basil`:
  1. Độ dài tối thiểu: `bancho.py` dùng 2-15 ký tự qua regex `^[\w \[\]-]{2,15}$`; `osu!` và `UserData.Name` dùng 3-15 ký tự.
  2. Trộn `' '` và `'_'` cùng tên, ví dụ `"a_b c"`: `bancho.py` `validate_username` từ chối; `UserData.Name` hiện chấp nhận.
  3. Toàn chữ số, ví dụ `"12345"`: `UserData.Name` từ chối; regex `bancho.py` không chặn.

Điều kiện: C1 đầu vào là `null`; C2 độ dài (`0-1`, `2`, `3-15`, `> 15`); C3 mọi ký tự thuộc `[a-zA-Z0-9_\-\[\] ]` ASCII; C4 có dấu cách ở đầu, cuối hoặc hai dấu cách liền nhau; C5 trộn cả `' '` và `'_'`; C6 toàn chữ số.

| ID | C1 `null` | C2 Độ dài | C3 Ký tự hợp lệ | C4 Dấu cách sai vị trí | C5 Trộn `' '` và `'_'` | C6 Toàn số | Đầu vào mẫu | Expected value | Nguồn spec | Đối chiếu |
| --- | :---: | :---: | :---: | :---: | :---: | :---: | --- | --- | --- | --- |
| `BB-103` | `Không` | `3-15` | `Có` | `Không` | `Không` | `Không` | `"abc"` | Hợp lệ; `NormalizedName = "abc"` | `osu!`; `UserData.Name` | On-point min = 3 |
| `BB-104` | `Không` | `3-15` | `Có` | `Không` | `Không` | `Không` | `"Abcdef123456789"` dài 15 ký tự | Hợp lệ; `NormalizedName = "abcdef123456789"` | `bancho.py`; `osu!` | On-point max = 15 |
| `BB-105` | `Không` | `3-15` | `Có` | `Không` | `Không` | `Không` | `"[a-b c1]"` | Hợp lệ; `NormalizedName = "[a-b_c1]"` | `osu! wiki`: `a-zA-Z0-9_-[] ` | Đủ nhóm ký tự hợp lệ; trường hợp trộn `'_'` và `' '` tách riêng ở `BB-112` |
| `BB-106` | `Không` | `3-15` | `Có` | `Không` | `Không` | `Không` | `"Bancho Bot"` và `"bancho_bot"` | Cả hai hợp lệ và cho cùng `NormalizedName = "bancho_bot"` | `docs/explanation/users/identity-and-privileges.md`; `bancho.py` | Bất biến chuẩn hoá tên |
| `BB-107` | `Không` | `2` | `Có` | `Không` | `Không` | `Không` | `"ab"` | Theo `bancho.py` thì hợp lệ; theo `UserData.Name` >= 3 thì từ chối | `bancho.py` `{2,15}` vs `UserData.Name` >= 3 | Chênh lệch 2 vs 3 với `bancho.py` |
| `BB-108` | `Không` | `0-1` | `*` | `*` | `*` | `*` | `""`, `"a"` | Từ chối với `InvalidUserNameException` | `bancho.py`; `osu!` | Cả 2 spec đều cấm |
| `BB-109` | `Không` | `> 15` | `*` | `*` | `*` | `*` | `"Abcdef1234567890"` dài 16 ký tự | Từ chối với `InvalidUserNameException` | `bancho.py`; `osu!` | Off-point `max + 1` |
| `BB-110` | `Có` | `*` | `*` | `*` | `*` | `*` | `null` | Ném `ArgumentNullException` | C# Null contract | |
| `BB-111` | `Không` | `3-15` | `Có` | `Có` | `*` | `*` | `" peppy"`, `"peppy "`, `"pep  py"` | Từ chối với `InvalidUserNameException` | `osu!` username rules; `UserData.Name` | Biên khoảng trắng |
| `BB-112` | `Không` | `3-15` | `Có` | `Không` | `Có` | `Không` | `"foo_ bar"` | Theo `bancho.py` `validate_username`: từ chối | `bancho.py` `app/services/accounts.py` | `UserData.Name` hiện không chặn trường hợp này |
| `BB-113` | `Không` | `3-15` | `Có` | `Không` | `Không` | `Có` | `"12345"` | Theo `UserData.Name`: từ chối với `InvalidUserNameException` | `UserData.Name` XML contract vs `bancho.py` | Regex `bancho.py` không chặn toàn số |
| `BB-114` | `Không` | `3-15` | `Không` | `*` | `*` | `*` | `"pep\tpy"`, `"a@b"`, `"a.b"`, `"a/b"`, `"a\0b"` | Từ chối với `InvalidUserNameException` | `osu!`; `bancho.py` | Ký tự cấm ASCII và tab/newline |
| `BB-115` | `Không` | `3-15` | `Không` | `*` | `*` | `*` | `"Tuấn"`, `"あいう"` | Từ chối với `InvalidUserNameException` | `osu!` ASCII username rule | `OsuUsernameChars` chỉ nhận ASCII |
| `BB-116` | `Không` | `3-15` | `Có` | `Không` | `Không` | `Không` | `"_peppy_"`, `"a__b"` | Hợp lệ; `NormalizedName = "_peppy_"`, `"a__b"` | `bancho.py` `USERNAME`; `UserData.Name` | Chỉ dấu `' '` bị cấm ở đầu/cuối/liên tiếp, `'_'` thì không |
| `BB-117` | `-` | `-` | `-` | `-` | `-` | `-` | `TryNormalize` trên `"Peppy"`, `"  "`, `"a"` | `"Peppy"` -> `"peppy"`; `"  "` và `"a"` -> `null` | `UserData.TryNormalize` | Không ném exception |

#### Phần B - Tên channel: `GeneralChannelRecord.IsValidName`, `RoomChannelRules`, `RFC 1459 / 2812`

Bảng B1 cho `GeneralChannelRecord.IsValidName`. Điều kiện: C1 bắt đầu bằng `#`; C2 độ dài (`< 2`, gồm cả `null`; `2-50`; `> 50`); C3 chứa khoảng trắng, `,`, NUL `\0` hoặc BELL `\x07`.

| ID | API | C1 Tiền tố `#` | C2 Độ dài | C3 Ký tự cấm | Đầu vào mẫu | Expected value | Nguồn spec | Đối chiếu |
| --- | --- | :---: | :---: | :---: | --- | --- | --- | --- |
| `BB-118` | `GeneralChannelRecord.IsValidName` | `Có` | `2-50` | `Không` | `"#osu"`, `"#a"`, `"#my-chat_1"` | `true` | `docs/user-stories.md` `CHAT-2`; `GeneralChannelRecord` | Bắt đầu bằng `#`, dài >= 2 |
| `BB-119` | `GeneralChannelRecord` equality | `-` | `-` | `-` | `"#OSU"` và `"#osu"` | `Equals = true`; cùng `GetHashCode` | IRC RFC 1459 Mục 2.3 | Case-insensitive |
| `BB-120` | `GeneralChannelRecord.IsValidName` | `Có` | `2-50` | `Không` | `"#"` + 49 ký tự `'a'` = 50 ký tự | `true` | RFC 2812 Mục 1.3: max channel name 50 chars | Kiểm biên dài chuẩn IRC |
| `BB-121` | `GeneralChannelRecord.IsValidName` | `Có` | `> 50` | `Không` | `"#"` + 50 ký tự `'a'` = 51 ký tự | Theo RFC 2812: `false` | RFC 2812 Mục 1.3 | `IsValidName` hiện chưa giới hạn trần 50 ký tự |
| `BB-122` | `GeneralChannelRecord.IsValidName` | `*` | `< 2` | `*` | `null`, `""`, `"#"` | `false` | `GeneralChannelRecord`; RFC 1459 | Phải có ít nhất 1 ký tự sau `#` |
| `BB-123` | `GeneralChannelRecord.IsValidName` | `Không` | `2-50` | `Không` | `"osu"`, `"&osu"` | `false` | `GeneralChannelRecord`; `bancho.py` | Kênh Basil chỉ dùng tiền tố `#` |
| `BB-124` | `GeneralChannelRecord.IsValidName` | `Có` | `2-50` | `Có` | `"#osu chat"`, `"#osu\t"`, `"#osu\n"` | `false` | RFC 1459; `GeneralChannelRecord` | Khoảng trắng |
| `BB-125` | `GeneralChannelRecord.IsValidName` | `Có` | `2-50` | `Có` | `"#a,b"`, `"#a\0b"` | `false` | RFC 1459: `,` là dấu tách kênh trong `JOIN` | |
| `BB-126` | `GeneralChannelRecord.IsValidName` | `Có` | `2-50` | `Có` | `"#a\x07b"` | Theo RFC 1459: từ chối `false` | RFC 1459 Mục 1.3 và Mục 2.3.1 | `char.IsWhiteSpace('\x07') == false` nên `IsValidName` hiện bỏ lọt `\x07` |

Bảng B2 cho `RoomChannelRules.TryParse` và `TryParseNormal`. Điều kiện: C1 tiền tố phân biệt hoa/thường (`#mp_`, `#mp_r`, khác); C2 phần sau tiền tố không rỗng và chỉ gồm `'0'..'9'`; C3 giá trị số không vượt `int.MaxValue`.

| ID | API | C1 Tiền tố | C2 Chỉ chữ số | C3 `<= int.MaxValue` | Đầu vào mẫu | Expected value | Nguồn spec | Đối chiếu |
| --- | --- | :---: | :---: | :---: | --- | --- | --- | --- |
| `BB-127` | `RoomChannelRules.TryParse` | `#mp_` | `Có` | `Có` | `"#mp_1"`, `"#mp_420"` | `TryParse = true` với `1`, `420`; `TryParseNormal = false` | `docs/user-stories.md` `Glossary`; `RoomChannelRules` | Kênh phòng giải đấu `#mp_<MatchId>` |
| `BB-128` | `RoomChannelRules.TryParseNormal` | `#mp_r` | `Có` | `Có` | `"#mp_r1"`, `"#mp_r99"` | `TryParseNormal = true` với `1`, `99`; `TryParse = false` | `docs/explanation/multiplayer/multiplayer.md`; `RoomChannelRules` | Kênh nội bộ phòng thường `#mp_r<WireId>` |
| `BB-129` | `RoomChannelRules` | `#mp_` hoặc `#mp_r` | `Không` | `*` | `"#mp_"`, `"#mp_r"` | `TryParse = false`; `TryParseNormal = false` | `RoomChannelRules` | Thiếu phần số sau prefix |
| `BB-130` | `RoomChannelRules` | `#mp_` hoặc `#mp_r` | `Không` | `*` | `"#mp_abc"`, `"#mp_-1"`, `"#mp_+1"`, `"#mp_r-5"`, `"#mp_1 "` | `TryParse = false`; `TryParseNormal = false` | `RoomChannelRules` chỉ nhận `'0'..'9'` | Chặn `+1` và `-1` của `int.TryParse` |
| `BB-131` | `RoomChannelRules` | `#mp_` hoặc `#mp_r` | `Có` | `Không` | `"#mp_2147483648"`, `"#mp_r2147483648"` | `false`, không ném `OverflowException` | `RoomChannelRules` | Biên tràn 32-bit |
| `BB-132` | `RoomChannelRules` | khác | `*` | `*` | `"#MP_1"`, `"mp_1"`, `"#MP_r1"` | `TryParse = false`; `TryParseNormal = false` | `RoomChannelRules`: so sánh `Ordinal` | Sai hoa/thường hoặc thiếu `#` |
| `BB-133` | `RoomChannelRules`, `IsValidName` | khác | `*` | `*` | `"#multiplayer"`, `"#spectator"` | `IsValidName = true`, nhưng `RoomChannelRules.TryParse = false` | `docs/user-stories.md` `CHAT-6`, `NR-7`; `bancho.py` | Kênh đặc biệt cố định của client |

---

### 2.3 `GameMods` theo mode và parse chuỗi mod

Quy tắc spec từ `osu! wiki - Game modifier / Summary`, `bancho.py - app/constants/mods.py`, và `GameMods.cs`:
- Mod theo mode:
  - `Standard` = 0: Mod chung + `Relax` + `OsuSpecific` gồm `Autopilot`, `SpunOut`, `Target`. Cấm `ManiaSpecific` gồm `FadeIn`, `Random`, `Mirror`, `KeyCoop`, `Key1..Key9`.
  - `Taiko` = 1 và `Catch` = 2: Chỉ mod chung + `Relax`. Cấm cả `OsuSpecific` và `ManiaSpecific`.
  - `Mania` = 3: Mod chung + `ManiaSpecific`. Cấm `OsuSpecific` và cấm `Relax`.
- Xung đột giữa các mod:
  - Mọi mode: `EZ + HR`; `DT|NC + HT`; `NF|RX|AP + SD|PF`; `RX|AP + NF`; `AU|CN + SD|PF|RX|AP|SO`; `Target` không đi cùng mod nào khác.
  - Riêng `Standard`: `AP + SO|RX`.
  - Riêng `Mania`: `HD + FI`; `HD|FI + FL` theo `osu! wiki`; nhiều hơn 1 keymod `Key1..Key9` đồng thời. Lưu ý `Key5 + KeyCoop` là 10K nên hợp lệ.
  - Ngoại lệ từ osu! client: `DoubleTime | Nightcore` và `SuddenDeath | Perfect` được xem là hợp lệ theo dạng canonical `Nightcore` và `Perfect`.

Điều kiện: C1 mode; C2 có mod nằm ngoài tập được phép của mode (kể cả bit ngoài enum); C3 luật xung đột mà tổ hợp vi phạm (`Không` nếu không vi phạm luật nào). Hành động: kết quả `IsValid` và phần `RemoveInvalidMods` giữ lại.

| ID | Mode / Hàm | C1 Mode | C2 Mod ngoài mode | C3 Xung đột | Tổ hợp / Chuỗi đầu vào | Expected value | Nguồn spec | Đối chiếu |
| --- | --- | :---: | :---: | :---: | --- | --- | --- | --- |
| `BB-134` | `IsValid` | Cả 4 mode | `Không` | `Không` | `NoMod`, `HD`, `HR`, `DT`, `HT`, `EZ`, `FL`, `NF`, `SD`, `PF`, `ScoreV2` đơn lẻ | `IsValid = true` trên mọi mode | `osu! wiki - Game modifier` | Mod dùng chung |
| `BB-135` | `IsValid`, `RemoveInvalidMods` | Cả 4 mode | `Không` | `Không` | `DoubleTime \| Nightcore` và `SuddenDeath \| Perfect` | `IsValid = true`; `RemoveInvalidMods` rút gọn còn `Nightcore`, `Perfect` | `bancho.py mods.py`; `osu! client` | Client tự bật bit phụ đi kèm |
| `BB-136` | `IsValid` | `Standard` | `Không` | `Không` | `Autopilot`, `SpunOut`, `Target`, `Relax`, `TouchScreen` đơn lẻ | `IsValid = true` | `osu! wiki - Game modifier` | Mod riêng Standard + `Relax` |
| `BB-137` | `IsValid`, `RemoveInvalidMods` | `Standard` | `Có` | `*` | Mỗi mod `ManiaSpecific`: `FadeIn`, `Random`, `Mirror`, `KeyCoop`, `Key4` | `IsValid = false`; `RemoveInvalidMods(Standard)` trả `NoMod` | `osu! wiki - Game modifier` | Mod Mania bị loại ở Standard |
| `BB-138` | `IsValid` | `Taiko` | `Không` | `Không` | `Relax`, `HD \| DT`, `EZ \| FL` | `IsValid = true` | `osu! wiki`; `bancho.py` | Taiko dùng được `Relax` |
| `BB-139` | `IsValid`, `RemoveInvalidMods` | `Taiko` | `Có` | `*` | `Autopilot`, `SpunOut`, `Target`, `FadeIn`, `Random`, `Mirror`, `Key4`, `KeyCoop` | `IsValid = false`; `RemoveInvalidMods(Taiko)` trả `NoMod` | `osu! wiki`; `bancho.py` | Taiko không có mod riêng |
| `BB-140` | `IsValid` | `Catch` | `Không` | `Không` | `Relax`, `HR \| PF`, `HD \| DT` | `IsValid = true` | `osu! wiki`; `bancho.py` | Catch dùng được `Relax` |
| `BB-141` | `IsValid`, `RemoveInvalidMods` | `Catch` | `Có` | `*` | `Autopilot`, `SpunOut`, `Target`, `FadeIn`, `Random`, `Mirror`, `Key7`, `KeyCoop` | `IsValid = false`; `RemoveInvalidMods(Catch)` trả `NoMod` | `osu! wiki`; `bancho.py` | Catch không có mod riêng |
| `BB-142` | `IsValid` | `Mania` | `Không` | `Không` | `FadeIn`, `Random`, `Mirror`, `Key1..Key9`, `KeyCoop`, `Key5 \| KeyCoop`, `MR \| RD \| 4K \| DT` | `IsValid = true` | `osu! wiki - Game modifier` | 1 keymod + Co-op hợp lệ |
| `BB-143` | `IsValid`, `RemoveInvalidMods` | `Mania` | `Có` | `*` | `Relax` | `IsValid = false`; `RemoveInvalidMods(Mania)` trả `NoMod` | `osu! wiki`; `bancho.py mods.py` | Mania cấm `Relax` |
| `BB-144` | `IsValid`, `RemoveInvalidMods` | `Mania` | `Có` | `*` | `Autopilot`, `SpunOut`, `Target` | `IsValid = false`; `RemoveInvalidMods(Mania)` trả `NoMod` | `osu! wiki`; `bancho.py mods.py` | Mod Standard bị loại ở Mania |
| `BB-145` | `IsValid`, `RemoveInvalidMods` | `Standard` | `Không` | `EZ + HR` | `Easy \| HardRock` | `IsValid = false`; `RemoveInvalidMods` giữ `Easy` | `bancho.py mods.py`; `osu! wiki` | Xung đột EZ với HR |
| `BB-146` | `IsValid`, `RemoveInvalidMods` | `Standard` | `Không` | `DT\|NC + HT` | `DoubleTime \| HalfTime` và `Nightcore \| HalfTime` | `IsValid = false`; `RemoveInvalidMods` bỏ `HalfTime`, giữ `DT` hoặc `NC` | `bancho.py mods.py`; `osu! wiki` | Xung đột tốc độ |
| `BB-147` | `IsValid`, `RemoveInvalidMods` | `Standard` | `Không` | `DT\|NC + HT` | `DoubleTime \| Nightcore \| HalfTime` | `IsValid = false`; `RemoveInvalidMods` giữ `Nightcore`, bỏ `DT` và `HT` | `bancho.py mods.py`; `GameMods.cs` | Ưu tiên NC > DT > HT |
| `BB-148` | `IsValid`, `RemoveInvalidMods` | `Standard` | `Không` | `NF + SD\|PF` | `NoFail \| SuddenDeath` và `NoFail \| Perfect` | `IsValid = false`; `RemoveInvalidMods` giữ `NoFail`, bỏ `SD`/`PF` | `bancho.py mods.py`; `osu! wiki` | Xung đột điều kiện thua |
| `BB-149` | `IsValid`, `RemoveInvalidMods` | `Standard` | `Không` | `RX + NF\|SD\|PF` | `Relax \| NoFail`, `Relax \| SuddenDeath`, `Relax \| Perfect` | `IsValid = false`; `RemoveInvalidMods` giữ `Relax` | `bancho.py mods.py`; `osu! wiki` | RX loại NF/SD/PF |
| `BB-150` | `IsValid`, `RemoveInvalidMods` | `Standard` | `Không` | `AP + NF\|SD\|PF` | `Autopilot \| NoFail`, `Autopilot \| SuddenDeath`, `Autopilot \| Perfect` | `IsValid = false`; `RemoveInvalidMods` giữ `Autopilot` | `bancho.py mods.py`; `osu! wiki` | AP loại NF/SD/PF |
| `BB-151` | `IsValid`, `RemoveInvalidMods` | `Standard` | `Không` | `AP + RX\|SO` | `Autopilot \| Relax` và `Autopilot \| SpunOut` | `IsValid = false`; `RemoveInvalidMods` bỏ `Autopilot`, giữ `Relax`/`SpunOut` | `bancho.py mods.py`; `osu! wiki` | Xung đột riêng Standard |
| `BB-152` | `IsValid`, `RemoveInvalidMods` | `Standard` | `Không` | `AU\|CN + SD\|PF\|RX\|AP\|SO` | `Autoplay \| Cinema` kết hợp với `SD`, `PF`, `RX`, `AP`, hoặc `SO` | `IsValid = false`; `RemoveInvalidMods` giữ `Autoplay`/`Cinema`, bỏ mod xung đột | `osu! wiki - Summary`; `GameMods.cs` | `bancho.py` không có nhánh `AU \| CN` này |
| `BB-153` | `IsValid` | `Standard` | `Không` | `Target` + mod khác | `Target \| HardRock` hoặc `Target` kèm bất kỳ mod nào khác | `IsValid = false` | `osu! wiki - Summary`: mọi mod khác huỷ `Target Practice` | `GameMods.cs` hiện giữ `Target` và xoá mod kia thay vì ngược lại |
| `BB-154` | `IsValid`, `RemoveInvalidMods` | `Mania` | `Không` | `HD + FI` | `Hidden \| FadeIn` | `IsValid = false`; `RemoveInvalidMods(Mania)` giữ `Hidden`, bỏ `FadeIn` | `bancho.py mods.py`; `osu! wiki` | HD và FI không đi cùng nhau |
| `BB-155` | `IsValid` | `Mania` | `Không` | `HD\|FI + FL` | `Hidden \| Flashlight` và `FadeIn \| Flashlight` | `IsValid = false` theo `osu! wiki` | `osu! wiki - Summary`; `GameMods.cs` | `bancho.py` không chặn `HD \| FL` và `FI \| FL`, còn `osu! wiki` và `Basil` có chặn |
| `BB-156` | `IsValid`, `RemoveInvalidMods` | `Mania` | `Không` | Nhiều hơn 1 keymod | `Key4 \| Key7`, `Key1 \| Key2 \| Key3` | `IsValid = false`; giữ lại 1 keymod đầu theo thứ tự `4K..9K, 1K, 3K, 2K` | `osu! wiki - xK`; `bancho.py mods.py` | Tối đa 1 keymod |
| `BB-157` | `ThrowIfInvalid(mode)` | `Standard` | `Không` | `Không` hoặc `EZ + HR` | Một tổ hợp hợp lệ và `EZ \| HR` | Hợp lệ không ném exception; `EZ \| HR` ném `InvalidModsException` | `GameMods` contract | Hai luật, bao phủ ngoại lệ |
| `BB-158` | `ReduceToDifficulty(Standard)` | `-` | `-` | `-` | `HD \| NC \| NF \| SO` | Giữ `HD \| DT`, quy đổi `NC -> DT` và loại `NF`, `SO` | `GameModsGroups.Difficulty` | Dùng tính star rating |
| `BB-159` | `ReduceToDifficulty(Mania)` | `-` | `-` | `-` | `Key5 \| KeyCoop \| Mirror \| Random \| SD` | Giữ `Key5 \| KeyCoop`, loại `Mirror`, `Random`, `SD` | `GameModsGroups.Difficulty` | Keymod và Co-op nằm trong Difficulty |
| `BB-160` | `FromModString` | `-` | `-` | `-` | Chuỗi hợp lệ hoa/thường: `"HDDT"`, `"hdhr"`, `"EzFlV2"`, `""` | Trả bitmask tương ứng; `""` trả `NoMod` | `bancho.py mods.py` `from_modstr` | Case-insensitive |
| `BB-161` | `FromModString` | `-` | `-` | `-` | Chuỗi chứa acronym lạ hoặc độ dài lẻ: `"HDXX"`, `"HDX"` | Bỏ qua phần không hợp lệ, vẫn giữ `Hidden` | `bancho.py mods.py` `from_modstr` | Hành vi lenient |
| `BB-162` | `TryParseStrict` | `-` | `-` | `-` | Chuỗi hợp lệ: `"NM"`, `"HDDT"`, `"4kco"`, `""` | Trả `true`, `unknown = null`, `mods` tương ứng với `"NM"` -> `NoMod` | `ModsExtensions.TryParseStrict` | Strict parser nhận `NM` |
| `BB-163` | `TryParseStrict` | `-` | `-` | `-` | Chuỗi chứa acronym sai hoặc độ dài lẻ: `"HDXX"`, `"X"`, `"12"` | `"HDXX"` -> `false`, `unknown = "XX"`, `mods = NoMod`; `"X"` -> `false`, `unknown = "X"` | `ModsExtensions.TryParseStrict` | Báo `unknown` đầu tiên bị sai |
| `BB-164` | `FromNowPlayingString` | `-` | `-` | `-` | Chuỗi `/np`: `"+Hidden +DoubleTime"`, `"~Relax~ -NoFail"`, `"\|10K\|"` | Lọc hợp lệ theo mode: `"\|10K\|"` ở `Mania` -> `Key5 \| KeyCoop`, ở `Standard` -> `NoMod` | `bancho.py mods.py` `from_np` | Tự gọi `RemoveInvalidMods(mode)` |
| `BB-165` | `IsValid` | `*` | `Có` | `*` | Giá trị cờ bit ngoài enum, ví dụ `1 << 31` | Không hợp lệ nếu truyền thẳng | `GameMods` bitmask bounds | Kiểm tra an toàn bitmask |
| `BB-166` | `IsValid` | `Taiko` | `Có` | `*` | `KeyCoop` đứng một mình hoặc kèm `NoFail` | `IsValid(Taiko) = false` | `osu! wiki - Co-op` | `bancho.py` bỏ sót `KEYCOOP` khỏi `MANIA_SPECIFIC_MODS`, nhưng `Basil` đã sửa đúng |
| `BB-167` | `IsValid` | `Standard` | `Không` | `Không` | `Autopilot \| Nightcore \| DoubleTime` | `IsValid = true` | `osu! wiki - Game modifier` | Tổ hợp hợp lệ không xung đột |
| `BB-168` | `IsValid` | `Standard` | `Không` | `Không` | `NoFail \| Easy \| Hidden \| Flashlight \| SpunOut` | `IsValid = true` | `osu! wiki - Summary` | `NF` không xung đột `EZ` và `SO` |
| `BB-169` | `IsValid` | `Mania` | `Không` | `Không` | `NoFail \| HardRock \| DoubleTime \| Key4 \| Mirror \| ScoreV2` | `IsValid = true` | `osu! wiki - Game modifier` | Tổ hợp hợp lệ đầy đủ của Mania |
| `BB-170` | `IsValid` | `Standard` | `Không` | `Không` | `TouchScreen \| HardRock \| DoubleTime` | `IsValid = true` | `osu! wiki`; `bancho.py` | `TD` không xung đột với `HR/DT/HD` |
| `BB-171` | `TryParseStrict` | `-` | `-` | `-` | `"NM"` đứng ghép cùng mod khác, mẫu `"NMHD"` | Chấp nhận `Hidden` do bỏ qua chunk `"NM"` từng cặp 2 ký tự | `ModsExtensions.TryParseStrict` | `NM` ghép với mod khác |

---

### 2.4 `OsuVersionExtensions` - `Parse`, `TryParse`, `ToText`

Quy tắc spec từ `bancho.py` `app/constants/regexes.py::OSU_VERSION` và `OsuVersionExtensions.cs`:
- Format chuẩn trên osu! stable client và `bancho.py`: `^b(?<date>\d{8})(?:\.(?<revision>\d))?(?<stream>beta|cuttingedge|dev|tourney)?$`.
- Điểm cần đối chiếu: `bancho.py` bắt buộc ký tự `'b'` ở đầu qua `^b`, trong khi regex hiện tại của `OsuVersionExtensions` dùng `^(?:b)?` nên cho qua chuỗi thiếu `'b'`.

Điều kiện: C1 mở đầu bằng đúng một chữ `'b'` thường (`null`, chuỗi rỗng và chuỗi toàn khoảng trắng tính là `Không`); C2 phần ngày có đúng 8 chữ số; C3 ngày tồn tại trên lịch Gregory; C4 revision (`không có`, `1 chữ số`, `sai`); C5 stream (`không hậu tố`, một trong `beta`, `cuttingedge`, `dev`, `tourney` viết thường, `khác`); C6 có ký tự thừa ở đầu hoặc cuối chuỗi.

| ID | API | C1 Tiền tố `b` | C2 8 chữ số | C3 Ngày có thật | C4 Revision | C5 Stream | C6 Ký tự thừa | Đầu vào mẫu | Expected value | Nguồn spec | Đối chiếu |
| --- | --- | :---: | :---: | :---: | :---: | :---: | :---: | --- | --- | --- | --- |
| `BB-172` | `Parse`, `TryParse` | `Có` | `Có` | `Có` | không có | không hậu tố | `Không` | `"b20250101"` | `true`; `Date = 2025-01-01`, `Revision = null`, `Stream = Stable` | `bancho.py OSU_VERSION` | Dạng phổ biến nhất |
| `BB-173` | `Parse`, `TryParse` | `Có` | `Có` | `Có` | 1 chữ số | không hậu tố | `Không` | `"b20250101.0"`, `"b20250101.9"` | `true`; `Revision = 0` hoặc `9`, `Stream = Stable` | `bancho.py OSU_VERSION` | Biên 1 chữ số `0` và `9` |
| `BB-174` | `Parse`, `TryParse` | `Có` | `Có` | `Có` | `*` | `beta` | `Không` | `"b20250101beta"`, `"b20250101.2beta"` | `true`; `Stream = Beta` | `bancho.py OSU_VERSION` | Có và không revision |
| `BB-175` | `Parse`, `TryParse` | `Có` | `Có` | `Có` | `*` | `cuttingedge` | `Không` | `"b20250101cuttingedge"`, `"b20250101.1cuttingedge"` | `true`; `Stream = CuttingEdge` | `bancho.py OSU_VERSION` | Có và không revision |
| `BB-176` | `Parse`, `TryParse` | `Có` | `Có` | `Có` | `*` | `dev` | `Không` | `"b20250101dev"`, `"b20250101.3dev"` | `true`; `Stream = Dev` | `bancho.py OSU_VERSION` | |
| `BB-177` | `Parse`, `TryParse` | `Có` | `Có` | `Có` | `*` | `tourney` | `Không` | `"b20250101tourney"`, `"b20250101.4tourney"` | `true`; `Stream = Tourney` | `bancho.py OSU_VERSION` | Dùng cho tourney client ở `ACC-5` |
| `BB-178` | `Parse`, `TryParse` | `Không` | `Có` | `Có` | `*` | `*` | `Không` | `"20250101"`, `"20250101.1tourney"` | Theo `bancho.py OSU_VERSION`: từ chối `false` / `FormatException` | `bancho.py regexes.py` `^b...` | Thiếu chữ `'b'`; `OsuVersionExtensions` dùng `(?:b)?` nên đang cho qua |
| `BB-179` | `Parse`, `TryParse` | `Có` | `Có` | `Không` | không có | không hậu tố | `Không` | `"b20250229"` | `false`; `Parse` ném `FormatException` | Lịch Gregory `DateOnly` | `29/02` năm không nhuận; năm nhuận `"b20240229"` trả `true` |
| `BB-180` | `Parse`, `TryParse` | `Có` | `Có` | `Không` | không có | không hậu tố | `Không` | `"b20250001"`, `"b20251301"`, `"b20250100"`, `"b20250132"` | `false` | Lịch Gregory `DateOnly` | Tháng `00`/`13`, ngày `00`/`32`: khớp 8 chữ số vẫn phải check lịch |
| `BB-181` | `Parse`, `TryParse` | `Có` | `Không` | `*` | `*` | `*` | `Không` | `"b2025011"`, `"b202501011"` | `false` | `bancho.py OSU_VERSION` `\d{8}` | Biên độ dài ngày 7 và 9 chữ số |
| `BB-182` | `Parse`, `TryParse` | `Có` | `Có` | `Có` | sai | `*` | `Không` | `"b20250101."`, `"b20250101.10"`, `"b20250101.-1"` | `false` | `bancho.py OSU_VERSION` | Revision rỗng, >= 2 chữ số hoặc âm; chỉ nhận đúng 1 chữ số sau dấu chấm |
| `BB-183` | `Parse`, `TryParse` | `Có` | `Có` | `Có` | `*` | khác | `Không` | `"b20250101stable"`, `"b20250101lazer"`, `"b20250101test"` | `false` | `bancho.py OSU_VERSION` | `stable` không có hậu tố chữ |
| `BB-184` | `Parse`, `TryParse` | `Không` hoặc `Có` | `Có` | `Có` | không có | `*` hoặc khác | `Không` | `"B20250101"`, `"b20250101BETA"`, `"b20250101Tourney"` | `false` | `bancho.py OSU_VERSION` | Regex phân biệt hoa/thường: `"B20250101"` vi phạm C1, hai chuỗi còn lại vi phạm C5 |
| `BB-185` | `Parse`, `TryParse` | `Không` | `*` | `*` | `*` | `*` | `*` | `null`, `""`, `"   "` | `TryParse = false`; `Parse` ném `FormatException` | API contract | |
| `BB-186` | `Parse`, `TryParse` | `*` | `Có` | `Có` | không có | không hậu tố | `Có` | `" b20250101"`, `"b20250101 "`, `"b20250101\n"` | `false` | `bancho.py OSU_VERSION` neo `\z` | Neo `\z` chặn luôn `\n` ở cuối |
| `BB-187` | `ToText` | `-` | `-` | `-` | `-` | `-` | `-` | `OsuVersion(2025-01-01, null, Stable)` | `"b20250101"` | `OsuVersionExtensions` contract | Bắt đầu bằng `'b'`, không hậu tố |
| `BB-188` | `ToText` | `-` | `-` | `-` | `-` | `-` | `-` | `OsuVersion(2025-01-01, 2, CuttingEdge)` | `"b20250101.2cuttingedge"` | `OsuVersionExtensions` contract | Stream viết thường nối liền revision |
| `BB-189` | `ToText` -> `Parse` | `-` | `-` | `-` | `-` | `-` | `-` | Mọi `OsuVersion` thuộc cả 5 stream, có hoặc không revision | `OsuVersionExtensions.Parse(v.ToText()) == v` luôn `true` | Spec round-trip | Bảo toàn toàn bộ dữ liệu |
| `BB-190` | `Parse`, `TryParse` | `Không` | `*` | `*` | `*` | `*` | `*` | `"build20250101"`, `"bb20250101"` | `TryParse = false`; `Parse` ném `FormatException` | `bancho.py OSU_VERSION` | Tiền tố sai hoặc lặp `'b'` |
| `BB-191` | `Parse`, `TryParse` | `Có` | `Có` | `Có` | không có | không hậu tố | `Không` | `"b20070916"` | `true`; `Date = 2007-09-16`, `Stream = Stable` | `bancho.py OSU_VERSION` | Ngày cũ hợp lệ: không đặt mốc ngày tối thiểu |

---

## 3. Decision Tables - Bảng quyết định

### 3.1 `UserAuthority.Covers` và ma trận quyền `USR-1..12`

Quy tắc spec từ `docs/user-stories.md` mục `Roles`, `Authority over users`, `USR-1..12`, `Permission tables`, `Decisions` #10, #20, #21, #23, #25 và `docs/explanation/users/identity-and-privileges.md` (quyết định owner 2026-12-03):
- Các privilege là các bit độc lập: mỗi hành động thuộc đúng một bit, không bit nào bao hàm bit khác. `Moderator` quản lý người và nội dung, `Developer` quản lý hệ thống, `Tournament` quản lý multiplayer, `Owner` quản lý staff.
- Tài khoản staff là tài khoản giữ ít nhất một bit thuộc `{Moderator, Developer, Tournament, Owner}`.
- `UserAuthority.Covers(actor, target)` chỉ xét đối tượng bị tác động, không xét bit của hành động: trả `true` khi và chỉ khi `target` không giữ bit staff nào, hoặc `actor` giữ `Owner` (kể cả khi `target` là `Owner` khác).
- Một hành động lên tài khoản khác cần **cả** bit của hành động **và** `Covers`. Ví dụ silence một `Developer` cần `Moderator | Owner`.
- Ngoại lệ tự tác động `Self`: hành động trên chính tài khoản mình được miễn `Covers`, ngoại trừ tự silence hoặc tự unsilence luôn bị từ chối.

#### Bảng 3.1A - Hàm thuần tuý `UserAuthority.Covers(actor, target)`

Quy ước ô điều kiện: `Có` = giữ bit; `Không` = không giữ bit; `*` = không ảnh hưởng.

| ID | Actor giữ `Owner` | Actor giữ bit khác | Target giữ `Owner` | Target giữ `Moderator` / `Developer` / `Tournament` | Expected `Covers` | Nguồn spec | Đối chiếu |
| --- | :---: | :---: | :---: | :---: | :---: | --- | --- |
| `BB-192` | `Có` | `*` | `Không` | `Không` | `true` | `docs/user-stories.md` `Authority over users` | Target không phải staff |
| `BB-193` | `Có` | `*` | `Không` | `Moderator` | `true` | `docs/user-stories.md` `USR-10`, Q#10 | Owner tác động lên staff |
| `BB-194` | `Có` | `*` | `Không` | `Developer` | `true` | `docs/user-stories.md` Q#10 | |
| `BB-195` | `Có` | `*` | `Không` | `Tournament` | `true` | `docs/user-stories.md` Q#10 | |
| `BB-196` | `Có` | `*` | `Có` | `*` | `true` | `docs/user-stories.md` Q#10: "Owners included" | Owner tác động được lên Owner khác |
| `BB-197` | `Không` | `Moderator` | `Không` | `Không` | `true` | `docs/user-stories.md` `USR-6..9` | Target là Player / Supporter |
| `BB-198` | `Không` | `Moderator` | `Không` | `Moderator` | `false` | `docs/user-stories.md` `Authority over users` | Staff target cần Owner |
| `BB-199` | `Không` | `Moderator` | `Không` | `Developer` | `false` | `docs/user-stories.md` `Authority over users` | |
| `BB-200` | `Không` | `Moderator` | `Không` | `Tournament` | `false` | `docs/user-stories.md` `Authority over users` | |
| `BB-201` | `Không` | `Moderator` | `Có` | `*` | `false` | `docs/user-stories.md` `Authority over users` | |
| `BB-202` | `Không` | `Moderator` | `Không` | `Supporter \| Tournament` | `false` | `docs/user-stories.md` `Authority over users` | Chỉ cần 1 bit staff là ngoài tầm |
| `BB-203` | `Không` | `Developer` | `Không` | `Không` | `true` | `UserAuthority.Covers` | `Covers` không xét bit của hành động; Developer vẫn không có hành động nào trên tài khoản (`USR-11`) |
| `BB-204` | `Không` | `Tournament` | `Không` | `Moderator` | `false` | `docs/user-stories.md` `Authority over users` | |
| `BB-205` | `Không` | `Player \| Supporter` | `Không` | `Không` | `true` | `UserAuthority.Covers` | Như `BB-203`: quyền hành động bị chặn ở bước kiểm bit |
| `BB-206` | `Không` | `None` | `Có` | `*` | `false` | `UserAuthority.Covers` | |

#### Bảng 3.1B - Ma trận hành động theo `USR-1..12` và `Permission tables`

| ID | Actor | Target | Điều kiện thêm | Hành động `USR-*` | Expected outcome | Nguồn spec | Đối chiếu |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `BB-207` | Bất kỳ user đã đăng nhập | Bất kỳ user khác | Đã sign in | Đọc hồ sơ công khai `USR-1` | `Allowed` | `docs/user-stories.md` `USR-1` | Mở cho mọi tài khoản đăng nhập |
| `BB-208` | `Player` / `Developer` / `Tournament` / `Owner` | `Self` | Khoá `Profiles` = OFF | Sửa tên, quốc gia, avatar, password, away, friends, sign-out theo `USR-2..5`, `ACC-8` | `Allowed` | `docs/user-stories.md` `USR-2..5`, `Permission tables` | Đổi password vẫn phải đưa old password theo `ACC-7` |
| `BB-209` | `Player` / `Developer` / `Tournament` / `Owner` | `Self` | Khoá `Profiles` = ON | Sửa tên, quốc gia, mật khẩu, avatar theo `USR-2` | `Refused - Locked` | `docs/user-stories.md` `USR-2`, Q#20, Q#21 | `Owner` không còn được miễn khoá |
| `BB-210` | `Moderator` | `Self` | Khoá `Profiles` = ON | Sửa tên, quốc gia, avatar, mật khẩu theo `USR-2` | `Allowed` | `docs/user-stories.md` Q#20 | Bit quản lý khu vực vượt khoá |
| `BB-211` | `Moderator` | `Player` không giữ bit staff | Khoá `Profiles` = ON hoặc OFF | Sửa hồ sơ/mật khẩu/rank, silence, unsilence, sign-out, cấp/gỡ `Supporter`, xoá tài khoản theo `USR-6..9`, `ACC-9` | `Allowed` | `docs/user-stories.md` `USR-6..9`, `ACC-9`, `Permission tables` | |
| `BB-212` | `Moderator` (kể cả kèm `Owner`) | `Self` | Không | Tự silence hoặc tự unsilence chính mình | `Refused - NotOutranking` | `docs/explanation/users/identity-and-privileges.md` | Ngoại lệ của quy tắc Self |
| `BB-213` | `Moderator` không có `Owner` | Tài khoản staff, hoặc bất kỳ | Không | Silence / sửa hồ sơ một staff; hoặc cấp/gỡ `Moderator`, `Developer`, `Tournament`, `Owner` cho bất kỳ ai | Staff target -> `Refused - NotOutranking`; cấp/gỡ bit staff -> `Refused - Denied` | `docs/user-stories.md` `USR-6..10`, Q#10 | |
| `BB-214` | `Moderator \| Owner` | `Moderator` / `Developer` / `Tournament` / `Owner` khác | Không | Sửa hồ sơ/mật khẩu, silence, sign-out, xoá tài khoản | `Allowed` | `docs/user-stories.md` `Authority over users`, Q#10 | Cần đủ cả hai bit |
| `BB-215` | `Owner` không có `Moderator` | Bất kỳ, kể cả `Owner` khác | Không | (a) Cấp/gỡ `Moderator`, `Developer`, `Tournament`, `Owner`; (b) silence, sửa hồ sơ, xoá tài khoản, đọc friends/blocks người khác | (a) `Allowed`; (b) `Refused - Denied` | `docs/user-stories.md` `USR-5`, `USR-10`, Q#10 | Owner chỉ quản lý staff; chỉ `Console` đọc friends/blocks người khác |
| `BB-216` | `Owner` hoặc `Moderator` | Bất kỳ hoặc `Self` | Set quyền mới thiếu `UserPrivileges.Player` | Gỡ quyền `Player` theo `USR-10` | `Refused - PlayerRequired` | `docs/user-stories.md` `USR-10`, Q#9; `privileges.md` | Bit `Player` là bất biến |
| `BB-217` | `Moderator \| Owner` | `BasilBot` Id 1 (mặc định giữ mọi bit, là staff) | Không | (a) Silence, xoá, đổi mật khẩu, thu hồi session, đặt rank; (b) đổi tên/quốc gia/avatar, đổi privilege | (a) `Refused - SystemAccount`; (b) `Allowed` | `docs/user-stories.md` Q#23, Q#25 | Thiếu `Owner` thì (b) -> `NotOutranking` vì BasilBot là staff |

---

### 3.2 `Room.Managers` theo kiểu phòng, vai trò và quyền tài khoản

Quy tắc spec từ `docs/user-stories.md` mục `Roles`, `Effective power in a room`, `The two kinds of room`, `Permission tables: Actions in rooms`, `Q#18`, `Q#22`, `Room.cs`, và `ScopedRoom.cs`:
- Ở tầng Domain thuần tuý:
  - `RoomKind.Normal` đặt `Room.Managers = RoomPrivileges.Host`; phòng thường không có `Creator` hay `Referee`.
  - `RoomKind.Tournament` đặt `Room.Managers = RoomPrivileges.Moderators` tức `Referee | Creator`. Trong phòng giải đấu, `Host` chỉ giữ host controls trên osu! client và không thuộc `Managers`.
- Ở tầng Effective authority qua `ScopedRoom`:
  - `UserPrivileges.Tournament` giữ quyền `Creator` ở mọi phòng giải đấu và quyền `Host` ở mọi phòng thường, đồng thời đọc được mọi phòng giải đấu `makeprivate`.
  - `Console` giữ quyền `Host` ở mọi phòng thường và mọi quyền ở phòng giải đấu.
  - `UserPrivileges.Owner` và `UserPrivileges.Moderator` không có quyền gì trong phòng, kể cả quyền đọc phòng `makeprivate`.
  - Phòng thường chỉ hiện với người tham gia (`Involves`): ngồi slot hoặc quan sát. Quyền `Host` của `Tournament` vì vậy chỉ dùng được khi người đó đang ở trong phòng, vì phòng thường không có API và chỉ nhận lệnh `!mp` trong `#multiplayer` của chính phòng.
  - `!mp invite`: phòng thường cho mọi người đang ngồi và host; phòng giải đấu chỉ cho `Creator`, `Referee` và `Tournament`.
  - Tài khoản mất `UserPrivileges.Player` và không có `Tournament` bị hạ xuống `Viewer`.

| ID | `RoomKind` | Vai trò phòng `RoomPrivileges` | Quyền tài khoản `UserPrivileges` | `Room.Managers` | Quản lý phòng `!mp` / API | Đổi host controls osu! | Quản lý list Referee | Xem phòng `makeprivate` & đọc `#mp` | Nguồn spec |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `BB-218` | `Normal` | `Viewer` ngoài phòng | `Player` | `Host` | `Denied` | `Denied` | N/A | N/A, luôn ẩn ngoài phòng | `NR-9`; `Room.cs` |
| `BB-219` | `Normal` | `Player` ngồi slot, != `Host` | `Player` | `Host` | `Denied`, trừ `invite` -> `Allowed` | `Denied` | N/A | Xem và chat `#multiplayer` | `NR-4`, `NR-7`; `ScopedRoomMembers.RequireInvite` |
| `BB-220` | `Normal` | `Host` | `Player` | `Host` | `Allowed`, trừ `ref` cmds | `Allowed` | `Denied - NotTournament` | Xem và chat `#multiplayer` | `NR-3`, `NR-5`, `NR-6` |
| `BB-221` | `Normal` | `Player` ngồi slot, != `Host` | `Tournament` + `Player` | `Host` | `Allowed` theo scope Host, trừ `ref` cmds | `Allowed` | `Denied - NotTournament` | Xem và chat `#multiplayer` | `docs/user-stories.md` `Effective power`, Q#22 |
| `BB-222` | `Normal` | `Viewer` ngoài phòng | `Tournament` + `Player` | `Host` | `MayAct(Staff) = Ok` nhưng không có đường gửi lệnh | `Denied` | N/A | `Denied`, không `Involves` | `docs/user-stories.md` Q#22; `Room.Involves` |
| `BB-223` | `Normal` | `Viewer` ngoài phòng | `Moderator` + `Player` | `Host` | `Denied` | `Denied` | N/A | `Denied` | `docs/user-stories.md` Q#22 |
| `BB-224` | `Normal` | `Player` ngồi slot, != `Host` | `Owner` + `Player`, không `Tournament` | `Host` | `Denied`, trừ `invite` -> `Allowed` | `Denied` | N/A | Xem và chat `#multiplayer` | `docs/user-stories.md` Q#22 |
| `BB-225` | `Normal` | `Viewer` / `Player` | `Console` / `Operator` | `Host` | `Allowed` | `Allowed` | N/A | `Allowed` | `docs/user-stories.md` Q#22 |
| `BB-226` | `Normal` | `Host` giữ slot trước đó | Mất `Player`, không `Tournament` | `Host` | `Denied` | `Denied` | N/A | `Denied` | `multiplayer.md`; `ScopedRoom` |
| `BB-227` | `Tournament` | `Viewer` phòng `make` | `Player` | `Creator \| Referee` | `Denied`, chỉ `!mp settings`, `listbans` | `Denied` | `Denied` | Xem công khai, không chat | `TR-12`; `Permission tables` |
| `BB-228` | `Tournament` | `Viewer` phòng `makeprivate` | `Player` | `Creator \| Referee` | `Denied`, trả như không tồn tại | `Denied` | `Denied` | `Denied`, ẩn như 404 | `TR-13`; `Permission tables` |
| `BB-229` | `Tournament` | `Player` ngồi slot, != Host/Ref/Creator | `Player` | `Creator \| Referee` | `Denied`, kể cả `invite` | `Denied` | `Denied` | Xem và chat `#mp_<id>` | `Permission tables`; `ScopedRoomMembers.RequireInvite` |
| `BB-230` | `Tournament` | Chỉ `Host`, != Ref/Creator/`Tournament` | `Player` | `Creator \| Referee` | `Denied` cho `!mp` và API; không đổi được password | `Allowed` cho map, mods, settings, lock slot, start, transfer host | `Denied` | Xem và chat `#mp_<id>` | `docs/user-stories.md` Q#18, `TR-6`; `multiplayer.md` |
| `BB-231` | `Tournament` | `Host \| Referee` | `Player` | `Creator \| Referee` | `Allowed` | `Allowed` | `Denied`, chỉ Creator | Xem và chat `#mp_<id>` | `TR-8`, `TR-9` |
| `BB-232` | `Tournament` | `Referee` ngồi hoặc ngoài slot | `Player` | `Creator \| Referee` | `Allowed` với `clearhost`, kick, ban, `private`, close, `listrefs`, `invite` | `Allowed` theo `Host \| Managers` | `Denied`, chỉ Creator | Xem và chat `#mp_<id>` | `TR-8`, `TR-9`, `Room commands` |
| `BB-233` | `Tournament` | `Creator` ngồi hoặc ngoài slot | `Player` | `Creator \| Referee` | `Allowed` | `Allowed` | `Allowed` với `addref`, `removeref` | Xem và chat `#mp_<id>` | `TR-8`, `Room commands` |
| `BB-234` | `Tournament` | `Viewer` bất kỳ phòng `make`/`makeprivate` | `Tournament` + `Player` | `Creator \| Referee` | `Allowed`, giữ vai trò `Creator` mọi phòng giải đấu | `Allowed` | `Allowed` | Xem và chat `#mp_<id>`, gồm cả tourney client | `docs/user-stories.md` `Effective power`, Q#22, `TC-3` |
| `BB-235` | `Tournament` | `Viewer` phòng `makeprivate` | `Moderator` + `Player` | `Creator \| Referee` | `Denied` | `Denied` | `Denied` | `Denied`, ẩn như 404 | `docs/user-stories.md` `TR-13`, Q#22 |
| `BB-236` | `Tournament` | `Viewer` phòng `makeprivate` | `Owner` + `Player`, không `Tournament` | `Creator \| Referee` | `Denied` | `Denied` | `Denied` | `Denied`, ẩn như 404 | `docs/user-stories.md` Q#10, Q#22 |
| `BB-237` | `Tournament` | `Creator` / `Referee` | Mất `Player` và không có `Tournament` | `Creator \| Referee` | `Denied`, mất mọi `RoomPrivileges` | `Denied` | `Denied` | Không `Involves` | `multiplayer.md`; `ScopedRoom.cs` |
| `BB-238` | `Tournament` | `Viewer` | `Console` / `Operator` | `Creator \| Referee` | `Allowed` | `Allowed` | `Allowed` | Xem và chat | `identity-privileges.md` |
| `BB-239` | `Tournament` | `Player` / `Referee` | Bị `Silence` | `Creator \| Referee` | Bị chặn gửi lệnh `!mp` trong `#mp`; vẫn được phép chơi trong phòng giải đấu theo `TR-14` | Không gửi chat `!mp` khi bị silence | N/A | Đọc được; gửi chat bị từ chối theo `CHAT-4` | `docs/user-stories.md` `TR-14`, `CHAT-4` |

---

### 3.3 `Grade` theo mode theo `osu! wiki`

Quy ước spec gốc từ `ppy/osu-wiki` `Gameplay/Grade/en.md` và `src/Basil.Domain/Scores/Grade.cs`:
- Trạng thái không hoàn thành hoặc chưa chấm: `Passed = false` trả `Grade.F`; chưa có điểm đánh giá trả `Grade.N`.
- Hạng bạc `Sh` và `Xh`: đạt `S` hoặc `X` đồng thời bật ít nhất 1 mod che tầm nhìn gồm `Hidden`, `Flashlight`, hoặc `FadeIn` riêng osu!mania. Các hạng `A`, `B`, `C`, `D` không có hạng bạc.
- Công thức theo từng mode:
  - `osu!standard`: Dựa trên tỷ lệ `300s` trên `total = 300 + 100 + 50 + miss`, tỷ lệ `50s <= 1%` và `miss == 0` cho S.
  - `osu!taiko`: Dựa trên tỷ lệ `GREAT 300s` trên `total = 300 + 100 + miss` và `miss == 0`.
  - `osu!catch`: Dựa thuần vào `% accuracy`: `98.01-99.99% -> S`, `94.01-98.00% -> A`, `90.01-94.00% -> B`, `85.01-90.00% -> C`, `<= 85.00% -> D`; có miss vẫn đạt được S.
  - `osu!mania`: Dựa thuần vào `% accuracy`: `> 95% -> S`, `> 90% -> A`, `> 80% -> B`, `> 70% -> C`, `<= 70% -> D`; có miss vẫn đạt được S. Với `ScoreV2`, trọng số `MAX = 305` và `300 = 300` nên có `300` thường trong `ScoreV2` sẽ < 100% và cho hạng `S` thay vì `X`.

Lưu ý đối chiếu: Trên nhánh `develop`, server mới parse và lưu `Grade` do client gửi lên qua `OsuWebRoutes` và `ScoreRecord`, chưa có hàm tính `Grade` từ `HitCounts`. Bảng 3.3 chốt spec chuẩn từ `osu! wiki` làm cơ sở kiểm tra.

#### Bảng 3.3A - Trạng thái chung và hạng bạc `N`, `F`, `Sh`, `Xh`

| ID | Mode | `Passed` | Hạng cơ sở trước mod | Vision Mods `HD` / `FL` / `FI` | Expected `Grade` | Nguồn spec |
| --- | --- | :---: | --- | --- | :---: | --- |
| `BB-240` | Bất kỳ | `false` | Dù tỷ lệ 300s > 95% nhưng chết cuối bài | Bất kỳ | `F` | `Grade.cs`; `osu! client` |
| `BB-241` | Bất kỳ | N/A | Chưa xếp hạng, tổng hit = 0 | `NoMod` | `N` | `Grade.cs` |
| `BB-242` | `Standard` / `Taiko` / `Catch` | `true` | `X` tại 100% acc | `Hidden`, `Flashlight`, hoặc `HD \| FL` | `Xh` | `osu! wiki - Grade` |
| `BB-243` | `Standard` / `Taiko` / `Catch` | `true` | `S` | `Hidden` hoặc `Flashlight` | `Sh` | `osu! wiki - Grade` |
| `BB-244` | `Mania` | `true` | `X` / `S` | `FadeIn`, `Hidden`, hoặc `Flashlight` | `Xh` / `Sh` | `osu! wiki - Grade` |
| `BB-245` | Bất kỳ | `true` | `A`, `B`, `C`, hoặc `D` | `Hidden`, `Flashlight`, hoặc `FadeIn` | Giữ nguyên `A` / `B` / `C` / `D` | `osu! wiki - Grade` |

#### Bảng 3.3B - `osu!standard` với `total = n300 + n100 + n50 + nmiss`

| ID | `100%` acc | `n300 / total` | `n50 / total` | `nmiss` | Vision Mods | Bộ hit mẫu `300 / 100 / 50 / miss` | Expected | Nguồn spec |
| --- | :---: | --- | --- | :---: | :---: | --- | :---: | --- |
| `BB-246` | `true` | `= 100%` | `0%` | `= 0` | `NoMod` | `100 / 0 / 0 / 0` | `X` | `osu! wiki` |
| `BB-247` | `false` | `> 90%`, ví dụ `91%` | `0% <= 1%` | `= 0` | `NoMod` | `91 / 9 / 0 / 0` | `S` | `osu! wiki` |
| `BB-248` | `false` | `> 90%`, ví dụ `91%` | `= 1%`, đúng biên `at most 1%` | `= 0` | `NoMod` | `91 / 8 / 1 / 0` | `S` | `osu! wiki` |
| `BB-249` | `false` | `> 90%`, ví dụ `91%` | `> 1%`, ví dụ `2%` | `= 0` | `NoMod` | `91 / 7 / 2 / 0` | `A` | `osu! wiki` |
| `BB-250` | `false` | `> 90%`, ví dụ `95%` | `0% <= 1%` | `> 0` | `NoMod` | `95 / 4 / 0 / 1` | `A` | `osu! wiki` |
| `BB-251` | `false` | `= 90%`, biên không vượt `> 90%` | `0%` | `= 0` | `NoMod` | `90 / 10 / 0 / 0` | `A` | `osu! wiki` |
| `BB-252` | `false` | `> 80%`, ví dụ `81%` | `2%` | `= 0` | `NoMod` | `81 / 17 / 2 / 0` | `A` | `osu! wiki` |
| `BB-253` | `false` | `= 90%` | `0%` | `> 0` | `NoMod` | `90 / 9 / 0 / 1` | `B` | `osu! wiki` |
| `BB-254` | `false` | `= 80%`, biên | `0%` | `= 0` | `NoMod` | `80 / 20 / 0 / 0` | `B` | `osu! wiki` |
| `BB-255` | `false` | `> 80%`, ví dụ `81%` | `0%` | `> 0` | `NoMod` | `81 / 18 / 0 / 1` | `B` | `osu! wiki` |
| `BB-256` | `false` | `> 70%`, ví dụ `71%` | `0%` | `= 0` | `NoMod` | `71 / 29 / 0 / 0` | `B` | `osu! wiki` |
| `BB-257` | `false` | `<= 80%`, ví dụ `75%` | `0%` | `> 0` | `NoMod` | `75 / 24 / 0 / 1` | `C` | `osu! wiki` |
| `BB-258` | `false` | `> 60%`, ví dụ `61%` | `0%` | `= 0` | `NoMod` | `61 / 39 / 0 / 0` | `C` | `osu! wiki` |
| `BB-259` | `false` | `<= 60%`, ví dụ `60%` và `59%` | `0%` | `= 0` hoặc `> 0` | `NoMod` | `60 / 40 / 0 / 0` | `D` | `osu! wiki` |

#### Bảng 3.3C - `osu!taiko` với `total = n300 + n100 + nmiss`

| ID | `100%` acc | `n300 / total` | `nmiss` | Bộ hit mẫu `300 / 100 / miss` | Expected | Nguồn spec |
| --- | :---: | --- | :---: | --- | :---: | --- |
| `BB-260` | `true` | `= 100%` | `= 0` | `100 / 0 / 0` | `X` | `osu! wiki` |
| `BB-261` | `false` | `> 90%`, ví dụ `91%` | `= 0` | `91 / 9 / 0` | `S` | `osu! wiki` |
| `BB-262` | `false` | `= 90%`, biên không vượt `> 90%` | `= 0` | `90 / 10 / 0` | `A` | `osu! wiki` |
| `BB-263` | `false` | `> 90%`, ví dụ `95%` | `> 0` | `95 / 4 / 1` | `A` | `osu! wiki` |
| `BB-264` | `false` | `> 80%`, ví dụ `81%` | `= 0` | `81 / 19 / 0` | `A` | `osu! wiki` |
| `BB-265` | `false` | `> 80%`, ví dụ `81%` | `> 0` | `81 / 18 / 1` | `B` | `osu! wiki` |
| `BB-266` | `false` | `> 70%`, ví dụ `71%` | `= 0` | `71 / 29 / 0` | `B` | `osu! wiki` |
| `BB-267` | `false` | `> 60%`, ví dụ `70%` và `61%` | `= 0` hoặc `> 0` | `70 / 30 / 0`, `61 / 38 / 1` | `C` | `osu! wiki` |
| `BB-268` | `false` | `<= 60%`, ví dụ `60%` | `= 0` hoặc `> 0` | `60 / 40 / 0` | `D` | `osu! wiki` |

#### Bảng 3.3D - `osu!catch` với `acc = 100 * (n300 + n100 + n50) / (n300 + n100 + n50 + nkatu + nmiss)`

| ID | Điều kiện Accuracy | `nmiss` | Giá trị biên mẫu | Expected | Nguồn spec |
| --- | --- | :---: | --- | :---: | --- |
| `BB-269` | `acc = 100.00%` | `= 0` | `100.00%` | `X` | `osu! wiki` |
| `BB-270` | `98.00% < acc < 100.00%` | `> 0` | `98.01%`, ví dụ 9801 catch / 199 miss | `S` | `osu! wiki` |
| `BB-271` | `94.00% < acc <= 98.00%` | `= 0` hoặc `> 0` | `98.00%` và `94.01%` | `A` | `osu! wiki` |
| `BB-272` | `90.00% < acc <= 94.00%` | `*` | `94.00%` và `90.01%` | `B` | `osu! wiki` |
| `BB-273` | `85.00% < acc <= 90.00%` | `*` | `90.00%` và `85.01%` | `C` | `osu! wiki` |
| `BB-274` | `acc <= 85.00%` | `*` | `85.00%` và `84.99%` | `D` | `osu! wiki` |

#### Bảng 3.3E - `osu!mania` theo `ScoreV1` và `ScoreV2`

| ID | Điều kiện Accuracy | `ScoreV2` | `nmiss` | Giá trị biên / bộ hit mẫu | Expected | Nguồn spec |
| --- | --- | :---: | :---: | --- | :---: | --- |
| `BB-275` | `acc = 100.00%` | `false` | `= 0` | `50 Geki + 50 300`, trọng số đều bằng 300 | `X` | `osu! wiki`; `HitCounts.cs` |
| `BB-276` | Có `300` thường ở `ScoreV2` | `true` | `= 0` | `99 Geki + 1 300`, đạt `acc = 99.9836% < 100%` | `S` | `HitCounts.cs`; `osu! wiki` |
| `BB-277` | `95.00% < acc < 100.00%` | `false` | `> 0` | `95.01%` dù có miss | `S` | `osu! wiki` |
| `BB-278` | `90.00% < acc <= 95.00%` | `false` | `*` | `95.00%` và `90.01%` | `A` | `osu! wiki` |
| `BB-279` | `80.00% < acc <= 90.00%` | `false` | `*` | `90.00%` và `80.01%` | `B` | `osu! wiki` |
| `BB-280` | `70.00% < acc <= 80.00%` | `false` | `*` | `80.00%` và `70.01%` | `C` | `osu! wiki` |
| `BB-281` | `acc <= 70.00%` | `false` | `*` | `70.00%` và `69.99%` | `D` | `osu! wiki` |

---

## 4. Tổng hợp các điểm lệch spec và khoảng trống API cho `U3-U6`

Danh sách này chỉ dùng để đối chiếu trước khi viết test thực thi. Không sửa production code server và không hạ chuẩn expected trong các bảng trên.

1. **`Sha256Hash` thiếu `Parse` / `TryParse` ở `BB-94` - `BB-99`:** `Md5Hash` cài `IParsable<Md5Hash>`, còn `Sha256Hash` mới chỉ có constructor `Sha256Hash(string)`.
2. **`IrcLines` và `IrcListener` với trần 512 B wire ở `BB-03`, `BB-07`:** RFC 1459 / IRCv3 giới hạn 512 B gồm cả `\r\n` tức body tối đa 510 B, còn code hiện kiểm tra `> 512` sau khi đã loại bỏ `\r\n`; đồng thời `IrcLines.ReadAsync` check `pending.Count >= 8703` khiến một dòng 8703 B trước `\r\n` gặp byte `\r` sẽ bị coi là overflow.
3. **`IrcText.Limit` và UTF-16 surrogate ở `BB-19`:** Cắt `text[..450]` theo `char` có thể cắt đôi ký tự 4-byte `U+1F600` tại vị trí 449-450.
4. **`IrcText.Pack` thiếu cộng 1 dấu cách ở `BB-20`:** Điều kiện `line.Length + entry.Length > 400` bỏ sót ký tự `' '` chèn giữa hai phần tử, có thể sinh chuỗi 401 ký tự.
5. **`UserData.Name` vs `bancho.py` ở `BB-107`, `BB-112`:** `bancho.py` cho phép độ dài 2-15 và cấm trộn `' '` với `'_'` trong cùng username; Basil đang yêu cầu >= 3 nhưng chưa chặn trộn `' '` và `'_'`.
6. **`GeneralChannelRecord.IsValidName` ở `BB-121`, `BB-126`:** `char.IsWhiteSpace('\x07')` trả `false` nên ký tự `BELL` bị cấm bởi RFC 1459 hiện vẫn đi qua, đồng thời chưa kiểm tra trần 50 ký tự của RFC 2812.
7. **`OsuVersionExtensions` ở `BB-178`:** `bancho.py` yêu cầu tiền tố `^b\d{8}...`, còn regex hiện tại của Basil dùng `(?:b)?`.
8. **`GameMods` ở `BB-153`, `BB-155`, `BB-166`:** `osu! wiki` quy định các mod khác huỷ `Target Practice`, còn `GameMods.cs` đang giữ `TP` và bỏ mod kia; đồng thời `osu! wiki` và `Basil` đều chặn `HD`/`FI` đi cùng `FL` ở Mania còn `bancho.py` thì bỏ qua.
9. **`PathValidation` với chỉ số trên `COM¹-COM³`, `LPT¹-LPT³` ở `BB-86`:** Microsoft Learn liệt kê thêm các tên thiết bị dùng chữ số mũ này ngoài `COM1-9` và `LPT1-9`.
10. **`Grade` theo mode ở `BB-240` - `BB-281`:** Server hiện chưa có hàm tính `Grade` từ `HitCounts`.
