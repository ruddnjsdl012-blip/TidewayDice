// Unity Web 출력에서 정적 호스팅용 폴더와 로컬에서 직접 열 수 있는 단일 HTML을 만든다.
import { readFileSync, mkdirSync, readdirSync, writeFileSync, copyFileSync, statSync } from 'node:fs'
import { join, resolve } from 'node:path'
import { fileURLToPath } from 'node:url'

const root = fileURLToPath(new URL('..', import.meta.url))
const src = resolve(root, 'Builds/WebPlayer/Build')
const dest = resolve(root, 'Builds/Web')
const files = {}
const read = path => readFileSync(join(root, path), 'utf8')
const data = (path, type) => 'data:' + type + ';base64,' + readFileSync(join(root, path)).toString('base64')
const icon = data('Web/compass.svg', 'image/svg+xml')
const cover = data('Assets/Resources/Art/Nightliner.png', 'image/png')
const sheet = read('Web/table.css')
const js = read('Web/table.js')
const template = read('Web/index.html').replaceAll('__ICON__', icon)
  .replace('/*TIDEWAY_CSS*/', () => sheet)
  .replace('/*TIDEWAY_SCRIPT*/', () => js)
mkdirSync(join(dest, 'Build'), { recursive: true })
mkdirSync(join(dest, 'Licenses'), { recursive: true })
const binaries = []
for (const [key, ext] of Object.entries({ loader: '.loader.js', wasm: '.wasm.unityweb',
  framework: '.framework.js.unityweb', data: '.data.unityweb' })) {
  const hits = readdirSync(src).filter(n => n.endsWith(ext))
  if (hits.length !== 1 || !/^[a-z0-9_.-]+$/i.test(hits[0])) throw Error('Check web files for ' + ext)
  const file = hits[0]
  files[key] = 'Build/' + file
  copyFileSync(join(src, file), join(dest, files[key]))
  const content = readFileSync(join(src, file)).toString('base64')
  binaries.push('<script type="application/octet-stream" data-build="' + key + '">' + content + '</script>')
}
const notices = []
for (const file of ['IBMPlexSansKR-OFL.txt', 'Limelight-OFL.txt']) {
  copyFileSync(join(root, 'ThirdParty', file), join(dest, 'Licenses', file))
  notices.push(read('ThirdParty/' + file))
}
const config = '<script type="application/json" id="build-files">' + JSON.stringify(files) + '</script>'
const notice = '<script type="text/plain" id="font-licenses">' + notices.join('\n\n') + '</script>'
copyFileSync(join(root, 'Assets/Resources/Art/Nightliner.png'), join(dest, 'Nightliner.png'))
const render = (image, scripts) => template.replace('__COVER__', image)
  .replace('<!--TIDEWAY_CONFIG-->', () => [config, ...scripts, notice].join('\n'))
writeFileSync(join(dest, 'index.html'), render('Nightliner.png', []))
writeFileSync(join(dest, '.nojekyll'), '')
const single = join(root, 'Builds/TidewayDice-Web.html')
writeFileSync(single, render(cover, binaries))
console.log('Static files', Object.values(files).map(n => [n, statSync(join(dest, n)).size]))
console.log('Portable HTML bytes', statSync(single).size)
