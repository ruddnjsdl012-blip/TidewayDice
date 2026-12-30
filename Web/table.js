(() => {
  'use strict'
  const el = id => document.getElementById(id)
  const tutorial = new URLSearchParams(location.search).get('practice')
  const practice = tutorial === '1' || tutorial === '2'
  const canvas = el('table')
  const frame = el('frame')
  const keys = ['F1', 'ArrowLeft', 'ArrowRight', ' ']
  const lookup = {
    Home: '승부 항해는 마지막 눈 앞에서 한 번 더 선택합니다. 기존 방식은 일반 항해로 즐기세요.',
    Chart: '내항의 목표가 더 낮아요. 외항은 적중할 때마다 3칩을 더 줍니다.',
    Bet: '숫자 1·2·3으로 구간, 좌우 키로 판돈을 고르고 Space로 굴리세요.',
    Rolling: '빨간 눈까지 포함한 세 주사위의 합으로 판정합니다.',
    Reveal: '정산을 누르세요. 한 칸 차이면 조타권으로 구제할 수 있습니다.',
    Rules: 'Space로 다음 설명을 보고, Esc로 닫으세요.',
    Options: '빠른 진행을 켜면 주사위 연출을 생략합니다.',
    Replace: '기존 항해가 남아 있습니다. 이어서 하려면 취소하세요.',
    Outfit: '장비 하나를 선택하세요. 장비는 이번 항해가 끝날 때까지 유지됩니다.',
    Log: '항해 기록을 선택하면 주사위와 정산 내역을 다시 볼 수 있습니다.',
    Detail: '정산한 손익과 매 판의 잔액을 비교해 보세요.',
    Arrived: '세 항구를 통과했습니다. 일지에서 방금 마친 항해를 복기해 보세요.',
    Stranded: '출항 화면에서 새 항해를 선택하면 다시 60칩으로 시작합니다.'
  }
  const hints = [
    '',
    '등대에 20칩이 선택됐어요. 주사위를 굴려 합이 10이나 11인지 확인하세요.',
    '시연을 따라 하려면 등대와 20칩을 누른 뒤 주사위를 굴리세요.',
    '그대로 정산하면 40칩, 조타하면 100칩이 됩니다. 조타로 첫 항구를 통과해 보세요.',
    '카드를 고르면 마지막 주사위를 굴립니다. 전환과 더블을 고른 판은 조타할 수 없어요.',
    '결과를 자동으로 정산합니다. 다음 판에서 구간을 다시 고르세요.',
    '빨간 눈을 보고 세 눈의 합을 예측하세요. 먼저 구간 하나를 고른 뒤 판돈을 정합니다.',
    '합을 한 칸 바꿔 살릴 수 있습니다. 조타하려면 R, 그대로 정산하려면 Space를 누르세요.'
  ]
  el(tutorial === '2' ? 'duel' : practice ? 'practice' : 'play').setAttribute('aria-current', 'page')
  if (practice) {
    el('message').textContent = tutorial === '2' ? '마지막 한 알, 어디에 걸까요?' : '조타권으로 첫 항구를 통과해 보세요.'
    el('hint').textContent = '연습 기록은 자유 항해와 분리되며, 새로고침하면 초기화됩니다.'
  }
  el('retry').addEventListener('click', () => location.reload())
  el('expand').addEventListener('click', async () => {
    try {
      if (document.fullscreenElement) await document.exitFullscreen()
      else await frame.requestFullscreen()
      canvas.focus()
    } catch {
      el('hint').textContent = '현재 브라우저에서 전체 화면을 사용할 수 없습니다.'
    }
  })
  if (!document.fullscreenEnabled) el('expand').hidden = true
  canvas.addEventListener('contextmenu', e => e.preventDefault())
  canvas.addEventListener('pointerdown', () => canvas.focus())
  canvas.addEventListener('keydown', event => {
    if (keys.includes(event.key)) event.preventDefault()
  })
  let shown = false
  let error = false
  let highest = 0
  window.addEventListener('tideway:screen', event => {
    const data = event.detail
    const hint = (data.view === 'Bet' || data.view === 'Reveal' || data.view === 'Fork') && hints[data.hint]
    el('hint').textContent = hint || lookup[data.view] || '세 항구를 차례로 지나면 완주합니다.'
    if (practice && !hint) {
      el('hint').textContent = '연습 · 기록은 새로고침 시 초기화됩니다. ' + el('hint').textContent
    }
    canvas.dataset.view = data.view
    if (!shown && !error) {
      shown = true
      requestAnimationFrame(() => requestAnimationFrame(() => {
        el('welcome').hidden = true
        canvas.focus()
      }))
    }
  })
  function fail(err) {
    if (error) return
    console.error('Tideway could not start', err)
    error = true
    el('welcome').hidden = false
    el('message').textContent = '게임을 불러오지 못했습니다.'
    el('percent').textContent = 'WebGL 2를 지원하는 최신 브라우저에서 다시 시도하세요.'
    el('load').hidden = true
    el('retry').hidden = false
    canvas.dataset.view = 'Error'
  }
  function progress(value) {
    highest = Math.max(highest, Math.min(100, Math.round(value * 100)))
    el('load').value = highest
    el('percent').textContent = highest >= 100 ? '테이블 준비 중' : '항해 준비 중　' + highest + '%'
  }
  async function urlFor(name, mime) {
    const source = document.querySelector('script[data-build="' + name + '"]')
    if (!source) return files[name] + '?v=1.2.0'
    const encoded = source.textContent.trim()
    const bytes = Uint8Array.fromBase64 ? Uint8Array.fromBase64(encoded) :
      Uint8Array.from(atob(encoded), char => char.charCodeAt(0))
    source.remove()
    let body = new Blob([bytes], { type: mime })
    if (bytes[0] === 31 && bytes[1] === 139 && 'DecompressionStream' in window) {
      const decompressed = body.stream().pipeThrough(new DecompressionStream('gzip'))
      body = new Blob([await new Response(decompressed).arrayBuffer()], { type: mime })
    }
    return URL.createObjectURL(body)
  }
  async function run() {
    const loaderUrl = await urlFor('loader', 'text/javascript')
    await new Promise((resolve, reject) => {
      const loader = document.createElement('script')
      loader.onload = resolve
      loader.onerror = () => reject(new Error('Loader unavailable'))
      loader.src = loaderUrl
      document.head.appendChild(loader)
    })
    const ratio = Math.min(2, window.devicePixelRatio || 1)
    const config = {
      dataUrl: await urlFor('data', 'application/octet-stream'),
      frameworkUrl: await urlFor('framework', 'text/javascript'),
      codeUrl: await urlFor('wasm', 'application/wasm'),
      companyName: 'Tideway', productName: 'Tideway Dice', productVersion: '1.2.0',
      streamingAssetsUrl: 'StreamingAssets', devicePixelRatio: ratio, autoSyncPersistentDataPath: true,
      showBanner: (message, type) => {
        if (type === 'error') fail(message)
        else console.warn(message)
      }
    }
    await createUnityInstance(canvas, config, progress)
    for (const path of [loaderUrl, config.dataUrl, config.frameworkUrl, config.codeUrl]) {
      if (path.startsWith('blob:')) URL.revokeObjectURL(path)
    }
  }
  const files = JSON.parse(el('build-files').textContent)
  run().catch(fail)
})()
