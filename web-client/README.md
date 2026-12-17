# osuBasil Web Console

Giao diện web phục vụ kiểm thử đầu-cuối cho các luồng REST và SSE của osuBasil bằng Playwright.

## Thành phần

- `server.mjs`: HTTP server dùng `node:http` phục vụ file tĩnh tại `public/` và cung cấp API giả lập theo đúng cấu trúc envelope của `Basil.Host.Rest`. Khi đặt biến môi trường `BASIL_API_URL`, server tự động chuyển tiếp các request `/v1/*` và `/health` sang backend Basil đang chạy.
- `public/`: giao diện HTML, CSS và JavaScript thuần gồm 4 màn hình chính: đăng nhập và phân quyền tài khoản, quản lý phòng giải đấu và referee, theo dõi luồng sự kiện trực tiếp SSE, quản trị kênh chat, khóa hệ thống và tra cứu beatmap.
- `tests/system-gui.spec.mjs`: bộ kịch bản kiểm thử Playwright chạy trên trình duyệt thật và xuất ảnh chụp màn hình vào `.report/figures/`.

## Khởi chạy giao diện

```bash
cd web-client
npm start
```

Mở trình duyệt tại `http://127.0.0.1:4173`. Để nối vào backend Basil thật, đặt biến môi trường trước khi chạy:

```bash
BASIL_API_URL=http://127.0.0.1:5000 npm start
```

## Chạy kiểm thử Playwright

```bash
cd web-client
npm install
npx playwright test
```
