// Node 20+ / .NET 10. 의존성 설치와 시스템 설정 변경 없이 실행한다.
import { spawnSync } from 'node:child_process'
import { existsSync, mkdirSync, readdirSync, readFileSync, writeFileSync } from 'node:fs'
import { summarize } from './feedback.mjs'
import { join, resolve } from 'node:path'
import { fileURLToPath } from 'node:url'

const root = fileURLToPath(new URL('..', import.meta.url))
const out = join(root, 'LocalOnly', 'verify-' + Date.now())
const args = process.argv.slice(2)
const player = args.includes('--player')
const skip = args.includes('--skip-editor')
const editor = process.env.UNITY_EDITOR || 'C:/Program Files/Unity/Hub/Editor/6000.3.22f1/Editor/Unity.exe'
const custom = args.find(a => a.startsWith('--exe='))
const executable = resolve(root, custom ? custom.slice('--exe='.length) : 'Builds/Windows/TidewayDice.exe')
const summary = { runtime: process.version, rules: 2, balanceMatched: [], player: [] }

function assert(ok, why) { if (!ok) throw Error(why + ' | ' + out) }
function run(exe, argv, cwd = root, timeout = 900000) {
  const result = spawnSync(exe, argv, { cwd, windowsHide: true, stdio: 'inherit', timeout,
    env: { ...process.env, DOTNET_CLI_TELEMETRY_OPTOUT: '1', DOTNET_NOLOGO: '1' } })
  if (result.error) throw result.error
  assert(result.status === 0, 'Exit ' + result.status + ' from ' + exe)
}
function contents(path) { return readFileSync(path, 'utf8').replaceAll('\r\n', '\n').trim() }

mkdirSync(out, { recursive: true })
console.log('Reports', out)
run(process.execPath, ['--test', 'Tools/feedback.test.mjs'])
const expectedFeedback = JSON.parse(contents(join(root, 'Docs/QA/feedback.json')))
run('dotnet', ['run', '--project', 'Tools/Lab', '-c', 'Release', '--',
  'Assets/Resources/Rules/voyage.json', '20000', join(out, 'lab')])
for (const file of ['odds.csv', 'simulation.csv', 'checks.json']) {
  assert(contents(join(out, 'lab', file)) === contents(join(root, 'Docs/Lab/v2', file)), 'Drift ' + file)
  summary.balanceMatched.push(file)
}
if (!skip) {
  assert(!existsSync(join(root, 'Temp/UnityLockfile')), 'Open project. Run --skip-editor or use a closed copy')
  assert(existsSync(editor), 'Set UNITY_EDITOR to the 6000.3.22f1 executable')
  const batch = ['-batchmode', '-nographics', '-projectPath', root, '-buildTarget', 'Win64']
  const xml = join(out, 'tests.xml')
  run(editor, [...batch, '-runTests', '-testPlatform', 'EditMode', '-assemblyNames', 'Tideway.Tests',
    '-testResults', xml, '-logFile', join(out, 'editor.log')])
  const report = contents(xml)
  const head = report.match(/<test-run [^>]+>/)?.[0] || ''
  const cases = Array.from(report.matchAll(/<test-case [^>]+>/g), m => m[0])
  assert(head.includes('result="Passed"') && cases.length >= 23 &&
    cases.every(t => t.includes('result="Passed"')), 'Incomplete EditMode tests')
  summary.editMode = cases.map(t => t.match(/ name="([^"]+)"/)?.[1])
  console.log('EditMode passed', summary.editMode.length)
  if (player && !custom) {
    const log = join(out, 'build.log')
    run(editor, [...batch, '-executeMethod', 'Tideway.Editor.PlayerBuild.Windows', '-quit', '-logFile', log])
    const m = contents(log).match(/TIDEWAY_BUILD_OK bytes=(\d+) errors=(\d+) warnings=(\d+)/)
    assert(m && m[2] === '0' && m[3] === '0', 'Review build.log')
    summary.build = { target: 'Windows x64', bytes: +m[1], errors: +m[2], warnings: +m[3] }
  }
}
if (player) {
  for (const size of ['1600x900', '1280x960']) {
    const [width, height] = size.split('x')
    const cwd = join(out, size)
    mkdirSync(cwd)
    run(executable, ['-tidewayQA', '-screen-fullscreen', '0', '-screen-width', width, '-screen-height', height,
      '-force-d3d11', '-logFile', 'player.log'], cwd, 160000)
    const data = JSON.parse(contents(join(cwd, 'LocalOnly/PlayerQA/summary.json')))
    assert(data.isolated && data.errors === 0 && data.layout === 0 && data.screens >= 16 &&
      data.clicks >= 160 && data.runs === 3 && data.wins === 2 && data.end === 'Home' &&
      data.width === +width && data.height === +height, 'Review player ' + size)
    const dir = join(cwd, 'LocalOnly/PlayerQA')
    const exports = readdirSync(dir).filter(name => /^tideway-.*\.csv$/.test(name))
    assert(exports.length === 1, 'Expected one export')
    const turns = contents(join(dir, exports[0]))
    assert(turns === contents(join(root, 'Docs/QA/simulated-turns.csv')), 'Changed player turns')
    const feedback = summarize(turns, 'qa')
    assert(JSON.stringify(expectedFeedback) === JSON.stringify(feedback), 'Changed feedback statistics')
    summary.feedback = feedback
    summary.player.push(data)
    console.log(size, data.clicks, 'clicks', data.screens, 'screens')
  }
}
writeFileSync(join(out, 'verified.json'), JSON.stringify(summary, null, 2) + '\n')
console.log('TIDEWAY_VERIFY_OK', out)
