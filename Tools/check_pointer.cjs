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
  window, document, Module:{canvas}, performance, LibraryManager:{}, mergeInto:(_, fns) => Object.assign(api, fns)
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
console.log("Обработчик мыши проверен в режимах рубки и пловца.")
