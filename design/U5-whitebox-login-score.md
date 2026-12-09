# U5 - Thiết kế kiểm thử hộp trắng LoginRequest, ScoreSubmission và ScoreSubmissionCipher

Tài liệu thiết kế kiểm thử hộp trắng cho issue **#30 - U5: White-box Login và Score**, tuân theo quy ước tại [`README.md`](README.md) và [`docs/how-to/development/write-tests.md`](../../docs/how-to/development/write-tests.md).

## Phạm vi

1. **`LoginRequest` parse** trong [`LoginRequest.cs`](../../src/Basil.Protocol.Game.Stable/Models/Authentication/LoginRequest.cs):
   - `LoginRequest.Parse(ReadOnlySpan<byte> body)` tại dòng 17-27
   - `LoginRequest.Parse(string body)` tại dòng 29-42
2. **`ScoreSubmission`** trong [`ScoreSubmission.cs`](../../src/Basil.Protocol.Game.Stable/Models/Scores/ScoreSubmission.cs):
   - `ScoreSubmission.Parse(string text)` tại dòng 28-53
   - Hàm cục bộ `Number(int index)` tại dòng 55-60
3. **`ScoreSubmissionCipher`** trong [`ScoreSubmissionCipher.cs`](../../src/Basil.Protocol.Game.Stable/Wire/Security/ScoreSubmissionCipher.cs):
   - `ScoreSubmissionCipher.Decrypt(string encryptedBase64, string ivBase64, string osuVersion)` tại dòng 15-41
4. **Chuyển test parse từ `bancho.py`**:
   - Port `test_from_submission_parses_stable_score_payload` từ `tests/unit/objects/score_test.py` sang `ScoreSubmissionTests.BP_68_Parse_ReadsBanchoPyStableScorePayload`.
   - Ghi nhận lý do không port `tests/unit/api/domains/osu_test.py` vào dự án protocol vì phần parse form multipart và JSON body nằm ở tầng Host tại [`OsuWebRoutes.cs`](../../src/Basil.Host.Stable/Web/OsuWebRoutes.cs).

---

## 1. `LoginRequest` parse - CFG, `V(G)` và CFT

Nguồn: [`src/Basil.Protocol.Game.Stable/Models/Authentication/LoginRequest.cs`](../../src/Basil.Protocol.Game.Stable/Models/Authentication/LoginRequest.cs).

### 1.1 `LoginRequest.Parse(ReadOnlySpan<byte> body)`

Đánh số câu lệnh theo dòng 17-27:

1. `new UTF8Encoding(false, true).GetString(body)` - nút điều kiện `1c1`: `UTF-8 valid` kiểm soát nhánh bình thường hay bắt `DecoderFallbackException`
2. `return Parse(text);`
3. `throw new FormatException("The login body is not valid UTF-8.", e);`

Chỉ số đồ thị:

- `N = 5` gồm `Start`, `1c1`, `2`, `3`, `End`; `E = 5`; `P = 1` gồm `1c1`
- `V(G) = E - N + 2 = 5 - 5 + 2 = 2`, bằng `P + 1`

```mermaid
flowchart TD
    classDef startNode fill:#000000,stroke:#ff0000,stroke-width:2px,color:#000000
    classDef endNode fill:#000000,stroke:#ff0000,stroke-width:2px,color:#000000
    classDef whiteNode fill:#ffffff,stroke:#000000,stroke-width:1.5px,color:#000000,font-family:Times New Roman

    Start((" ")):::startNode --> C1c1(("1c1: UTF-8 valid")):::whiteNode
    C1c1 -- "T" --> N2(("2: return Parse(text)")):::whiteNode
    C1c1 -- "F" --> N3(("3: catch DecoderFallbackException -> throw FormatException")):::whiteNode
    N2 --> End(((" "))):::endNode
    N3 --> End

    linkStyle 0 stroke:#ff0000,stroke-width:2px
```

#### Bảng đường đi độc lập `LoginRequest.Parse(ReadOnlySpan<byte>)`

| ID | Đường đi trên CFG | Đầu vào mẫu | Kết quả kỳ vọng | Test phủ |
| --- | --- | --- | --- | --- |
| `LR-PB-01` | `Start -> 1c1(T) -> 2 -> End` | Chuỗi byte UTF-8 đủ 3 dòng đúng chuẩn đăng nhập | Trả về `LoginRequest` đầy đủ 7 trường | `LoginRequestTests.LR_PB_01_ParseSpan_ValidUtf8Bytes_ReturnsLoginRequest` |
| `LR-PB-02` | `Start -> 1c1(F) -> 3 -> End` | Byte chứa cặp UTF-8 sai `0xFF, 0xFE` dù khung vẫn đủ 3 dòng | Ném `FormatException` kèm `InnerException` là `DecoderFallbackException` | `LoginRequestTests.LR_PB_02_ParseSpan_InvalidUtf8Bytes_ThrowsFormatException` |

---

### 1.2 `LoginRequest.Parse(string body)`

Đánh số câu lệnh theo dòng 29-42:

1. `var lines = body.TrimEnd('\n').Split('\n', 3);`
2. `if (lines.Length != 3)` - nút `2c1`: `lines.Length != 3`
3. `throw new FormatException("The login body needs three lines.");`
4. `var fields = lines[2].Split('|', 5);`
5. `if (fields.Length != 5)` - nút `5c1`: `fields.Length != 5`
6. `throw new FormatException("The login body's third line needs five fields.");`
7. `if (!int.TryParse(fields[1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var utcOffset))` - nút `7c1`: `!int.TryParse(fields[1], out utcOffset)`
8. `throw new FormatException("The login body's UTC offset is not an integer.");`
9. `return new LoginRequest(lines[0], lines[1], OsuVersionExtensions.Parse(fields[0]), utcOffset, fields[2] == "1", ClientFingerprintExtensions.Parse(fields[3]), fields[4] == "1");`

Chỉ số đồ thị:

- `N = 11` gồm `Start`, `1`, `2c1`, `3`, `4`, `5c1`, `6`, `7c1`, `8`, `9`, `End`; `E = 13`; `P = 3` gồm `2c1`, `5c1`, `7c1`
- `V(G) = E - N + 2 = 13 - 11 + 2 = 4`, bằng `P + 1`

```mermaid
flowchart TD
    classDef startNode fill:#000000,stroke:#ff0000,stroke-width:2px,color:#000000
    classDef endNode fill:#000000,stroke:#ff0000,stroke-width:2px,color:#000000
    classDef whiteNode fill:#ffffff,stroke:#000000,stroke-width:1.5px,color:#000000,font-family:Times New Roman

    Start((" ")):::startNode --> N1(("1: lines = TrimEnd('\n').Split('\n', 3)")):::whiteNode
    N1 --> C2c1(("2c1: lines.Length != 3")):::whiteNode
    C2c1 -- "T" --> N3(("3: throw FormatException 3 lines")):::whiteNode
    C2c1 -- "F" --> N4(("4: fields = lines[2].Split('|', 5)")):::whiteNode
    N4 --> C5c1(("5c1: fields.Length != 5")):::whiteNode
    C5c1 -- "T" --> N6(("6: throw FormatException 5 fields")):::whiteNode
    C5c1 -- "F" --> C7c1(("7c1: !int.TryParse(fields[1], out utcOffset)")):::whiteNode
    C7c1 -- "T" --> N8(("8: throw FormatException utcOffset")):::whiteNode
    C7c1 -- "F" --> N9(("9: return new LoginRequest(...)")):::whiteNode
    N3 --> End(((" "))):::endNode
    N6 --> End
    N8 --> End
    N9 --> End

    linkStyle 0 stroke:#ff0000,stroke-width:2px
```

#### Bảng đường đi độc lập `LoginRequest.Parse(string)`

| ID | Đường đi trên CFG | Đầu vào mẫu | Kết quả kỳ vọng | Test phủ |
| --- | --- | --- | --- | --- |
| `LR-PS-01` | `Start -> 1 -> 2c1(F) -> 4 -> 5c1(F) -> 7c1(F) -> 9 -> End` | 3 dòng đủ 5 trường, UTC offset `+7`, cờ `1`, kết thúc `\n\n` | Trả về `LoginRequest` với `UtcOffset = 7`, cả hai cờ `true` | `LoginRequestTests.LR_PS_01_ParseString_ValidBodyWithTrailingNewline_ReturnsLoginRequest` |
| `LR-PS-02` | `Start -> 1 -> 2c1(T) -> 3 -> End` | Chuỗi 1 hoặc 2 dòng trước khi `Split('\n', 3)` | Ném `FormatException` | `LoginRequestTests.LR_PS_02_ParseString_LineCountNotEqualThree_ThrowsFormatException` |
| `LR-PS-03` | `Start -> 1 -> 2c1(F) -> 4 -> 5c1(T) -> 6 -> End` | Đủ 3 dòng nhưng dòng thứ 3 chỉ có 1 hoặc 4 trường ngăn cách bởi `\|` | Ném `FormatException` | `LoginRequestTests.LR_PS_03_ParseString_FieldCountNotEqualFive_ThrowsFormatException` |
| `LR-PS-04` | `Start -> 1 -> 2c1(F) -> 4 -> 5c1(F) -> 7c1(T) -> 8 -> End` | Trường `fields[1]` là `"abc"`, `" 5"` hoặc `""` | Ném `FormatException` | `LoginRequestTests.LR_PS_04_ParseString_InvalidUtcOffset_ThrowsFormatException` |

---

## 2. `ScoreSubmission` - CFG, `V(G)`, DFG và Def-Use

Nguồn: [`src/Basil.Protocol.Game.Stable/Models/Scores/ScoreSubmission.cs`](../../src/Basil.Protocol.Game.Stable/Models/Scores/ScoreSubmission.cs).

### 2.1 `ScoreSubmission.Parse(string text)` và hàm cục bộ `Number(int index)` - CFG và CFT

Đánh số câu lệnh `ScoreSubmission.Parse` theo dòng 28-53:

1. `var fields = text.Split(':');`
2. `if (fields.Length < FieldCount)` - nút `2c1`: `fields.Length < 18`
3. `throw new FormatException("Score submission has too few fields.");`
4. `return new ScoreSubmission(fields[0..2], Number(3..10), fields[11] == "True", fields[12], Number(13), fields[14] == "True", Number(15), DateTimeOffset.ParseExact(fields[16], ...), (ClientFlags)(fields[17].Count(c => c == ' ') & ~4));`

Đánh số câu lệnh hàm cục bộ `Number(int index)` theo dòng 55-60:

1. `int.TryParse(fields[index], NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)` - nút `1c1`: `int.TryParse(fields[index], out value)`
2. `return value;`
3. `throw new FormatException($"Score submission field {index} is not a number.");`

Chỉ số đồ thị:

- **`ScoreSubmission.Parse`:** `N = 6` gồm `Start`, `1`, `2c1`, `3`, `4`, `End`; `E = 6`; `P = 1` gồm `2c1` -> `V(G) = 6 - 6 + 2 = 2`, bằng `P + 1`
- **`Number(int index)`:** `N = 5` gồm `Start`, `1c1`, `2`, `3`, `End`; `E = 5`; `P = 1` gồm `1c1` -> `V(G) = 5 - 5 + 2 = 2`, bằng `P + 1`

```mermaid
flowchart TD
    classDef startNode fill:#000000,stroke:#ff0000,stroke-width:2px,color:#000000
    classDef endNode fill:#000000,stroke:#ff0000,stroke-width:2px,color:#000000
    classDef whiteNode fill:#ffffff,stroke:#000000,stroke-width:1.5px,color:#000000,font-family:Times New Roman

    Start((" ")):::startNode --> N1(("1: fields = text.Split(':')")):::whiteNode
    N1 --> C2c1(("2c1: fields.Length < 18")):::whiteNode
    C2c1 -- "T" --> N3(("3: throw FormatException")):::whiteNode
    C2c1 -- "F" --> N4(("4: return new ScoreSubmission(...)")):::whiteNode
    N3 --> End(((" "))):::endNode
    N4 --> End

    linkStyle 0 stroke:#ff0000,stroke-width:2px
```

```mermaid
flowchart TD
    classDef startNode fill:#000000,stroke:#ff0000,stroke-width:2px,color:#000000
    classDef endNode fill:#000000,stroke:#ff0000,stroke-width:2px,color:#000000
    classDef whiteNode fill:#ffffff,stroke:#000000,stroke-width:1.5px,color:#000000,font-family:Times New Roman

    Start((" ")):::startNode --> C1c1(("1c1: int.TryParse(fields[index], out value)")):::whiteNode
    C1c1 -- "T" --> N2(("2: return value")):::whiteNode
    C1c1 -- "F" --> N3(("3: throw FormatException")):::whiteNode
    N2 --> End(((" "))):::endNode
    N3 --> End

    linkStyle 0 stroke:#ff0000,stroke-width:2px
```

#### Bảng đường đi độc lập `ScoreSubmission.Parse` và `Number`

| ID | Hàm | Đường đi trên CFG | Đầu vào mẫu | Kết quả kỳ vọng | Test phủ |
| --- | --- | --- | --- | --- | --- |
| `SS-P-01` | `Parse` | `Start -> 1 -> 2c1(F) -> 4 -> End` | Đúng 18 trường phân tách bởi `:` với số nguyên không âm, `True`, timestamp hợp lệ | Trả về `ScoreSubmission` khớp toàn bộ 18 thuộc tính | `ScoreSubmissionTests.SS_P_01_Parse_ExactEighteenFields_ReturnsScoreSubmission` |
| `SS-P-02` | `Parse` | `Start -> 1 -> 2c1(T) -> 3 -> End` | 17 trường hoặc chuỗi rỗng `""` | Ném `FormatException` | `ScoreSubmissionTests.SS_P_02_Parse_FewerThanEighteenFields_ThrowsFormatException` |
| `SS-N-01` | `Number` | `Start -> 1c1(T) -> 2 -> End` | Các trường số mang `0` và số nguyên âm `-1` ở 10 vị trí `3..10, 13, 15` | Trả về đúng giá trị nguyên có dấu | `ScoreSubmissionTests.SS_N_01_Parse_ZeroAndNegativeNumericFields_ReturnsParsedIntegers` |
| `SS-N-02` | `Number` | `Start -> 1c1(F) -> 3 -> End` | Từng vị trí trong 10 trường `3..10, 13, 15` chứa `"not-a-number"` | Ném `FormatException` | `ScoreSubmissionTests.SS_N_02_Parse_NonIntegerNumericField_ThrowsFormatException` |

---

### 2.2 Đồ thị luồng dữ liệu cho `ScoreSubmission`

**def ScoreSubmission.Parse(text)**

Ánh xạ số nút:

- `1`: `fields = text.Split(':')`
- `2`: Kiểm tra `fields.Length < 18`
- `3`: `throw FormatException` khi thiếu trường
- `4`: `return new ScoreSubmission(fields[0..2], Number(3..10), fields[11] == 'True', fields[12], Number(13), fields[14] == 'True', Number(15), ParseExact(fields[16]), (ClientFlags)(fields[17].Count(c => c == ' ') & ~4))`

```mermaid
flowchart TD
    classDef endNode fill:#000000,stroke:#ff0000,stroke-width:2px,color:#000000
    classDef whiteNode fill:#ffffff,stroke:#000000,stroke-width:1.5px,color:#000000,font-family:Times New Roman

    N1(("1")):::whiteNode --> N2(("2")):::whiteNode
    N2 -- "~(fields.Length < 18)" --> N4(("4")):::whiteNode
    N4 --> End2(((" "))):::endNode
    N2 -- "fields.Length < 18" --> N3(("3")):::whiteNode
    N3 --> End1(((" "))):::endNode
```

**def Number(index)**

Ánh xạ số nút:

- `1`: Kiểm tra `int.TryParse(fields[index], Integer, InvariantCulture, out var value)`
- `2`: `return value`
- `3`: `throw FormatException` khi trường tại `index` không phải số nguyên

```mermaid
flowchart TD
    classDef endNode fill:#000000,stroke:#ff0000,stroke-width:2px,color:#000000
    classDef whiteNode fill:#ffffff,stroke:#000000,stroke-width:1.5px,color:#000000,font-family:Times New Roman

    N1(("1")):::whiteNode -- "~(int.TryParse(fields[index], out value))" --> N3(("3")):::whiteNode
    N3 --> End2(((" "))):::endNode
    N1 -- "int.TryParse(fields[index], out value)" --> N2(("2")):::whiteNode
    N2 --> End1(((" "))):::endNode
```

---

### 2.3 Bảng Def-Use từng biến trên `ScoreSubmission`

Bảng dưới dùng thống nhất mã nút CFG mục `2.1`, mỗi dòng biểu diễn đúng một cặp định nghĩa - sử dụng và trỏ tới đúng một case kiểm thử phủ cặp đó.

| ID | Hàm | Biến | Định nghĩa tại | Sử dụng tại | Loại use | Test phủ |
| --- | --- | --- | --- | --- | --- | --- |
| `SS-DU-01` | `Parse` | `text` | `Start` / L28 | `1` / L30 | c-use | `SS-P-01` - `ScoreSubmissionTests.SS_P_01_Parse_ExactEighteenFields_ReturnsScoreSubmission` |
| `SS-DU-02` | `Parse` | `fields` | `1` / L30 | `2c1(T)` / L31 | p-use | `SS-P-02` - `ScoreSubmissionTests.SS_P_02_Parse_FewerThanEighteenFields_ThrowsFormatException` |
| `SS-DU-03` | `Parse` | `fields` | `1` / L30 | `2c1(F)` / L31 | p-use | `SS-P-01` - `ScoreSubmissionTests.SS_P_01_Parse_ExactEighteenFields_ReturnsScoreSubmission` |
| `SS-DU-04` | `Parse` | `fields` | `1` / L30 | `4` / L35-37, L47 | c-use | `SS-P-01` - `ScoreSubmissionTests.SS_P_01_Parse_ExactEighteenFields_ReturnsScoreSubmission` |
| `SS-DU-05` | `Parse` | `fields` | `1` / L30 | `4` / L46 `fields[11] == "True"` | c-use | `SS-P-01` - `ScoreSubmissionTests.SS_P_01_Parse_ExactEighteenFields_ReturnsScoreSubmission` |
| `SS-DU-06` | `Parse` | `fields` | `1` / L30 | `4` / L49 `fields[14] == "True"` với đầu vào `"False"`, `"true"` | c-use | `SS-DU-06` - `ScoreSubmissionTests.SS_DU_06_Parse_FalseAndNonTrueBooleanStrings_SetFlagsToFalse` |
| `SS-DU-07` | `Parse` | `fields` | `1` / L30 | `4` / L51 `fields[16]` hợp lệ | c-use | `SS-P-01` - `ScoreSubmissionTests.SS_P_01_Parse_ExactEighteenFields_ReturnsScoreSubmission` |
| `SS-DU-08` | `Parse` | `fields` | `1` / L30 | `4` / L51 `fields[16]` sai định dạng | c-use | `SS-DU-08` - `ScoreSubmissionTests.SS_DU_08_Parse_InvalidTimestamp_ThrowsFormatException` |
| `SS-DU-09` | `Parse` | `fields` | `1` / L30 | `4` / L53 `fields[17]` với phép lọc `& ~4` | c-use | `SS-DU-09` - `ScoreSubmissionTests.SS_DU_09_Parse_ClientFlagsSpaces_CountsSpacesAndMasksBitFour` |
| `SS-DU-10` | `Parse` | `c` | `4` / L53 | `4(T)` / L53 `c == ' '` đạt `true` | p-use | `SS-DU-09` - `ScoreSubmissionTests.SS_DU_09_Parse_ClientFlagsSpaces_CountsSpacesAndMasksBitFour` |
| `SS-DU-11` | `Parse` | `c` | `4` / L53 | `4(F)` / L53 `c == ' '` đạt `false` | p-use | `SS-DU-09` - `ScoreSubmissionTests.SS_DU_09_Parse_ClientFlagsSpaces_CountsSpacesAndMasksBitFour` |
| `SS-DU-12` | `Number` | `fields` | `Parse:1` / L30 | `Number:1c1` / L57 `fields[index]` | c-use | `SS-N-01` - `ScoreSubmissionTests.SS_N_01_Parse_ZeroAndNegativeNumericFields_ReturnsParsedIntegers` |
| `SS-DU-13` | `Number` | `index` | `Number:Start` / L55 | `Number:1c1` / L57 | c-use | `SS-N-01` - `ScoreSubmissionTests.SS_N_01_Parse_ZeroAndNegativeNumericFields_ReturnsParsedIntegers` |
| `SS-DU-14` | `Number` | `index` | `Number:Start` / L55 | `Number:3` / L59 | c-use | `SS-N-02` - `ScoreSubmissionTests.SS_N_02_Parse_NonIntegerNumericField_ThrowsFormatException` |
| `SS-DU-15` | `Number` | `TryParse` | `Number:1c1` / L57 | `Number:1c1(T)` / L57 | p-use | `SS-N-01` - `ScoreSubmissionTests.SS_N_01_Parse_ZeroAndNegativeNumericFields_ReturnsParsedIntegers` |
| `SS-DU-16` | `Number` | `TryParse` | `Number:1c1` / L57 | `Number:1c1(F)` / L57 | p-use | `SS-N-02` - `ScoreSubmissionTests.SS_N_02_Parse_NonIntegerNumericField_ThrowsFormatException` |
| `SS-DU-17` | `Number` | `value` | `Number:1c1(T)` / L57 | `Number:2` / L58 | c-use | `SS-N-01` - `ScoreSubmissionTests.SS_N_01_Parse_ZeroAndNegativeNumericFields_ReturnsParsedIntegers` |

---

## 3. `ScoreSubmissionCipher` - CFG, `V(G)` và CFT

Nguồn: [`src/Basil.Protocol.Game.Stable/Wire/Security/ScoreSubmissionCipher.cs`](../../src/Basil.Protocol.Game.Stable/Wire/Security/ScoreSubmissionCipher.cs).

### 3.1 `ScoreSubmissionCipher.Decrypt(string encryptedBase64, string ivBase64, string osuVersion)`

Đánh số câu lệnh theo dòng 15-41:

1. `var key = Encoding.UTF8.GetBytes($"osu!-scoreburgr---------{osuVersion}");`
2. `if (key.Length is not (16 or 24 or 32))` - tách thành chuỗi điều kiện kiểm tra độ dài khóa hợp lệ `2c1`: `key.Length == 16`, `2c2`: `key.Length == 24`, `2c3`: `key.Length == 32`
3. `throw new ArgumentException(..., nameof(osuVersion));`
4. `var iv = Convert.FromBase64String(ivBase64);`
5. `if (iv.Length != InitializationVectorBytes)` - nút `5c1`: `iv.Length != 32`
6. `throw new ArgumentException(..., nameof(ivBase64));`
7. Giải mã `encryptedBase64` bằng `RijndaelEngine(256)` kết hợp `CbcBlockCipher` và `Pkcs7Padding` rồi trả về chuỗi UTF-8

Chỉ số đồ thị:

- `N = 11` gồm `Start`, `1`, `2c1`, `2c2`, `2c3`, `3`, `4`, `5c1`, `6`, `7`, `End`; `E = 14`; `P = 4` gồm `2c1`, `2c2`, `2c3`, `5c1`
- `V(G) = E - N + 2 = 14 - 11 + 2 = 5`, bằng `P + 1`
- Nhánh `2c1(T)` tức `key.Length == 16` bất khả thi vì tiền tố `"osu!-scoreburgr---------"` luôn dài sẵn `24` byte nên `key.Length >= 24` với mọi chuỗi `osuVersion`. Do đó tập phủ mọi đường đi khả thi gồm **4 đường đi độc lập** `SC-01`..`SC-04`.

```mermaid
flowchart TD
    classDef startNode fill:#000000,stroke:#ff0000,stroke-width:2px,color:#000000
    classDef endNode fill:#000000,stroke:#ff0000,stroke-width:2px,color:#000000
    classDef whiteNode fill:#ffffff,stroke:#000000,stroke-width:1.5px,color:#000000,font-family:Times New Roman

    Start((" ")):::startNode --> N1(("1: key = UTF8(prefix + osuVersion)")):::whiteNode
    N1 --> C2c1(("2c1: key.Length == 16")):::whiteNode
    C2c1 -- "T" --> N4(("4: iv = FromBase64(ivBase64)")):::whiteNode
    C2c1 -- "F" --> C2c2(("2c2: key.Length == 24")):::whiteNode
    C2c2 -- "T" --> N4
    C2c2 -- "F" --> C2c3(("2c3: key.Length == 32")):::whiteNode
    C2c3 -- "T" --> N4
    C2c3 -- "F" --> N3(("3: throw ArgumentException osuVersion")):::whiteNode
    N3 --> End(((" "))):::endNode
    N4 --> C5c1(("5c1: iv.Length != 32")):::whiteNode
    C5c1 -- "T" --> N6(("6: throw ArgumentException ivBase64")):::whiteNode
    C5c1 -- "F" --> N7(("7: Rijndael-256-CBC Decrypt -> return UTF8")):::whiteNode
    N6 --> End
    N7 --> End

    linkStyle 0 stroke:#ff0000,stroke-width:2px
```

#### Bảng đường đi độc lập `ScoreSubmissionCipher.Decrypt`

| ID | Đường đi trên CFG | Đầu vào mẫu | Kết quả kỳ vọng | Test phủ |
| --- | --- | --- | --- | --- |
| `SC-01` | `Start -> 1 -> 2c1(F) -> 2c2(F) -> 2c3(T) -> 4 -> 5c1(F) -> 7 -> End` | `osuVersion = "20240102"` cho khóa 32 byte, IV 32 byte | Giải mã về đúng plaintext UTF-8 ban đầu | `ScoreSubmissionCipherTests.SC_01_Decrypt_ThirtyTwoByteKeyAndValidIv_ReturnsPlaintext` |
| `SC-02` | `Start -> 1 -> 2c1(F) -> 2c2(T) -> 4 -> 5c1(F) -> 7 -> End` | `osuVersion = ""` cho khóa 24 byte, IV 32 byte | Giải mã về đúng plaintext UTF-8 ban đầu | `ScoreSubmissionCipherTests.SC_02_Decrypt_TwentyFourByteKeyAndValidIv_ReturnsPlaintext` |
| `SC-03` | `Start -> 1 -> 2c1(F) -> 2c2(F) -> 2c3(F) -> 3 -> End` | `osuVersion` độ dài 1, 7, 9 byte cho khóa 25, 31, 33 byte | Ném `ArgumentException` với `ParamName = "osuVersion"` | `ScoreSubmissionCipherTests.SC_03_Decrypt_UnsupportedKeyLength_ThrowsArgumentException` |
| `SC-04` | `Start -> 1 -> 2c1(F) -> 2c2(F) -> 2c3(T) -> 4 -> 5c1(T) -> 6 -> End` | IV sau giải mã Base64 dài 0, 31 hoặc 33 byte | Ném `ArgumentException` với `ParamName = "ivBase64"` | `ScoreSubmissionCipherTests.SC_04_Decrypt_InvalidIvLength_ThrowsArgumentException` |

---

## 4. Chuyển phần parse từ `bancho.py` và bổ sung nhánh còn thiếu

### 4.1 Ánh xạ test parse từ `bancho.py`

| Nguồn `bancho.py` | Lớp hoặc route Basil | Trạng thái và ghi chú | Test phủ |
| --- | --- | --- | --- |
| `tests/unit/objects/score_test.py::test_from_submission_parses_stable_score_payload` | `ScoreSubmission.Parse` | Port đầy đủ 18 trường bằng cách thêm tiền tố `BeatmapHash:Username:` vào chuỗi payload 16 phần tử của bancho.py; `Mode` lưu giá trị nguyên thô `0` | `ScoreSubmissionTests.BP_68_Parse_ReadsBanchoPyStableScorePayload` |
| `tests/unit/api/domains/osu_test.py` | `OsuWebRoutes.SubmitAsync` và `OsuWebRoutes.GetBeatmapInfoAsync` | Không port trong dự án protocol vì Basil tách việc parse multipart form qua `UploadForm` và JSON body `BeatmapInfoBody` lên tầng Host | Ngoài phạm vi `Basil.Protocol.Game.Stable` |

### 4.2 Bổ sung nhánh, biên và ngoại lệ từ kiểm tra phủ

| Mục tiêu | Nhánh hoặc biên bổ sung | Test phủ |
| --- | --- | --- |
| `LoginRequest.Parse(ReadOnlySpan<byte>)` | UTF-8 hợp lệ nhưng nội dung thiếu 3 dòng truyền thẳng `FormatException` từ `Parse(string)` không qua nhánh `DecoderFallbackException` | `LoginRequestTests.LR_PB_03_ParseSpan_ValidUtf8ButMalformedBody_ThrowsFormatExceptionWithoutDecoderFallback` |
| `LoginRequest.Parse(string)` | Cờ `"0"` cho `DisplayCity = false`, `BlockNonFriendDms = false` và `UtcOffset = 0` | `LoginRequestTests.LR_BR_01_ParseString_ZeroBooleanFlagsAndZeroUtcOffset_ReturnsFalseFlags` |
| `LoginRequest.Parse(string)` | Biên trên 6 phần tử của `Split('\|', 5)` giữ phần dư ở `fields[4]` | `LoginRequestTests.LR_BR_02_ParseString_ExtraPipeBeyondFiveFields_KeepsFifthFieldWithTrailingSegment` |
| `LoginRequest.Parse(string)` | `OsuVersionExtensions.Parse(fields[0])` ném `FormatException` | `LoginRequestTests.LR_BR_03_ParseString_InvalidOsuVersionField_ThrowsFormatException` |
| `LoginRequest.Parse(string)` | `ClientFingerprintExtensions.Parse(fields[3])` ném `FormatException` | `LoginRequestTests.LR_BR_04_ParseString_InvalidFingerprintField_ThrowsFormatException` |
| `LoginRequest.Parse(string)` | `ClientFingerprintExtensions.Parse(fields[3])` ném `FormatException` khi fingerprint thiếu dấu `:` cuối (bancho.py không đòi dấu này) | `LoginRequestTests.LR_BR_05_ParseString_FingerprintWithoutTrailingColon_ThrowsFormatException` |
| `ScoreSubmission.Parse` | Biên `fields.Length > 18` đi qua `2c1(F)` và vẫn đọc đúng 18 trường đầu | `ScoreSubmissionTests.SS_BR_01_Parse_MoreThanEighteenFields_ReadsFirstEighteenFields` |
| `ScoreSubmissionCipher.Decrypt` | Plaintext rỗng `""` giải mã PKCS7 trả về chuỗi rỗng | `ScoreSubmissionCipherTests.SC_BR_01_Decrypt_EmptyPlaintext_ReturnsEmptyString` |
| `ScoreSubmissionCipher.Decrypt` | Chuỗi `ivBase64` sai chuẩn Base64 ném `FormatException` | `ScoreSubmissionCipherTests.SC_BR_02_Decrypt_InvalidIvBase64_ThrowsFormatException` |
| `ScoreSubmissionCipher.Decrypt` | Chuỗi `encryptedBase64` sai chuẩn Base64 ném `FormatException` | `ScoreSubmissionCipherTests.SC_BR_03_Decrypt_InvalidCiphertextBase64_ThrowsFormatException` |
| `ScoreSubmissionCipher.Decrypt` | Ciphertext bị cắt cụt không đủ bội số 32 byte ném `DataLengthException` | `ScoreSubmissionCipherTests.SC_BR_04_Decrypt_TruncatedCiphertext_ThrowsDataLengthException` |
| `ScoreSubmissionCipher.Decrypt` | Sai `osuVersion` làm hỏng padding PKCS7 khi giải mã ném `InvalidCipherTextException` | `ScoreSubmissionCipherTests.SC_BR_05_Decrypt_WrongVersionPaddingMismatch_ThrowsInvalidCipherTextException` |

Kết quả độ phủ Cobertura khi chạy tập test `Story=U5` đạt **100.0% line** và **100.0% branch** trên cả 3 lớp mục tiêu: `LoginRequest.cs` 20/20 line và 6/6 branch, `ScoreSubmission.cs` 42/42 line và 2/2 branch, `ScoreSubmissionCipher.cs` 19/19 line và 8/8 branch.

