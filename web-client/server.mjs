import http from 'node:http';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const PUBLIC_DIR = path.join(__dirname, 'public');
const PORT = Number(process.env.PORT || 4173);
const BASIL_API_URL = process.env.BASIL_API_URL || '';

const ALL_PRIVILEGES = ['player', 'supporter', 'moderator', 'developer', 'tournament', 'owner'];
const STAFF_PRIVILEGES = new Set(['moderator', 'developer', 'tournament', 'owner']);

const MIME_TYPES = {
  '.html': 'text/html; charset=utf-8',
  '.css': 'text/css; charset=utf-8',
  '.js': 'application/javascript; charset=utf-8',
  '.json': 'application/json; charset=utf-8',
  '.svg': 'image/svg+xml'
};

let state;

function createInitialState() {
  return {
    nextUserId: 106,
    nextRoomId: 402,
    sessions: new Map(),
    users: [
      {
        id: 101,
        username: 'owner_only',
        country: 'VN',
        privileges: ['player', 'owner'],
        silencedUntil: null
      },
      {
        id: 102,
        username: 'admin_mod',
        country: 'VN',
        privileges: ['player', 'moderator', 'owner'],
        silencedUntil: null
      },
      {
        id: 103,
        username: 'ref_nam',
        country: 'VN',
        privileges: ['player', 'tournament'],
        silencedUntil: null
      },
      {
        id: 104,
        username: 'player_an',
        country: 'VN',
        privileges: ['player'],
        silencedUntil: null
      },
      {
        id: 105,
        username: 'dev_ops',
        country: 'VN',
        privileges: ['player', 'developer'],
        silencedUntil: null
      }
    ],
    rooms: [
      {
        id: 401,
        name: 'VNMO 2026 Grand Finals Lobby',
        password: 'vnmo-gf-8812',
        maxSlots: 8,
        hostId: 103,
        hostUsername: 'ref_nam',
        referees: ['ref_nam', 'admin_mod'],
        status: 'in_progress',
        beatmap: 'xi - FREEDOM DiVE [FOUR DIMENSIONS]'
      }
    ],
    matches: {
      401: {
        id: 401,
        name: 'VNMO 2026 Grand Finals',
        beatmap: 'xi - FREEDOM DiVE [FOUR DIMENSIONS]',
        beatmapId: 129891,
        mode: 'osu',
        players: [
          { slot: 1, username: 'player_an', team: 'Red', score: 942180, combo: 1124, accuracy: 99.12 },
          { slot: 2, username: 'kuro_vn', team: 'Blue', score: 918450, combo: 980, accuracy: 98.45 }
        ]
      }
    },
    channels: [
      { name: '#osu', topic: 'Kenh chung nguoi choi osuBasil', public: true, activeUsers: 42 },
      { name: '#vietnam', topic: 'Cong dong nguoi choi Viet Nam', public: true, activeUsers: 18 },
      { name: '#mp_401', topic: 'Phong giai dau VNMO 2026', public: false, activeUsers: 6 }
    ],
    beatmapsets: [
      { id: 39804, artist: 'xi', title: 'FREEDOM DiVE', creator: 'Nakagawa-Kanon', bpm: 222.22, status: 'Ranked', modes: ['osu'] },
      { id: 765778, artist: 'Camellia', title: 'GHOST', creator: 'Mirash', bpm: 220, status: 'Ranked', modes: ['osu'] },
      { id: 1011011, artist: 'Utsu-P', title: 'The Big Top', creator: 'Sotarks', bpm: 195, status: 'Approved', modes: ['osu', 'taiko'] },
      { id: 482012, artist: 'Imperial Circus Dead Decadence', title: 'Yomi yori Kikoyu', creator: 'DoKito', bpm: 220, status: 'Ranked', modes: ['osu'] }
    ],
    settings: {
      locks: {
        rooms: false,
        login: false,
        scores: false
      }
    }
  };
}

state = createInitialState();

function sendJson(res, statusCode, payload) {
  res.writeHead(statusCode, { 'Content-Type': 'application/json; charset=utf-8' });
  res.end(JSON.stringify(payload));
}

function sendOk(res, data, statusCode = 200) {
  sendJson(res, statusCode, { ok: true, data });
}

function sendErr(res, statusCode, code, message) {
  sendJson(res, statusCode, { ok: false, error: { code, message } });
}

function cloneUser(user) {
  return {
    id: user.id,
    username: user.username,
    country: user.country,
    privileges: [...user.privileges],
    silencedUntil: user.silencedUntil
  };
}

function cloneRoom(room) {
  return {
    id: room.id,
    name: room.name,
    password: room.password,
    maxSlots: room.maxSlots,
    hostId: room.hostId,
    hostUsername: room.hostUsername,
    referees: [...room.referees],
    status: room.status,
    beatmap: room.beatmap
  };
}

async function readBody(req) {
  const chunks = [];
  for await (const chunk of req) {
    chunks.push(chunk);
  }
  const text = Buffer.concat(chunks).toString('utf8');
  if (!text) return {};
  try {
    return JSON.parse(text);
  } catch {
    return null;
  }
}

function getAuthActor(req) {
  const header = req.headers.authorization || '';
  if (!header.startsWith('Bearer ')) return null;
  const token = header.slice('Bearer '.length).trim();
  const userId = state.sessions.get(token);
  if (!userId) return null;
  return state.users.find((u) => u.id === userId) || null;
}

function hasPriv(user, priv) {
  return Boolean(user && user.privileges.includes(priv));
}

async function proxyToRealBasil(req, res, targetUrl) {
  const headers = { ...req.headers };
  delete headers.host;
  const chunks = [];
  for await (const chunk of req) {
    chunks.push(chunk);
  }
  const body = chunks.length > 0 && req.method !== 'GET' && req.method !== 'HEAD'
    ? Buffer.concat(chunks)
    : undefined;

  try {
    const upstream = await fetch(`${BASIL_API_URL}${targetUrl}`, {
      method: req.method,
      headers,
      body
    });
    const outHeaders = {};
    upstream.headers.forEach((value, key) => {
      if (key.toLowerCase() !== 'transfer-encoding') outHeaders[key] = value;
    });
    res.writeHead(upstream.status, outHeaders);
    if (!upstream.body) {
      res.end();
      return;
    }
    const reader = upstream.body.getReader();
    req.on('close', () => reader.cancel().catch(() => {}));
    while (true) {
      const { done, value } = await reader.read();
      if (done) break;
      res.write(value);
    }
    res.end();
  } catch (err) {
    sendErr(res, 502, 'upstreamUnavailable', `Khong ket noi duoc toi ${BASIL_API_URL}: ${err.message}`);
  }
}

function handleSseStream(req, res, streamPath) {
  res.writeHead(200, {
    'Content-Type': 'text/event-stream; charset=utf-8',
    'Cache-Control': 'no-cache, no-transform',
    Connection: 'keep-alive'
  });

  const writeEvent = (event, data) => {
    if (res.writableEnded) return;
    res.write(`event: ${event}\n`);
    res.write(`data: ${JSON.stringify(data)}\n\n`);
  };

  const match = state.matches[401];
  const nowIso = () => new Date().toISOString();

  writeEvent('snapshot', {
    stream: streamPath,
    timestamp: nowIso(),
    matchId: match.id,
    name: match.name,
    beatmap: match.beatmap,
    mode: match.mode,
    players: match.players
  });

  const scriptEvents = [
    {
      event: 'beatmap_changed',
      data: () => ({
        timestamp: nowIso(),
        matchId: match.id,
        beatmapId: 482012,
        beatmap: 'Imperial Circus Dead Decadence - Yomi yori Kikoyu [Kyouaku]'
      })
    },
    {
      event: 'slot_updated',
      data: () => ({
        timestamp: nowIso(),
        matchId: match.id,
        slot: 1,
        username: 'player_an',
        state: 'Ready',
        mods: ['HD', 'HR']
      })
    },
    {
      event: 'score_submitted',
      data: () => ({
        timestamp: nowIso(),
        matchId: match.id,
        username: 'player_an',
        score: 968420,
        combo: 1246,
        accuracy: 99.34
      })
    },
    {
      event: 'score_submitted',
      data: () => ({
        timestamp: nowIso(),
        matchId: match.id,
        username: 'kuro_vn',
        score: 951210,
        combo: 1102,
        accuracy: 98.78
      })
    }
  ];

  let step = 0;
  const timer = setInterval(() => {
    const item = scriptEvents[step % scriptEvents.length];
    step += 1;
    writeEvent(item.event, item.data());
  }, 350);

  req.on('close', () => {
    clearInterval(timer);
    if (!res.writableEnded) res.end();
  });
}

async function handleApi(req, res, urlObj) {
  const { pathname, searchParams } = urlObj;
  const method = req.method || 'GET';

  if (pathname === '/__test/reset' && method === 'POST') {
    state = createInitialState();
    sendOk(res, { reset: true });
    return;
  }

  if (BASIL_API_URL) {
    await proxyToRealBasil(req, res, `${pathname}${urlObj.search}`);
    return;
  }

  if (pathname === '/health' && method === 'GET') {
    sendOk(res, 'healthy');
    return;
  }

  if (pathname === '/v1/auth/login' && method === 'POST') {
    const body = await readBody(req);
    if (!body || !body.username || !body.password) {
      sendErr(res, 400, 'invalidRequest', 'Thieu ten dang nhap hoac mat khau');
      return;
    }
    const user = state.users.find((u) => u.username === body.username);
    if (!user || body.password !== 'basil1234') {
      sendErr(res, 401, 'invalidCredentials', 'Sai ten dang nhap hoac mat khau');
      return;
    }
    const token = `basil_${user.username}_${Date.now()}`;
    state.sessions.set(token, user.id);
    sendOk(res, { token, expiresIn: 28800, user: cloneUser(user) }, 201);
    return;
  }

  const actor = getAuthActor(req);

  if (pathname === '/v1/auth/logout' && method === 'POST') {
    if (!actor) {
      sendErr(res, 401, 'unauthorized', 'Can token xac thuc');
      return;
    }
    const token = (req.headers.authorization || '').slice('Bearer '.length).trim();
    state.sessions.delete(token);
    sendOk(res, { signedOut: true });
    return;
  }

  if (pathname === '/v1/auth/session' && method === 'GET') {
    if (!actor) {
      sendErr(res, 401, 'unauthorized', 'Phien dang nhap khong hop le hoac da het han');
      return;
    }
    sendOk(res, { user: cloneUser(actor) });
    return;
  }

  if (pathname === '/v1/matches' && method === 'GET') {
    sendOk(res, Object.values(state.matches));
    return;
  }

  if (/^\/v1\/matches\/\d+$/.test(pathname) && method === 'GET') {
    handleSseStream(req, res, pathname);
    return;
  }

  if (/^\/v1\/rooms\/\d+$/.test(pathname) && method === 'GET') {
    handleSseStream(req, res, pathname);
    return;
  }

  if (/^\/v1\/users\/\d+\/spectate$/.test(pathname) && method === 'GET') {
    handleSseStream(req, res, pathname);
    return;
  }

  if (!actor) {
    sendErr(res, 401, 'unauthorized', 'Can dang nhap voi bearer token hop le');
    return;
  }

  if (pathname === '/v1/users' && method === 'GET') {
    sendOk(res, state.users.map(cloneUser));
    return;
  }

  if (pathname === '/v1/users' && method === 'POST') {
    if (!hasPriv(actor, 'moderator') && !hasPriv(actor, 'owner')) {
      sendErr(res, 403, 'privilegeDenied', 'Can quyen moderator hoac owner de tao tai khoan');
      return;
    }
    const body = await readBody(req);
    if (!body || !body.username) {
      sendErr(res, 400, 'invalidRequest', 'Ten tai khoan khong hop le');
      return;
    }
    const created = {
      id: state.nextUserId++,
      username: String(body.username).trim(),
      country: 'VN',
      privileges: ['player'],
      silencedUntil: null
    };
    state.users.push(created);
    sendOk(res, cloneUser(created), 201);
    return;
  }

  const userMatch = pathname.match(/^\/v1\/users\/(\d+)$/);
  if (userMatch) {
    const targetId = Number(userMatch[1]);
    const target = state.users.find((u) => u.id === targetId);
    if (!target) {
      sendErr(res, 404, 'noSuchUser', `Khong tim thay user ${targetId}`);
      return;
    }
    if (method === 'GET') {
      sendOk(res, cloneUser(target));
      return;
    }
    if (method === 'PATCH') {
      const body = await readBody(req);
      if (!body || !Array.isArray(body.privileges)) {
        sendErr(res, 400, 'invalidRequest', 'Can danh sach privileges hop le');
        return;
      }

      // Reproduce F-S4-01: ScopedUser.MayUpdate requires self or moderator, blocking Owner-without-Moderator.
      const isSelf = actor.id === target.id;
      if (!isSelf && !hasPriv(actor, 'moderator')) {
        sendErr(
          res,
          403,
          'privilegeDenied',
          'ScopedUser.MayUpdate từ chối PATCH /v1/users/{id}: tài khoản Owner không có quyền moderator'
        );
        return;
      }

      const normalized = [...new Set(body.privileges.filter((p) => ALL_PRIVILEGES.includes(p)))];
      const staffChanged =
        [...STAFF_PRIVILEGES].some(
          (priv) => target.privileges.includes(priv) !== normalized.includes(priv)
        );
      if (staffChanged && !hasPriv(actor, 'owner')) {
        sendErr(
          res,
          403,
          'privilegeDenied',
          'Chỉ tài khoản có quyền owner mới được thay đổi nhóm quyền staff'
        );
        return;
      }

      if (!normalized.includes('player')) {
        sendErr(
          res,
          422,
          'playerRequired',
          'Quyền player là quyền cơ bản và không thể bị gỡ khỏi tài khoản'
        );
        return;
      }

      target.privileges = normalized;
      sendOk(res, cloneUser(target));
      return;
    }
  }

  const silenceMatch = pathname.match(/^\/v1\/users\/(\d+)\/silence$/);
  if (silenceMatch) {
    const targetId = Number(silenceMatch[1]);
    const target = state.users.find((u) => u.id === targetId);
    if (!target) {
      sendErr(res, 404, 'noSuchUser', `Khong tim thay user ${targetId}`);
      return;
    }
    if (!hasPriv(actor, 'moderator')) {
      sendErr(res, 403, 'privilegeDenied', 'Can quyen moderator de cam lang nguoi choi');
      return;
    }
    if (method === 'PUT') {
      target.silencedUntil = new Date(Date.now() + 600_000).toISOString();
      sendOk(res, cloneUser(target));
      return;
    }
    if (method === 'DELETE') {
      target.silencedUntil = null;
      sendOk(res, cloneUser(target));
      return;
    }
  }

  if (pathname === '/v1/rooms' && method === 'GET') {
    sendOk(res, state.rooms.map(cloneRoom));
    return;
  }

  if (pathname === '/v1/rooms' && method === 'POST') {
    if (!hasPriv(actor, 'tournament') && !hasPriv(actor, 'moderator') && !hasPriv(actor, 'owner')) {
      sendErr(res, 403, 'privilegeDenied', 'Can quyen tournament hoac moderator de tao phong giai dau');
      return;
    }
    const body = await readBody(req);
    const name = String(body?.name || '').trim();
    if (!name) {
      sendErr(res, 400, 'invalidRoomName', 'Ten phong giai dau khong duoc de trong');
      return;
    }
    if (state.settings.locks.rooms) {
      sendErr(res, 403, 'roomsLocked', 'He thong dang bat khoa tao phong');
      return;
    }
    const password = String(body?.password || '').trim() || `basil-${Math.floor(1000 + Math.random() * 9000)}`;
    const maxSlots = Math.min(16, Math.max(2, Number(body?.maxSlots || 8)));
    const created = {
      id: state.nextRoomId++,
      name,
      password,
      maxSlots,
      hostId: actor.id,
      hostUsername: actor.username,
      referees: [actor.username],
      status: 'open',
      beatmap: 'Chua chon beatmap'
    };
    state.rooms.push(created);
    sendOk(res, cloneRoom(created), 201);
    return;
  }

  const roomCmdMatch = pathname.match(/^\/v1\/rooms\/(\d+)\/(addref|removeref|close)$/);
  if (roomCmdMatch && method === 'POST') {
    const roomId = Number(roomCmdMatch[1]);
    const command = roomCmdMatch[2];
    const room = state.rooms.find((r) => r.id === roomId);
    if (!room) {
      sendErr(res, 404, 'noSuchRoom', `Khong tim thay phong ${roomId}`);
      return;
    }
    if (!hasPriv(actor, 'tournament') && !hasPriv(actor, 'moderator') && room.hostId !== actor.id) {
      sendErr(res, 403, 'privilegeDenied', 'Khong co quyen dieu khien phong giai dau');
      return;
    }
    const body = await readBody(req);
    if (command === 'addref') {
      const refName = String(body?.username || '').trim();
      if (!refName) {
        sendErr(res, 400, 'invalidUsername', 'Can nhap ten referee');
        return;
      }
      if (room.referees.includes(refName)) {
        sendErr(res, 409, 'alreadyReferee', `${refName} da la referee cua phong`);
        return;
      }
      if (room.referees.length >= 8) {
        sendErr(res, 422, 'refereeLimitReached', 'Mỗi phòng giải đấu chỉ được tối đa 8 referee');
        return;
      }
      room.referees.push(refName);
      sendOk(res, cloneRoom(room));
      return;
    }
    if (command === 'removeref') {
      const refName = String(body?.username || '').trim();
      room.referees = room.referees.filter((r) => r !== refName);
      sendOk(res, cloneRoom(room));
      return;
    }
    if (command === 'close') {
      room.status = 'closed';
      sendOk(res, cloneRoom(room));
      return;
    }
  }

  if (pathname === '/v1/channels' && method === 'GET') {
    sendOk(res, state.channels);
    return;
  }

  if (pathname === '/v1/channels' && method === 'POST') {
    if (!hasPriv(actor, 'moderator') && !hasPriv(actor, 'developer') && !hasPriv(actor, 'owner')) {
      sendErr(res, 403, 'privilegeDenied', 'Can quyen quan tri de tao kenh chat');
      return;
    }
    const body = await readBody(req);
    const rawName = String(body?.name || '').trim();
    if (!rawName) {
      sendErr(res, 400, 'invalidChannelName', 'Ten kenh khong duoc de trong');
      return;
    }
    const name = rawName.startsWith('#') ? rawName : `#${rawName}`;
    if (state.channels.some((c) => c.name.toLowerCase() === name.toLowerCase())) {
      sendErr(res, 409, 'channelExists', `Kenh ${name} da ton tai`);
      return;
    }
    const channel = {
      name,
      topic: String(body?.topic || 'Kenh thao luan moi').trim(),
      public: Boolean(body?.public ?? true),
      activeUsers: 1
    };
    state.channels.push(channel);
    sendOk(res, channel, 201);
    return;
  }

  const channelDelMatch = pathname.match(/^\/v1\/channels\/(.+)$/);
  if (channelDelMatch && method === 'DELETE') {
    const channelName = decodeURIComponent(channelDelMatch[1]);
    const idx = state.channels.findIndex((c) => c.name.toLowerCase() === channelName.toLowerCase());
    if (idx === -1) {
      sendErr(res, 404, 'channelNotFound', `Khong tim thay kenh ${channelName}`);
      return;
    }
    state.channels.splice(idx, 1);
    sendOk(res, { deleted: channelName });
    return;
  }

  if (pathname === '/v1/beatmapsets' && method === 'GET') {
    const q = (searchParams.get('q') || '').trim().toLowerCase();
    const list = q
      ? state.beatmapsets.filter(
          (b) =>
            b.title.toLowerCase().includes(q) ||
            b.artist.toLowerCase().includes(q) ||
            b.creator.toLowerCase().includes(q)
        )
      : state.beatmapsets;
    sendOk(res, list);
    return;
  }

  if (pathname === '/v1/settings' && method === 'GET') {
    sendOk(res, state.settings);
    return;
  }

  if (pathname === '/v1/settings/locks' && method === 'PATCH') {
    if (!hasPriv(actor, 'developer') && !hasPriv(actor, 'owner')) {
      sendErr(res, 403, 'privilegeDenied', 'Can quyen developer hoac owner de thay doi khoa he thong');
      return;
    }
    const body = await readBody(req);
    state.settings.locks = {
      rooms: typeof body?.rooms === 'boolean' ? body.rooms : state.settings.locks.rooms,
      login: typeof body?.login === 'boolean' ? body.login : state.settings.locks.login,
      scores: typeof body?.scores === 'boolean' ? body.scores : state.settings.locks.scores
    };
    sendOk(res, state.settings);
    return;
  }

  sendErr(res, 404, 'notFound', `Khong co endpoint ${method} ${pathname}`);
}

function serveStatic(res, pathname) {
  const relPath = pathname === '/' ? 'index.html' : pathname.replace(/^\/+/, '');
  const fullPath = path.resolve(PUBLIC_DIR, relPath);
  if (!fullPath.startsWith(PUBLIC_DIR)) {
    res.writeHead(403);
    res.end('Forbidden');
    return;
  }
  if (!fs.existsSync(fullPath) || fs.statSync(fullPath).isDirectory()) {
    res.writeHead(404);
    res.end('Not found');
    return;
  }
  const ext = path.extname(fullPath);
  res.writeHead(200, { 'Content-Type': MIME_TYPES[ext] || 'application/octet-stream' });
  fs.createReadStream(fullPath).pipe(res);
}

const server = http.createServer(async (req, res) => {
  const urlObj = new URL(req.url || '/', `http://127.0.0.1:${PORT}`);
  const { pathname } = urlObj;

  if (pathname.startsWith('/v1/') || pathname === '/health' || pathname.startsWith('/__test/')) {
    await handleApi(req, res, urlObj);
    return;
  }
  serveStatic(res, pathname);
});

server.listen(PORT, '127.0.0.1', () => {
  console.log(`Basil Web Console listening at http://127.0.0.1:${PORT}${BASIL_API_URL ? ` -> ${BASIL_API_URL}` : ' (local API mode)'}`);
});
