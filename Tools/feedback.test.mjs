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
