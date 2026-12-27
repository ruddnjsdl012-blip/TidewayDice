// 공개 QA 표본과 참여자 동의로 받은 로컬 CSV를 분리한다. 한 번에 한 기기의 최근 내보내기 한 파일만 받는다.
import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { pathToFileURL } from 'node:url'

const read = file => readFileSync(file, 'utf8').replace(/^\uFEFF/, '').replaceAll('\r\n', '\n').trim()
const rules = JSON.parse(read(new URL('../Assets/Resources/Rules/voyage.json', import.meta.url)))
const sample = read(new URL('../Docs/QA/simulated-turns.csv', import.meta.url))
const header = 'revision,run,seed,daily,arrived,rating,port,outer,roll,red,left,right,band,stake,hitCases,adjust,delta,balance'
const band = sum => sum < 10 ? 'Ebb' : sum < 12 ? 'Beacon' : 'Flood'
const pct = (n, count) => count > 0 ? Number((100 * n / count).toFixed(2)) : null
function validate(condition, message) { if (!condition) throw Error(message) }

export function summarize(text, source) {
  text = text.replace(/^\uFEFF/, '').replaceAll('\r\n', '\n').trim()
  validate(source === 'qa' || source === 'local-export', 'Specify qa or local-export')
  validate(source !== 'local-export' || text !== sample, 'Use --qa for the automated example')
  const [first, ...lines] = text.split('\n')
  validate(first === header && lines.length > 0 && lines.length <= 12 * 18, 'Unexpected CSV header or row count')
  const keys = header.split(',')
  const runs = new Map()
  const choices = { Ebb: 0, Beacon: 0, Flood: 0 }
  let steered = 0, outer = 0
  for (const [index, line] of lines.entries()) {
    const values = line.split(',')
    const check = ok => validate(ok, 'Check CSV row ' + (index + 2))
    check(values.length === keys.length)
    const row = Object.fromEntries(keys.map((k, i) => {
      if (k === 'band') return [k, values[i]]
      if (['daily', 'arrived', 'outer'].includes(k)) {
        check(['True', 'False'].includes(values[i]))
        return [k, values[i] === 'True']
      }
      check(/^-?\d+$/.test(values[i]) && Number.isSafeInteger(Number(values[i])))
      return [k, Number(values[i])]
    }))
    check(row.revision === rules.revision && row.run > 0 && row.seed > 0 && row.rating >= 0 && row.rating <= 5)
    check(row.port >= 1 && row.port <= 3 && row.roll >= 1 && row.roll <= rules.ports[row.port - 1].turns)
    check([row.red, row.left, row.right].every(v => v >= 1 && v <= 6))
    check(rules.stakes.includes(row.stake) && Object.hasOwn(choices, row.band))
    let hits = 0
    for (let b = 1; b <= 6; ++b)
      for (let c = 1; c <= 6; ++c) if (band(row.red + b + c) === row.band) ++hits
    check(hits === row.hitCases)
    const sum = row.red + row.left + row.right
    check(Math.abs(row.adjust) <= 1)
    if (row.adjust) check(band(sum) !== row.band && band(sum + row.adjust) === row.band)
    const win = band(sum + row.adjust) === row.band
    check(win ? row.delta > 0 : row.delta === -row.stake || row.delta === rules.refund - row.stake)

    const prev = runs.get(row.run)
    if (!prev) check(row.port === 1 && row.roll === 1)
    else {
      check(['daily', 'arrived', 'rating', 'seed'].every(k => prev[k] === row[k]))
      if (row.port === prev.port) check(row.roll === prev.roll + 1 && row.outer === prev.outer)
      else check(row.port > prev.port && row.roll === 1)
    }
    const balance = prev ? prev.balance : rules.start
    check(balance >= row.stake && row.balance === balance + row.delta)
    runs.set(row.run, row)
    choices[row.band]++
    if (row.adjust) steered++
    if (row.outer) outer++
  }
  const journeys = [...runs.values()]
  validate(journeys.length <= 12, 'Only one recent export per device is supported')
  const ratings = [0, 0, 0, 0, 0]
  for (const run of journeys) if (run.rating) ratings[run.rating - 1]++
  const count = journeys.length
  const arrived = journeys.filter(r => r.arrived).length
  const failedFirst = journeys.filter(r => !r.arrived && r.port === 1).length
  return {
    source, revision: rules.revision, runs: count, arrived, clearPct: pct(arrived, count),
    failedFirst, turns: lines.length, meanTurns: Number((lines.length / count).toFixed(2)),
    steered, steerPct: pct(steered, lines.length), outerTurns: outer, choices,
    answered: ratings.reduce((a, b) => a + b), difficulty1To5: ratings
  }
}

if (process.argv[1] && pathToFileURL(resolve(process.argv[1])).href === import.meta.url) {
  const [flag, path, ...extra] = process.argv.slice(2)
  if (flag === '--qa' && !path) console.log(JSON.stringify(summarize(sample, 'qa'), null, 2))
  else if (flag === '--local-export' && path && !extra.length)
    console.log(JSON.stringify(summarize(read(path), 'local-export'), null, 2))
  else throw Error('node Tools/feedback.mjs --qa | --local-export <one-file.csv>')
}
