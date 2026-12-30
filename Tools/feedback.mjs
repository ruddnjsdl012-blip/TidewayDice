// 공개 QA 표본과 참여자 동의로 받은 로컬 CSV를 분리한다. 한 번에 한 기기의 최근 내보내기 한 파일만 받는다.
import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { pathToFileURL } from 'node:url'

const read = file => readFileSync(file, 'utf8').replace(/^\uFEFF/, '').replaceAll('\r\n', '\n').trim()
const rules = JSON.parse(read(new URL('../Assets/Resources/Rules/voyage.json', import.meta.url)))
const sample = read(new URL('../Docs/QA/simulated-turns.csv', import.meta.url))
const header = 'revision,run,seed,daily,arrived,rating,port,outer,roll,red,left,right,band,stake,hitCases,adjust,delta,balance'
const extendedHeader = header + ',mode,initialBand,doubled,switched'
const band = sum => sum < 10 ? 'Ebb' : sum < 12 ? 'Beacon' : 'Flood'
const bands = ['Ebb', 'Beacon', 'Flood']
const newChoices = () => ({ Ebb: 0, Beacon: 0, Flood: 0 })
const pct = (n, count) => count > 0 ? Number((100 * n / count).toFixed(2)) : null
function validate(condition, message) { if (!condition) throw Error(message) }

// 전환 시 원래 구간과 변경 구간을 이미 공개한 두 눈에 대해 비교한다.
function directHits(row, guess) {
  let hits = 0
  for (let c = 1; c <= 6; ++c) if (band(row.red + row.left + c) === guess) hits++
  return hits
}

function report(rows) {
  const runs = new Map(), choices = newChoices(), initialChoices = newChoices()
  let steered = 0, outer = 0, doubled = 0, switched = 0
  for (const row of rows) {
    runs.set(row.run, row)
    choices[row.band]++
    initialChoices[row.initialBand]++
    if (row.adjust) steered++
    if (row.outer) outer++
    if (row.doubled) doubled++
    if (row.switched) switched++
  }
  const journeys = [...runs.values()]
  const ratings = [0, 0, 0, 0, 0]
  for (const run of journeys) if (run.rating) ratings[run.rating - 1]++
  const count = journeys.length
  const arrived = journeys.filter(r => r.arrived).length
  const failedFirst = journeys.filter(r => !r.arrived && r.port === 1).length
  return {
    runs: count, arrived, clearPct: pct(arrived, count),
    failedFirst, turns: rows.length, meanTurns: Number((rows.length / count).toFixed(2)),
    steered, steerPct: pct(steered, rows.length), outerTurns: outer, choices,
    answered: ratings.reduce((a, b) => a + b), difficulty1To5: ratings,
    ...(rows[0].mode ? { initialChoices, doubled, switched } : {})
  }
}

export function summarize(text, source) {
  text = text.replace(/^\uFEFF/, '').replaceAll('\r\n', '\n').trim()
  validate(source === 'qa' || source === 'local-export', 'Specify qa or local-export')
  validate(source !== 'local-export' || text !== sample, 'Use --qa for the automated example')
  const [first, ...lines] = text.split('\n')
  const extended = first === extendedHeader
  validate((first === header || extended) && lines.length > 0 && lines.length <= 12 * 18, 'Unexpected CSV header or row count')
  const keys = first.split(',')
  const runs = new Map()
  const rows = []
  for (const [index, line] of lines.entries()) {
    const values = line.split(',')
    const check = ok => validate(ok, 'Check CSV row ' + (index + 2))
    check(values.length === keys.length)
    const row = Object.fromEntries(keys.map((k, i) => {
      if (['band', 'initialBand', 'mode'].includes(k)) return [k, values[i]]
      if (['daily', 'arrived', 'outer', 'doubled', 'switched'].includes(k)) {
        check(['True', 'False'].includes(values[i]))
        return [k, values[i] === 'True']
      }
      check(/^-?\d+$/.test(values[i]) && Number.isSafeInteger(Number(values[i])))
      return [k, Number(values[i])]
    }))
    check(row.revision === rules.revision && row.run > 0 && row.seed > 0 && row.rating >= 0 && row.rating <= 5)
    check(row.port >= 1 && row.port <= 3 && row.roll >= 1 && row.roll <= rules.ports[row.port - 1].turns)
    check([row.red, row.left, row.right].every(v => v >= 1 && v <= 6))
    check(rules.stakes.includes(row.stake) && bands.includes(row.band))
    if (extended) {
      check(['Classic', 'Showdown'].includes(row.mode) && bands.includes(row.initialBand))
      check(row.switched === (row.initialBand !== row.band))
      if (row.switched || row.doubled) check(row.mode === 'Showdown' && !row.adjust)
      if (row.switched) check(!row.doubled && directHits(row, row.band) >= directHits(row, row.initialBand) + 2)
      if (row.doubled) {
        const faces = directHits(row, row.band)
        check(faces >= 2 && faces <= 5)
      }
    } else row.initialBand = row.band
    let hits = 0
    for (let b = 1; b <= 6; ++b)
      for (let c = 1; c <= 6; ++c) if (band(row.red + b + c) === row.band) ++hits
    check(hits === row.hitCases)
    const sum = row.red + row.left + row.right
    check(Math.abs(row.adjust) <= 1)
    if (row.adjust) check(band(sum) !== row.band && band(sum + row.adjust) === row.band)
    const win = band(sum + row.adjust) === row.band
    const multiplier = row.doubled ? 2 : 1
    const change = row.delta / multiplier
    if (win) {
      // 일지에 장비명이 없으므로 보유 가능한 장비 보너스의 조합을 확인한다.
      const base = rules.profit[bands.indexOf(row.band)] * row.stake + (row.outer ? rules.outerBonus : 0)
      const beacon = row.port > 1 && row.band === 'Beacon' ? rules.beacon : 0
      const winch = row.port > 1 && row.stake === rules.stakes[2] ? rules.heavy : 0
      check([0, beacon, winch, row.port > 2 ? beacon + winch : 0].includes(change - base))
    } else check(change === -row.stake || (row.port > 1 && change === rules.refund - row.stake))

    const prev = runs.get(row.run)
    if (!prev) check(row.port === 1 && row.roll === 1)
    else {
      check(['daily', 'arrived', 'rating', 'seed', 'mode'].every(k => prev[k] === row[k]))
      if (row.port === prev.port) check(row.roll === prev.roll + 1 && row.outer === prev.outer)
      else check(row.port > prev.port && row.roll === 1)
    }
    const balance = prev ? prev.balance : rules.start
    check(balance >= row.stake * multiplier && row.balance === balance + row.delta)
    const samePort = prev && prev.port === row.port
    row.usedDouble = (samePort ? prev.usedDouble : 0) + (row.doubled ? 1 : 0)
    row.usedHelms = (samePort ? prev.usedHelms : 0) + (row.switched || row.adjust ? 1 : 0)
    check(row.usedDouble <= 1 && row.usedHelms <= rules.helm + (row.port > 1 ? 1 : 0))
    runs.set(row.run, row)
    rows.push(row)
  }
  validate(runs.size <= 12, 'Only one recent export per device is supported')
  const summary = { source, revision: rules.revision, ...report(rows) }
  if (extended) {
    summary.byMode = {}
    for (const mode of ['Classic', 'Showdown']) {
      const subset = rows.filter(row => row.mode === mode)
      if (subset.length) summary.byMode[mode] = report(subset)
    }
  }
  return summary
}

if (process.argv[1] && pathToFileURL(resolve(process.argv[1])).href === import.meta.url) {
  const [flag, path, ...extra] = process.argv.slice(2)
  if (flag === '--qa' && !path) console.log(JSON.stringify(summarize(sample, 'qa'), null, 2))
  else if (flag === '--local-export' && path && !extra.length)
    console.log(JSON.stringify(summarize(read(path), 'local-export'), null, 2))
  else throw Error('node Tools/feedback.mjs --qa | --local-export <one-file.csv>')
}
