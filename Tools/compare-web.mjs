// node Tools/compare-web.mjs <두 번째 단일 HTML 파일> [첫 번째 단일 HTML 파일]
// Unity 빌드를 다시 만들었을 때 압축 포장과 빌드 식별자 외에 달라진 곳을 감지한다.
import { readFileSync } from 'node:fs'
import { gunzipSync } from 'node:zlib'
import { createHash } from 'node:crypto'
import assert from 'node:assert/strict'

function unpack(filename) {
  const bytes = readFileSync(filename)
  const parts = {}
  const pattern = /(<script type="application\/octet-stream" data-build="([a-z]+)">)([A-Za-z0-9+/=]+)<\/script>/g
  const page = bytes.toString('utf8').replace(pattern, (_, tag, key, base64) => {
    assert.ok(!Object.hasOwn(parts, key), 'Duplicate file ' + key)
    const packed = Buffer.from(base64, 'base64')
    parts[key] = key === 'loader' ? packed : gunzipSync(packed)
    return tag + '</script>'
  })
  assert.deepEqual(Object.keys(parts).sort(), ['data', 'framework', 'loader', 'wasm'])
  return { parts, page, bytes: bytes.length, sha256: createHash('sha256').update(bytes).digest('hex') }
}

function withoutBuildId(input) {
  assert.equal(input.toString('ascii', 0, 16), 'UnityWebData1.0\0')
  const headerEnd = input.readUInt32LE(16)
  assert.ok(headerEnd <= input.length)
  let position = 20
  let field = null
  while (position < headerEnd) {
    const offset = input.readUInt32LE(position)
    const size = input.readUInt32LE(position + 4)
    const nameSize = input.readUInt32LE(position + 8)
    position += 12
    assert.ok(position + nameSize <= headerEnd && offset >= headerEnd && offset + size <= input.length)
    const name = input.toString('utf8', position, position + nameSize)
    position += nameSize
    if (name !== 'boot.config') continue
    assert.equal(field, null)
    const text = input.toString('latin1', offset, offset + size)
    const match = /^build-guid=([a-f0-9]{32})\r?$/m.exec(text)
    assert.ok(match, 'Missing boot.config build-guid')
    field = offset + match.index + 'build-guid='.length
  }
  assert.notEqual(field, null)
  const copy = Buffer.from(input)
  copy.fill(0, field, field + 32)
  return copy
}

if (!process.argv[2]) throw Error('Specify the new TidewayDice-Web.html as the first argument')
const original = unpack(process.argv[3] || new URL('../Builds/TidewayDice-Web.html', import.meta.url))
const rebuilt = unpack(process.argv[2])
assert.ok(original.page === rebuilt.page, 'HTML, cover art, CSS, JS or notices changed')
const summary = x => ({ bytes: x.bytes, sha256: x.sha256 })
const report = { original: summary(original), rebuilt: summary(rebuilt), samePage: true, files: {} }
for (const name of ['loader', 'framework', 'wasm', 'data']) {
  const first = original.parts[name]
  const second = rebuilt.parts[name]
  const identical = first.equals(second)
  if (!identical) {
    assert.equal(name, 'data', 'Executable changed in ' + name)
    assert.ok(withoutBuildId(first).equals(withoutBuildId(second)), 'Changed game data beyond boot.config build-guid')
  }
  report.files[name] = { bytes: first.length, comparison: identical ? 'identical' : 'only-boot.config-build-guid' }
}
console.log(JSON.stringify(report, null, 2))
