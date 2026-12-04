// The phone's little server on the home Wi-Fi (Docs/claude/phone-build.md):
//  - GET  /            a page listing the phone builds (every .apk in the folder) to download
//  - GET  /<name>.apk  the build itself
//  - POST /log         lines from a development build (Core/PhoneLog.cs), appended to phone.log in the folder
// node serve.js [folder] [port]      (defaults: Builds/Android of this repository, 8765 = AndroidBuild.LogPort)
// Start it with Tools/phone/serve.ps1, which also prints the address to open on the phone.
const http = require('http');
const fs = require('fs');
const path = require('path');
const folder = path.resolve(process.argv[2] || path.join(__dirname, '..', '..', 'Builds', 'Android'));
const port = parseInt(process.argv[3] || '8765', 10);
const logFile = path.join(folder, 'phone.log');

function builds() {
  if (!fs.existsSync(folder)) return [];
  return fs.readdirSync(folder).filter(f => f.toLowerCase().endsWith('.apk')).map(f => {
    const st = fs.statSync(path.join(folder, f));
    return { name: f, size: st.size, time: st.mtime };
  }).sort((a, b) => b.time - a.time);
}

http.createServer((req, res) => {
  const stamp = new Date().toISOString();
  if (req.method === 'POST' && req.url === '/log') {
    let body = '';
    req.setEncoding('utf8');
    req.on('data', c => body += c);
    req.on('end', () => {
      fs.mkdirSync(folder, { recursive: true });
      fs.appendFileSync(logFile, body.split('\n').filter(l => l).map(l => stamp.substr(11, 8) + ' ' + l).join('\n') + '\n');
      res.writeHead(200); res.end('ok');
    });
    return;
  }
  if (req.url === '/') {
    const rows = builds().map(b =>
      `<p><a style="color:#e33" href="/${encodeURIComponent(b.name)}">${b.name}</a><br>` +
      `<small>${(b.size / 1048576).toFixed(0)} MB, ${b.time.toLocaleString('cs-CZ')}</small></p>`).join('');
    res.writeHead(200, { 'Content-Type': 'text/html; charset=utf-8' });
    res.end(`<html><head><meta name="viewport" content="width=device-width"></head>` +
      `<body style="font:24px sans-serif;background:#111;color:#ddd;padding:30px">` +
      `<h3>Crimson Veil – buildy pro telefon</h3>${rows || '<p>Žádné APK ve složce.</p>'}</body></html>`);
    console.log(stamp, req.socket.remoteAddress, 'page');
    return;
  }
  const name = decodeURIComponent(req.url.slice(1));
  const b = builds().find(x => x.name === name);
  if (!b) { res.writeHead(404); res.end(); return; }
  res.writeHead(200, {
    'Content-Type': 'application/vnd.android.package-archive',
    'Content-Length': b.size,
    'Content-Disposition': `attachment; filename="${b.name}"`,
  });
  console.log(stamp, req.socket.remoteAddress, 'download start', b.name, b.size);
  fs.createReadStream(path.join(folder, b.name)).pipe(res);
  res.on('finish', () => console.log(new Date().toISOString(), req.socket.remoteAddress, 'download done', b.name));
  res.on('close', () => { if (!res.writableFinished) console.log(new Date().toISOString(), req.socket.remoteAddress, 'download aborted', b.name); });
}).listen(port, '0.0.0.0', () => console.log('serving', folder, 'on port', port, '- log to', logFile));
