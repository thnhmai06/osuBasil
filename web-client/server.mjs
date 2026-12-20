import http from 'node:http';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const PUBLIC_DIR = path.join(__dirname, 'public');
const PORT = Number(process.env.PORT || 4173);
const BASIL_API_URL = (process.env.BASIL_API_URL || 'http://127.0.0.1:5000').replace(/\/+$/, '');

const MIME_TYPES = {
  '.html': 'text/html; charset=utf-8',
  '.css': 'text/css; charset=utf-8',
  '.js': 'application/javascript; charset=utf-8',
  '.json': 'application/json; charset=utf-8',
  '.svg': 'image/svg+xml'
};

function sendJson(res, statusCode, payload) {
  res.writeHead(statusCode, { 'Content-Type': 'application/json; charset=utf-8' });
  res.end(JSON.stringify(payload));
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
    if (res.headersSent) {
      res.end();
      return;
    }
    sendJson(res, 502, {
      ok: false,
      error: { code: 'upstreamUnavailable', message: `Không kết nối được tới ${BASIL_API_URL}: ${err.message}` }
    });
  }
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

  if (pathname === '/config.json') {
    sendJson(res, 200, { apiUrl: BASIL_API_URL });
    return;
  }
  if (pathname.startsWith('/v1/') || pathname === '/health') {
    await proxyToRealBasil(req, res, `${pathname}${urlObj.search}`);
    return;
  }
  serveStatic(res, pathname);
});

server.listen(PORT, '127.0.0.1', () => {
  console.log(`Basil Web Console listening at http://127.0.0.1:${PORT} -> ${BASIL_API_URL}`);
});
