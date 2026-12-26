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
let released = 0, requests = 0
document.exitPointerLock = () => released++
canvas.requestPointerLock = () => requests++
function changeLock(value) {
  document.pointerLockElement = value ? canvas : null
  document.emit("pointerlockchange")
}
const key = (code, options = {}) => window.emit("keydown", {code, isTrusted:true, ...options})
const mouse = (type, button = 0, options = {}) => window.emit(type, {
  target:canvas, clientX:740, clientY:410, button, buttons:type === "pointerdown" ? 1 << button : 0,
  pointerType:"mouse", isTrusted:true, preventDefault() {}, ...options
})
function click(button = 0) {
  mouse("pointerdown", button)
  mouse("pointerup", button)
  mouse(button ? "auxclick" : "click", button)
}
function beginLock(mode = 1) {
  api.AbyssMode(0)
  if (document.pointerLockElement) changeLock(false)
  api.AbyssMode(mode)
  changeLock(true)
  released = requests = 0
}
function completeRelock(count = 1) {
  assert.equal(released, count)
  assert.equal(requests, count - 1)
  assert.equal(read(1), 0)
  changeLock(false)
  assert.equal(read(0), 0)
  assert.equal(read(1), 0)
  assert.equal(requests, count)
  move(740, 410, 99, -80)
  changeLock(true)
  assert.equal(read(0), 1)
  assert.equal(read(1), 0)
  assert.equal(requests, count)
}
for (const mode of [1, 2]) {
  beginLock(mode)
  for (const [i, button] of [0, 0, 2, 1].entries()) {
    mouse("pointerdown", button)
    move(740, 410, 0, -42, 1 << button)
    key("KeyR")
    assert.equal(released, i)
    mouse("pointerup", button)
    assert.equal(released, i)
    mouse(button ? "auxclick" : "click", button)
    completeRelock(i + 1)
    assert.deepEqual(motion(), [0, 42])
    assert.equal(read(6), mode === 1 && button === 2 ? 1 : 0)
  }
  click()
  click()
  completeRelock(5)
  key("KeyE")
  assert.equal(released, 5)
  for (const flags of [{ctrlKey:true}, {repeat:true}, {isTrusted:false}, {shiftKey:true}]) key("KeyR", flags)
  assert.equal(released, 5)
  key("KeyR")
  key("KeyR")
  completeRelock(6)
}
beginLock()
move(740, 410, -74, 63)
mouse("pointerdown")
move(740, 410, 0, -50, 1)
assert.deepEqual([read(10), read(11)], [0, 50])
assert.deepEqual(motion(), [-74, -13])
assert.deepEqual([read(10), read(11)], [0, 0])
mouse("pointerup")
mouse("click")
completeRelock()
beginLock()
mouse("pointerdown")
move(740, 410, 0, -50, 1)
mouse("pointercancel")
assert.deepEqual([read(10), read(11)], [0, 0])
mouse("click")
mouse("click", 0, {isTrusted:false})
assert.equal(released, 0)
mouse("pointerdown")
api.AbyssMode(0)
changeLock(false)
mouse("pointerup")
mouse("click")
click()
key("KeyR")
assert.equal(requests, 0)
mouse("pointerdown")
api.AbyssMode(2)
changeLock(true)
released = requests = 0
mouse("pointerup")
mouse("click")
assert.equal(released, 0)

for (const stop of [() => key("Escape"), () => window.emit("blur"), () => {
  document.hidden = true
  document.emit("visibilitychange")
}]) {
  beginLock()
  click()
  stop()
  changeLock(false)
  assert.equal(read(1), 1)
  assert.equal(requests, 0)
  document.hidden = false
}
beginLock()
click()
api.AbyssMode(0)
changeLock(false)
assert.equal(requests, 0)
assert.equal(read(1), 0)
beginLock()
click()
changeLock(false)
api.AbyssMode(0)
changeLock(true)
assert.equal(released, 2)
changeLock(false)
assert.equal(requests, 1)

beginLock()
click()
changeLock(false)
document.emit("pointerlockerror")
assert.equal(read(1), 0)
assert.equal(read(0), 0)
move(740, 410, -2, 2)
assert.deepEqual(motion(), [-2, -2])
click(2)
assert.equal(requests, 1)
click()
assert.equal(requests, 2)
changeLock(true)
click()
changeLock(false)
now += 1501
assert.equal(read(1), 0)
assert.equal(requests, 3)
beginLock()
key("KeyR")
changeLock(false)
document.emit("pointerlockerror")
assert.equal(read(1), 1)
assert.equal(requests, 1)

function swimClick() {
  beginLock()
  move(740, 410, 3718, 493)
  motion()
  api.AbyssMode(2)
  move(740, 410, 1980, -572)
  assert.deepEqual(motion(), [1980, 572])
  click()
  completeRelock()
}
for (const delay of [15, 256, 751]) {
  swimClick()
  now += delay
  move(740, 410, -5700, 79)
  assert.deepEqual(motion(), delay <= 750 ? [0, 0] : [-5700, -79])
  assert.equal(released, 1)
}
swimClick()
move(740, 410, 513, -11)
assert.deepEqual(motion(), [513, 11])
swimClick()
move(740, 410, -5700, 200)
assert.deepEqual(motion(), [-5700, -200])
swimClick()
move(740, 410, 2, -1)
move(740, 410, -5700, 79)
assert.deepEqual(motion(), [-5698, -78])

function motorClick() {
  beginLock()
  move(740, 410, 4936, 55)
  motion()
  click()
  completeRelock()
  now += 16
  move(740, 410, 1, -4)
  assert.deepEqual(motion(), [1, 4])
  now += 527
}
motorClick()
move(740, 410, -5183, -192)
assert.deepEqual(motion(), [0, 0])
assert.equal(released, 1)
api.AbyssMode(2)
key("KeyE")
move(740, 410, 0, -240)
assert.deepEqual(motion(), [0, 240])
assert.equal(released, 1)
motorClick()
move(740, 410, 5183, -192)
assert.deepEqual(motion(), [5183, 192])
motorClick()
move(740, 410, -5183, -1100)
assert.deepEqual(motion(), [-5183, 1100])
api.AbyssMode(0)
changeLock(false)
released = requests = 0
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

canvas.getBoundingClientRect = () => ({left:424.281, right:2756.719, top:0, bottom:1312})
canvas.clientWidth = 2332
canvas.clientHeight = 1312
for (const [clientX, clientY] of [[127,1244], [170,581], [510,-38]]) {
  beginLock()
  const at = {clientX, clientY}
  mouse("pointerdown", 0, at)
  move(clientX, clientY, 1, -6, 1)
  assert.deepEqual(motion(), [1, 6])
  assert.equal(released, 0)
  mouse("pointerup", 0, at)
  mouse("click", 0, at)
  completeRelock()
  now += clientX === 127 ? 4916 : 127
  move(clientX, clientY, 0, 0)
  move(clientX, clientY, -2461, 84)
  assert.deepEqual(motion(), [0, 0])
  move(clientX, clientY, 15, -1)
  assert.deepEqual(motion(), [15, 1])
  move(clientX, clientY, -2461, 84)
  assert.deepEqual(motion(), [-2461, -84])
  assert.equal(requests, 1)
  mouse("pointerup", 0, at)
  mouse("click", 0, at)
  assert.equal(released, 1)
  api.AbyssMode(0)
  changeLock(false)
  api.AbyssMode(1)
  document.emit("pointerlockerror")
  released = requests = 0
  mouse("pointerdown")
  mouse("pointerup", 0, at)
  mouse("click", 0, at)
  assert.equal(requests, 0)
}
for (const mode of [1, 2]) {
  beginLock(mode)
  for (const [dx,dy] of [[1571,-523],[1422,-1277]]) {
    window.emit("resize")
    move(740, 410, dx, dy)
    assert.deepEqual(motion(), [0, 0])
    move(740, 410, -12, 4)
    assert.deepEqual(motion(), [-12, -4])
    window.emit("resize")
    move(740, 410, 2, -3)
    assert.deepEqual(motion(), [2, 3])
    move(740, 410, dx, dy)
    assert.deepEqual(motion(), [dx, -dy])
  }
  for (const type of ["mousedown", "dragstart", "selectstart"]) {
    let prevented = false
    mouse(type, 0, {preventDefault() { prevented = true }})
    assert.equal(prevented, true)
    api.AbyssMode(0)
    changeLock(false)
    mouse(type, 0, {preventDefault() { throw new Error(type) }})
    beginLock(mode)
  }
}

beginLock(1)
key("Tab", {preventDefault() {}})
assert.equal(requests, 0)
mouse("pointerdown")
api.AbyssMode(2)
mouse("pointerup")
mouse("click")
completeRelock()

console.log("Обработчик мыши проверен в режимах рубки и пловца.")
