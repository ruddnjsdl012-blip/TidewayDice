import { readFileSync } from 'node:fs'
import test from 'node:test'
import assert from 'node:assert/strict'
import { summarize } from './feedback.mjs'

const csv = readFileSync(new URL('../Docs/QA/simulated-turns.csv', import.meta.url), 'utf8').trim()
test('한 항해의 난이도 응답을 판마다 중복 집계하지 않는다', () => {
  const data = summarize(csv, 'qa')
  assert.equal(data.runs, 3)
  assert.equal(data.turns, 30)
  assert.equal(data.arrived, 2)
  assert.equal(data.answered, 1)
  assert.deepEqual(data.difficulty1To5, [0, 0, 1, 0, 0])
  assert.equal(data.steered, 5)
  assert.equal(data.failedFirst, 1)
  assert.ok(!JSON.stringify(data).includes('287054'))
})
test('같은 파일을 사람의 의견으로 재분류하지 않는다', () => {
  assert.throws(() => summarize(csv, 'local-export'), /--qa/)
})
test('중복 판, 잘못된 잔액, 변경된 경우의 수를 걸러낸다', () => {
  assert.throws(() => summarize(csv + '\n' + csv.split('\n').at(-1), 'qa'), /CSV row/)
  assert.throws(() => summarize(csv.replace('43,103', '43,999'), 'qa'), /CSV row/)
  assert.throws(() => summarize(csv.replace('20,11,0,43', '20,36,0,43'), 'qa'), /CSV row/)
})
test('응답이 없는 파일에서 난이도를 0점으로 만들지 않는다', () => {
  const local = csv.replaceAll('287054,False,True,3,', '287054,False,True,0,')
  const data = summarize(local, 'local-export')
  assert.equal(data.answered, 0)
  assert.deepEqual(data.difficulty1To5, [0, 0, 0, 0, 0])
})

const extended = csv.split('\n')[0] + ',mode,initialBand,doubled,switched'
const switched = '2,2,287054,False,False,0,1,False,1,3,6,3,Flood,20,10,0,20,80,Showdown,Ebb,False,True'
const doubled = '2,2,287054,False,False,0,1,False,1,3,6,3,Beacon,20,11,0,-40,20,Showdown,Beacon,True,False'
test('혼합 일지에서 모드별 기록과 첫 선택, 최종 선택을 구분한다', () => {
  const classic = csv.split('\n')[1] + ',Classic,Beacon,False,False'
  const data = summarize([extended, classic, switched].join('\n'), 'qa')
  assert.equal(data.runs, 2)
  assert.equal(data.byMode.Classic.turns, 1)
  assert.equal(data.byMode.Showdown.runs, 1)
  assert.equal(data.byMode.Showdown.switched, 1)
  assert.equal(data.byMode.Showdown.initialChoices.Ebb, 1)
  assert.equal(data.byMode.Showdown.choices.Flood, 1)
  assert.equal(data.byMode.Showdown.steered, 0)
  assert.deepEqual(data.choices, { Ebb: 0, Beacon: 1, Flood: 1 })
  assert.equal(summarize(csv, 'qa').byMode, undefined)
})
test('더블은 기본 판돈 그대로 기록하고 보너스와 손실을 두 배로 계산한다', () => {
  const win = '2,1,287054,False,False,0,1,True,1,3,6,3,Flood,20,10,0,46,106,Showdown,Flood,True,False'
  const data = summarize([extended, doubled, win].join('\n'), 'qa')
  assert.equal(data.byMode.Showdown.doubled, 2)
  for (const invalid of [doubled.replace('-40,20', '-20,40'), win.replace('46,106', '23,83')])
    assert.throws(() => summarize(extended + '\n' + invalid, 'qa'), /CSV row/)
})
test('전환 조건과 더블·조타 중복 사용을 검사한다', () => {
  for (const invalid of [
    switched.replace('Showdown', 'Classic'), switched.replace('Showdown', 'Unknown'),
    switched.replace('Ebb,False,True', 'Ebb,True,True'), switched.replace('Ebb,False,True', 'Flood,False,True'),
    switched.replace('3,6,3,Flood', '3,3,6,Flood'),
    doubled.replace('11,0,-40,20', '11,-1,80,140'),
    doubled.replace('3,6,3,Beacon', '3,1,3,Beacon')
  ]) assert.throws(() => summarize(extended + '\n' + invalid, 'qa'), /CSV row/)
  const second = '2,2,287054,False,False,0,1,False,2,3,6,3,Beacon,10,11,0,-20,0,Showdown,Beacon,True,False'
  assert.throws(() => summarize([extended, doubled, second].join('\n'), 'qa'), /CSV row/)
  assert.throws(() => summarize([extended, switched, switched.replace('False,1,3', 'False,2,3').replace('20,80', '20,100')].join('\n'), 'qa'), /CSV row/)
})
