// 用法：node Tools/Rien/ImportAudio.cjs "<伙伴模组目录>" [资源清单片段.tsv]
// 保留未经转码的原声。资源已经存在时只校验，先把要替换的文件备份并移出资源目录。
'use strict'
const fs = require('node:fs')
const path = require('node:path')
const { randomUUID } = require('node:crypto')
const { execFileSync } = require('node:child_process')
const project = path.resolve(__dirname, '../..')
const dir = path.join(project, 'Assets/Duel/Resources/Duel/RienAudio')
if (!process.argv[2]) throw Error('需要传入里恩模组目录')
const source = path.resolve(process.argv[2], 'resource')
const json = name => JSON.parse(fs.readFileSync(path.join(source, name), 'utf8').replace(/^\uFEFF/, ''))
const book = json('战斗/演出/999.bin')
const voices = json('voice-subtitles.json').lines
const effects = {}
const output = new Map()
function sample(file, alias = path.basename(file, '.ogg')) {
    const relative = 'sound/' + file
    const name = alias + '.ogg'
    if (!/^[A-Za-z0-9_-]+$/.test(alias) || !file.endsWith('.ogg') || /\\|\.\.|:/.test(file)) throw Error(file)
    const was = output.get(name)
    if (was && was.relative !== relative) throw Error('重名 ' + name)
    if (!was) output.set(name, {relative, data: fs.readFileSync(path.join(source, relative))})
    return alias
}
const tracks = []
for (const key of Object.keys(book).sort()) {
    if (!/^134[78]-S(?:[1-9]-[123]|10-1)$/.test(key)) continue
    let last = -1
    const cues = book[key].map(c => {
        if (!(c.at >= last && c.at >= 0 && c.volume > 0 && c.volume <= 100) ||
            (c.speed != null && c.speed !== 1) || c.group) throw Error('无法转换音轨 ' + key)
        last = c.at
        const cue = {at: c.at, clip: sample(c.file), gain: c.volume / 100}
        if (c.voice) cue.voice = true
        return cue
    })
    if (!cues.length) throw Error('空音轨 ' + key)
    tracks.push({key, cues})
}
if (tracks.length !== 56) throw Error('需要戴面与摘面各 28 条武器音轨')
const hand = json('skill-audio/886210.json').cues
if (hand.length !== 1 || hand[0].at !== 0 || hand[0].speed !== 1 || hand[0].volume !== 100) throw Error('换手音轨已变化')
effects.handoff = sample(hand[0].file, 'handoff')
effects.order = sample(voices.find(c => c.id === 'rien_order_clear').file, 'order')
const mask = [23.16, 23.76, 25.70, 29.98].map((at,i) => ({
    at, clip: sample('04 战斗音效/演出 sq2/indexfather_sq2_' + (i + 2) + '.ogg'), gain: 0.83
}))
const lines = [3,4,5,10,11,12,13,14,15,16,17,18,22,23,31,32,35].map(id => {
    const line = voices.find(c => c.id === '9SV-BAT17-' + String(id).padStart(2,'0'))
    if (!line || !line.text) throw Error('缺少播报 ' + id)
    return {id, clip: sample(line.file, 'line' + id), subtitle: line.text}
})
const sheet = { ...effects, tracks, mask, lines }
output.set('tracks.json', {relative:'战斗/演出/999.bin', data: Buffer.from(JSON.stringify(sheet) + '\n')})
for (const [name, asset] of output) {
    const dest = path.join(dir, name)
    if (fs.existsSync(dest) && !fs.readFileSync(dest).equals(asset.data)) throw Error('先备份并移出已有资源 ' + name)
}
fs.mkdirSync(dir, {recursive:true})
function meta(dest, template) {
    if (fs.existsSync(dest + '.meta')) return
    const src = fs.readFileSync(path.join(dir, '..', template + '.meta'), 'utf8')
    const body = src.replace(/^guid: .+$/m, 'guid: ' + randomUUID().replaceAll('-',''))
        .replace('preloadAudioData: 0','preloadAudioData: 1').replace(/[ \t]+$/gm, '')
    fs.writeFileSync(dest + '.meta', body, {flag:'wx'})
}
meta(dir, 'Sound')
for (const [name, {data}] of output) {
    const dest = path.join(dir, name)
    if (!fs.existsSync(dest)) fs.writeFileSync(dest, data, {flag:'wx'})
    meta(dest, name.endsWith('.ogg') ? 'Sound/heavy.ogg' : 'voices.json')
}
if (process.argv[3]) {
    const names = [...output.keys()]
    const hashes = execFileSync('git', ['hash-object','--no-filters','--stdin-paths'], {
        cwd:project, input: names.map(n=>path.relative(project,path.join(dir,n)).split(path.sep).join('/')).join('\n') + '\n', encoding:'utf8', windowsHide:true
    }).trim().split(/\r?\n/)
    if (names.length !== hashes.length) throw Error('资源数量不符')
    const rows = names.map((n,i) => ['mods/里恩/resource/' + output.get(n).relative,'RienAudio/' + n,hashes[i]].join('\t'))
    fs.writeFileSync(process.argv[3], rows.join('\n') + '\n', {flag:'wx'})
}
console.log('武器音轨 ' + tracks.length + '，音频 ' + (output.size - 1) + '，摘面 ' + mask.length + '，播报 ' + lines.length)
