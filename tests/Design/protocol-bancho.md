# U3 - Protocol osu! port từ bancho.py

Bảng case cho issue **U3 · Protocol osu! từ bancho.py**. Mỗi case mang ID `BP-xx`, tên test C# bắt đầu bằng `BP_xx_` và có
trait `Source` trỏ về test hoặc hàm gốc trong [`osuAkatsuki/bancho.py`](https://github.com/osuAkatsuki/bancho.py).

Expected value lấy nguyên từ bancho.py: các chuỗi byte trong `tests/unit/packets_test.py` được chép sang hex, payload của
match được dựng lại từng trường theo `_expected_match_payload`. Không có giá trị nào lấy từ việc chạy code của Basil.

Kỹ thuật: `BVA` cho các case biên `0` và `2^31 - 1` của bancho.py; `EP` cho các cặp giá trị thường và chuỗi rỗng, và cho
các case chỉ có một lớp.

## 1. `PacketWriter` - `tests/unit/packets_test.py` (56 test)

File test: `tests/Protocol/Game.Stable/PacketWriterTests.cs`, riêng `BP-15` ở `tests/Protocol/Game.Stable/Wire/Packets/MatchPayloadTests.cs`.

| ID | Test bancho.py | Method Basil | Kỹ thuật | Ghi chú |
| --- | --- | --- | --- | --- |
| `BP-01` | `test_write_user_id` | `LoginReply` | BVA | |
| `BP-02` | `test_write_send_message` | `SendMessage` | EP | |
| `BP-03` | `test_write_pong` | `Pong` | EP | |
| `BP-04` | `test_write_change_username` | - | - | Không port: Basil không dùng packet 9, `PacketWriter` không có method ghi (trưởng nhóm xác nhận 04/12) |
| `BP-05` | `test_write_user_stats` | `UserStats` | EP | |
| `BP-67` | - (`app/packets.py::_user_stats`) | `UserStats` | BVA | Thêm theo review: pp = 65535 ghi nguyên; pp = 65536 và 70000 thì trường ranked score mang pp, trường pp = 0. Finding `F-U3-01` |
| `BP-06` | `test_write_logout` | `Logout` | BVA | |
| `BP-07` | `test_write_spectator_joined` | `SpectatorJoined` | BVA | |
| `BP-08` | `test_write_spectator_left` | `SpectatorLeft` | BVA | |
| `BP-09` | `test_write_spectate_frames` | `SpectateFrames` | EP | |
| `BP-10` | `test_write_version_update` | `VersionUpdate` | EP | |
| `BP-11` | `test_write_spectator_cant_spectate` | `SpectatorCantSpectate` | BVA | |
| `BP-12` | `test_write_get_attention` | `GetAttention` | EP | |
| `BP-13` | `test_write_notification` | `Notification` | EP | |
| `BP-14` | `test_write_update_match` | `UpdateMatch` | EP | Hai lớp: gửi và ẩn mật khẩu |
| `BP-15` | `test_write_match_payload` | payload của `UpdateMatch` | DT, EP | File `Wire/Packets/MatchPayloadTests.cs`: kiểm từng nhánh của `write_match` theo vị trí trường (mật khẩu có/không × gửi/ẩn; id người chơi chỉ ghi cho slot có trạng thái thuộc `has_player`; mod từng slot chỉ ghi khi bật free mods) |
| `BP-16` | `test_write_new_match` | `NewMatch` | EP | |
| `BP-17` | `test_write_dispose_match` | `DisposeMatch` | BVA | |
| `BP-18` | `test_write_toggle_block_non_friend_pm` | - | - | Không port: Basil không dùng packet 34, `PacketWriter` không có method ghi (trưởng nhóm xác nhận 04/12) |
| `BP-19` | `test_write_match_join_success` | `MatchJoinSuccess` | EP | |
| `BP-20` | `test_write_match_join_fail` | `MatchJoinFail` | EP | |
| `BP-21` | `test_write_fellow_spectator_joined` | `FellowSpectatorJoined` | BVA | |
| `BP-22` | `test_write_fellow_spectator_left` | `FellowSpectatorLeft` | BVA | |
| `BP-23` | `test_write_match_start` | `MatchStart` | EP | |
| `BP-24` | `test_write_match_score_update` | `MatchScoreUpdate` | EP | |
| `BP-25` | `test_write_match_transfer_host` | `MatchTransferHost` | EP | |
| `BP-26` | `test_write_match_all_players_loaded` | `MatchAllPlayersLoaded` | EP | |
| `BP-27` | `test_write_match_player_failed` | `MatchPlayerFailed` | BVA | |
| `BP-28` | `test_write_match_complete` | `MatchComplete` | EP | |
| `BP-29` | `test_write_match_skip` | `MatchSkip` | EP | |
| `BP-30` | `test_write_channel_join` | `ChannelJoin` | EP | |
| `BP-31` | `test_write_channel_info` | `ChannelInfo` | EP | |
| `BP-32` | `test_write_channel_kick` | `ChannelKick` | EP | |
| `BP-33` | `test_write_channel_auto_join` | `ChannelAutoJoin` | EP | |
| `BP-34` | `test_write_bancho_privileges` | `Privileges` | BVA | |
| `BP-35` | `test_write_friends_list` | `FriendsList` | EP | |
| `BP-36` | `test_write_protocol_version` | `ProtocolVersion` | BVA | |
| `BP-37` | `test_write_main_menu_icon` | `MainMenuIcon` | EP | |
| `BP-38` | `test_write_monitor` | `Monitor` | EP | |
| `BP-39` | `test_write_match_player_skipped` | `MatchPlayerSkipped` | BVA | |
| `BP-40` | `test_write_user_presence` | `UserPresence` | EP | |
| `BP-41` | `test_write_restart_server` | `RestartServer` | BVA | |
| `BP-42` | `test_write_match_invite` | `MatchInvite` | EP | Basil nhận sẵn câu mời; test truyền đúng câu bancho.py dựng từ `match.embed` |
| `BP-43` | `test_channel_info_end` | `ChannelInfoEnd` | EP | |
| `BP-44` | `test_write_match_change_password` | `MatchChangePassword` | EP | |
| `BP-45` | `test_write_silence_end` | `SilenceEnd` | BVA | |
| `BP-46` | `test_write_user_silenced` | `UserSilenced` | BVA | |
| `BP-47` | `test_write_user_presence_single` | `UserPresenceSingle` | BVA | |
| `BP-48` | `test_write_user_presence_bundle` | `UserPresenceBundle` | EP | |
| `BP-49` | `test_write_user_dm_blocked` | `UserDmBlocked` | EP | |
| `BP-50` | `test_write_target_silenced` | `TargetSilenced` | EP | |
| `BP-51` | `test_write_version_update_forced` | `VersionUpdateForced` | EP | |
| `BP-52` | `test_write_switch_server` | `SwitchServer` | BVA | |
| `BP-53` | `test_write_account_restricted` | `AccountRestricted` | EP | |
| `BP-54` | `test_write_rtx` | `Rtx` | EP | |
| `BP-55` | `test_write_match_abort` | `MatchAbort` | EP | |
| `BP-56` | `test_write_switch_tournament_server` | `SwitchTournamentServer` | EP | |

## 2. Đăng nhập và client - `tests/unit/api/domains/cho_test.py`

| ID | Test bancho.py | API Basil | Kỹ thuật | Ghi chú |
| --- | --- | --- | --- | --- |
| `BP-57` | `test_parse_login_data_handles_protocol_trailing_newline` | `LoginRequest.Parse` | EP | Các hash `osu-path.adapt`, `adapters`, `uninstall`, `disk` được thay bằng 32 chữ số hex vì Basil giữ chúng dưới dạng `Md5Hash` |
| `BP-58` | `test_parse_osu_version_string` | `OsuVersionExtensions.TryParse` | EP | |
| `BP-59` | `test_parse_osu_version_string_rejects_invalid_versions` | `OsuVersionExtensions.TryParse` | EP | |
| `BP-60` | `test_parse_adapters_string` | `ClientFingerprintExtensions.TryParse` | EP | Basil không tách danh sách adapter; test kiểm chuỗi được giữ nguyên và không phải Wine |
| `BP-61` | `test_parse_adapters_string_detects_wine` | `ClientFingerprintExtensions.TryParse` | EP | |
| `BP-62` | `test_parse_adapters_string_rejects_non_wine_without_trailing_delimiter` | `ClientFingerprintExtensions.TryParse` | EP | bancho.py ném `ValueError`; Basil trả `false` |
| `BP-63` | `test_client_details_client_hash_preserves_wine_adapter_sentinel` | `ClientFingerprintExtensions.ToText` | EP | |

Không port: `test_validate_match_data_*` (ngoài phạm vi U3).

## 3. Match round-trip và link phòng

| ID | Nguồn bancho.py | API Basil | Kỹ thuật | Expected |
| --- | --- | --- | --- | --- |
| `BP-64` | `app/packets.py`: `write_match`, `BanchoPacketReader.read_match` | `PacketWriter.UpdateMatch` rồi `PacketReader.ReadMatch` | EP | Đọc lại đúng mọi trường; mật khẩu bị ẩn đọc ra chuỗi rỗng |
| `BP-65` | `app/objects/match.py`: `Match.embed` | `RoomLink.Embed` | EP | `[osump://7/secret party]`, và `[osump://7/ party]` khi không có mật khẩu |
| `BP-66` | `app/objects/match.py`: `Match.url` | `RoomLink.Address` | EP | `osump://7/secret`, và `osump://7/` khi không có mật khẩu |

Bỏ qua `OsuWebWriter.DirectLine` theo issue (W20 đang sửa).

## 4. Finding

| ID | Case | Spec | Thực tế |
| --- | --- | --- | --- |
| `F-U3-01` | `BP-67` | bancho.py `_user_stats`: pp > 65535 thì gửi pp ở trường ranked score và pp = 0 | `PacketWriter.UserStats` ghi `checked((ushort)pp)`, ném `OverflowException` sau khi đã ghi header |
