# U6 - Thiết kế kiểm thử Unit Domain (`tests/Domain`)

Tài liệu đối chiếu kiểm thử đơn vị tầng `Basil.Domain` dựa trên bảng hộp đen U1 ([`black-box.md`](black-box.md)), tài liệu đặc tả hiện hành ([`identity-and-privileges.md`](../../docs/explanation/users/identity-and-privileges.md), [`sessions.md`](../../docs/explanation/sessions/sessions.md), [`multiplayer.md`](../../docs/explanation/multiplayer/multiplayer.md)) và bộ test tham chiếu từ `bancho.py`.

## 1. Ánh xạ vùng kiểm thử Domain

| Nhóm | File test trong `tests/Domain/` | Phạm vi U1 & nguồn tham chiếu |
| --- | --- | --- |
| Users — Authority | `UserAuthorityTests.cs` | Bảng quyết định 3.1A (`BB-192`–`BB-206`) + ma trận đủ `6 × 6` các cờ `Owner`, `Moderator`, `Developer`, `Tournament`, `Supporter`, `Player` |
| Users — Privileges & Data | `Users/UserPrivilegesAndDataTests.cs` | Độc lập quyền (không quyền nào kéo theo quyền khác), `Player` không bao giờ bị gỡ (`BB-216`), `UserRecord.CheckSignIn` (tham khảo `bancho.py/tests/unit/services/bancho_authentication_test.py`), `UserData.Name` (`BB-103`–`BB-117`) |
| Users — Password | `Users/PasswordRulesTests.cs` | BVA độ dài mật khẩu `8..128` (`BB-21`–`BB-28`) |
| Sessions | `Sessions/SessionRulesTests.cs` | BVA ngưỡng `10 s` / `300 s` / `8 h` và tính độc quyền `IsExclusive` bằng `FakeTimeProvider` (`BB-51`–`BB-66`) |
| Multiplayer — RoomKind & Managers | `Multiplayer/Room/RoomRulesAndLifecycleTests.cs` | `RoomKind`, `Room.Managers`, `Involves`, `CanBeViewedBy` (Bảng quyết định 3.2 `BB-218`–`BB-238`), mật khẩu phòng giải đấu (`TR-5`, `TR-6`), chuyển host & bỏ qua `NoMap` (tham khảo `bancho.py/tests/unit/objects/match_test.py`) |
| Multiplayer — Slots & Locks | `Multiplayer/Room/RoomSlotsAndLockTests.cs` | Slot `1–16` và `Resize` `2–16` (`BB-29`–`BB-43`), `LockSlot`, `SetLocked`, round lock (`AltersTheRound`), timeout `60 s` `DropUnloaded` với `FakeTimeProvider`, freemod (`NR-3`, `NR-4`) |
| Multiplayer — Referees | `Multiplayer/Room/RoomRefereesTests.cs` | Giới hạn tối đa 8 trọng tài (`BB-44`–`BB-50`), bảo vệ Creator & Referee khỏi `Kick`/`Ban` |
| Game — Mods | `Game/GameModsTests.cs` | Chuyển toàn bộ `bancho.py/tests/unit/constants/mods_test.py` + phân vùng `BB-134`–`BB-171` theo 4 mode |
| Scores — Grade & Accuracy | `Scores/GradeAndAccuracyTests.cs` | Cặp input/output viết tay cho `HitCounts.CalculateAccuracy` 4 mode (+ Mania `ScoreV2`), thứ tự & hợp lệ `Grade`, `ScoreData` |

> **Ghi chú về `Grade` (U1 Bảng 3.3 `BB-240`–`BB-281`):** `Basil.Domain` hiện lưu `Grade` do osu! client gửi lên và kiểm tra giá trị enum hợp lệ trong `ScoreData` (chưa có hàm tính `Grade` từ `HitCounts` ở server). Vì vậy `tests/Domain/Scores/GradeAndAccuracyTests.cs` kiểm tra đầy đủ thứ tự enum `Grade` (`N < F < D < C < B < A < S < Sh < X < Xh`), hợp lệ `ScoreData`/`ScoreState` và toàn bộ công thức `HitCounts.CalculateAccuracy` 4 mode (kể cả biên `BB-275`/`BB-276` Mania `ScoreV1` vs `ScoreV2`).
>
> **Ghi chú về `bancho_authentication_test.py`:** Việc băm/đối chiếu bcrypt và cache mật khẩu nằm ở tầng Application/Infrastructure (`Basil.Application.Sessions`), đã được kiểm thử ở S3 (`tests/Basil/Stories/AccountTests.cs`, `SessionTests.cs`); tầng Domain kiểm thử điều kiện đăng nhập tài khoản (`UserRecord.CheckSignIn`), `PasswordRules` và vòng đời `Session`/`SessionRules`.

## 2. Đối chiếu đầy đủ luật `NR-*` và `TR-*` (Domain vs System Test)

Mọi luật phòng thường (`NR-1`..`NR-9`) và phòng giải đấu (`TR-1`..`TR-14`, gồm `TR-7a`) được phân bổ rõ ràng giữa Unit Domain và Application/System Test:

| Mã luật | Nơi kiểm thử | Test Domain tương ứng / Lý do để ở Application hoặc System Test |
| --- | --- | --- |
| `NR-1` | Domain + System | **Domain:** `RoomKind_Normal_HasNoMatch_ForcesPublic_AndHostIsManager`, `MatchLifecycle_TeamVsJoin_HostDepartureTransfersHost_LastLeaveEmpties`, `BB_29_30_35_*`, `BB_31_To_34_*`. Phần hiển thị ở lobby và giới hạn 1 phòng/người do `Lobby` (Application) & `StableClient` (System S5) quản lý. |
| `NR-2` | Domain + System | **Domain:** `NR_2_NormalRoom_EmptyPasswordMatchesAny_AndPrivateChangeRefused`, `BB_40_41_Seat_Accepts16thPlayer_AndRefuses17thWithFull`. Luồng join qua gói tin `MatchJoin` nằm ở System S5. |
| `NR-3` | Domain | **Domain:** `NR_3_NR_4_FreemodSplitsHostMods_AndStripsPlayerSpeedMods`, `BB_36_39_Resize_*`, `BB_37_38_Resize_*`, `BB_42_ResizeDown_*`. |
| `NR-4` | Domain | **Domain:** `NR_3_NR_4_FreemodSplitsHostMods_AndStripsPlayerSpeedMods` (chặn `SetMods` khi freemod tắt, tước speed-changing mods của người chơi khi freemod bật). |
| `NR-5` | Domain + System | **Domain:** `BB_50_NormalRoom_AddReferee_ReturnsNotTournament`, `RoomKind_Normal_*` (`Managers == Host`). Lệnh `!mp` chạy qua kênh `#multiplayer` của BasilBot thuộc tầng Application/System (S5/S6). |
| `NR-6` | Domain + System | **Domain:** `BB_43_LockSlot_*`, `RoomSlotLock_*`, `MatchLifecycle_*`. Phân quyền gọi lệnh qua `ScopedRoom` / `!mp` thuộc Application/System (S5). |
| `NR-7` | System | Kênh chat `#multiplayer` và phạm vi gửi tin nhắn chỉ tới người trong phòng thuộc module Chat (`RoomChannel`), không tồn tại ở `Basil.Domain` thuần → kiểm thử ở System (S4/S5). |
| `NR-8` | Domain + System | **Domain:** `RoomKind_Normal_*` (`Match == null`, không có match report) và `MatchLifecycle_*` (người cuối rời phòng làm trống toàn bộ slot & host). Hành vi `Lobby` tự đóng phòng ngay lập tức khi trống thuộc Application/System (S5). |
| `NR-9` | Domain + System | **Domain:** `BB_218_To_224_NormalRoom_VisibilityFollowsParticipation` (`CanBeViewedBy == false` với người ngoài). Trả 404 trên REST API và từ chối tourney client thuộc Integration/System (I4/S6). |
| `TR-1` | Domain + System | **Domain:** `RoomKind_Tournament_RequiresMatch_AndModeratorsAreManagers`, `RoomCtor_KindAndMatchMismatch_ThrowsArgumentException`. Giới hạn 32 phòng/tài khoản, sinh `MatchId` và link mời thuộc `Lobby` / REST / Bot (I4, S6). |
| `TR-2` | Domain + System | **Domain:** `BB_227_To_236_TournamentRoom_VisibilityAndInvolvement` (`IsPrivate = true` ẩn với Viewer). Lệnh `!mp makeprivate` thuộc Bot/System (S6). |
| `TR-3` | System / Integration | Kiểm tra quyền `UserPrivileges.Tournament` khi mở phòng nằm ở `ScopedLobby` (Application) và đã có test tích hợp `RH_07` trong `tests/Hosts/Rest`. |
| `TR-4` | System | Tự động xếp Creator đang online osu! client (và chưa ở phòng nào) vào ghế Host phụ thuộc `SessionRegistry` và `Lobby` (Application/System S6). |
| `TR-5` | Domain | **Domain:** `TR_5_TournamentRoom_EmptyPasswordOnCreateOrConfigure_ThrowsInvalidRoomSettings` (phòng giải đấu bắt buộc có password khác rỗng). Phần sinh chuỗi ngẫu nhiên thuộc Application/Host. |
| `TR-6` | Domain | **Domain:** `TR_5_TournamentRoom_EmptyPasswordOnCreateOrConfigure_ThrowsInvalidRoomSettings`, `TR_6_TournamentRoom_NonEmptyPasswordChange_UpdatesAndChecksMatch`. |
| `TR-7` | Domain + System | **Domain:** `TR_6_TournamentRoom_NonEmptyPasswordChange_UpdatesAndChecksMatch` (`PasswordMatches`). Luồng join bằng `osump://` link và ẩn khỏi lobby thuộc Stable/System (S6). |
| `TR-7a` | System | Lệnh `!mp join <MatchId>` vào lại phòng không cần mật khẩu cho Creator/Referee/`Tournament` là hành vi kết hợp Bot + `ScopedRoomMembers.RejoinAsync` (System S6). |
| `TR-8` | Domain | **Domain:** `BB_44_45_46_48_49_TournamentRoom_RefereeCapacityBoundaries`, `BB_47_AddReferee_Creator_ReturnsIsCreator`, `CreatorAndReferees_CannotBeKickedOrBanned`, `BB_232_233_237_*`. |
| `TR-9` | Domain + System | **Domain:** `RoomKind_Tournament_*` (`Managers == Moderators`), `RoundLock_BlocksGameplayAndSlotChanges_AllowsNamePasswordAndPrivacy`, `RoomSlotLock_*`. Phân quyền gọi qua `!mp`/API (`ScopedRoom`) thuộc Application/System (S6). |
| `TR-10` | Domain + System | **Domain:** `DropUnloaded_Uses60sLoadTimeoutWithFakeTimeProvider` (60 s load timeout), `RoomSlots.Reseat`/`Leave`. Chuỗi mất kết nối và quay lại giữa vòng qua client thuộc System (S6). |
| `TR-11` | System | Bộ đếm 15 phút phòng giải đấu trống kèm cảnh báo trước khi đóng chạy bằng background worker của Application/Infrastructure (`CloseEmptyRooms`), không nằm trong Domain thuần → kiểm thử ở System (S6). |
| `TR-12` | Domain + System | **Domain:** `BB_227_To_236_TournamentRoom_VisibilityAndInvolvement` (`BB-227`: Viewer đọc được phòng `make`). SSE `/v1/rooms/{id}`, `/v1/matches/{id}` và `#mp_<id>` thuộc Integration/System (I4, S6). |
| `TR-13` | Domain + System | **Domain:** `BB_227_To_236_TournamentRoom_VisibilityAndInvolvement` (`BB-228`, `BB-234`–`BB-236`), `BB_232_233_237_*`, `Privileges_ReadsEveryTournamentMatch_OnlyForTournament`. Ẩn 404 trên REST/SSE/IRC thuộc System (S6). |
| `TR-14` | System | Trạng thái silence chặn gửi chat (`CHAT-4`) nhưng không chặn chơi trong phòng giải đấu là tương tác giữa module Chat và Multiplayer ở tầng Application/System (S4/S6). |

## 3. Các Finding phát hiện khi đối chiếu spec (giữ test đỏ theo quy tắc #3)

| Finding | Case U1 | Test method | Mô tả sai lệch so với spec |
| --- | --- | --- | --- |
| `F-U6-01` | `BB-147` | `GameModsTests.BB_147_DoubleTimeNightcoreHalfTime_ResolvesToNightcoreOnly` | `ModsExtensions.ResolveSpeedConflicts` dùng `else if` nên khi input chứa đồng thời `DoubleTime \| Nightcore \| HalfTime`, hàm chỉ bỏ `DoubleTime` mà không bỏ `HalfTime`, trả về `Nightcore \| HalfTime` (vẫn xung đột tốc độ) thay vì `Nightcore`. |
| `F-U6-02` | `BB-165` | `GameModsTests.BB_165_UndefinedBitOutsideEnum_IsInvalid` | `ModsExtensions.IsValid` kiểm tra `canonical == canonical.RemoveInvalidMods(mode)` mà không kiểm tra bit ngoài tập cờ hợp lệ của `GameMods`, khiến giá trị ngoài enum như `(GameMods)(1 << 31)` trả về `true` thay vì `false`. |
