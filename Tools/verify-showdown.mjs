// npm install --prefix LocalOnly --ignore-scripts --no-save playwright-core
// node Tools/verify-showdown.mjs [--viewport=1600x900] [--touch] [--offline]
// TIDEWAY_HTML에 공개 주소 또는 로컬 단일 HTML 경로를 지정하면 테스트 서버를 열지 않는다.
import assert from 'node:assert/strict'
import { existsSync, mkdirSync, writeFileSync } from 'node:fs'
import { join, resolve } from 'node:path'
import { fileURLToPath, pathToFileURL } from 'node:url'
import { chromium } from '../LocalOnly/node_modules/playwright-core/index.mjs'
import { serve } from './web-server.mjs'

const root = fileURLToPath(new URL('..', import.meta.url))
const touch = process.argv.includes('--touch')
const size = process.argv.find(a => a.startsWith('--viewport='))?.slice(11) ||
  process.env.TIDEWAY_VIEWPORT || (touch ? '844x390' : '1652x1100')
assert.match(size, /^\d{3,4}x\d{3,4}$/)
const [width, height] = size.split('x').map(Number)
const viewport = { width, height }
const html = process.env.TIDEWAY_HTML ||
  (process.argv.includes('--offline') ? resolve(root, 'Builds/TidewayDice-Web.html') : '')
const output = join(root, 'LocalOnly', 'showdown-' + size + '-' + Date.now())
mkdirSync(output, { recursive: true })
console.log('Reports', output)

const executablePath = [process.env.TIDEWAY_BROWSER, 'C:/Program Files/Google/Chrome/Application/chrome.exe',
  'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'].find(p => p && existsSync(p))
if (!executablePath) throw Error('TIDEWAY_BROWSER에 Chromium 브라우저 실행 파일을 지정하세요.')
const browser = await chromium.launch({ executablePath, headless: true,
  args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--disable-background-timer-throttling'] })
let local, page
const errors = [], warnings = []
const report = { browser: browser.version(), viewport, touch, screenshots: [], branches: [], errors }
try {
  if (!html) local = await serve()
  const source = !html ? new URL(local.address) :
    /^(https?:|file:)\/\//i.test(html) ? new URL(html) : pathToFileURL(resolve(html))
  source.searchParams.delete('practice')
  const demo = new URL(source)
  demo.searchParams.set('practice', '2')
  report.mode = local ? 'static' : source.protocol === 'file:' ? 'single' : 'remote'
  // 임시 컨텍스트 하나에서 연습 항해를 반복한 뒤 일반 항해의 저장 상태가 깨끗한지 확인한다.
  const context = await browser.newContext({ viewport, hasTouch: touch, isMobile: touch, deviceScaleFactor: touch ? 2 : 1 })
  if (report.mode === 'single') await context.setOffline(true)
  page = await context.newPage()
  const canvas = page.locator('#table')
  await page.addInitScript(() => {
    window.gameHistory = []
    window.addEventListener('tideway:screen', e => window.gameHistory.push(e.detail))
  })
  page.on('pageerror', err => errors.push(err.message))
  page.on('dialog', async dialog => { errors.push(dialog.message().slice(0, 300)); await dialog.dismiss() })
  page.on('console', msg => {
    const line = msg.text().slice(0, 800)
    if (msg.type() === 'warning') warnings.push(line)
    if (msg.type() === 'error' || /Exception:|shader error/i.test(line)) errors.push(line)
  })
  page.on('request', req => {
    const url = new URL(req.url())
    if (!['blob:', 'data:'].includes(url.protocol) && url.origin !== source.origin)
      errors.push('예상하지 못한 외부 요청 ' + url.origin)
  })

  async function expectView(view, chips, turn, timeout = 20000) {
    await page.waitForFunction(({ view, chips, turn }) => {
      const state = window.gameHistory.at(-1)
      return document.getElementById('table').dataset.view === 'Error' ||
        (document.getElementById('welcome').hidden && state?.view === view &&
          state.chips === chips && state.turn === turn)
    }, { view, chips, turn }, { timeout })
    // 화면 전환 이벤트가 발생한 프레임의 Unity 입력 잠금이 풀릴 때까지 기다린다.
    await page.waitForTimeout(190)
    const state = await page.evaluate(() => window.gameHistory.at(-1))
    assert.deepEqual([state?.view, state?.chips, state?.turn], [view, chips, turn])
    console.log(view, chips, turn)
  }
  async function capture(name) {
    const clip = await canvas.boundingBox()
    assert.ok(clip && clip.width > 0 && clip.height > 0)
    await page.screenshot({ path: join(output, name + '.png'), clip })
    report.screenshots.push(name)
  }
  async function click(x, y) {
    const rect = await canvas.boundingBox()
    const a = rect.x + rect.width * x / 1600, b = rect.y + rect.height * y / 900
    if (touch) await page.touchscreen.tap(a, b)
    else {
      await page.mouse.move(a, b)
      await page.waitForTimeout(115)
      await page.mouse.click(a, b, { delay: 160 })
    }
  }
  async function requireBand() {
    await canvas.focus()
    const n = await page.evaluate(() => window.gameHistory.length)
    await page.keyboard.press('Space', { delay: 130 })
    await page.waitForTimeout(950)
    const steps = await page.evaluate(i => window.gameHistory.slice(i - 1), n)
    assert.ok(steps.every(s => s.view === 'Bet' && s.turn === 0 && s.chips === 60),
      '구간 선택 전 Space로 굴림이 실행되었습니다.')
  }

  for (const [choice, x, chips, shot] of [
    ['keep', 330, 100, '03-keep'], ['switch', 800, 80, '05-switch'], ['double', 1270, 20, '07-double']
  ]) {
    if (choice === 'keep') await page.goto(demo.href, { waitUntil: 'load', timeout: 180000 })
    else await page.reload({ waitUntil: 'load', timeout: 180000 })
    await expectView('Bet', 60, 0, 150000)
    if (choice === 'keep') await capture('01-bet')
    await click(1240, 745)
    await expectView('Fork', 60, 0)
    if (choice === 'keep') await capture('02-fork')
    await click(x, 735)
    await expectView('Reveal', 60, 0)
    await capture(shot)
    if (choice === 'keep') {
      // 조타 가능한 판만 정산을 보류한다. 자동 정산 시간 뒤에도 사용자가 선택할 수 있어야 한다.
      await page.waitForTimeout(1700)
      assert.equal(await canvas.getAttribute('data-view'), 'Reveal')
      await click(1260, 745)
      await expectView('Outfit', chips, 1)
      await capture('04-outfit')
    } else {
      // 포인터, 키 입력 없이 정산되어야 하며 한 판만 소비한다.
      await expectView('Bet', chips, 1)
      await capture(choice === 'switch' ? '06-after-switch' : '08-after-double')
    }
    const history = await page.evaluate(() => window.gameHistory)
    assert.ok(history.every(s => s.turn <= 1 && (s.turn === 0 ? s.chips === 60 : s.chips === chips)))
    report.branches.push({ choice, chips, history })
  }

  await page.goto(source.href, { waitUntil: 'load', timeout: 180000 })
  await expectView('Home', 0, 0, 150000)
  await capture('09-home')
  await click(334, 570)
  await expectView('Chart', 60, 0)
  await click(460, 615)
  await expectView('Bet', 60, 0)
  await requireBand()
  report.blockedUnselectedRoll = true
  await capture('10-select-band')
  // 연습을 벗어난 실제 항해 한 번을 기록한다. 새 프로필에서만 이어하기를 시험한다.
  if (!touch) {
    const key = async k => {
      await page.keyboard.press(k, { delay: 170 })
      await page.waitForTimeout(220)
    }
    const latest = () => page.evaluate(() => window.gameHistory.at(-1))
    const waitForNext = async (before, turn) => {
      await page.waitForFunction(({before,turn}) => {
        const s = window.gameHistory.at(-1)
        return s && s.view !== 'Rolling' && (before !== s.view || s.turn !== turn)
      }, {before,turn}, {timeout:30000})
      await page.waitForTimeout(220)
      return latest()
    }
    let state = await latest()
    const seen = report.voyage = []
    for (let i = 0; i < 75; i++) {
      seen.push(state)
      const {view,turn,chips} = state
      assert.ok(chips >= 0 && turn <= 18)
      if (view === 'Arrived' || view === 'Stranded') break
      if (!report.resumed && (view === 'Fork' || (view === 'Bet' && turn >= 2))) {
        await page.waitForTimeout(1100)
        await page.reload({waitUntil:'load', timeout:180000})
        await expectView('Home',0,0,150000)
        await key('Space')
        await expectView(view,chips,turn)
        assert.deepEqual(await latest(),state)
        report.resumed = state
      }
      if (view === 'Bet') {
        await key('2')
        await key('ArrowRight')
        await key('Space')
      } else if (view === 'Fork') await key('2')
      else if (view === 'Chart' || view === 'Outfit') await key('1')
      else if (view === 'Reveal') {
        if (state.hint === 7) await key('r')
        else assert.equal(state.hint,5)
      } else throw Error(view)
      const next = await waitForNext(view,turn)
      assert.equal(next.turn,turn + (view === 'Reveal' ? 1 : 0))
      state = next
    }
    assert.ok(report.resumed && ['Arrived','Stranded'].includes(state.view))
    console.log('Resume',report.resumed.view,'Finish',state.view,state.turn,state.chips)
    await capture('11-end')
  }
  assert.deepEqual(errors, [])
  report.passed = true
  console.log('TIDEWAY_SHOWDOWN_OK', report.mode, size, report.screenshots.length, 'screens')
} catch (error) {
  report.passed = false
  report.failure = error.message
  if (page && !page.isClosed()) {
    report.last = await page.evaluate(() => window.gameHistory?.slice(-8)).catch(() => [])
    console.error('LAST', report.last)
    await page.screenshot({ path: join(output, 'failure.png') }).catch(() => {})
  }
  console.error(errors.slice(-4))
  throw error
} finally {
  writeFileSync(join(output, 'showdown.json'), JSON.stringify(report, null, 2) + '\n')
  writeFileSync(join(output, 'browser.log'), [...warnings, ...errors].join('\n'))
  if (local) local.server.close()
  await browser.close()
}
