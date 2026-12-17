import { test, expect } from '@playwright/test';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const FIGURES_DIR = path.resolve(__dirname, '../../.report/figures');

async function signIn(page, username, password = 'basil1234') {
  await page.goto('/');
  await page.fill('#login-username', username);
  await page.fill('#login-password', password);
  await page.click('#login-submit');
}

test.beforeEach(async ({ request }) => {
  fs.mkdirSync(FIGURES_DIR, { recursive: true });
  const res = await request.post('/__test/reset');
  expect(res.ok()).toBeTruthy();
});

test('ACC-1 & ACC-2: đăng nhập, từ chối sai mật khẩu và đăng xuất', async ({ page }) => {
  await page.goto('/');
  await expect(page.locator('#health-indicator')).toHaveText('Server sẵn sàng');

  await page.fill('#login-username', 'admin_mod');
  await page.fill('#login-password', 'wrong-pass');
  await page.click('#login-submit');
  await expect(page.locator('#login-error')).toContainText('401 invalidCredentials');

  await page.fill('#login-password', 'basil1234');
  await page.click('#login-submit');
  await expect(page.locator('#app-shell')).toBeVisible();
  await expect(page.locator('#session-user')).toHaveText('admin_mod');

  await page.click('#logout-btn');
  await expect(page.locator('#view-login')).toBeVisible();
});

test('USR-10 [F-S4-01]: Owner không có Moderator bị từ chối khi cấp quyền staff trên giao diện web', async ({ page }) => {
  await signIn(page, 'owner_only');
  await expect(page.locator('#app-shell')).toBeVisible();

  await page.locator('#users-tbody tr', { hasText: 'player_an' }).click();
  await expect(page.locator('#selected-user-id')).toHaveText('#104');

  await page.locator('#priv-checkboxes input[value="moderator"]').check();
  await page.locator('#priv-checkboxes input[value="tournament"]').check();
  await page.click('#save-privs-btn');

  await expect(page.locator('#user-http-box')).toBeVisible();
  await expect(page.locator('#user-http-status')).toContainText('403 privilegeDenied');
  await expect(page.locator('#user-http-msg')).toContainText('ScopedUser.MayUpdate');

  await page.screenshot({ path: path.join(FIGURES_DIR, 'gui-users-f-s4-01.png') });
});

test('USR-10 & USR-11: Admin có Moderator cập nhật quyền thành công và giữ bắt buộc quyền player', async ({ page }) => {
  await signIn(page, 'admin_mod');
  await page.locator('#users-tbody tr', { hasText: 'player_an' }).click();

  await page.locator('#priv-checkboxes input[value="tournament"]').check();
  await page.click('#save-privs-btn');
  await expect(page.locator('#user-http-status')).toContainText('200 OK');

  await page.locator('#priv-checkboxes input[value="player"]').uncheck();
  await page.click('#save-privs-btn');
  await expect(page.locator('#user-http-status')).toContainText('422 playerRequired');
});

test('TR-1 & TR-4: Referee tạo phòng giải đấu và kiểm tra giới hạn tối đa 8 referee', async ({ page }) => {
  await signIn(page, 'ref_nam');
  await page.click('.nav-item[data-view="rooms"]');

  await page.fill('#room-name-input', 'VNMO Qualifier Lobby #1');
  await page.fill('#room-slots-input', '8');
  await page.click('#create-room-btn');

  await expect(page.locator('#room-http-status')).toContainText('201 OK');
  await expect(page.locator('#rooms-tbody')).toContainText('VNMO Qualifier Lobby #1');
  await expect(page.locator('#ref-limit-badge')).toHaveText('1 / 8');

  const extraRefs = ['ref_02', 'ref_03', 'ref_04', 'ref_05', 'ref_06', 'ref_07', 'ref_08'];
  for (const [idx, name] of extraRefs.entries()) {
    await page.fill('#add-ref-input', name);
    await page.click('#add-ref-btn');
    await expect(page.locator('#room-http-status')).toContainText('200 OK');
    await expect(page.locator('#ref-limit-badge')).toHaveText(`${idx + 2} / 8`);
  }

  await page.fill('#add-ref-input', 'ref_09');
  await page.click('#add-ref-btn');
  await expect(page.locator('#room-http-status')).toContainText('422 refereeLimitReached');

  await page.screenshot({ path: path.join(FIGURES_DIR, 'gui-rooms-referee.png') });
});

test('API-1 & API-4: Mở luồng SSE trực tiếp và nhận snapshot cùng sự kiện cập nhật', async ({ page }) => {
  await signIn(page, 'ref_nam');
  await page.click('.nav-item[data-view="sse"]');

  await page.click('#sse-connect-btn');
  await expect(page.locator('#sse-status-pill')).toContainText('Đang nhận sự kiện');
  await expect(page.locator('#sse-log')).toContainText('snapshot');
  await expect(page.locator('#sse-log')).toContainText('beatmap_changed');
  await expect(page.locator('#sse-log')).toContainText('score_submitted');

  await page.screenshot({ path: path.join(FIGURES_DIR, 'gui-sse-stream.png') });
  await page.click('#sse-disconnect-btn');
});

test('CHAT-1, MAP-1 & SYS-3: Tạo kênh chat, tra cứu beatmap và bật khóa tạo phòng', async ({ page }) => {
  await signIn(page, 'dev_ops');
  await page.click('.nav-item[data-view="system"]');

  await page.fill('#channel-name-input', '#tourney-staff');
  await page.fill('#channel-topic-input', 'Điều phối trọng tài vòng bảng');
  await page.click('#create-channel-btn');
  await expect(page.locator('#channels-tbody')).toContainText('#tourney-staff');

  await page.fill('#beatmap-search-input', 'FREEDOM');
  await page.click('#beatmap-search-btn');
  await expect(page.locator('#beatmaps-tbody')).toContainText('FREEDOM DiVE');

  const roomsLockBtn = page.locator('button[data-lock-key="rooms"]');
  await roomsLockBtn.click();
  await expect(roomsLockBtn).toHaveText('Đang bật');
});
