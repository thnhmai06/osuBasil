# U4 - Thiết kế kiểm thử hộp trắng IRC Wire và PROXY Protocol

Tài liệu thiết kế kiểm thử hộp trắng cho issue **#24 - U4: White-box IRC và PROXY**, tuân theo quy ước tại [`README.md`](README.md) và [`docs/how-to/development/write-tests.md`](../../docs/how-to/development/write-tests.md).

## Phạm vi

1. **`IrcWire` và các hàm parse dây IRC:** Tệp [`src/Basil.Protocol.Irc/IrcWire.cs`](../../src/Basil.Protocol.Irc/IrcWire.cs) chỉ định nghĩa 6 hằng số giới hạn khung truyền và không có hàm `Parse`. Các bộ phân tích cú pháp dây IRC thực tế nằm trong `src/Basil.Protocol.Irc/Models/`:
   - `IrcMessage.TryParse` và `IrcMessage.Parse` trong [`IrcMessage.cs`](../../src/Basil.Protocol.Irc/Models/IrcMessage.cs)
   - `IrcTag.Parse` và `IrcTag.Unescape` trong [`IrcTag.cs`](../../src/Basil.Protocol.Irc/Models/IrcTag.cs)
   - `IrcUserPrefix.TryParse` và `IrcUserPrefix.Parse` trong [`IrcUserPrefix.cs`](../../src/Basil.Protocol.Irc/Models/IrcUserPrefix.cs)
2. **`ProxyProtocol`:** Hai phương thức `IsComplete` và `TryParse` trong [`ProxyProtocol.cs`](../../src/Basil.Protocol.Irc/ProxyProtocol.cs).

---

## 1. ProxyProtocol - CFG và CFT

Nguồn: [`src/Basil.Protocol.Irc/ProxyProtocol.cs`](../../src/Basil.Protocol.Irc/ProxyProtocol.cs).

### 1.1 `ProxyProtocol.IsComplete(ReadOnlySpan<byte> bytes)`

Đánh số câu lệnh:

1. `if (bytes.Length >= 2 && bytes[^2] == '\r' && bytes[^1] == '\n')` - gồm `1c1`: `bytes.Length >= 2`, `1c2`: `bytes[^2] == CR`, `1c3`: `bytes[^1] == LF`
2. `return true;`
3. `return false;`

Chỉ số đồ thị:

- `N = 7` gồm `Start`, `1c1`, `1c2`, `1c3`, `2`, `3`, `End`; `E = 9`; `P = 3` gồm `1c1`, `1c2`, `1c3`
- `V(G) = E - N + 2 = 9 - 7 + 2 = 4`, bằng `P + 1`

```mermaid
flowchart TD
    classDef startNode fill:#000000,stroke:#ff0000,stroke-width:2px,color:#000000
    classDef endNode fill:#000000,stroke:#ff0000,stroke-width:2px,color:#000000
    classDef whiteNode fill:#ffffff,stroke:#000000,stroke-width:1.5px,color:#000000,font-family:Times New Roman

    Start((" ")):::startNode --> C1c1(("1c1: bytes.Length >= 2")):::whiteNode
    C1c1 -- "T" --> C1c2(("1c2: bytes[^2] == CR")):::whiteNode
    C1c1 -- "F" --> N3(("3: return false")):::whiteNode
    C1c2 -- "T" --> C1c3(("1c3: bytes[^1] == LF")):::whiteNode
    C1c2 -- "F" --> N3
    C1c3 -- "T" --> N2(("2: return true")):::whiteNode
    C1c3 -- "F" --> N3
    N2 --> End(((" "))):::endNode
    N3 --> End

    linkStyle 0 stroke:#ff0000,stroke-width:2px
```

#### Bảng đường đi độc lập `ProxyProtocol.IsComplete`

| ID           | Đường đi trên CFG                              | Đầu vào mẫu                  | Kết quả kỳ vọng | Test phủ                                                                   |
| ------------ | --------------------------------------------------- | -------------------------------- | ------------------- | --------------------------------------------------------------------------- |
| `PP-IC-01` | `Start -> 1c1(T) -> 1c2(T) -> 1c3(T) -> 2 -> End` | `"\r\n"`, `"PROXY ... \r\n"` | `true`            | `ProxyProtocolTests.PP_IC_01_IsComplete_ValidCrLfSuffix_ReturnsTrue`      |
| `PP-IC-02` | `Start -> 1c1(F) -> 3 -> End`                     | `""`, `"\n"`                 | `false`           | `ProxyProtocolTests.PP_IC_02_IsComplete_LengthBelowTwo_ReturnsFalse`      |
| `PP-IC-03` | `Start -> 1c1(T) -> 1c2(F) -> 3 -> End`           | `"ab"`, `"a\n"`              | `false`           | `ProxyProtocolTests.PP_IC_03_IsComplete_SecondLastByteNotCr_ReturnsFalse` |
| `PP-IC-04` | `Start -> 1c1(T) -> 1c2(T) -> 1c3(F) -> 3 -> End` | `"\r\r"`, `"PROXY\rx"`       | `false`           | `ProxyProtocolTests.PP_IC_04_IsComplete_LastByteNotLf_ReturnsFalse`       |

### 1.2 `ProxyProtocol.TryParse(ReadOnlySpan<byte> header, out IPAddress source)`

Đánh số câu lệnh:

1. `source = IPAddress.None;`
2. `if (header.Length > MaxLength || !IsComplete(header))` - gồm `2c1`: `header.Length > MaxLength`, `2c2`: `!IsComplete(header)`
3. `return false;`
4. `parts = Encoding.ASCII.GetString(header[..^2]).Split(' ');`
5. `if (parts.Length != 6 || parts[0] != "PROXY")` - gồm `5c1`: `parts.Length != 6`, `5c2`: `parts[0] != PROXY`
6. `return false;`
7. `family = parts[1] switch { "TCP4" => InterNetwork, "TCP6" => InterNetworkV6, _ => Unknown };` - gồm `7c1`: `parts[1] == TCP4`, `7c2`: `parts[1] == TCP6`, gán tới `7a`, `7b`, `7c`
8. `if (family == Unknown || !IPAddress.TryParse(parts[2], out parsed) || parsed.AddressFamily != family || !IPAddress.TryParse(parts[3], out destination) || destination.AddressFamily != family || !ushort.TryParse(parts[4], out _) || !ushort.TryParse(parts[5], out _))` - gồm `8c1`..`8c7`
9. `return false;`
10. `source = parsed; return true;`

Chỉ số đồ thị:

- `N = 24`, `E = 36`, `P = 13`
- `V(G) = E - N + 2 = 36 - 24 + 2 = 14`, trong đó nút `8c1` kiểm tra lại biến `family` do `7a`, `7b`, `7c` vừa gán nên nhánh `7a/7b -> 8c1(T)` và `7c -> 8c1(F)` bất khả thi. Tập phủ toàn bộ cạnh khả thi gồm **13 đường đi độc lập** `PP-TP-01`..`PP-TP-13`.

```mermaid
flowchart TD
    classDef startNode fill:#000000,stroke:#ff0000,stroke-width:2px,color:#000000
    classDef endNode fill:#000000,stroke:#ff0000,stroke-width:2px,color:#000000
    classDef whiteNode fill:#ffffff,stroke:#000000,stroke-width:1.5px,color:#000000,font-family:Times New Roman

    Start((" ")):::startNode --> N1(("1: source = None")):::whiteNode
    N1 --> C2c1(("2c1: header.Length > MaxLength")):::whiteNode
    C2c1 -- "T" --> N3(("3: return false")):::whiteNode
    C2c1 -- "F" --> C2c2(("2c2: !IsComplete")):::whiteNode
    C2c2 -- "T" --> N3
    C2c2 -- "F" --> N4(("4: parts = Split header")):::whiteNode
    N4 --> C5c1(("5c1: parts.Length != 6")):::whiteNode
    C5c1 -- "T" --> N6(("6: return false")):::whiteNode
    C5c1 -- "F" --> C5c2(("5c2: parts[0] != PROXY")):::whiteNode
    C5c2 -- "T" --> N6
    C5c2 -- "F" --> C7c1(("7c1: parts[1] == TCP4")):::whiteNode
    C7c1 -- "T" --> S7a(("7a: family = IPv4")):::whiteNode
    C7c1 -- "F" --> C7c2(("7c2: parts[1] == TCP6")):::whiteNode
    C7c2 -- "T" --> S7b(("7b: family = IPv6")):::whiteNode
    C7c2 -- "F" --> S7c(("7c: family = Unknown")):::whiteNode
    S7a --> C8c1(("8c1: family == Unknown")):::whiteNode
    S7b --> C8c1
    S7c --> C8c1
    C8c1 -- "T" --> N9(("9: return false")):::whiteNode
    C8c1 -- "F" --> C8c2(("8c2: !TryParse src")):::whiteNode
    C8c2 -- "T" --> N9
    C8c2 -- "F" --> C8c3(("8c3: src.Family != family")):::whiteNode
    C8c3 -- "T" --> N9
    C8c3 -- "F" --> C8c4(("8c4: !TryParse dst")):::whiteNode
    C8c4 -- "T" --> N9
    C8c4 -- "F" --> C8c5(("8c5: dst.Family != family")):::whiteNode
    C8c5 -- "T" --> N9
    C8c5 -- "F" --> C8c6(("8c6: !ushort srcPort")):::whiteNode
    C8c6 -- "T" --> N9
    C8c6 -- "F" --> C8c7(("8c7: !ushort dstPort")):::whiteNode
    C8c7 -- "T" --> N9
    C8c7 -- "F" --> N10(("10: source = parsed; return true")):::whiteNode
    N3 --> End(((" "))):::endNode
    N6 --> End
    N9 --> End
    N10 --> End

    linkStyle 0 stroke:#ff0000,stroke-width:2px
```

#### Bảng đường đi độc lập `ProxyProtocol.TryParse`

| ID           | Nhánh quyết định chính                                                           | Đầu vào mẫu                                                                         | Kết quả kỳ vọng                          | Test phủ                                                                                                                                                            |
| ------------ | ------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------- | -------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `PP-TP-01` | Tất cả guard pass qua `7c1(T)`                                                    | `"PROXY TCP4 203.0.113.10 10.0.0.5 54321 6697\r\n"`                                   | `true`, `source = 203.0.113.10`          | `ProxyProtocolTests.PP_TP_01_TryParse_ValidTcp4Header_ReturnsTrueAndSource`                                                                                        |
| `PP-TP-02` | Tất cả guard pass qua `7c1(F) -> 7c2(T)`, gồm biên `107` byte tại `2c1(F)` | `"PROXY TCP6 2001:db8::1 2001:db8::2 4444 6697\r\n"`, header IPv6 đúng `107` byte | `true`, `source` khớp địa chỉ nguồn | `ProxyProtocolTests.PP_TP_02_TryParse_ValidTcp6Header_ReturnsTrueAndSource`, `ProxyProtocolTests.PP_TP_02_TryParse_Tcp6AtExactMaxLength107_ReturnsTrueAndSource` |
| `PP-TP-03` | `2c1(T)`                                                                            | Chuỗi dài `108` byte kết thúc bằng `\r\n`                                      | `false`, `source = None`                 | `ProxyProtocolTests.PP_TP_03_TryParse_HeaderOverMaxLength107_ReturnsFalseAndNone`                                                                                  |
| `PP-TP-04` | `2c1(F) -> 2c2(T)`                                                                  | `"PROXY TCP4 203.0.113.10 10.0.0.5 80 443\n"`                                         | `false`, `source = None`                 | `ProxyProtocolTests.PP_TP_04_TryParse_MissingCrLf_ReturnsFalseAndNone`                                                                                             |
| `PP-TP-05` | `5c1(T)`                                                                            | `"PROXY TCP4 203.0.113.10 10.0.0.5 80\r\n"`                                           | `false`, `source = None`                 | `ProxyProtocolTests.PP_TP_05_TryParse_UnexpectedPartCount_ReturnsFalseAndNone`                                                                                     |
| `PP-TP-06` | `5c2(T)`                                                                            | `"HELLO TCP4 203.0.113.10 10.0.0.5 80 443\r\n"`                                       | `false`, `source = None`                 | `ProxyProtocolTests.PP_TP_06_TryParse_WrongProtocolPrefix_ReturnsFalseAndNone`                                                                                     |
| `PP-TP-07` | `7c1(F) -> 7c2(F) -> 7c -> 8c1(T)`                                                  | `"PROXY UNKNOWN 203.0.113.10 10.0.0.5 80 443\r\n"`                                    | `false`, `source = None`                 | `ProxyProtocolTests.PP_TP_07_TryParse_UnsupportedAddressFamily_ReturnsFalseAndNone`                                                                                |
| `PP-TP-08` | `8c2(T)`                                                                            | `"PROXY TCP4 not-an-ip 10.0.0.5 80 6697\r\n"`                                         | `false`, `source = None`                 | `ProxyProtocolTests.PP_TP_08_TryParse_InvalidSourceAddress_ReturnsFalseAndNone`                                                                                    |
| `PP-TP-09` | `8c3(T)`                                                                            | `"PROXY TCP4 2001:db8::1 10.0.0.5 80 6697\r\n"`                                       | `false`, `source = None`                 | `ProxyProtocolTests.PP_TP_09_TryParse_Tcp4WithIpv6SourceAddress_ReturnsFalseAndNone`                                                                               |
| `PP-TP-10` | `8c4(T)`                                                                            | `"PROXY TCP4 203.0.113.10 not-an-ip 80 6697\r\n"`                                     | `false`, `source = None`                 | `ProxyProtocolTests.PP_TP_10_TryParse_InvalidDestinationAddress_ReturnsFalseAndNone`                                                                               |
| `PP-TP-11` | `8c5(T)`                                                                            | `"PROXY TCP4 203.0.113.10 2001:db8::2 80 6697\r\n"`                                   | `false`, `source = None`                 | `ProxyProtocolTests.PP_TP_11_TryParse_Tcp4WithIpv6DestinationAddress_ReturnsFalseAndNone`                                                                          |
| `PP-TP-12` | `8c6(T)`                                                                            | `"PROXY TCP4 203.0.113.10 10.0.0.5 65536 6697\r\n"`                                   | `false`, `source = None`                 | `ProxyProtocolTests.PP_TP_12_TryParse_InvalidSourcePort_ReturnsFalseAndNone`                                                                                       |
| `PP-TP-13` | `8c7(T)`                                                                            | `"PROXY TCP4 203.0.113.10 10.0.0.5 80 -1\r\n"`                                        | `false`, `source = None`                 | `ProxyProtocolTests.PP_TP_13_TryParse_InvalidDestinationPort_ReturnsFalseAndNone`                                                                                  |

---

## 2. ProxyProtocol - DFG và bảng Def-Use

### 2.1 Đồ thị luồng dữ liệu cho `ProxyProtocol.IsComplete`

**def ProxyProtocol.IsComplete(bytes)**

Ánh xạ số nút DFG sang nút CFG mục 1.1:

- `1`: Điểm vào hàm `Start` - tham số `bytes`
- `2`: Cụm điều kiện `1c1`, `1c2`, `1c3` - kiểm tra `bytes.Length >= 2 and bytes[^2] == CR and bytes[^1] == LF`
- `3`: Nút `2` của CFG - `return true`
- `4`: Nút `3` của CFG - `return false`

```mermaid
flowchart TD
    classDef endNode fill:#000000,stroke:#ff0000,stroke-width:2px,color:#000000
    classDef whiteNode fill:#ffffff,stroke:#000000,stroke-width:1.5px,color:#000000,font-family:Times New Roman

    N1(("1")):::whiteNode --> N2(("2")):::whiteNode
    N2 -- "~(bytes.Length >= 2 and bytes[^2] == CR and bytes[^1] == LF)" --> N4(("4")):::whiteNode
    N4 --> End2(((" "))):::endNode
    N2 -- "bytes.Length >= 2 and bytes[^2] == CR and bytes[^1] == LF" --> N3(("3")):::whiteNode
    N3 --> End1(((" "))):::endNode
```

### 2.2 Đồ thị luồng dữ liệu cho `ProxyProtocol.TryParse`

**def ProxyProtocol.TryParse(header, out source)**

Ánh xạ số nút:

- `1`: `source = IPAddress.None`
- `2`: Kiểm tra `header.Length > MaxLength or !IsComplete(header)`
- `3`: `return false`
- `4`: `parts = Encoding.ASCII.GetString(header[..^2]).Split(' ')`
- `5`: Kiểm tra `parts.Length != 6 or parts[0] != PROXY`
- `6`: `return false`
- `7`: `family = switch(parts[1])` - gồm `7a`: `TCP4 -> InterNetwork`, `7b`: `TCP6 -> InterNetworkV6`, `7c`: `_ -> Unknown`
- `8`: Kiểm tra `family == Unknown or !TryParse(parts[2], out parsed) or parsed.AddressFamily != family or !TryParse(parts[3], out destination) or destination.AddressFamily != family or !ushort.TryParse(parts[4]) or !ushort.TryParse(parts[5])`
- `9`: `return false`
- `10`: `source = parsed; return true`

```mermaid
flowchart TD
    classDef endNode fill:#000000,stroke:#ff0000,stroke-width:2px,color:#000000
    classDef whiteNode fill:#ffffff,stroke:#000000,stroke-width:1.5px,color:#000000,font-family:Times New Roman

    N1(("1")):::whiteNode --> N2(("2")):::whiteNode
    N2 -- "~(header.Length > MaxLength or !IsComplete(header))" --> N4(("4")):::whiteNode
    N2 -- "header.Length > MaxLength or !IsComplete(header)" --> N3(("3")):::whiteNode
    N3 --> End1(((" "))):::endNode
    N4 --> N5(("5")):::whiteNode
    N5 -- "~(parts.Length != 6 or parts[0] != PROXY)" --> N7(("7")):::whiteNode
    N5 -- "parts.Length != 6 or parts[0] != PROXY" --> N6(("6")):::whiteNode
    N6 --> End2(((" "))):::endNode
    N7 --> N8(("8")):::whiteNode
    N8 -- "~(family == Unknown or !TryParse(parts[2]) or src.Family != family or !TryParse(parts[3]) or dst.Family != family or !ushort(parts[4]) or !ushort(parts[5]))" --> N10(("10")):::whiteNode
    N10 --> End4(((" "))):::endNode
    N8 -- "family == Unknown or !TryParse(parts[2]) or src.Family != family or !TryParse(parts[3]) or dst.Family != family or !ushort(parts[4]) or !ushort(parts[5])" --> N9(("9")):::whiteNode
    N9 --> End3(((" "))):::endNode
```

### 2.3 Bảng Def-Use từng biến trên `ProxyProtocol`

Bảng dưới dùng thống nhất mã nút CFG mục `1.1` và `1.2`, mỗi dòng tương ứng một cặp định nghĩa - sử dụng và trỏ tới đúng một case kiểm thử phủ cặp đó.

| ID           | Hàm           | Biến           | Định nghĩa tại | Sử dụng tại    | Loại use | Test phủ                                                                                                  |
| ------------ | -------------- | --------------- | ------------------ | ----------------- | --------- | ---------------------------------------------------------------------------------------------------------- |
| `PP-DU-01` | `IsComplete` | `bytes`       | `Start` / L13    | `1c1(T)` / L15a | p-use     | `PP-IC-01` - `ProxyProtocolTests.PP_IC_01_IsComplete_ValidCrLfSuffix_ReturnsTrue`                      |
| `PP-DU-02` | `IsComplete` | `bytes`       | `Start` / L13    | `1c1(F)` / L15a | p-use     | `PP-IC-02` - `ProxyProtocolTests.PP_IC_02_IsComplete_LengthBelowTwo_ReturnsFalse`                      |
| `PP-DU-03` | `IsComplete` | `bytes`       | `Start` / L13    | `1c2(T)` / L15b | p-use     | `PP-IC-01` - `ProxyProtocolTests.PP_IC_01_IsComplete_ValidCrLfSuffix_ReturnsTrue`                      |
| `PP-DU-04` | `IsComplete` | `bytes`       | `Start` / L13    | `1c2(F)` / L15b | p-use     | `PP-IC-03` - `ProxyProtocolTests.PP_IC_03_IsComplete_SecondLastByteNotCr_ReturnsFalse`                 |
| `PP-DU-05` | `IsComplete` | `bytes`       | `Start` / L13    | `1c3(T)` / L15c | p-use     | `PP-IC-01` - `ProxyProtocolTests.PP_IC_01_IsComplete_ValidCrLfSuffix_ReturnsTrue`                      |
| `PP-DU-06` | `IsComplete` | `bytes`       | `Start` / L13    | `1c3(F)` / L15c | p-use     | `PP-IC-04` - `ProxyProtocolTests.PP_IC_04_IsComplete_LastByteNotLf_ReturnsFalse`                       |
| `PP-DU-07` | `TryParse`   | `header`      | `Start` / L20    | `2c1(T)` / L23a | p-use     | `PP-TP-03` - `ProxyProtocolTests.PP_TP_03_TryParse_HeaderOverMaxLength107_ReturnsFalseAndNone`         |
| `PP-DU-08` | `TryParse`   | `header`      | `Start` / L20    | `2c1(F)` / L23a | p-use     | `PP-TP-02` - `ProxyProtocolTests.PP_TP_02_TryParse_Tcp6AtExactMaxLength107_ReturnsTrueAndSource`       |
| `PP-DU-09` | `TryParse`   | `header`      | `Start` / L20    | `2c2(T)` / L23b | c-use     | `PP-TP-04` - `ProxyProtocolTests.PP_TP_04_TryParse_MissingCrLf_ReturnsFalseAndNone`                    |
| `PP-DU-10` | `TryParse`   | `header`      | `Start` / L20    | `2c2(F)` / L23b | c-use     | `PP-TP-01` - `ProxyProtocolTests.PP_TP_01_TryParse_ValidTcp4Header_ReturnsTrueAndSource`               |
| `PP-DU-11` | `TryParse`   | `header`      | `Start` / L20    | `4` / L25       | c-use     | `PP-TP-01` - `ProxyProtocolTests.PP_TP_01_TryParse_ValidTcp4Header_ReturnsTrueAndSource`               |
| `PP-DU-12` | `TryParse`   | `source`      | `1` / L22        | `3` / L23       | out-use   | `PP-TP-03` - `ProxyProtocolTests.PP_TP_03_TryParse_HeaderOverMaxLength107_ReturnsFalseAndNone`         |
| `PP-DU-13` | `TryParse`   | `source`      | `1` / L22        | `6` / L26       | out-use   | `PP-TP-05` - `ProxyProtocolTests.PP_TP_05_TryParse_UnexpectedPartCount_ReturnsFalseAndNone`            |
| `PP-DU-14` | `TryParse`   | `source`      | `1` / L22        | `9` / L38       | out-use   | `PP-TP-07` - `ProxyProtocolTests.PP_TP_07_TryParse_UnsupportedAddressFamily_ReturnsFalseAndNone`       |
| `PP-DU-15` | `TryParse`   | `source`      | `10` / L40       | thoát hàm / L41 | out-use   | `PP-TP-01` - `ProxyProtocolTests.PP_TP_01_TryParse_ValidTcp4Header_ReturnsTrueAndSource`               |
| `PP-DU-16` | `TryParse`   | `parts`       | `4` / L25        | `5c1(T)` / L26a | p-use     | `PP-TP-05` - `ProxyProtocolTests.PP_TP_05_TryParse_UnexpectedPartCount_ReturnsFalseAndNone`            |
| `PP-DU-17` | `TryParse`   | `parts`       | `4` / L25        | `5c1(F)` / L26a | p-use     | `PP-TP-01` - `ProxyProtocolTests.PP_TP_01_TryParse_ValidTcp4Header_ReturnsTrueAndSource`               |
| `PP-DU-18` | `TryParse`   | `parts`       | `4` / L25        | `5c2(T)` / L26b | p-use     | `PP-TP-06` - `ProxyProtocolTests.PP_TP_06_TryParse_WrongProtocolPrefix_ReturnsFalseAndNone`            |
| `PP-DU-19` | `TryParse`   | `parts`       | `4` / L25        | `5c2(F)` / L26b | p-use     | `PP-TP-01` - `ProxyProtocolTests.PP_TP_01_TryParse_ValidTcp4Header_ReturnsTrueAndSource`               |
| `PP-DU-20` | `TryParse`   | `parts`       | `4` / L25        | `7c1(T)` / L28  | p-use     | `PP-TP-01` - `ProxyProtocolTests.PP_TP_01_TryParse_ValidTcp4Header_ReturnsTrueAndSource`               |
| `PP-DU-21` | `TryParse`   | `parts`       | `4` / L25        | `7c2(T)` / L28  | p-use     | `PP-TP-02` - `ProxyProtocolTests.PP_TP_02_TryParse_ValidTcp6Header_ReturnsTrueAndSource`               |
| `PP-DU-22` | `TryParse`   | `parts`       | `4` / L25        | `7c2(F)` / L28  | p-use     | `PP-TP-07` - `ProxyProtocolTests.PP_TP_07_TryParse_UnsupportedAddressFamily_ReturnsFalseAndNone`       |
| `PP-DU-23` | `TryParse`   | `parts`       | `4` / L25        | `8c2` / L35a    | c-use     | `PP-TP-08` - `ProxyProtocolTests.PP_TP_08_TryParse_InvalidSourceAddress_ReturnsFalseAndNone`           |
| `PP-DU-24` | `TryParse`   | `parts`       | `4` / L25        | `8c4` / L36a    | c-use     | `PP-TP-10` - `ProxyProtocolTests.PP_TP_10_TryParse_InvalidDestinationAddress_ReturnsFalseAndNone`      |
| `PP-DU-25` | `TryParse`   | `parts`       | `4` / L25        | `8c6(T)` / L37a | p-use     | `PP-TP-12` - `ProxyProtocolTests.PP_TP_12_TryParse_InvalidSourcePort_ReturnsFalseAndNone`              |
| `PP-DU-26` | `TryParse`   | `parts`       | `4` / L25        | `8c6(F)` / L37a | p-use     | `PP-TP-01` - `ProxyProtocolTests.PP_TP_01_TryParse_ValidTcp4Header_ReturnsTrueAndSource`               |
| `PP-DU-27` | `TryParse`   | `parts`       | `4` / L25        | `8c7(T)` / L37b | p-use     | `PP-TP-13` - `ProxyProtocolTests.PP_TP_13_TryParse_InvalidDestinationPort_ReturnsFalseAndNone`         |
| `PP-DU-28` | `TryParse`   | `parts`       | `4` / L25        | `8c7(F)` / L37b | p-use     | `PP-TP-01` - `ProxyProtocolTests.PP_TP_01_TryParse_ValidTcp4Header_ReturnsTrueAndSource`               |
| `PP-DU-29` | `TryParse`   | `family`      | `7c` / L32       | `8c1(T)` / L34  | p-use     | `PP-TP-07` - `ProxyProtocolTests.PP_TP_07_TryParse_UnsupportedAddressFamily_ReturnsFalseAndNone`       |
| `PP-DU-30` | `TryParse`   | `family`      | `7a` / L30       | `8c1(F)` / L34  | p-use     | `PP-TP-01` - `ProxyProtocolTests.PP_TP_01_TryParse_ValidTcp4Header_ReturnsTrueAndSource`               |
| `PP-DU-31` | `TryParse`   | `family`      | `7a` / L30       | `8c3(T)` / L35b | p-use     | `PP-TP-09` - `ProxyProtocolTests.PP_TP_09_TryParse_Tcp4WithIpv6SourceAddress_ReturnsFalseAndNone`      |
| `PP-DU-32` | `TryParse`   | `family`      | `7a` / L30       | `8c3(F)` / L35b | p-use     | `PP-TP-01` - `ProxyProtocolTests.PP_TP_01_TryParse_ValidTcp4Header_ReturnsTrueAndSource`               |
| `PP-DU-33` | `TryParse`   | `family`      | `7a` / L30       | `8c5(T)` / L36b | p-use     | `PP-TP-11` - `ProxyProtocolTests.PP_TP_11_TryParse_Tcp4WithIpv6DestinationAddress_ReturnsFalseAndNone` |
| `PP-DU-34` | `TryParse`   | `family`      | `7a` / L30       | `8c5(F)` / L36b | p-use     | `PP-TP-01` - `ProxyProtocolTests.PP_TP_01_TryParse_ValidTcp4Header_ReturnsTrueAndSource`               |
| `PP-DU-35` | `TryParse`   | `family`      | `7b` / L31       | `8c1(F)` / L34  | p-use     | `PP-TP-02` - `ProxyProtocolTests.PP_TP_02_TryParse_ValidTcp6Header_ReturnsTrueAndSource`               |
| `PP-DU-36` | `TryParse`   | `family`      | `7b` / L31       | `8c3(T)` / L35b | p-use     | `PP-DU-36` - `ProxyProtocolTests.PP_DU_36_TryParse_Tcp6WithIpv4SourceAddress_ReturnsFalseAndNone`      |
| `PP-DU-37` | `TryParse`   | `family`      | `7b` / L31       | `8c3(F)` / L35b | p-use     | `PP-TP-02` - `ProxyProtocolTests.PP_TP_02_TryParse_ValidTcp6Header_ReturnsTrueAndSource`               |
| `PP-DU-38` | `TryParse`   | `family`      | `7b` / L31       | `8c5(T)` / L36b | p-use     | `PP-DU-38` - `ProxyProtocolTests.PP_DU_38_TryParse_Tcp6WithIpv4DestinationAddress_ReturnsFalseAndNone` |
| `PP-DU-39` | `TryParse`   | `family`      | `7b` / L31       | `8c5(F)` / L36b | p-use     | `PP-TP-02` - `ProxyProtocolTests.PP_TP_02_TryParse_ValidTcp6Header_ReturnsTrueAndSource`               |
| `PP-DU-40` | `TryParse`   | `parsed`      | `8c2` / L35a     | `8c3(T)` / L35b | p-use     | `PP-TP-09` - `ProxyProtocolTests.PP_TP_09_TryParse_Tcp4WithIpv6SourceAddress_ReturnsFalseAndNone`      |
| `PP-DU-41` | `TryParse`   | `parsed`      | `8c2` / L35a     | `8c3(F)` / L35b | p-use     | `PP-TP-01` - `ProxyProtocolTests.PP_TP_01_TryParse_ValidTcp4Header_ReturnsTrueAndSource`               |
| `PP-DU-42` | `TryParse`   | `parsed`      | `8c2` / L35a     | `10` / L40      | c-use     | `PP-TP-01` - `ProxyProtocolTests.PP_TP_01_TryParse_ValidTcp4Header_ReturnsTrueAndSource`               |
| `PP-DU-43` | `TryParse`   | `destination` | `8c4` / L36a     | `8c5(T)` / L36b | p-use     | `PP-TP-11` - `ProxyProtocolTests.PP_TP_11_TryParse_Tcp4WithIpv6DestinationAddress_ReturnsFalseAndNone` |
| `PP-DU-44` | `TryParse`   | `destination` | `8c4` / L36a     | `8c5(F)` / L36b | p-use     | `PP-TP-01` - `ProxyProtocolTests.PP_TP_01_TryParse_ValidTcp4Header_ReturnsTrueAndSource`               |
| `PP-DU-45` | `TryParse`   | `parts`       | `4` / L25        | `7c1(F)` / L28  | p-use     | `PP-TP-02` - `ProxyProtocolTests.PP_TP_02_TryParse_ValidTcp6Header_ReturnsTrueAndSource`               |

---

## 3. IRC Wire Parsers - CFG và CFT

### 3.1 `IrcMessage.TryParse` và `IrcMessage.Parse`

Nguồn: [`src/Basil.Protocol.Irc/Models/IrcMessage.cs`](../../src/Basil.Protocol.Irc/Models/IrcMessage.cs), dòng 61-137.

Đánh số câu lệnh `TryParse`:

1. `result = null;`
2. `if (string.IsNullOrEmpty(s))` - nút `2c1`
3. `return false;`
4. `if (s.AsSpan().IndexOfAny('\r', '\n', '\0') >= 0)` - nút `4c1`
5. `return false;`
6. `rest = s; tags = [];`
7. `if (rest[0] == '@')` - nút `7c1`
8. `tagEnd = rest.IndexOf(' '); if (tagEnd < 0)` - nút `8c1`
9. `return false;`
10. `tags = Split(';').Select(IrcTag.Parse); rest = rest[(tagEnd+1)..].TrimStart(' ');`
11. `if (rest.Length == 0)` - nút `11c1`
12. `return false;`
13. `prefix = null; if (rest[0] == ':')` - nút `13c1`
14. `spaceIndex = rest.IndexOf(' '); if (spaceIndex <= 1)` - nút `14c1`
15. `return false;`
16. `prefix = rest[1..spaceIndex]; rest = rest[(spaceIndex+1)..];`
17. `trailing = null; colonIndex = rest.IndexOf(" :"); if (colonIndex >= 0)` - nút `17c1`
18. `trailing = rest[(colonIndex+2)..]; rest = rest[..colonIndex];`
19. `else if (rest.StartsWith(':'))` - nút `19c1`
20. `trailing = rest[1..]; rest = "";`
21. `tokens = rest.Split(' ', RemoveEmptyEntries); if (tokens.Length == 0)` - nút `21c1`
22. `return false;`
23. `parameters = []; i = 1; while (i < tokens.Length)` - nút `23c1`
24. `parameters.Add(tokens[i]); i++;`
25. `if (trailing is not null)` - nút `25c1`
26. `parameters.Add(trailing);`
27. `result = new IrcMessage(tokens[0].ToUpperInvariant(), prefix, parameters) { Tags = tags }; return true;`

Chỉ số đồ thị:

- **`TryParse`:** `N = 29`, `E = 40`, `P = 12` - dẫn tới `V(G) = 40 - 29 + 2 = 13`. Nhánh `19c1(T)` đặt `rest = ""` nên luôn đi vào `21c1(T)`, cạnh `20 -> 21c1(F)` bất khả thi.
- **`Parse`:** `N = 5`, `E = 5`, `P = 1` - dẫn tới `V(G) = 2`.

```mermaid
flowchart TD
    classDef startNode fill:#000000,stroke:#ff0000,stroke-width:2px,color:#000000
    classDef endNode fill:#000000,stroke:#ff0000,stroke-width:2px,color:#000000
    classDef whiteNode fill:#ffffff,stroke:#000000,stroke-width:1.5px,color:#000000,font-family:Times New Roman

    Start((" ")):::startNode --> N1(("1: result = null")):::whiteNode
    N1 --> C2c1(("2c1: IsNullOrEmpty(s)")):::whiteNode
    C2c1 -- "T" --> N3(("3: return false")):::whiteNode
    C2c1 -- "F" --> C4c1(("4c1: IndexOfAny CR LF NUL >= 0")):::whiteNode
    C4c1 -- "T" --> N5(("5: return false")):::whiteNode
    C4c1 -- "F" --> N6(("6: rest = s; tags = []")):::whiteNode
    N6 --> C7c1(("7c1: rest[0] == '@'")):::whiteNode
    C7c1 -- "T" --> C8c1(("8c1: tagEnd < 0")):::whiteNode
    C7c1 -- "F" --> C11c1(("11c1: rest.Length == 0")):::whiteNode
    C8c1 -- "T" --> N9(("9: return false")):::whiteNode
    C8c1 -- "F" --> N10(("10: parse tags; trim rest")):::whiteNode
    N10 --> C11c1
    C11c1 -- "T" --> N12(("12: return false")):::whiteNode
    C11c1 -- "F" --> C13c1(("13c1: rest[0] == ':'")):::whiteNode
    C13c1 -- "T" --> C14c1(("14c1: spaceIndex <= 1")):::whiteNode
    C13c1 -- "F" --> C17c1(("17c1: colonIndex >= 0")):::whiteNode
    C14c1 -- "T" --> N15(("15: return false")):::whiteNode
    C14c1 -- "F" --> N16(("16: extract prefix, rest")):::whiteNode
    N16 --> C17c1
    C17c1 -- "T" --> N18(("18: extract trailing")):::whiteNode
    C17c1 -- "F" --> C19c1(("19c1: rest.StartsWith ':'")):::whiteNode
    N18 --> C21c1(("21c1: tokens.Length == 0")):::whiteNode
    C19c1 -- "T" --> N20(("20: trailing = rest[1..]; rest = empty")):::whiteNode
    C19c1 -- "F" --> C21c1
    N20 --> C21c1
    C21c1 -- "T" --> N22(("22: return false")):::whiteNode
    C21c1 -- "F" --> C23c1(("23c1: i < tokens.Length")):::whiteNode
    C23c1 -- "T" --> N24(("24: add tokens[i]; i++")):::whiteNode
    N24 --> C23c1
    C23c1 -- "F" --> C25c1(("25c1: trailing is not null")):::whiteNode
    C25c1 -- "T" --> N26(("26: add trailing")):::whiteNode
    C25c1 -- "F" --> N27(("27: result = IrcMessage; return true")):::whiteNode
    N26 --> N27
    N3 --> End(((" "))):::endNode
    N5 --> End
    N9 --> End
    N12 --> End
    N15 --> End
    N22 --> End
    N27 --> End

    linkStyle 0 stroke:#ff0000,stroke-width:2px
```

```mermaid
flowchart TD
    classDef startNode fill:#000000,stroke:#ff0000,stroke-width:2px,color:#000000
    classDef endNode fill:#000000,stroke:#ff0000,stroke-width:2px,color:#000000
    classDef whiteNode fill:#ffffff,stroke:#000000,stroke-width:1.5px,color:#000000,font-family:Times New Roman

    Start((" ")):::startNode --> C1c1(("1c1: TryParse(s, provider, out msg)")):::whiteNode
    C1c1 -- "T" --> N2(("2: return msg")):::whiteNode
    C1c1 -- "F" --> N3(("3: throw FormatException")):::whiteNode
    N2 --> End(((" "))):::endNode
    N3 --> End

    linkStyle 0 stroke:#ff0000,stroke-width:2px
```

#### Bảng đường đi độc lập `IrcMessage.TryParse` và `Parse`

| ID           | Nhánh quyết định chính                                  | Đầu vào mẫu                                          | Kết quả kỳ vọng                                                    | Test phủ                                                                                       |
| ------------ | ------------------------------------------------------------ | -------------------------------------------------------- | ---------------------------------------------------------------------- | ----------------------------------------------------------------------------------------------- |
| `IM-TP-01` | Đường đi gốc không tag, prefix, param, trailing        | `"ping"`                                               | `true`, `Command = "PING"`, `Prefix = null`, `Parameters = []` | `IrcMessageTests.IM_TP_01_TryParse_MinimalCommand_UppercasesCommand`                          |
| `IM-TP-02` | `2c1(T)`                                                   | `null`, `""`                                         | `false`, `result = null`                                           | `IrcMessageTests.IM_TP_02_TryParse_NullOrEmpty_ReturnsFalseAndNull`                           |
| `IM-TP-03` | `4c1(T)`                                                   | `"PING\r1"`, `"PING\n1"`, `"PING\0"`               | `false`, `result = null`                                           | `IrcMessageTests.IM_TP_03_TryParse_ControlCharacters_ReturnFalseAndNull`                      |
| `IM-TP-04` | `7c1(T) -> 8c1(T)`                                         | `"@time=2026"`                                         | `false`, `result = null`                                           | `IrcMessageTests.IM_TP_04_TryParse_TagsWithoutSpace_ReturnsFalseAndNull`                      |
| `IM-TP-05` | `7c1(T) -> 8c1(F) -> 11c1(T)`                              | `"@time=2026   "`                                      | `false`, `result = null`                                           | `IrcMessageTests.IM_TP_05_TryParse_TagsWithOnlyTrailingSpaces_ReturnsFalseAndNull`            |
| `IM-TP-06` | `7c1(T) -> 8c1(F) -> 11c1(F) -> ... -> 27`                 | `"@time=2026;flag   PING"`                             | `true`, 2 tag, `Command = "PING"`                                  | `IrcMessageTests.IM_TP_06_TryParse_TagsAndCommand_ParsesTagsAndCommand`                       |
| `IM-TP-07` | `13c1(T) -> 14c1(T)`                                       | `":irc.example"`, `": PING"`                         | `false`, `result = null`                                           | `IrcMessageTests.IM_TP_07_TryParse_MalformedPrefix_ReturnsFalseAndNull`                       |
| `IM-TP-08` | `13c1(T) -> 14c1(F) -> ... -> 23c1(F) -> 25c1(F) -> 27`    | `":irc.basil.local MOTD"`                              | `true`, `Prefix = "irc.basil.local"`, `Command = "MOTD"`         | `IrcMessageTests.IM_TP_08_TryParse_PrefixAndCommand_ParsesPrefixAndCommand`                   |
| `IM-TP-09` | `17c1(T) -> 23c1(F) -> 25c1(T) -> 27`                      | `"QUIT :Gone to sleep"`                                | `true`, `Command = "QUIT"`, `Parameters = ["Gone to sleep"]`     | `IrcMessageTests.IM_TP_09_TryParse_CommandAndTrailing_ParsesTrailingParameter`                |
| `IM-TP-10` | `17c1(F) -> 23c1(T) -> 25c1(F) -> 27`                      | `"MODE #osu +o"`                                       | `true`, `Command = "MODE"`, `Parameters = ["#osu", "+o"]`        | `IrcMessageTests.IM_TP_10_TryParse_CommandAndMiddleParameters_ParsesParameters`               |
| `IM-TP-11` | `7c1(T) -> 13c1(T) -> 17c1(T) -> 23c1(T) -> 25c1(T) -> 27` | `"@a=1 :alice!a@h PRIVMSG #osu :hello there"`          | `true`, đủ tag, prefix, middle param, trailing                     | `IrcMessageTests.IM_TP_11_TryParse_TagsPrefixMiddleAndTrailing_ParsesAllParts`                |
| `IM-TP-12` | `17c1(F) -> 19c1(F) -> 21c1(T)`                            | `"   "`, `":irc.basil.local "`, `" :onlytrailing"` | `false`, `result = null`                                           | `IrcMessageTests.IM_TP_12_TryParse_NoCommandTokens_ReturnsFalseAndNull`                       |
| `IM-TP-13` | `13c1(T) -> 14c1(F) -> 17c1(F) -> 19c1(T) -> 21c1(T)`      | `":irc.basil.local :trailingWithoutCmd"`               | `false`, `result = null`                                           | `IrcMessageTests.IM_TP_13_TryParse_PrefixFollowedDirectlyByColonTrailing_ReturnsFalseAndNull` |
| `IM-P-01`  | `Parse`: `1c1(T)`                                        | `"PING :token"`                                        | Trả `IrcMessage("PING", null, "token")`                             | `IrcMessageTests.IM_P_01_Parse_ValidLine_ReturnsMessage`                                      |
| `IM-P-02`  | `Parse`: `1c1(F)`                                        | `"@broken"`                                            | Ném `FormatException`                                               | `IrcMessageTests.IM_P_02_Parse_MalformedLine_ThrowsFormatException`                           |

### 3.2 `IrcTag.Parse` và `IrcTag.Unescape`

Nguồn: [`src/Basil.Protocol.Irc/Models/IrcTag.cs`](../../src/Basil.Protocol.Irc/Models/IrcTag.cs), dòng 7-14 và 38-55.

Đánh số câu lệnh `Parse`:

1. `equals = text.IndexOf('='); if (equals < 0)` - nút `1c1`
2. `return new IrcTag(text);`
3. `value = Unescape(text[(equals + 1)..]); if (value.Length == 0)` - nút `3c1`
4. `return new IrcTag(text[..equals], null);`
5. `return new IrcTag(text[..equals], value);`

Đánh số câu lệnh `Unescape`:

1. `while (i < value.Length)` - nút `1c1`
2. `if (value[i] != '\\')` - nút `2c1`
3. `builder.Append(value[i]);`
4. `if (++i == value.Length)` - nút `4c1`, `T` thoát vòng lặp tới `11`
5. `switch (value[i])` - gồm `5c1`..`5c4`: `':'`, `'s'`, `'r'`, `'n'`, còn lại dẫn tới `6`..`10`
6. `return builder.ToString();`

Chỉ số đồ thị:

- **`Parse`:** `N = 7`, `E = 8`, `P = 2` - dẫn tới `V(G) = 3`.
- **`Unescape`:** `N = 16`, `E = 22`, `P = 7` - dẫn tới `V(G) = 8`.

```mermaid
flowchart TD
    classDef startNode fill:#000000,stroke:#ff0000,stroke-width:2px,color:#000000
    classDef endNode fill:#000000,stroke:#ff0000,stroke-width:2px,color:#000000
    classDef whiteNode fill:#ffffff,stroke:#000000,stroke-width:1.5px,color:#000000,font-family:Times New Roman

    Start((" ")):::startNode --> C1c1(("1c1: equals < 0")):::whiteNode
    C1c1 -- "T" --> N2(("2: return IrcTag(text)")):::whiteNode
    C1c1 -- "F" --> C3c1(("3c1: Unescape len == 0")):::whiteNode
    C3c1 -- "T" --> N4(("4: return IrcTag(key, null)")):::whiteNode
    C3c1 -- "F" --> N5(("5: return IrcTag(key, value)")):::whiteNode
    N2 --> End(((" "))):::endNode
    N4 --> End
    N5 --> End

    linkStyle 0 stroke:#ff0000,stroke-width:2px
```

```mermaid
flowchart TD
    classDef startNode fill:#000000,stroke:#ff0000,stroke-width:2px,color:#000000
    classDef endNode fill:#000000,stroke:#ff0000,stroke-width:2px,color:#000000
    classDef whiteNode fill:#ffffff,stroke:#000000,stroke-width:1.5px,color:#000000,font-family:Times New Roman

    Start((" ")):::startNode --> C1c1(("1c1: i < value.Length")):::whiteNode
    C1c1 -- "F" --> N11(("11: return string")):::whiteNode
    C1c1 -- "T" --> C2c1(("2c1: value[i] != backslash")):::whiteNode
    C2c1 -- "T" --> N3(("3: Append value[i]")):::whiteNode
    N3 --> C1c1
    C2c1 -- "F" --> C4c1(("4c1: ++i == value.Length")):::whiteNode
    C4c1 -- "T" --> N11
    C4c1 -- "F" --> C5c1(("5c1: value[i] == ':'")):::whiteNode
    C5c1 -- "T" --> N6(("6: Append ';'")):::whiteNode
    N6 --> C1c1
    C5c1 -- "F" --> C5c2(("5c2: value[i] == 's'")):::whiteNode
    C5c2 -- "T" --> N7(("7: Append space")):::whiteNode
    N7 --> C1c1
    C5c2 -- "F" --> C5c3(("5c3: value[i] == 'r'")):::whiteNode
    C5c3 -- "T" --> N8(("8: Append CR")):::whiteNode
    N8 --> C1c1
    C5c3 -- "F" --> C5c4(("5c4: value[i] == 'n'")):::whiteNode
    C5c4 -- "T" --> N9(("9: Append LF")):::whiteNode
    N9 --> C1c1
    C5c4 -- "F" --> N10(("10: Append value[i]")):::whiteNode
    N10 --> C1c1
    N11 --> End(((" "))):::endNode

    linkStyle 0 stroke:#ff0000,stroke-width:2px
```

#### Bảng đường đi độc lập `IrcTag.Parse` và `Unescape`

| ID          | Nhánh quyết định chính             | Đầu vào mẫu                     | Kết quả kỳ vọng                                      | Test phủ                                                                    |
| ----------- | --------------------------------------- | ----------------------------------- | -------------------------------------------------------- | ---------------------------------------------------------------------------- |
| `IT-P-01` | `Parse`: `1c1(T)`                   | `"draft/flag"`                    | `Key = "draft/flag"`, `Value = null`                 | `IrcTagTests.IT_P_01_Parse_BareKeyWithoutEquals_ReturnsNullValue`          |
| `IT-P-02` | `Parse`: `1c1(F) -> 3c1(T)`         | `"key="`, `"key=\\"`            | `Key = "key"`, `Value = null`                        | `IrcTagTests.IT_P_02_Parse_EmptyOrTrailingBackslashValue_NormalizesToNull` |
| `IT-P-03` | `Parse`: `1c1(F) -> 3c1(F)`         | `"time=2026-01-01T00:00:00.000Z"` | `Key = "time"`, `Value = "2026-01-01T00:00:00.000Z"` | `IrcTagTests.IT_P_03_Parse_KeyWithNonEmptyValue_ReturnsKeyAndValue`        |
| `IT-U-01` | `Unescape`: `1c1(F)` ngay từ đầu | `"key="`                          | `Value = null`                                         | `IrcTagTests.IT_P_02_Parse_EmptyOrTrailingBackslashValue_NormalizesToNull` |
| `IT-U-02` | `Unescape`: `1c1(T) -> 2c1(T)`      | `"k=plain"`                       | `Value = "plain"`                                      | `IrcTagTests.IT_U_02_Parse_PlainValue_ReturnsUnchangedText`                |
| `IT-U-03` | `Unescape`: `2c1(F) -> 4c1(T)`      | `"k=abc\\"`                       | `Value = "abc"`                                        | `IrcTagTests.IT_U_03_Parse_TrailingBackslash_DropsDanglingBackslash`       |
| `IT-U-04` | `Unescape`: `5c1(T)`                | `"k=a\\:b"`                       | `Value = "a;b"`                                        | `IrcTagTests.IT_U_04_Parse_EscapedColon_UnescapesToSemicolon`              |
| `IT-U-05` | `Unescape`: `5c2(T)`                | `"k=a\\sb"`                       | `Value = "a b"`                                        | `IrcTagTests.IT_U_05_Parse_EscapedLowercaseS_UnescapesToSpace`             |
| `IT-U-06` | `Unescape`: `5c3(T)`                | `"k=a\\rb"`                       | `Value = "a\rb"`                                       | `IrcTagTests.IT_U_06_Parse_EscapedLowercaseR_UnescapesToCarriageReturn`    |
| `IT-U-07` | `Unescape`: `5c4(T)`                | `"k=a\\nb"`                       | `Value = "a\nb"`                                       | `IrcTagTests.IT_U_07_Parse_EscapedLowercaseN_UnescapesToLineFeed`          |
| `IT-U-08` | `Unescape`: `5c4(F)`                | `"k=a\\\\b\\x"`                   | `Value = "a\\bx"`                                      | `IrcTagTests.IT_U_08_Parse_OtherEscapedCharacters_DropsBackslash`          |

### 3.3 `IrcUserPrefix.TryParse` và `IrcUserPrefix.Parse`

Nguồn: [`src/Basil.Protocol.Irc/Models/IrcUserPrefix.cs`](../../src/Basil.Protocol.Irc/Models/IrcUserPrefix.cs), dòng 30-70.

Đánh số câu lệnh `TryParse`:

1. `result = default; if (string.IsNullOrEmpty(s))` - nút `1c1`
2. `return false;`
3. `bang = s.IndexOf('!'); at = s.IndexOf('@');`
4. `if (bang < 0 && at < 0)` - gồm `4c1`: `bang < 0`, `4c2`: `at < 0`
5. `result = new IrcUserPrefix(s); return true;`
6. `if (bang < 0)` - nút `6c1`
7. `if (at <= 0 || at == s.Length - 1)` - gồm `7c1`: `at <= 0`, `7c2`: `at == s.Length - 1`
8. `return false;`
9. `result = new IrcUserPrefix(s[..at], null, s[(at+1)..]); return true;`
10. `if (at <= bang + 1 || bang <= 0 || at == s.Length - 1)` - gồm `10c1`: `at <= bang + 1`, `10c2`: `bang <= 0`, `10c3`: `at == s.Length - 1`
11. `return false;`
12. `result = new IrcUserPrefix(s[..bang], s[(bang+1)..at], s[(at+1)..]); return true;`

Chỉ số đồ thị:

- **`TryParse`:** `N = 18`, `E = 26`, `P = 9` - dẫn tới `V(G) = 26 - 18 + 2 = 10`. Nhánh `6c1` lặp lại điều kiện `bang < 0` của `4c1` nên `4c2(F) -> 6c1(F)` và `4c1(F) -> 6c1(T)` bất khả thi; có **9 đường đi khả thi** phủ toàn bộ cạnh thực thi.
- **`Parse`:** `N = 5`, `E = 5`, `P = 1` - dẫn tới `V(G) = 2`.

```mermaid
flowchart TD
    classDef startNode fill:#000000,stroke:#ff0000,stroke-width:2px,color:#000000
    classDef endNode fill:#000000,stroke:#ff0000,stroke-width:2px,color:#000000
    classDef whiteNode fill:#ffffff,stroke:#000000,stroke-width:1.5px,color:#000000,font-family:Times New Roman

    Start((" ")):::startNode --> C1c1(("1c1: IsNullOrEmpty(s)")):::whiteNode
    C1c1 -- "T" --> N2(("2: return false")):::whiteNode
    C1c1 -- "F" --> N3(("3: bang, at = IndexOf")):::whiteNode
    N3 --> C4c1(("4c1: bang < 0")):::whiteNode
    C4c1 -- "T" --> C4c2(("4c2: at < 0")):::whiteNode
    C4c1 -- "F" --> C6c1(("6c1: bang < 0")):::whiteNode
    C4c2 -- "T" --> N5(("5: return true nick")):::whiteNode
    C4c2 -- "F" --> C6c1
    C6c1 -- "T" --> C7c1(("7c1: at <= 0")):::whiteNode
    C6c1 -- "F" --> C10c1(("10c1: at <= bang + 1")):::whiteNode
    C7c1 -- "T" --> N8(("8: return false")):::whiteNode
    C7c1 -- "F" --> C7c2(("7c2: at == len - 1")):::whiteNode
    C7c2 -- "T" --> N8
    C7c2 -- "F" --> N9(("9: return true nick@host")):::whiteNode
    C10c1 -- "T" --> N11(("11: return false")):::whiteNode
    C10c1 -- "F" --> C10c2(("10c2: bang <= 0")):::whiteNode
    C10c2 -- "T" --> N11
    C10c2 -- "F" --> C10c3(("10c3: at == len - 1")):::whiteNode
    C10c3 -- "T" --> N11
    C10c3 -- "F" --> N12(("12: return true nick!user@host")):::whiteNode
    N2 --> End(((" "))):::endNode
    N5 --> End
    N8 --> End
    N9 --> End
    N11 --> End
    N12 --> End

    linkStyle 0 stroke:#ff0000,stroke-width:2px
```

```mermaid
flowchart TD
    classDef startNode fill:#000000,stroke:#ff0000,stroke-width:2px,color:#000000
    classDef endNode fill:#000000,stroke:#ff0000,stroke-width:2px,color:#000000
    classDef whiteNode fill:#ffffff,stroke:#000000,stroke-width:1.5px,color:#000000,font-family:Times New Roman

    Start((" ")):::startNode --> C1c1(("1c1: TryParse(s, provider, out prefix)")):::whiteNode
    C1c1 -- "T" --> N2(("2: return prefix")):::whiteNode
    C1c1 -- "F" --> N3(("3: throw FormatException")):::whiteNode
    N2 --> End(((" "))):::endNode
    N3 --> End

    linkStyle 0 stroke:#ff0000,stroke-width:2px
```

#### Bảng đường đi độc lập `IrcUserPrefix.TryParse` và `Parse`

| ID           | Nhánh quyết định chính              | Đầu vào mẫu                                                          | Kết quả kỳ vọng                    | Test phủ                                                                            |
| ------------ | ---------------------------------------- | ------------------------------------------------------------------------ | -------------------------------------- | ------------------------------------------------------------------------------------ |
| `IP-TP-01` | `1c1(T)`                               | `null`, `""`                                                         | `false`, `default`                 | `IrcUserPrefixTests.IP_TP_01_TryParse_NullOrEmpty_ReturnsFalse`                    |
| `IP-TP-02` | `4c1(T) -> 4c2(T) -> 5`                | `"Alice"`, `"irc.basil.local"`                                       | `true`, chỉ có `Nick`            | `IrcUserPrefixTests.IP_TP_02_TryParse_NickOnly_ExtractsNick`                       |
| `IP-TP-03` | `4c1(T) -> 4c2(F) -> 6c1(T) -> 7c1(T)` | `"@osu.ppy.sh"`                                                        | `false`, `default`                 | `IrcUserPrefixTests.IP_TP_03_TryParse_LeadingAtWithoutNick_ReturnsFalse`           |
| `IP-TP-04` | `6c1(T) -> 7c1(F) -> 7c2(T)`           | `"Alice@"`                                                             | `false`, `default`                 | `IrcUserPrefixTests.IP_TP_04_TryParse_NickWithTrailingAt_ReturnsFalse`             |
| `IP-TP-05` | `6c1(T) -> 7c1(F) -> 7c2(F) -> 9`      | `"Alice@osu.ppy.sh"`                                                   | `true`, `Nick`, `Host`           | `IrcUserPrefixTests.IP_TP_05_TryParse_NickAndHost_ExtractsNickAndHost`             |
| `IP-TP-06` | `4c1(F) -> 6c1(F) -> 10c1(T)`          | `"Alice!ident"`, `"Alice!@osu.ppy.sh"`, `"Alice@osu.ppy.sh!ident"` | `false`, `default`                 | `IrcUserPrefixTests.IP_TP_06_TryParse_MissingOrMisorderedUserAndHost_ReturnsFalse` |
| `IP-TP-07` | `10c1(F) -> 10c2(T)`                   | `"!ident@osu.ppy.sh"`                                                  | `false`, `default`                 | `IrcUserPrefixTests.IP_TP_07_TryParse_LeadingBangWithoutNick_ReturnsFalse`         |
| `IP-TP-08` | `10c1(F) -> 10c2(F) -> 10c3(T)`        | `"Alice!ident@"`                                                       | `false`, `default`                 | `IrcUserPrefixTests.IP_TP_08_TryParse_FullMaskWithTrailingAt_ReturnsFalse`         |
| `IP-TP-09` | `10c1(F) -> 10c2(F) -> 10c3(F) -> 12`  | `"Alice!ident@osu.ppy.sh"`                                             | `true`, `Nick`, `User`, `Host` | `IrcUserPrefixTests.IP_TP_09_TryParse_FullNickUserHost_ExtractsAllComponents`      |
| `IP-P-01`  | `Parse`: `1c1(T)`                    | `"Alice!ident@host"`                                                   | Trả `IrcUserPrefix`                 | `IrcUserPrefixTests.IP_P_01_Parse_ValidPrefix_ReturnsPrefix`                       |
| `IP-P-02`  | `Parse`: `1c1(F)`                    | `"Alice!"`                                                             | Ném `FormatException`               | `IrcUserPrefixTests.IP_P_02_Parse_InvalidPrefix_ThrowsFormatException`             |

---

## 4. Bổ sung nhánh còn thiếu từ kết quả coverage

| Mục tiêu                                                   | Nhánh bổ sung                                                                                                                                                                                                                                           | Test phủ                                                                                                                                           |
| ------------------------------------------------------------ | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------- |
| `IrcMessage.ToString` và `override ToString`            | `Prefix` null/non-null, `Tags` có/không, `ForceTrailing`, cuối chứa khoảng trắng/`:`/rỗng, gọi qua `(object)message`                                                                                                                    | `IrcMessageTests.ToString_FormatsTagsPrefixAndParameters`                                                                                         |
| `IrcMessage.EnsureSingleLine` và guard tham số giữa     | Guard ký tự `\r`/`\n`/`\0` trong `Command`/`Prefix`/`Parameters`, guard tham số giữa rỗng/khoảng trắng/`:`                                                                                                                           | `IrcMessageTests.ToString_ControlCharacters_ThrowArgumentException`, `IrcMessageTests.ToString_InvalidNonLastParameter_ThrowsArgumentException` |
| `IrcMessage.Tag` và `WithTag`                           | Đọc tag có value/rỗng/thiếu, bất biến `WithTag`                                                                                                                                                                                                  | `IrcMessageTests.Tag_And_WithTag_ReadAndAppendWithoutMutatingOriginal`                                                                            |
| `IrcMessage.Equals` và `GetHashCode`                    | Bằng nhau, `null`, và khác theo `Command`/`Prefix`/`Tags`/`Parameters`                                                                                                                                                                       | `IrcMessageTests.Equals_And_GetHashCode_CompareCommandPrefixTagsAndParameters`                                                                    |
| `IrcMessage` factory methods                               | Toàn bộ factory `Numeric`, `Privmsg`, `Notice`, `Join`, `Part`, `Topic`, `Quit`, `Ping`, `Pong`, `Kick`, `NickChange`, `Away`, `Error`, `Cap`, `Authenticate`, `Fail`, `ServerNotice`, `ServerPing`, `ServerPong` | `IrcMessageTests.Factories_CreateExpectedCommandsPrefixesAndParameters`                                                                           |
| `IrcTag.ToString` và `Escape`                           | Value null/rỗng chỉ trả `Key`; escape đủ `;`, khoảng trắng, `\`, `\r`, `\n`, ký tự thường; round-trip `Parse`/`ToString`                                                                                                         | `IrcTagTests.ToString_FormatsAndEscapesAllCharacters`, `IrcTagTests.ToString_ThenParse_RoundTripsSpecialCharacters`                             |
| `IrcUserPrefix` ctor, `Format` và `override ToString` | Guard `user != null && host == null` ném `ArgumentException`; `ToString()`, `ToString(null, null)` và `(object)prefix` cho 3 dạng prefix                                                                                                     | `IrcUserPrefixTests.Constructor_UserWithoutHost_ThrowsArgumentException`, `IrcUserPrefixTests.ToString_FormatsAllPrefixShapes`                  |

Ghi chú: các số dưới đây do tác giả đo bằng Cobertura và chưa được reviewer chạy lại; project test chưa bật extension coverage nên lệnh `--coverage` mặc định không chạy được.

Kết quả độ phủ Cobertura sau khi bổ sung nhánh còn thiếu đạt **100.0% line** và **100.0% branch** trên cả 4 lớp mục tiêu: `ProxyProtocol.cs` (`18/18`, `28/28`), `IrcMessage.cs` (`107/107`, `78/78`), `IrcTag.cs` (`25/25`, `36/36`), `IrcUserPrefix.cs` (`33/33`, `28/28`).
