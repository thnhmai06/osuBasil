# osuBasil Web Console

Giao diện web (GUI) nối vào một server Basil đang chạy, phục vụ kiểm thử đầu-cuối cho các luồng REST và SSE của osuBasil bằng Playwright.

## Thành phần

- `server.mjs`: HTTP server dùng `node:http` phục vụ file tĩnh tại `public/` và chuyển tiếp các request `/v1/*` và `/health` (kể cả luồng SSE) sang server Basil đang chạy theo `BASIL_API_URL`, và trả `/config.json` để giao diện hiển thị địa chỉ này.
- `public/`: giao diện HTML, CSS và JavaScript thuần gồm 4 màn hình chính: đăng nhập và phân quyền tài khoản, quản lý phòng giải đấu và referee, theo dõi luồng sự kiện trực tiếp SSE, quản trị kênh chat, khóa hệ thống và tra cứu beatmap.
- `tests/system-gui.spec.mjs`: bộ kịch bản kiểm thử Playwright chạy trên trình duyệt thật và xuất ảnh chụp màn hình vào `.report/figures/`.

## Khởi chạy giao diện

Console không có API giả lập. Cần chạy sẵn server Basil, và `BASIL_API_URL` (mặc định `http://127.0.0.1:5000`) phải trỏ tới server đó.

```bash
cd web-client
BASIL_API_URL=http://127.0.0.1:5000 npm start
```

Mở trình duyệt tại `http://127.0.0.1:4173`.

## Chạy kiểm thử Playwright

Playwright khởi động console và chạy trực tiếp trên server Basil tại `BASIL_API_URL`, nên server này phải chạy trước và có sẵn các tài khoản mà kịch bản dùng.

```bash
cd web-client
npm install
BASIL_API_URL=http://127.0.0.1:5000 npx playwright test
```
