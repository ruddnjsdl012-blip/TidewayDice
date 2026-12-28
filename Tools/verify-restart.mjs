// 브라우저 프로세스를 완전히 닫은 후에도 주사위, 정산 결과와 다음 턴이 보존되는지 확인한다.
import assert from 'node:assert/strict'
import { existsSync, mkdirSync, mkdtempSync, writeFileSync } from 'node:fs'
import { join, resolve } from 'node:path'
import { fileURLToPath, pathToFileURL } from 'node:url'
import { chromium } from '../LocalOnly/node_modules/playwright-core/index.mjs'

const root = fileURLToPath(new URL('..', import.meta.url))
const executablePath = [process.env.TIDEWAY_BROWSER, 'C:/Program Files/Google/Chrome/Application/chrome.exe',
  'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'].find(p => p && existsSync(p))
if (!executablePath) throw Error('Set TIDEWAY_BROWSER to a Chromium based browser executable')
const target = resolve(process.env.TIDEWAY_HTML || join(root, 'Builds/TidewayDice-Web.html'))
const url = pathToFileURL(target).href
mkdirSync(join(root, 'LocalOnly'), { recursive: true })
const output = mkdtempSync(join(root, 'LocalOnly', 'restart-'))
const profile = join(output, 'profile')
const report = { offline: true, launches: 0 }
const errors = []
console.log('Reports', output)

// 매 실행에서만 쓰는 빈 프로필로 시작한다. 사용자의 브라우저와 세이브는 열지 않는다.
async function session(check) {
  const context = await chromium.launchPersistentContext(profile, {
    executablePath, headless: true, viewport: { width: 1440, height: 900 },
    args: ['--use-angle=swiftshader', '--disable-background-timer-throttling']
  })
  report.launches++
  try {
    report.browser = context.browser().version()
    await context.setOffline(true)
    const page = context.pages()[0] || await context.newPage()
    page.on('pageerror', err => errors.push(err.message))
    page.on('console', msg => {
      if (msg.type() === 'error' || /Exception:|shader error/i.test(msg.text())) errors.push(msg.text().slice(0, 300))
    })
    page.on('request', request => {
      if (!/^(blob:|data:|file:)/.test(request.url())) errors.push('Unexpected external request')
    })
    await page.addInitScript(() => {
      window.addEventListener('tideway:screen', event => { window.lastTable = event.detail })
    })
    async function expect(view) {
      await page.waitForFunction(name => window.lastTable?.view === name &&
        document.querySelector('#welcome')?.hidden, view, { timeout: view === 'Home' ? 120000 : 20000 })
      await page.waitForTimeout(420)
      const state = await page.evaluate(() => window.lastTable)
      assert.equal(state.view, view)
      console.log(report.launches, view, state.turn, state.chips)
      return state
    }
    async function press(key) {
      await page.keyboard.press(key, { delay: 105 })
      await page.waitForTimeout(160)
    }
    async function snapshot(label) {
      const r = await page.locator('#table').boundingBox()
      // 고정된 주사위 세 개와 공개 눈, 합계, 배당 카드 및 판돈을 실제 렌더링에서 비교한다.
      const clip = { x: r.x + r.width * .05, y: r.y + r.height * .14,
        width: r.width * .9, height: r.height * .77 }
      return page.screenshot({ clip, path: join(output, label + '.png') })
    }
    await page.goto(url, { waitUntil: 'load', timeout: 180000 })
    await expect('Home')
    await check({ expect, press, snapshot, page })
    assert.deepEqual(errors, [])
  } finally {
    await context.close()
  }
}

// 다른 프로세스에서 같은 글자를 그릴 때 가장자리 색이 8비트 한 단계 달라질 수 있다.
// PNG 압축 결과가 아닌 실제 픽셀을 비교한다. 모든 채널의 최대 차이를 기록한다.
async function compare(page, first, second) {
  return page.evaluate(async urls => {
    const [a, b] = await Promise.all(urls.map(async url => {
      const bitmap = await createImageBitmap(await (await fetch(url)).blob())
      const target = document.createElement('canvas')
      target.width = bitmap.width
      target.height = bitmap.height
      const drawing = target.getContext('2d')
      drawing.drawImage(bitmap, 0, 0)
      bitmap.close()
      return drawing.getImageData(0, 0, target.width, target.height)
    }))
    if (a.width !== b.width || a.height !== b.height) throw Error('Different viewports')
    let changedChannels = 0
    let maxDifference = 0
    for (let i = 0; i < a.data.length; ++i) {
      const delta = Math.abs(a.data[i] - b.data[i])
      if (delta > 0) changedChannels++
      maxDifference = Math.max(maxDifference, delta)
    }
    return { width: a.width, height: a.height, changedChannels, maxDifference }
  }, [first, second].map(bytes => 'data:image/png;base64,' + bytes.toString('base64')))
}

let before, revealed, settled
await session(async ({ expect, press, snapshot, page }) => {
  await press('Space')
  await expect('Chart')
  await press('1')
  await expect('Bet')
  await press('2')
  await press('ArrowRight')
  const closed = await snapshot('hidden')
  await press('Space')
  revealed = await expect('Reveal')
  assert.equal(revealed.turn, 0)
  assert.equal(revealed.chips, 60)
  before = await snapshot('before')
  report.hiddenVsShown = await compare(page, closed, before)
  assert.ok(report.hiddenVsShown.maxDifference > 1, 'Control failed to detect revealed dice')
})
await session(async ({ expect, press, snapshot, page }) => {
  await press('Space')
  assert.deepEqual(await expect('Reveal'), revealed)
  const after = await snapshot('after')
  report.beforeVsRestored = await compare(page, before, after)
  assert.ok(report.beforeVsRestored.maxDifference <= 1, 'Restored dice table differs from the original')
  await press('Space')
  await page.waitForFunction(() => ['Bet', 'Outfit'].includes(window.lastTable?.view), undefined, { timeout: 20000 })
  settled = await expect(await page.evaluate(() => window.lastTable.view))
  assert.equal(settled.turn, 1)
  assert.ok([40, 100].includes(settled.chips), 'Wrong result for a 20-chip Beacon bet')
  await page.waitForTimeout(850)
})
await session(async ({ expect, press }) => {
  await press('Space')
  assert.deepEqual(await expect(settled.view), settled)
  report.settledOnce = true
  report.turnAfterRestart = settled.turn
})
report.errors = errors.length
writeFileSync(join(output, 'restart.json'), JSON.stringify(report, null, 2) + '\n')
console.log('TIDEWAY_RESTART_OK', JSON.stringify(report))
