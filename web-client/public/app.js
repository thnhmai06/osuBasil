const ALL_PRIVILEGES = ['player', 'supporter', 'moderator', 'developer', 'tournament', 'owner'];

const VIEW_META = {
  users: {
    title: 'Tài khoản và quyền',
    subtitle: 'Quản lý phân quyền staff, trạng thái câm lặng và kiểm tra quy tắc bảo vệ qua REST API'
  },
  rooms: {
    title: 'Phòng giải đấu',
    subtitle: 'Khởi tạo phòng thi đấu, quản lý danh sách referee tối đa 8 người và đóng phòng'
  },
  sse: {
    title: 'Luồng SSE trực tiếp',
    subtitle: 'Kết nối EventSource tới trận đấu, phòng giải đấu hoặc người chơi đang spectate'
  },
  system: {
    title: 'Kênh chat và hệ thống',
    subtitle: 'Quản trị kênh chat, khóa vận hành hệ thống và tra cứu kho beatmap nội bộ'
  }
};

const appState = {
  token: null,
  actor: null,
  activeView: 'users',
  users: [],
  selectedUserId: 104,
  rooms: [],
  selectedRoomId: 401,
  channels: [],
  beatmapsets: [],
  locks: { rooms: false, login: false, scores: false },
  sseSource: null,
  sseEvents: []
};

const el = (id) => document.getElementById(id);

async function apiRequest(method, path, body) {
  const headers = { 'Content-Type': 'application/json' };
  if (appState.token) {
    headers.Authorization = `Bearer ${appState.token}`;
  }
  const response = await fetch(path, {
    method,
    headers,
    body: body !== undefined ? JSON.stringify(body) : undefined
  });
  const payload = await response.json();
  return { status: response.status, payload };
}

function showHttpBox(prefix, method, path, status, payload) {
  const box = el(`${prefix}-http-box`);
  box.classList.remove('hidden', 'http-ok', 'http-err');
  const isOk = payload && payload.ok;
  box.classList.add(isOk ? 'http-ok' : 'http-err');

  el(`${prefix}-http-route`).textContent = `${method} ${path}`;
  el(`${prefix}-http-status`).textContent = isOk
    ? `${status} OK`
    : `${status} ${payload?.error?.code || 'error'}`;
  el(`${prefix}-http-code`).textContent = isOk
    ? 'Yêu cầu hợp lệ, dữ liệu đã được cập nhật'
    : `Mã lỗi: ${payload?.error?.code || 'unknown'}`;
  el(`${prefix}-http-msg`).textContent = isOk
    ? `Phản hồi từ server thành công lúc ${new Date().toLocaleTimeString('vi-VN')}`
    : (payload?.error?.message || 'Yêu cầu bị từ chối');
}

function renderPrivilegeTags(container, privs) {
  container.innerHTML = '';
  for (const priv of privs) {
    const span = document.createElement('span');
    span.className = priv === 'owner' || priv === 'moderator' ? 'tag tag-accent' : 'tag';
    span.textContent = priv;
    container.appendChild(span);
  }
}

async function checkHealth() {
  const indicator = el('health-indicator');
  try {
    const cfg = await (await fetch('/config.json')).json();
    el('api-url').textContent = `Basil REST API · ${cfg.apiUrl}`;
  } catch { /* giữ nhãn mặc định */ }
  try {
    const { status, payload } = await apiRequest('GET', '/health');
    indicator.textContent = status === 200 && payload.ok ? 'Server sẵn sàng' : 'Không phản hồi';
  } catch {
    indicator.textContent = 'Mất kết nối server';
  }
}

function switchView(viewName) {
  appState.activeView = viewName;
  document.querySelectorAll('.nav-item').forEach((btn) => {
    btn.classList.toggle('active', btn.dataset.view === viewName);
  });
  document.querySelectorAll('.view-panel').forEach((panel) => {
    panel.classList.toggle('hidden', panel.id !== `panel-${viewName}`);
  });
  const meta = VIEW_META[viewName];
  el('page-title').textContent = meta.title;
  el('page-subtitle').textContent = meta.subtitle;

  if (viewName === 'users') loadUsers();
  if (viewName === 'rooms') loadRooms();
  if (viewName === 'sse') loadMatchSnapshot();
  if (viewName === 'system') loadSystemData();
}

async function enterConsole(user) {
  appState.actor = user;
  el('view-login').classList.add('hidden');
  el('app-shell').classList.remove('hidden');

  el('session-user').textContent = user.username;
  el('actor-badge').textContent = `${user.username} (#${user.id})`;
  renderPrivilegeTags(el('session-privs'), user.privileges);

  await loadUsers();
  switchView('users');
}

function leaveConsole() {
  disconnectSse();
  appState.token = null;
  appState.actor = null;
  el('app-shell').classList.add('hidden');
  el('view-login').classList.remove('hidden');
  el('login-error').classList.add('hidden');
  el('user-http-box').classList.add('hidden');
  el('room-http-box').classList.add('hidden');
}

async function loadUsers() {
  const { payload } = await apiRequest('GET', '/v1/users');
  if (!payload.ok) return;
  appState.users = payload.data;
  if (!appState.users.some((u) => u.id === appState.selectedUserId) && appState.users.length > 0) {
    appState.selectedUserId = appState.users[0].id;
  }
  renderUsersTable();
  renderUserEditor();
}

function renderUsersTable() {
  const tbody = el('users-tbody');
  tbody.innerHTML = '';
  el('users-count').textContent = `${appState.users.length} tài khoản`;

  for (const user of appState.users) {
    const tr = document.createElement('tr');
    tr.className = `selectable${user.id === appState.selectedUserId ? ' selected' : ''}`;
    tr.dataset.userId = String(user.id);

    const idTd = document.createElement('td');
    idTd.className = 'num';
    idTd.textContent = String(user.id);

    const nameTd = document.createElement('td');
    nameTd.style.fontWeight = '500';
    nameTd.textContent = user.username;

    const privTd = document.createElement('td');
    const tagRow = document.createElement('div');
    tagRow.className = 'tag-row';
    renderPrivilegeTags(tagRow, user.privileges);
    privTd.appendChild(tagRow);

    const statusTd = document.createElement('td');
    const badge = document.createElement('span');
    if (user.silencedUntil) {
      badge.className = 'tag tag-danger';
      badge.textContent = 'Đang câm lặng';
    } else {
      badge.className = 'tag';
      badge.textContent = 'Hoạt động';
    }
    statusTd.appendChild(badge);

    tr.append(idTd, nameTd, privTd, statusTd);
    tr.addEventListener('click', () => {
      appState.selectedUserId = user.id;
      renderUsersTable();
      renderUserEditor();
    });
    tbody.appendChild(tr);
  }
}

function renderUserEditor() {
  const target = appState.users.find((u) => u.id === appState.selectedUserId);
  if (!target) return;

  el('user-editor-title').textContent = `Chỉnh sửa: ${target.username}`;
  el('user-editor-endpoint').textContent = `PATCH /v1/users/${target.id}`;
  el('selected-user-id').textContent = `#${target.id}`;
  el('silence-user-btn').textContent = target.silencedUntil ? 'Bỏ câm lặng' : 'Câm lặng 600 giây';

  const container = el('priv-checkboxes');
  container.innerHTML = '';
  for (const priv of ALL_PRIVILEGES) {
    const label = document.createElement('label');
    label.className = 'priv-item';

    const checkbox = document.createElement('input');
    checkbox.type = 'checkbox';
    checkbox.name = 'privilege';
    checkbox.value = priv;
    checkbox.checked = target.privileges.includes(priv);

    const text = document.createElement('span');
    text.textContent = priv;

    label.append(checkbox, text);
    container.appendChild(label);
  }
}

async function handleSavePrivileges() {
  const target = appState.users.find((u) => u.id === appState.selectedUserId);
  if (!target) return;

  const selectedPrivs = [...document.querySelectorAll('#priv-checkboxes input[name="privilege"]:checked')]
    .map((input) => input.value);

  const route = `/v1/users/${target.id}`;
  const { status, payload } = await apiRequest('PATCH', route, { privileges: selectedPrivs });
  showHttpBox('user', 'PATCH', route, status, payload);
  if (payload.ok) {
    await loadUsers();
  }
}

async function handleToggleSilence() {
  const target = appState.users.find((u) => u.id === appState.selectedUserId);
  if (!target) return;

  const isSilenced = Boolean(target.silencedUntil);
  const method = isSilenced ? 'DELETE' : 'PUT';
  const route = `/v1/users/${target.id}/silence`;
  const { status, payload } = await apiRequest(method, route, isSilenced ? undefined : { durationSeconds: 600 });
  showHttpBox('user', method, route, status, payload);
  await loadUsers();
}

async function loadRooms() {
  const { payload } = await apiRequest('GET', '/v1/rooms');
  if (!payload.ok) return;
  appState.rooms = payload.data;
  if (!appState.rooms.some((r) => r.id === appState.selectedRoomId) && appState.rooms.length > 0) {
    appState.selectedRoomId = appState.rooms[0].id;
  }
  renderRoomsTable();
  renderRefereePanel();
}

function renderRoomsTable() {
  const tbody = el('rooms-tbody');
  tbody.innerHTML = '';
  el('rooms-count').textContent = `${appState.rooms.length} phòng`;

  for (const room of appState.rooms) {
    const tr = document.createElement('tr');
    tr.className = `selectable${room.id === appState.selectedRoomId ? ' selected' : ''}`;

    const idTd = document.createElement('td');
    idTd.className = 'num';
    idTd.textContent = String(room.id);

    const nameTd = document.createElement('td');
    nameTd.style.fontWeight = '500';
    nameTd.textContent = room.status === 'closed' ? `${room.name} (Đã đóng)` : room.name;

    const passTd = document.createElement('td');
    passTd.className = 'mono-meta';
    passTd.textContent = room.password;

    const slotTd = document.createElement('td');
    slotTd.className = 'num';
    slotTd.textContent = String(room.maxSlots);

    const refTd = document.createElement('td');
    refTd.className = 'num';
    refTd.textContent = `${room.referees.length} / 8`;

    tr.append(idTd, nameTd, passTd, slotTd, refTd);
    tr.addEventListener('click', () => {
      appState.selectedRoomId = room.id;
      renderRoomsTable();
      renderRefereePanel();
    });
    tbody.appendChild(tr);
  }
}

function renderRefereePanel() {
  const room = appState.rooms.find((r) => r.id === appState.selectedRoomId);
  if (!room) return;

  el('ref-panel-title').textContent = `Referee: ${room.name}`;
  el('ref-panel-endpoint').textContent = `POST /v1/rooms/${room.id}/addref`;
  el('ref-limit-badge').textContent = `${room.referees.length} / 8`;

  const list = el('ref-list');
  list.innerHTML = '';
  for (const refName of room.referees) {
    const chip = document.createElement('span');
    chip.className = 'ref-chip';
    chip.textContent = refName;

    const removeBtn = document.createElement('button');
    removeBtn.type = 'button';
    removeBtn.className = 'ref-remove';
    removeBtn.title = `Gỡ referee ${refName}`;
    removeBtn.textContent = '×';
    removeBtn.addEventListener('click', async () => {
      const route = `/v1/rooms/${room.id}/removeref`;
      const { status, payload } = await apiRequest('POST', route, { username: refName });
      showHttpBox('room', 'POST', route, status, payload);
      await loadRooms();
    });

    chip.appendChild(removeBtn);
    list.appendChild(chip);
  }
}

async function loadMatchSnapshot() {
  const { payload } = await apiRequest('GET', '/v1/matches');
  if (!payload.ok || payload.data.length === 0) return;
  const match = payload.data[0];
  renderMatchSummary(match);
}

function renderMatchSummary(data) {
  if (data.name) el('sse-match-name').textContent = data.name;
  if (data.beatmap) el('sse-beatmap-name').textContent = data.beatmap;
  if (Array.isArray(data.players)) {
    const tbody = el('sse-players-tbody');
    tbody.innerHTML = '';
    for (const p of data.players) {
      const tr = document.createElement('tr');
      tr.innerHTML = `
        <td style="font-weight:500">${p.username}</td>
        <td>${p.team}</td>
        <td class="num">${Number(p.score).toLocaleString('en-US')}</td>
        <td class="num">${p.combo}x</td>
        <td class="num">${Number(p.accuracy).toFixed(2)}%</td>
      `;
      tbody.appendChild(tr);
    }
  }
}

function appendSseEvent(eventType, rawData) {
  let parsed;
  try {
    parsed = JSON.parse(rawData);
  } catch {
    parsed = rawData;
  }

  if (eventType === 'snapshot') {
    renderMatchSummary(parsed);
  } else if (eventType === 'beatmap_changed' && parsed.beatmap) {
    el('sse-beatmap-name').textContent = parsed.beatmap;
  }

  appState.sseEvents.unshift({
    eventType,
    time: new Date().toLocaleTimeString('vi-VN'),
    payload: parsed
  });
  el('sse-event-count').textContent = `${appState.sseEvents.length} sự kiện`;

  const log = el('sse-log');
  if (appState.sseEvents.length === 1) {
    log.innerHTML = '';
  }

  const entry = document.createElement('div');
  entry.className = 'sse-entry';

  const head = document.createElement('div');
  head.className = 'sse-entry-head';

  const nameSpan = document.createElement('span');
  nameSpan.className = 'sse-event-name';
  nameSpan.textContent = eventType;

  const timeSpan = document.createElement('span');
  timeSpan.className = 'mono-meta';
  timeSpan.textContent = appState.sseEvents[0].time;

  const pre = document.createElement('pre');
  pre.className = 'sse-payload';
  pre.textContent = typeof parsed === 'string' ? parsed : JSON.stringify(parsed);

  head.append(nameSpan, timeSpan);
  entry.append(head, pre);
  log.prepend(entry);
}

function connectSse() {
  disconnectSse();
  const path = el('sse-endpoint-select').value;
  const source = new EventSource(path);
  appState.sseSource = source;

  el('sse-status-pill').innerHTML = '<span class="dot dot-live"></span>Đang nhận sự kiện';
  el('sse-connect-btn').disabled = true;
  el('sse-disconnect-btn').disabled = false;

  for (const eventName of ['snapshot', 'beatmap_changed', 'slot_updated', 'score_submitted']) {
    source.addEventListener(eventName, (ev) => {
      appendSseEvent(eventName, ev.data);
    });
  }

  source.onerror = () => {
    if (source.readyState === EventSource.CLOSED) {
      disconnectSse();
    }
  };
}

function disconnectSse() {
  if (appState.sseSource) {
    appState.sseSource.close();
    appState.sseSource = null;
  }
  el('sse-status-pill').innerHTML = '<span class="dot"></span>Chưa kết nối';
  el('sse-connect-btn').disabled = false;
  el('sse-disconnect-btn').disabled = true;
}

async function loadSystemData() {
  const [chRes, setRes, mapRes] = await Promise.all([
    apiRequest('GET', '/v1/channels'),
    apiRequest('GET', '/v1/settings'),
    apiRequest('GET', '/v1/beatmapsets')
  ]);
  if (chRes.payload.ok) {
    appState.channels = chRes.payload.data;
    renderChannels();
  }
  if (setRes.payload.ok) {
    appState.locks = setRes.payload.data.locks;
    renderLocks();
  }
  if (mapRes.payload.ok) {
    appState.beatmapsets = mapRes.payload.data;
    renderBeatmaps();
  }
}

function renderChannels() {
  const tbody = el('channels-tbody');
  tbody.innerHTML = '';
  for (const ch of appState.channels) {
    const tr = document.createElement('tr');
    tr.innerHTML = `
      <td class="mono-meta" style="color:var(--text-primary);font-weight:600">${ch.name}</td>
      <td>${ch.topic}</td>
      <td class="num">${ch.activeUsers}</td>
    `;
    tbody.appendChild(tr);
  }
}

function renderLocks() {
  const list = el('locks-list');
  list.innerHTML = '';
  const labels = {
    rooms: ['Khóa tạo phòng', 'Chặn tạo phòng multiplayer mới từ client'],
    login: ['Khóa đăng nhập', 'Tạm ngưng nhận phiên Bancho mới'],
    scores: ['Khóa nộp điểm', 'Từ chối nộp điểm trong thời gian bảo trì']
  };
  for (const key of ['rooms', 'login', 'scores']) {
    const row = document.createElement('div');
    row.className = 'lock-row';

    const info = document.createElement('div');
    info.innerHTML = `<div class="lock-title">${labels[key][0]}</div><div class="lock-desc">${labels[key][1]}</div>`;

    const btn = document.createElement('button');
    btn.type = 'button';
    btn.className = appState.locks[key] ? 'btn btn-primary' : 'btn btn-secondary';
    btn.dataset.lockKey = key;
    btn.textContent = appState.locks[key] ? 'Đang bật' : 'Đang tắt';
    btn.addEventListener('click', async () => {
      const patch = { [key]: !appState.locks[key] };
      const { status, payload } = await apiRequest('PATCH', '/v1/settings/locks', patch);
      const box = el('system-http-box');
      box.classList.remove('hidden', 'http-ok', 'http-err');
      box.classList.add(payload.ok ? 'http-ok' : 'http-err');
      box.textContent = payload.ok
        ? `PATCH /v1/settings/locks -> ${status} OK`
        : `${status} ${payload.error?.code}: ${payload.error?.message}`;
      if (payload.ok) {
        appState.locks = payload.data.locks;
        renderLocks();
      }
    });

    row.append(info, btn);
    list.appendChild(row);
  }
}

function renderBeatmaps() {
  const tbody = el('beatmaps-tbody');
  tbody.innerHTML = '';
  for (const b of appState.beatmapsets) {
    const tr = document.createElement('tr');
    tr.innerHTML = `
      <td class="num">${b.id}</td>
      <td>${b.artist} - ${b.title}</td>
      <td>${b.creator}</td>
      <td class="num">${b.bpm}</td>
      <td><span class="tag tag-accent">${b.status}</span></td>
    `;
    tbody.appendChild(tr);
  }
}

// Bindings
document.querySelectorAll('.quick-fill').forEach((btn) => {
  btn.addEventListener('click', () => {
    el('login-username').value = btn.dataset.user || '';
    el('login-password').value = btn.dataset.pass || '';
    el('login-error').classList.add('hidden');
  });
});

el('login-form').addEventListener('submit', async (ev) => {
  ev.preventDefault();
  const username = el('login-username').value.trim();
  const password = el('login-password').value;
  const errBox = el('login-error');
  errBox.classList.add('hidden');

  const { status, payload } = await apiRequest('POST', '/v1/auth/login', { username, password });
  if (!payload.ok) {
    errBox.textContent = `${status} ${payload.error?.code || 'error'}: ${payload.error?.message || 'Đăng nhập thất bại'}`;
    errBox.classList.remove('hidden');
    return;
  }

  appState.token = payload.data.token;
  await enterConsole(payload.data.user);
});

el('logout-btn').addEventListener('click', async () => {
  if (appState.token) {
    await apiRequest('POST', '/v1/auth/logout');
  }
  leaveConsole();
});

document.querySelectorAll('.nav-item').forEach((btn) => {
  btn.addEventListener('click', () => switchView(btn.dataset.view));
});

el('save-privs-btn').addEventListener('click', handleSavePrivileges);
el('silence-user-btn').addEventListener('click', handleToggleSilence);

el('create-room-form').addEventListener('submit', async (ev) => {
  ev.preventDefault();
  const name = el('room-name-input').value.trim();
  const password = el('room-pass-input').value.trim();
  const maxSlots = Number(el('room-slots-input').value || 8);

  const { status, payload } = await apiRequest('POST', '/v1/rooms', { name, password, maxSlots });
  showHttpBox('room', 'POST', '/v1/rooms', status, payload);
  if (payload.ok) {
    appState.selectedRoomId = payload.data.id;
    el('room-name-input').value = '';
    el('room-pass-input').value = '';
    await loadRooms();
  }
});

el('add-ref-form').addEventListener('submit', async (ev) => {
  ev.preventDefault();
  const room = appState.rooms.find((r) => r.id === appState.selectedRoomId);
  if (!room) return;
  const username = el('add-ref-input').value.trim();
  const route = `/v1/rooms/${room.id}/addref`;
  const { status, payload } = await apiRequest('POST', route, { username });
  showHttpBox('room', 'POST', route, status, payload);
  if (payload.ok) {
    el('add-ref-input').value = '';
    await loadRooms();
  }
});

el('close-room-btn').addEventListener('click', async () => {
  const room = appState.rooms.find((r) => r.id === appState.selectedRoomId);
  if (!room) return;
  const route = `/v1/rooms/${room.id}/close`;
  const { status, payload } = await apiRequest('POST', route, {});
  showHttpBox('room', 'POST', route, status, payload);
  await loadRooms();
});

el('sse-connect-btn').addEventListener('click', connectSse);
el('sse-disconnect-btn').addEventListener('click', disconnectSse);
el('sse-clear-btn').addEventListener('click', () => {
  appState.sseEvents = [];
  el('sse-event-count').textContent = '0 sự kiện';
  el('sse-log').innerHTML = '<div class="empty-state">Đã xóa nhật ký sự kiện.</div>';
});

el('create-channel-form').addEventListener('submit', async (ev) => {
  ev.preventDefault();
  const name = el('channel-name-input').value.trim();
  const topic = el('channel-topic-input').value.trim();
  const { status, payload } = await apiRequest('POST', '/v1/channels', { name, topic, public: true });
  const box = el('system-http-box');
  box.classList.remove('hidden', 'http-ok', 'http-err');
  box.classList.add(payload.ok ? 'http-ok' : 'http-err');
  box.textContent = payload.ok
    ? `POST /v1/channels -> ${status} OK`
    : `${status} ${payload.error?.code}: ${payload.error?.message}`;
  if (payload.ok) {
    el('channel-name-input').value = '';
    el('channel-topic-input').value = '';
    await loadSystemData();
  }
});

el('beatmap-search-form').addEventListener('submit', async (ev) => {
  ev.preventDefault();
  const q = el('beatmap-search-input').value.trim();
  const { payload } = await apiRequest('GET', `/v1/beatmapsets?q=${encodeURIComponent(q)}`);
  if (payload.ok) {
    appState.beatmapsets = payload.data;
    renderBeatmaps();
  }
});

checkHealth();
