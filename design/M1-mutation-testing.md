# M1 · Mutation testing (Stryker.NET)

Mỗi test project đích có một `stryker-config.json` với ngưỡng high 80, low 60, break 50. Chạy cục bộ bằng
`dotnet tool restore`, rồi `dotnet stryker` trong thư mục test project. Báo cáo HTML và JSON nằm trong `StrykerOutput/`
(không commit); trên CI lấy từ artifact `stryker-reports`.

## Phạm vi

`Basil.Shared`, `Basil.Protocol.Irc` và `Basil.Protocol.Game.Stable` được mutate toàn bộ. Điểm của `Basil.Domain` chỉ
tính trên vùng U6 đã kiểm thử (danh sách `mutate` trong `tests/Domain/stryker-config.json`), không đại diện cho cả
project.

## Điểm

Score = (Killed + Timeout) / (Killed + Timeout + Survived + NoCoverage).

| Project | Baseline | Cuối | Killed | Survived | NoCoverage | Timeout |
| --- | --- | --- | --- | --- | --- | --- |
| Shared | 78.4% | 78.4% | 145 | 9 | 31 | 0 |
| Protocol.Irc | 93.3% | 93.3% | 306 | 22 | 0 | 2 |
| Protocol.Game.Stable | 53.5% | 89.1% | 433 | 48 | 5 | 0 |
| Domain (vùng U6) | 61.4% | 92.7% | 839 | 45 | 21 | 0 |

Shared và Irc đã đạt mục tiêu ở baseline nên không thêm test.

## Test đang đỏ khi đo

Các test dưới đây đã đỏ trước thay đổi này. Stryker vẫn chạy tiếp nhưng cảnh báo rằng kết quả bị ảnh hưởng.

| Project | Test |
| --- | --- |
| Shared | `BB_86` (6 ca, #58), `SymmetricExceptWith_DuplicateElementsInOther_AreIgnored` (#63) |
| Protocol.Irc | `BB_07` (#59), `BB_19` (#60), `BB_20` (#61), `TryDecodePlain_MismatchedAuthorizationIdentity_RejectsDelegation` (#62) |
| Protocol.Game.Stable | `BP_67` (2 ca, #55) |
| Domain | `BB_147` (#56), `BB_165` (#57) |

## Equivalent mutant

Không có test nào phân biệt được các mutant sau. Chúng được giữ là Survived, không tắt trong code hay config. Đường dẫn
tính từ thư mục project nguồn.

| File:dòng | Lý do |
| --- | --- |
| `Wire/Binary/BinaryReaderExtensions.cs:48` | `\|=` thành `^=`: các nhóm 7 bit không chồng nhau |
| `Wire/Binary/BinaryWriterExtensions.cs:14` | `>>>=` trên `uint` |
| `Wire/Binary/BinaryWriterExtensions.cs:17` | `^=`: bit 7 luôn bằng 0 sau `& 0x7F` |
| `Models/Authentication/LoginRequest.cs:21` | cờ BOM không ảnh hưởng việc giải mã |
| `Wire/Packets/PacketReader.cs:160` | reader không ghi vào stream |
| `Wire/Packets/PacketWriter.cs:33` | cần payload trên 2 GiB |
| `Models/Client/OsuVersionExtensions.cs:33` | pattern chỉ cho một chữ số nên parse không thể lỗi |
| `Models/Client/OsuVersionExtensions.cs:41` | mọi tên stream trong pattern đều có trong enum |
| `Multiplayer/Room/RoomSlot.cs:50-69` | mọi nơi gọi đã kiểm tra cùng điều kiện |
| `Multiplayer/Room/RoomSlot.cs:108` | không nơi gọi nào đặt lại trạng thái đang có |
| `Multiplayer/Room/RoomSlots.cs:44-45` | `RoomSettings.AreValid` đã từ chối kích thước sai |
| `Multiplayer/Room/RoomRounds.cs:216` | `Settle()` đã đóng settlement trước đó |
| `Multiplayer/Room/RoomMembers.cs:164,169` | không đường nào cấp lại vai trò đang có |

## Mutant không đáng diệt hoặc chưa xét

Mutant đổi chuỗi message của exception được để sống, vì test không khẳng định message nội bộ. Một số mutant bỏ
`checked` ở Protocol.Game.Stable và các giá trị mặc định ở `RoomSettingsChange.cs:36` (chưa có đặc tả) cũng được để
sống. Các mutant sống còn lại chưa được phân loại từng cái, gồm toàn bộ của Shared và Irc.
