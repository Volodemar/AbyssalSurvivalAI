const assert = require("node:assert/strict")
const fs = require("node:fs")
const path = require("node:path")
const vm = require("node:vm")

function target() {
  const handlers = {}
  return {
    addEventListener(type, fn) { (handlers[type] ??= []).push(fn) },
    emit(type, e = {}) { for (const fn of handlers[type] || []) fn({type, ...e}) }
  }
}

let now = 100
const window = target()
const classList = { add() {}, remove() {}, toggle() {} }
const canvas = Object.assign(target(), {
  classList, clientWidth:1280, clientHeight:720,
  getBoundingClientRect: () => ({left:100, right:1380, top:50, bottom:770}),
  requestPointerLock() { throw new Error("Denied") }
})
const document = Object.assign(target(), {
  body:{classList}, activeElement:canvas, hasFocus:() => true, pointerLockElement:null
})
const api = {}
const plugin = path.join(__dirname, "../Abyssal Survival AI/Assets/!AbyssalSurvivalAI/Plugins/AbyssPointer.jslib")
vm.runInNewContext(fs.readFileSync(plugin, "utf8"), {
  window, document, Module:{canvas}, performance:{now:() => now}, LibraryManager:{}, mergeInto:(_, fns) => Object.assign(api, fns)
})
const read = api.AbyssInput
const motion = () => [read(2), read(3)]
const move = (clientX, clientY, movementX, movementY, buttons = 0) =>
  document.emit("mousemove", {clientX, clientY, movementX, movementY, buttons, isTrusted:true})

for (const mode of [1, 2]) {
  api.AbyssMode(mode)
  assert.equal(read(0), 0)
  assert.deepEqual([read(7), read(8)], [1280, 720])
  for (const [x, y, dx, dy, expected] of [
    [106, 400, 96, 0, [6, 0]], [1375, 400, -163, 0, [-5, 0]],
    [700, 54, 0, 80, [0, -4]], [700, 759, 0, -110, [0, 11]],
    [108, 80, 80, 100, [8, -10]]
  ]) {
    move(760, 420, 20, 10)
    window.emit("mouseout", {relatedTarget:null})
    assert.equal(read(4), 1)
    assert.deepEqual(motion(), [0, 0])
    canvas.emit("mouseenter")
    move(x, y, dx, dy)
    assert.equal(read(4), 0)
    assert.equal(read(5), 1)
    assert.equal(read(5), 0)
    assert.deepEqual(motion(), expected)
    move(x + 2, y + 3, 2, 3)
    assert.deepEqual(motion(), [2, -3])
    assert.deepEqual(motion(), [0, 0])
  }
  const right = {target:canvas, pointerType:"mouse", button:2, preventDefault() {}}
  window.emit("pointerdown", right)
  assert.equal(read(9), 1)
  move(740, 410, 110, 75, 2)
  window.emit("pointerup", right)
  assert.equal(read(9), 0)
  assert.equal(read(6), 0)
  assert.deepEqual(motion(), [0, 0])
  window.emit("pointerdown", right)
  window.emit("pointerup", right)
  assert.equal(read(6), mode === 1 ? 1 : 0)
  document.pointerLockElement = canvas
  document.emit("pointerlockchange")
  assert.equal(read(0), 1)
  move(740, 410, 4000, 50)
  move(740, 410, 500, -30)
  assert.deepEqual(motion(), [4500, -20])
  assert.deepEqual(motion(), [0, 0])
  document.pointerLockElement = null
  document.emit("pointerlockchange")
  assert.equal(read(1), 1)
  api.AbyssMode(mode)
  move(740, 410, 120, 80)
  window.emit("blur")
  assert.equal(read(1), 1)
  assert.deepEqual(motion(), [0, 0])
  api.AbyssMode(0)
  assert.equal(read(1), 0)
}
const click = () => window.emit("click", {
  target:canvas, clientX:740, clientY:410, button:0, isTrusted:true, preventDefault() {}
})
let released = 0, requests = 0
document.exitPointerLock = () => released++
canvas.requestPointerLock = () => requests++
function changeLock(value) {
  document.pointerLockElement = value ? canvas : null
  document.emit("pointerlockchange")
}
function beginLock() {
  api.AbyssMode(0)
  if (document.pointerLockElement) changeLock(false)
  api.AbyssMode(1)
  changeLock(true)
  released = requests = 0
  move(740, 410, 3718, 493)
  motion()
  api.AbyssMode(2)
  move(740, 410, 1980, -572)
  assert.deepEqual(motion(), [1980, 572])
  click()
  assert.equal(released, 0)
}
function jump(delay = 15) {
  beginLock()
  now += delay
  move(740, 410, -5700, 79)
  assert.deepEqual(motion(), [0, 0])
  assert.equal(released, 1)
  assert.equal(requests, 0)
  assert.equal(read(1), 0)
}
beginLock()
move(740, 410, 513, -11)
assert.deepEqual(motion(), [513, 11])
assert.equal(released, 0)
beginLock()
move(740, 410, -5700, 200)
assert.deepEqual(motion(), [-5700, -200])
assert.equal(released, 0)
beginLock()
move(740, 410, 2, -1)
move(740, 410, -5700, 79)
assert.deepEqual(motion(), [-5698, -78])
assert.equal(released, 0)
beginLock()
now += 751
move(740, 410, -5700, 79)
assert.deepEqual(motion(), [-5700, -79])
assert.equal(released, 0)
jump(256)
changeLock(false)
assert.equal(requests, 1)
move(740, 410, 99, -80)
assert.deepEqual(motion(), [0, 0])
changeLock(true)
assert.equal(read(0), 1)
assert.equal(read(1), 0)
move(740, 410, -2, 2)
assert.deepEqual(motion(), [-2, -2])
assert.equal(requests, 1)
jump()
changeLock(false)
document.emit("pointerlockerror")
assert.equal(read(1), 1)
assert.equal(requests, 1)
jump()
window.emit("keydown", {code:"Escape"})
changeLock(false)
assert.equal(read(1), 1)
assert.equal(requests, 0)
jump()
window.emit("blur")
changeLock(false)
assert.equal(read(1), 1)
assert.equal(requests, 0)
jump()
api.AbyssMode(0)
changeLock(false)
assert.equal(requests, 0)
assert.equal(read(1), 0)
jump()
changeLock(false)
now += 1501
assert.equal(read(1), 1)
assert.equal(requests, 1)

const key = (code, options = {}) => window.emit("keydown", {code, isTrusted:true, ...options})
function motorClick() {
  api.AbyssMode(0)
  if (document.pointerLockElement) changeLock(false)
  api.AbyssMode(1)
  changeLock(true)
  released = requests = 0
  move(740, 410, 4936, 55)
  motion()
  window.emit("pointerdown", {target:canvas, pointerType:"mouse", button:0, buttons:1, isTrusted:true})
  key("KeyR")
  assert.equal(released, 0)
  window.emit("pointerup", {target:canvas, pointerType:"mouse", button:0, buttons:0, isTrusted:true})
  click()
  now += 16
  move(740, 410, 1, -4)
  assert.deepEqual(motion(), [1, 4])
  now += 527
}
motorClick()
move(740, 410, -5183, -192)
assert.deepEqual(motion(), [0, 0])
assert.equal(released, 1)
changeLock(false)
assert.equal(requests, 1)
changeLock(true)
api.AbyssMode(2)
key("KeyE")
move(740, 410, 0, -240)
assert.deepEqual(motion(), [0, 240])
assert.equal(released, 1)
motorClick()
move(740, 410, 5183, -192)
assert.deepEqual(motion(), [5183, 192])
assert.equal(released, 0)
motorClick()
move(740, 410, -5183, -1100)
assert.deepEqual(motion(), [-5183, 1100])
assert.equal(released, 0)
for (const mode of [1, 2]) {
  api.AbyssMode(mode)
  released = requests = 0
  for (const flags of [{ctrlKey:true}, {repeat:true}, {isTrusted:false}, {shiftKey:true}]) key("KeyR", flags)
  assert.equal(released, 0)
  key("KeyR")
  key("KeyR")
  assert.equal(released, 1)
  changeLock(false)
  assert.equal(requests, 1)
  changeLock(true)
  assert.equal(read(1), 0)
  assert.equal(read(0), 1)
}
api.AbyssMode(0)
changeLock(false)
released = requests = 0
key("KeyR")
assert.equal(requests, 0)
api.AbyssMode(2)
document.emit("pointerlockerror")
requests = 0
key("KeyR")
assert.equal(requests, 1)
assert.equal(released, 0)
key("Escape")
key("KeyR")
assert.equal(requests, 1)
assert.equal(read(1), 1)

console.log("Обработчик мыши проверен в режимах рубки и пловца.")
