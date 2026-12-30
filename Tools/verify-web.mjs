// npm install --prefix LocalOnly --ignore-scripts --no-save playwright-core
import assert from 'node:assert/strict'
import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs'
import { join, resolve } from 'node:path'
import { fileURLToPath, pathToFileURL } from 'node:url'
import { chromium } from '../LocalOnly/node_modules/playwright-core/index.mjs'
import { serve } from './web-server.mjs'
import { summarize } from './feedback.mjs'

const root = fileURLToPath(new URL('..', import.meta.url))
const offline = process.argv.includes('--offline')
const touch = process.argv.includes('--touch')
const mode = (offline ? 'single' : 'static') + (touch ? '-touch' : '')
const output = join(root, 'LocalOnly', 'web-' + mode + '-' + Date.now())
mkdirSync(output, { recursive: true })
console.log('Reports', output)
const executablePath = [process.env.TIDEWAY_BROWSER, 'C:/Program Files/Google/Chrome/Application/chrome.exe',
  'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'].find(p => p && existsSync(p))
if (!executablePath) throw Error('Set TIDEWAY_BROWSER to a Chromium based browser executable')
const browser = await chromium.launch({ executablePath, headless: true,
  args: ['--use-angle=swiftshader', '--disable-background-timer-throttling'] })
let local
const events = [], errors = []
const info = { mode, browser: browser.version(), screenshots: [], save: false, touches: 0, clicks: 0, keys: 0 }
let page
try {
  if (!offline) local = await serve()
  const file = process.env.TIDEWAY_HTML || resolve(root, 'Builds/TidewayDice-Web.html')
  const address = offline ? pathToFileURL(resolve(file)).href : local.address
  const viewport = touch ? { width: 844, height: 390 } : { width: 1440, height: 900 }
  const context = await browser.newContext({ viewport, hasTouch: touch, isMobile: touch,
    deviceScaleFactor: touch ? 2 : 1, acceptDownloads: true })
  if (offline) await context.setOffline(true)
  page = await context.newPage()
  await page.addInitScript(() => {
    window.gameHistory = []
    window.addEventListener('tideway:screen', e => { window.gameHistory.push(e.detail) })
  })
  page.on('console', msg => {
    const line = msg.text().slice(0, 800)
    if (['error', 'warning'].includes(msg.type())) events.push(msg.type() + ' ' + line)
    if (msg.type() === 'error' || /Exception:|shader error/i.test(line)) errors.push(line)
  })
  page.on('pageerror', err => errors.push(err.message))
  page.on('dialog', async dialog => { errors.push(dialog.message().slice(0, 200)); await dialog.dismiss() })
  page.on('request', r => {
    if (!['data:', 'blob:', 'file:', 'http://127.0.0.1:'].some(prefix => r.url().startsWith(prefix)))
      errors.push('Unexpected network request ' + r.url().slice(0, 100))
  })

  async function expectView(view, chips, timeout = 18000) {
    await page.waitForFunction(({ name, value }) => {
      const shot = window.gameHistory.at(-1)
      return document.querySelector('#table')?.dataset.view === 'Error' ||
        (document.getElementById('welcome')?.hidden && shot?.view === name &&
          (value === undefined || shot.chips === value))
    }, { name: view, value: chips }, { timeout })
    const state = await page.evaluate(() => window.gameHistory.at(-1))
    assert.equal(state?.view, view)
    if (chips !== undefined) assert.equal(state.chips, chips)
    await page.waitForTimeout(170)
    console.log(view, state.chips, state.turn)
  }
  async function capture(name) {
    await page.waitForTimeout(260)
    await page.screenshot({ path: join(output, name + '.png'), fullPage: true })
    info.screenshots.push(name)
  }
  async function open(practice) {
    await page.goto(address + (practice ? '?practice=1' : ''), { waitUntil: 'load', timeout: 180000 })
    await expectView(practice ? 'Bet' : 'Home', practice ? 60 : 0, 150000)
  }
  async function click(x, y) {
    const rect = await page.locator('#table').boundingBox()
    const a = rect.x + rect.width * x / 1600, b = rect.y + rect.height * y / 900
    if (touch) { await page.touchscreen.tap(a, b); info.touches++ }
    else { await page.mouse.click(a, b, { delay: 95 }); info.clicks++ }
  }
  async function press(key) {
    await page.keyboard.press(key, { delay: 105 })
    info.keys++
  }

  await open(true)
  info.viewport = viewport
  info.offline = offline
  assert.equal(await page.locator('#practice').getAttribute('aria-current'), 'page')
  assert.ok(await page.locator('#play').isVisible())
  await capture('01-practice')
  await click(1230, 745)
  await expectView('Reveal', 60)
  const tip = await page.locator('#hint').textContent()
  assert.ok(tip.includes('40칩') && tip.includes('100칩'))
  await capture('02-steer')
  await click(1260, 745)
  await expectView('Outfit', 100)
  await capture('03-outfit')
  if (!touch) {
    await click(273, 548)
    await expectView('Chart', 100)
    await press('1')
    await expectView('Bet', 100)
    // 287054번 항해를 열 판 완주한다. 매 판에서 실제 키와 버튼을 사용한다.
    for (const [index, amount] of [120, 140, 120, 140, 160, 185, 165, 210, 235].entries()) {
      if (index === 5) {
        await press('3')
        await expectView('Chart', 160)
        await press('1')
        await expectView('Bet', 160)
      }
      if ([6, 7].includes(index)) {
        await click(792, 560)
        await page.waitForTimeout(220)
      }
      await click(1240, 745)
      await expectView('Reveal')
      if (index === 0 || index === 3) await press('r')
      else await click(1240, 745)
      await expectView(index === 4 ? 'Outfit' : index === 8 ? 'Arrived' : 'Bet', amount)
    }
    await capture('04-arrival')
    await click(870, 675)
    await expectView('Log')
    const pending = page.waitForEvent('download', { timeout: 15000 })
    await click(1100, 726)
    const file = await pending
    assert.match(file.suggestedFilename(), /^tideway-practice-.+\.csv$/)
    const rows = readFileSync(await file.path(), 'utf8').trim()
    const expected = readFileSync(join(root, 'Docs/QA/simulated-turns.csv'), 'utf8').trim().split(/\r?\n/)
    const sample = [expected[0], ...expected.filter(v => v.includes(',287054,')).map(v =>
      v.replace('287054,False,True,3,', '287054,False,True,0,'))].join('\n')
    assert.equal(rows.replaceAll('\r', ''), sample)
    info.journal = summarize(rows, 'qa')
    await capture('05-journal')
    await open(false)
    await capture('06-home')
    await click(236, 665)
    await expectView('Chart', 60)
    await click(465, 615)
    await expectView('Bet', 60)
    await click(1240, 745)
    await expectView('Reveal', 60)
    await page.waitForTimeout(900)
    await page.locator('#practice').click()
    await expectView('Bet', 60, 120000)
    await page.locator('#play').click()
    await expectView('Home', 0, 120000)
    await capture('07-resume')
    await click(337, 565)
    await expectView('Reveal', 60)
    info.save = true
    await capture('08-restored')
    await press('F1')
    await expectView('Rules', 60)
    await press('Escape')
    await expectView('Reveal', 60)
    if (await page.locator('#expand').isVisible()) {
      await page.locator('#expand').click()
      await page.waitForFunction(() => Boolean(document.fullscreenElement), undefined, { timeout: 8000 })
      await page.evaluate(() => document.exitFullscreen())
      await expectView('Reveal', 60)
      info.fullscreen = true
    }
  } else {
    info.save = null
    await page.setViewportSize({ width: 390, height: 844 })
    await expectView('Outfit', 100)
    await capture('04-portrait')
    assert.ok(await page.locator('#portrait').isVisible())
    const notice = await page.locator('#portrait').boundingBox()
    const guide = await page.locator('#hint').boundingBox()
    assert.ok(notice.y >= guide.y + guide.height, 'Orientation notice overlaps game instructions')
    await page.locator('#play').tap()
    await expectView('Home', 0, 120000)
    await page.setViewportSize(viewport)
    await expectView('Home', 0)
    await capture('05-landscape')
    info.rotated = true
  }
  assert.deepEqual(errors, [])
  info.errors = errors.length
  writeFileSync(join(output, 'web.json'), JSON.stringify(info, null, 2) + '\n')
  console.log('TIDEWAY_WEB_VERIFY_OK', JSON.stringify(info))
} catch (error) {
  if (page && !page.isClosed()) {
    console.log('LAST', await page.evaluate(() => window.gameHistory?.slice(-3)).catch(() => []))
    await page.screenshot({ path: join(output, 'failure.png') }).catch(() => {})
  }
  console.error('Errors', errors.slice(-3), 'Events', events.slice(-3))
  throw error
} finally {
  writeFileSync(join(output, 'browser.log'), [...events, ...errors].join('\n'))
  if (local) local.server.close()
  await browser.close()
}
