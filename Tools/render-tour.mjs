// Usage: node Tools/render-tour.mjs LocalOnly/PlayerQA LocalOnly/TidewayDice.mp4
import { spawnSync } from 'node:child_process'
import { readFileSync, writeFileSync, readdirSync } from 'node:fs'
import { join, resolve } from 'node:path'
import { fileURLToPath } from 'node:url'

const root = fileURLToPath(new URL('..', import.meta.url))
const src = resolve(process.argv[2])
const out = resolve(process.argv[3])
const cues = readFileSync(join(src, 'cues.csv'), 'utf8').trim().split(/\r?\n/).slice(1)
if (cues.length !== 30 || readdirSync(join(src, 'Frames')).filter(p => p.endsWith('.jpg')).length !== 1152)
  throw new Error('Incomplete tour')
function readPcm(name) {
  const file = readFileSync(join(root, 'Assets/Resources/Audio', name + '.wav'))
  if (file.toString('ascii', 0, 4) !== 'RIFF' || file.readUInt16LE(20) !== 1 ||
      file.readUInt16LE(22) !== 2 || file.readUInt16LE(34) !== 16 || file.readUInt32LE(24) !== 48000)
    throw new Error('Expected stereo 48 kHz PCM16')
  const start = file.indexOf('data', 36)
  if (start < 0) throw new Error('No sample data')
  return new Int16Array(file.buffer, file.byteOffset + start + 8, file.readUInt32LE(start + 4) / 2)
}
const music = readPcm('Salon'), chip = readPcm('Chip'), roll = readPcm('Roll')
const mix = Float32Array.from(music, n => .69 * n)
function add(clip, offset, gain, rate = 1) {
  for (let i = 0; i * rate < clip.length / 2 && offset + i < mix.length / 2; ++i)
    for (let ch = 0; ch < 2; ++ch) mix[(offset + i) * 2 + ch] += gain * clip[Math.floor(i * rate) * 2 + ch]
}
for (const cue of cues) {
  const [frame, type] = cue.split(',')
  const offset = Number(frame) * 2000
  if (type === 'roll') add(roll, offset, .94)
  else if (type === 'gain') {
    add(chip, offset, .95, .90)
    add(chip, offset + 5760, .76, 1.15)
  } else add(chip, offset, .82)
}
let peak = 0
const samples = Int16Array.from(mix, (v, i) => {
  peak = Math.max(peak, Math.abs(v))
  return Math.round(v * Math.min(1, (mix.length - i) / 114000))
})
if (peak > 31500 || samples.length !== 48 * 96000) throw new Error('Check mix headroom or duration')
const pcm = join(src, 'mix.pcm')
writeFileSync(pcm, Buffer.from(samples.buffer))
const ffmpeg = process.env.FFMPEG || 'ffmpeg'
const result = spawnSync(ffmpeg, ['-nostdin', '-v', 'error', '-n', '-framerate', '24', '-i',
  join(src, 'Frames', '%04d.jpg'), '-f', 's16le', '-ar', '48000', '-ac', '2', '-i', pcm,
  '-vf', 'scale=in_range=full:out_range=tv:out_color_matrix=bt709,format=yuv420p',
  '-c:v', 'libx264', '-preset', 'medium', '-crf', '17', '-threads', '4', '-g', '48',
  '-colorspace', 'bt709', '-color_primaries', 'bt709', '-color_trc', 'bt709',
  '-c:a', 'aac', '-b:a', '192k', '-movflags', '+faststart', '-shortest', out],
  { windowsHide: true, stdio: 'inherit' })
if (result.error) throw result.error
if (result.status !== 0) throw Error('Encoding failed')
console.log(JSON.stringify({ frames: 1152, fps: 24, sfx: cues.length, peak: Math.round(peak) }))
