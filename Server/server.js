const http = require('http');
const fs = require('fs');
const path = require('path');

const HOST = process.env.HOST || '127.0.0.1';
const PORT = Number(process.env.PORT) || 3000;
const DATA_DIR = path.join(__dirname, 'data');
const MAX_BODY_BYTES = 1024 * 1024; // 1 MB
const KEY_PATTERN = /^[a-zA-Z0-9_-]{1,64}$/;

fs.mkdirSync(DATA_DIR, { recursive: true });

function setCorsHeaders(res) {
  res.setHeader('Access-Control-Allow-Origin', '*');
  res.setHeader('Access-Control-Allow-Methods', 'GET, POST, PUT, DELETE, OPTIONS');
  res.setHeader('Access-Control-Allow-Headers', 'Content-Type');
}

function sendJson(res, statusCode, payload) {
  setCorsHeaders(res);
  res.writeHead(statusCode, { 'Content-Type': 'application/json; charset=utf-8' });
  res.end(JSON.stringify(payload, null, 2));
}

function getFilePathForKey(key) {
  if (!KEY_PATTERN.test(key)) {
    return null;
  }
  const resolved = path.resolve(DATA_DIR, `${key}.json`);
  if (!resolved.startsWith(DATA_DIR + path.sep)) {
    return null;
  }
  return resolved;
}

function readRequestBody(req) {
  return new Promise((resolve, reject) => {
    let totalBytes = 0;
    const chunks = [];

    req.on('data', (chunk) => {
      totalBytes += chunk.length;
      if (totalBytes > MAX_BODY_BYTES) {
        const err = new Error('Payload too large (max 1 MB).');
        err.statusCode = 413;
        reject(err);
        req.destroy();
        return;
      }
      chunks.push(chunk);
    });

    req.on('end', () => {
      resolve(Buffer.concat(chunks).toString('utf8'));
    });

    req.on('error', reject);
  });
}

async function handleRequest(req, res) {
  setCorsHeaders(res);

  if (req.method === 'OPTIONS') {
    res.writeHead(204);
    res.end();
    return;
  }

  const parsedUrl = new URL(req.url, `http://${req.headers.host || `${HOST}:${PORT}`}`);
  const pathname = parsedUrl.pathname.replace(/\/+$/, '') || '/';

  // GET /health
  if (req.method === 'GET' && pathname === '/health') {
    sendJson(res, 200, { status: 'ok', time: new Date().toISOString() });
    return;
  }

  // GET /json - list all stored keys
  if (req.method === 'GET' && pathname === '/json') {
    try {
      const files = fs.readdirSync(DATA_DIR);
      const keys = files
        .filter((f) => f.endsWith('.json'))
        .map((f) => f.slice(0, -5))
        .sort();
      sendJson(res, 200, { keys });
    } catch (err) {
      console.error('Failed to list JSON files:', err);
      sendJson(res, 500, { error: 'Failed to list stored JSON files.' });
    }
    return;
  }

  // /json/:key
  const match = pathname.match(/^\/json\/([^/]+)$/);
  if (!match) {
    sendJson(res, 404, {
      error: 'Not found.',
      endpoints: [
        'GET /health',
        'GET /json',
        'GET /json/:key',
        'POST /json/:key',
        'PUT /json/:key',
        'DELETE /json/:key',
      ],
    });
    return;
  }

  const key = decodeURIComponent(match[1]);
  const filePath = getFilePathForKey(key);
  if (!filePath) {
    sendJson(res, 400, {
      error: 'Invalid key. Use 1-64 characters: letters, numbers, underscores, or hyphens.',
    });
    return;
  }

  // GET /json/:key
  if (req.method === 'GET') {
    if (!fs.existsSync(filePath)) {
      sendJson(res, 404, { error: `No JSON found for key "${key}".` });
      return;
    }
    try {
      const raw = fs.readFileSync(filePath, 'utf8');
      res.writeHead(200, { 'Content-Type': 'application/json; charset=utf-8' });
      res.end(raw);
    } catch (err) {
      console.error(`Failed to read ${key}:`, err);
      sendJson(res, 500, { error: 'Failed to read JSON file.' });
    }
    return;
  }

  // POST or PUT /json/:key
  if (req.method === 'POST' || req.method === 'PUT') {
    try {
      const rawBody = await readRequestBody(req);
      if (!rawBody.trim()) {
        sendJson(res, 400, { error: 'Request body is empty.' });
        return;
      }

      let parsed;
      try {
        parsed = JSON.parse(rawBody);
      } catch {
        sendJson(res, 400, { error: 'Request body must be valid JSON.' });
        return;
      }

      const formatted = JSON.stringify(parsed, null, 2);
      fs.writeFileSync(filePath, formatted, 'utf8');
      console.log(`Saved "${key}.json" (${Buffer.byteLength(formatted, 'utf8')} bytes)`);
      sendJson(res, 200, { ok: true, key, file: `${key}.json` });
    } catch (err) {
      const status = err.statusCode || 500;
      console.error(`Failed to save ${key}:`, err);
      sendJson(res, status, { error: err.message || 'Failed to save JSON file.' });
    }
    return;
  }

  // DELETE /json/:key
  if (req.method === 'DELETE') {
    if (!fs.existsSync(filePath)) {
      sendJson(res, 404, { error: `No JSON found for key "${key}".` });
      return;
    }
    try {
      fs.unlinkSync(filePath);
      console.log(`Deleted "${key}.json"`);
      sendJson(res, 200, { ok: true, key });
    } catch (err) {
      console.error(`Failed to delete ${key}:`, err);
      sendJson(res, 500, { error: 'Failed to delete JSON file.' });
    }
    return;
  }

  sendJson(res, 405, { error: `Method ${req.method} not allowed.` });
}

const server = http.createServer((req, res) => {
  handleRequest(req, res).catch((err) => {
    console.error('Unhandled error:', err);
    if (!res.headersSent) {
      sendJson(res, 500, { error: 'Internal server error.' });
    } else {
      res.end();
    }
  });
});

server.listen(PORT, HOST, () => {
  console.log(`JSON Server running at http://${HOST}:${PORT}`);
  console.log(`Data directory: ${DATA_DIR}`);
});
