// Unity CLI의 프로젝트 고정 MCP 연결을 확인한다. 범용 코드 실행 권한은 요청하지 않는다.
import { spawn } from 'node:child_process'
import { createInterface } from 'node:readline'
import { fileURLToPath } from 'node:url'
import { realpathSync } from 'node:fs'
import { resolve } from 'node:path'

const root = realpathSync(fileURLToPath(new URL('..', import.meta.url)))
const allowed = ['editor_status', 'scene_list_open', 'console_status']
const child = spawn('unity', ['mcp', '--project-path', root, '--tools', allowed.join(',')], {
  cwd: root, stdio: ['pipe', 'pipe', 'inherit'], windowsHide: true
})
const pending = new Map()
let next = 0
const lines = createInterface({ input: child.stdout })
lines.on('line', line => {
  let msg
  try { msg = JSON.parse(line) } catch { return }
  if (!pending.has(msg.id)) return
  const call = pending.get(msg.id)
  clearTimeout(call.timeout)
  pending.delete(msg.id)
  if (msg.error) call.reject(new Error(msg.error.message))
  else call.resolve(msg.result)
})
child.on('error', err => { console.error(err.message); process.exitCode = 1 })
child.on('exit', () => {
  for (const call of pending.values()) { clearTimeout(call.timeout); call.reject(new Error('MCP closed')) }
  pending.clear()
})
function send(msg) { child.stdin.write(JSON.stringify({ jsonrpc: '2.0', ...msg }) + '\n') }
function request(method, params) {
  const id = ++next
  return new Promise((resolve, reject) => {
    const timeout = setTimeout(() => { pending.delete(id); reject(new Error('No response: ' + method)) }, 30000)
    pending.set(id, { resolve, reject, timeout })
    send({ id, method, params })
  })
}
function parseAnswer(result) {
  if (result.isError) throw new Error('Read-only MCP request failed')
  const values = result.content.filter(c => c.type === 'text').map(c => {
    try { return JSON.parse(c.text) } catch { return c.text }
  })
  return result.structuredContent ?? values[0]
}

try {
  const hello = await request('initialize', {
    protocolVersion: '2025-06-18', capabilities: {}, clientInfo: { name: 'tideway-probe', version: '1.0' }
  })
  send({ method: 'notifications/initialized' })
  const tools = (await request('tools/list', {})).tools.map(t => t.name)
  if (tools.some(t => !allowed.includes(t)) || tools.length !== allowed.length)
    throw new Error('Unexpected tools: ' + tools.join(','))
  const info = {}
  for (const name of allowed) {
    const answer = parseAnswer(await request('tools/call', { name, arguments: {} }))
    const path = answer.projectPath ?? answer.project?.path
    if (path && realpathSync(resolve(path)) !== root) throw new Error('Unexpected editor')
    info[name] = answer
  }
  const scenes = JSON.stringify(info.scene_list_open)
  if (!scenes.includes('Table.unity')) throw new Error('Open Assets/Scenes/Table.unity first')
  const summary = { server: hello.serverInfo.name, protocol: hello.protocolVersion, tools, scene: 'Assets/Scenes/Table.unity' }
  console.log(JSON.stringify(summary, null, 2))
} catch (err) {
  console.error(err.message)
  process.exitCode = 1
} finally {
  child.stdin.end()
  lines.close()
  setTimeout(() => { if (child.exitCode === null) child.kill() }, 1500).unref()
}
