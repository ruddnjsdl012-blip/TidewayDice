import { createServer } from 'node:http'
import { createReadStream, readdirSync, statSync } from 'node:fs'
import { extname, join, resolve } from 'node:path'
import { fileURLToPath, pathToFileURL } from 'node:url'

// 테스트용 루프백 서버. 빌드에 포함된 일반 파일만 제공한다.
export async function serve(port = 0) {
  const root = fileURLToPath(new URL('../Builds/Web/', import.meta.url))
  const available = new Map()
  for (const prefix of ['', 'Build/', 'Licenses/']) {
    for (const entry of readdirSync(join(root, prefix), { withFileTypes: true })) {
      if (entry.isFile() && !entry.name.startsWith('.')) {
        available.set('/' + prefix + entry.name, join(root, prefix, entry.name))
      }
    }
  }
  const types = { '.html': 'text/html;charset=utf-8', '.js': 'text/javascript',
    '.txt': 'text/plain;charset=utf-8', '.png': 'image/png' }
  const server = createServer((request, response) => {
    const path = request.url.split('?')[0]
    const file = available.get(path === '/' ? '/index.html' : path)
    if (!file || !['GET', 'HEAD'].includes(request.method)) return response.writeHead(404).end()
    response.writeHead(200, {
      'Content-Type': types[extname(file)] ?? 'application/octet-stream',
      'Content-Length': statSync(file).size, 'Cache-Control': 'no-store',
      'X-Content-Type-Options': 'nosniff'
    })
    if (request.method === 'HEAD') response.end()
    else createReadStream(file).on('error', () => response.destroy()).pipe(response)
  })
  await new Promise((ok, fail) => { server.once('error', fail); server.listen(port, '127.0.0.1', ok) })
  return { address: 'http://127.0.0.1:' + server.address().port + '/', server }
}

if (process.argv[1] && pathToFileURL(resolve(process.argv[1])).href === import.meta.url) {
  const local = await serve(8765)
  console.log('Tideway Dice', local.address, '  Ctrl+C to stop')
}
