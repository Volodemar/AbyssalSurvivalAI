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

let now = 100, timeout
const clock = { setTimeout(fn) { timeout = fn }, clearTimeout() { timeout = null } }
const window = target()
const browser = {userAgent:""}
const events = []
window.abyssInputTrace = { event: type => events.push(type) }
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
  ...clock, navigator:browser, window, document, Module:{canvas}, performance:{now:() => now}, LibraryManager:{}, mergeInto:(_, fns) => Object.assign(api, fns)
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
  const right = {target:canvas, clientX:740, clientY:410, pointerId:1, isTrusted:true, pointerType:"mouse", button:2, preventDefault() {}}
  window.emit("pointerdown", right)
  move(740, 410, 110, 75, 2)
  window.emit("pointerup", right)
  assert.equal(read(6), mode === 1 ? 1 : 0)
  assert.deepEqual(motion(), [110, -75])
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
  target:canvas, pointerId:1, clientX:740, clientY:410, button, buttons:type === "pointerdown" ? [1,4,2][button] : 0,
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
  released = requests = events.length = 0
}
function assertContinuous() {
  assert.equal(released, 0)
  assert.equal(requests, 0)
  assert.equal(read(0), 1)
  assert.equal(read(1), 0)
}
function triggerDrift() {
  move(740, 410, 1, 0)
  move(740, 410, -1, 0)
  canvas.emit("mouseleave", {clientX:313, clientY:-17})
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
  for (const button of [0, 0, 2, 1]) {
    mouse("pointerdown", button)
    move(740, 410, 0, -42, [1,4,2][button])
    key("KeyR")
    assert.equal(released, 0)
    mouse("pointerup", button)
    assert.equal(released, 0)
    mouse(button ? "auxclick" : "click", button)
    assertContinuous()
    assert.deepEqual(motion(), [0, 42])
    assert.equal(read(6), mode === 1 && button === 2 ? 1 : 0)
  }
  click()
  click()
  assertContinuous()
  key("KeyE")
  assert.equal(released, 0)
  key("KeyR")
  assert.equal(released, 0)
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
assertContinuous()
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
  triggerDrift()
  stop()
  changeLock(false)
  assert.equal(read(1), 1)
  assert.equal(requests, 0)
  document.hidden = false
}
beginLock()
triggerDrift()
api.AbyssMode(0)
changeLock(false)
assert.equal(requests, 0)
assert.equal(read(1), 0)
beginLock()
triggerDrift()
changeLock(false)
api.AbyssMode(0)
changeLock(true)
assert.equal(released, 2)
changeLock(false)
assert.equal(requests, 1)

beginLock()
triggerDrift()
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
triggerDrift()
changeLock(false)
now += 1501
timeout()
assert.equal(read(1), 0)
assert.equal(requests, 3)
function swimClick() {
  beginLock()
  move(740, 410, 3718, 493)
  motion()
  api.AbyssMode(2)
  move(740, 410, 1980, -572)
  assert.deepEqual(motion(), [1980, 572])
  click()
  assertContinuous()
}
for (const delay of [15, 256, 751]) {
  swimClick()
  now += delay
  move(740, 410, -5700, 79)
  assert.deepEqual(motion(), delay <= 750 ? [0, 0] : [-5700, -79])
  assert.equal(released, 0)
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
  assertContinuous()
  now += 16
  move(740, 410, 1, -4)
  assert.deepEqual(motion(), [1, 4])
  now += 527
}
motorClick()
move(740, 410, -5183, -192)
assert.deepEqual(motion(), [0, 0])
assert.equal(released, 0)
api.AbyssMode(2)
key("KeyE")
move(740, 410, 0, -240)
assert.deepEqual(motion(), [0, 240])
assert.equal(released, 0)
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
assert.equal(requests, 0)
assert.equal(released, 0)
key("Escape")
key("KeyW")
assert.equal(requests, 0)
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
  assertContinuous()
  now += clientX === 127 ? 4916 : 127
  move(clientX, clientY, 0, 0)
  move(clientX, clientY, -2461, 84)
  assert.deepEqual(motion(), [0, 0])
  move(clientX, clientY, 15, -1)
  assert.deepEqual(motion(), [15, 1])
  move(clientX, clientY, -2461, 84)
  assert.deepEqual(motion(), [-2461, -84])
  assert.equal(requests, 0)
  mouse("pointerup", 0, at)
  mouse("click", 0, at)
  assert.equal(released, 0)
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
assertContinuous()

for (const button of [0, 1, 2]) {
  beginLock()
  mouse("pointerdown", button)
  mouse("pointerup", button)
  mouse("click", button, {pointerId:0, pointerType:""})
  mouse("auxclick", button)
  assert.deepEqual(events, ["clickHeld"])
  assertContinuous()
}

for (const mode of [1, 2]) {
  beginLock(mode)
  for (const [clientX, clientY] of [[731,1055], [313,-17], [1063,921], [1909,650]]) {
    beginLock(mode)
    const at = {clientX,clientY}
    let prevented = false
    mouse("pointerdown", 0, {...at, preventDefault() { prevented = true }})
    assert.equal(prevented, true)
    move(clientX, clientY, 20, -190, 1)
    mouse("pointerup", 0, at)
    mouse("click", 0, at)
    move(clientX, clientY, 50, -80)
    assertContinuous()
    assert.deepEqual(events, ["clickHeld"])
    assert.deepEqual(motion(), [70,270])
    window.emit("resize")
    move(clientX, clientY, -460, -2875)
    assert.deepEqual(motion(), [0,0])
    mouse("pointerup", 0, at)
    mouse("click", 0, at)
    assertContinuous()
    assert.deepEqual(events, ["clickHeld","resizeJump"])
  }
  beginLock(mode)
  mouse("pointerdown")
  move(740,410,4,-5,1)
  canvas.emit("mouseleave", {clientX:313, clientY:-17})
  assertContinuous()
  mouse("pointerup")
  mouse("click")
  completeRelock()
  assert.deepEqual(events, ["driftRelock", "request", "relocked"])
}

function failRestore() {
  triggerDrift()
  changeLock(false)
  document.emit("pointerlockerror")
  assert.equal(read(15), 1)
  assert.equal(read(1), 0)
}
for (const mode of [1, 2]) {
  beginLock(mode)
  assert.equal(read(14), 1)
  for (const x of [420, 421, 422]) move(x, 402, 40, 0)
  assert.equal(read(14), 1)
  assert.equal(read(15), 0)
  assert.equal(read(0), 0)
  assert.equal(read(14), 0)
  assert.deepEqual([read(12), read(13)], [0, 0])
  move(423, 402, 5000, 1000)
  changeLock(true)
  assert.equal(requests, 0)
  completeRelock()
  assert.equal(read(14), 1)
  assert.equal(read(14), 0)
  move(423, 402, 40, 0)
  assert.deepEqual(motion(), [120, 0])
  assert.deepEqual(motion(), [0, 0])
  canvas.emit("mouseleave", {clientX:800, clientY:400})
  assert.equal(released, 1)
  canvas.emit("mouseleave", {clientX:250, clientY:400})
  window.emit("mouseout", {relatedTarget:null, clientX:-1, clientY:400})
  completeRelock(2)

  beginLock(mode)
  mouse("pointerdown")
  for (const x of [500,501,502,503]) move(x, 400, 6, -12, 1)
  canvas.emit("mouseleave", {clientX:-2, clientY:401})
  mouse("click")
  assert.equal(released, 0)
  assert.equal(read(17), mode === 1 ? 1 : 0)
  mouse("pointerup")
  mouse("click")
  completeRelock()
  assert.equal(read(16), mode === 1 ? 1 : 0)
  assert.equal(read(17), 0)
  assert.deepEqual(motion(), [24, 48])

  beginLock(mode)
  for (const bad of [
    () => mouse("pointerup", 0, {pointerId:8}),
    () => mouse("pointerup", 0, {buttons:2}),
    () => mouse("pointerup", 2),
    () => mouse("pointercancel"),
    () => canvas.emit("lostpointercapture", {pointerId:1}),
    () => mouse("pointerup", 0, {isTrusted:false})
  ]) {
    mouse("pointerdown")
    bad()
    mouse("click")
    assert.equal(released, 0)
    mouse("pointercancel")
    assert.equal(read(16), 0)
    assert.equal(read(17), 0)
  }
  for (const options of [{pointerId:0}, {pointerId:2}, {target:window}, {isTrusted:false}, {buttons:2}, {button:2}]) {
    mouse("pointerdown")
    mouse("pointerup")
    mouse("click", 0, options)
    assert.equal(released, 0)
  }
  mouse("pointerdown", 0, {isTrusted:false})
  mouse("pointerup")
  mouse("click")
  assert.equal(released, 0)
  assert.equal(read(16), mode === 1 ? 1 : 0)
  assert.deepEqual(events, [])
  motion()

  beginLock(mode)
  move(740, 410, 80, -10)
  failRestore()
  for (const flags of [{ctrlKey:true}, {metaKey:true}, {altKey:true}, {repeat:true}, {isTrusted:false}, {isComposing:true}])
    key("KeyW", flags)
  document.activeElement = null
  key("ArrowLeft")
  document.activeElement = canvas
  key("KeyR")
  key("KeyX")
  assert.equal(requests, 1)
  move(747, 404, 7, -6)
  assert.deepEqual([read(12), read(13)], [7, 6])
  key("KeyW")
  assert.equal(requests, 2)
  assert.equal(read(15), 0)
  move(740, 410, 319, -260)
  changeLock(true)
  move(740, 410, 3, 0)
  assert.deepEqual([read(12), read(13)], [7, 6])
  assert.deepEqual(motion(), [90, 16])
  assert.deepEqual([read(12), read(13)], [0, 0])
  assert.deepEqual(motion(), [0, 0])

  for (const code of ["KeyA","KeyS","KeyD","KeyE","Space","ArrowLeft","ArrowRight","ArrowUp","ArrowDown"]) {
    beginLock(mode)
    failRestore()
    mouse("pointerdown")
    key(code)
    assert.equal(requests, 1)
    mouse("pointercancel")
    key(code)
    document.emit("pointerlockerror")
    for (let i=0; i<10; i++) {
      key(code)
      read(0)
    }
    assert.equal(requests, 2)
    assert.equal(read(15), 1)
  }
  beginLock(mode)
  failRestore()
  api.AbyssMode(0)
  key("KeyW")
  assert.equal(requests, 1)

  beginLock(mode)
  for (let i=1; i<=48; i++) {
    const sign = i <= 24 ? 1 : -1
    for (let j=0; j<16; j++) move(740, 410, sign * 105, 2)
    click()
    click()
    click()
    assertContinuous()
    if (i % 6 === 0) {
      assert.deepEqual(motion(), [sign * 10080, -192])
      assert.deepEqual(motion(), [0, 0])
    }
  }
}

beginLock(2)
move(740, 410, 3900, 0)
motion()
triggerDrift()
changeLock(false)
now += 1300
changeLock(true)
move(740, 410, 180, 0)
now += 220
move(740, 410, -4080, 0)
assert.deepEqual(motion(), [180, 0])
move(740, 410, -4080, 0)
assert.deepEqual(motion(), [-4080, 0])

beginLock(1)
move(740, 410, -74, 63)
mouse("pointerdown")
move(740, 410, 0, -50, 1)
mouse("pointerup")
mouse("click")
assertContinuous()
assert.equal(read(16), 1)
move(740, 410, 14, -120)
const afterPress = [read(10), read(11)]
const afterRelease = [read(18), read(19)]
const total = motion()
assert.deepEqual(total.map((n, i) => n - afterPress[i]), [-74, -63])
assert.deepEqual(afterPress.map((n, i) => n - afterRelease[i]), [0, 50])
assert.deepEqual(afterRelease, [14, 120])
assert.deepEqual([read(18), read(19)], [0, 0])
assert.equal(read(16), 0)

let captured = null
canvas.setPointerCapture = id => { captured = id }
canvas.hasPointerCapture = id => captured === id
canvas.releasePointerCapture = () => { captured = null }
beginLock()
failRestore()
mouse("pointerdown")
assert.equal(captured, 1)
canvas.emit("lostpointercapture", {pointerId:1})
mouse("pointerup")
mouse("click")
assert.equal(requests, 1)
mouse("pointerdown")
mouse("pointerup")
canvas.emit("lostpointercapture", {pointerId:1})
mouse("click")
assert.equal(requests, 2)
assert.equal(captured, null)

const rejections = []
canvas.requestPointerLock = () => {
  requests++
  return {catch(fn) { rejections.push(fn) }}
}
beginLock(2)
triggerDrift()
changeLock(false)
const oldTimer = timeout
const oldReject = rejections.at(-1)
api.AbyssMode(0)
api.AbyssMode(1)
oldTimer()
oldReject(new Error())
document.emit("pointerlockerror")
assert.equal(read(15), 0)
changeLock(true)
assert.equal(read(0), 1)
triggerDrift()
changeLock(false)
rejections.at(-1)(new Error())
assert.equal(read(15), 1)
key("KeyE")
assert.equal(requests, 4)
timeout()
assert.equal(read(15), 1)
key("ArrowUp")
assert.equal(requests, 4)
beginLock(2)
triggerDrift()
timeout()
assert.equal(read(0), 1)
assert.equal(requests, 0)
assert.equal(read(1), 0)
for (const type of ["blur", "Escape"]) {
  beginLock()
  if (type === "blur") window.emit("blur")
  else key(type)
  assert.equal(released, 1)
  changeLock(false)
  assert.equal(read(1), 1)
  assert.equal(requests, 0)
}
for (const mode of [1, 2]) {
  Object.assign(window, {innerWidth:3142, innerHeight:1312, screenX:0, screenY:0})
  beginLock(mode)
  mouse("pointerdown")
  move(740,410,40,-30,1)
  window.innerWidth = 3134
  window.innerHeight = 1304
  window.emit("resize")
  document.pointerLockElement = null
  assert.equal(read(1), 1)
  assert.equal(read(17), 0)
  assert.deepEqual(motion(), [0,0])
  mouse("pointerup")
  mouse("click")
  window.innerHeight = mode === 1 ? 1439 : 1454
  window.emit("resize")
  assert.equal(released, 1)
  assert.equal(requests, 0)
  assert.deepEqual(events, ["windowResized"])

  beginLock(mode)
  window.screenX = -40
  assert.equal(read(1), 1)
  assert.deepEqual(events, ["windowMoved"])
  changeLock(false)
  api.AbyssMode(0)
  window.innerHeight = 608
  window.emit("resize")
  assert.equal(read(1), 0)

  beginLock(mode)
  document.fullscreenElement = {}
  document.emit("fullscreenchange")
  window.innerHeight = 1440
  window.emit("resize")
  assertContinuous()
  mouse("pointerdown")
  document.fullscreenElement = null
  document.emit("fullscreenchange")
  changeLock(false)
  assert.deepEqual(events, ["fullscreenLost"])
  assert.equal(read(1), 1)
  assert.equal(read(17), 0)
  assert.equal(requests, 0)
}
const opera = "Mozilla/5.0 (X11; Linux x86_64) Chrome/159.0.0.0 OPR/142.0.0.0"
Object.assign(window, {innerWidth:1388, innerHeight:786, screenX:0, screenY:0})
for (const mode of [1,2]) {
  browser.userAgent = opera
  api.AbyssMode(0)
  if (document.pointerLockElement) changeLock(false)
  requests = 0
  api.AbyssMode(mode)
  assert.equal(requests, 1)
  changeLock(true)
  released = requests = 0
  for (const sign of [-1,1]) {
    for (let i=0; i<90; i++) move(658,342,100*sign,0)
    assert.deepEqual(motion(), [9000*sign,0])
    assertContinuous()
  }
  for (const sign of [-1,1]) {
    beginLock(mode)
    for (let i=0; i<34; i++) move(658,342,0,19*sign)
    mouse("pointerdown",0,{timeStamp:500, clientY:342})
    for (let i=34; i<65; i++) move(658,342,0,19*sign,1)
    if (mode === 1) assert.equal(read(11),-589*sign)
    mouse("pointerup",0,{timeStamp:749})
    mouse("click")
    assert.deepEqual(motion(),[0,-1235*sign])
    assertContinuous()
    for (const span of [0.2,6.4,10.6]) {
      beginLock(mode)
      move(658,342,0,646*sign)
      mouse("pointerdown",0,{timeStamp:500, clientY:342})
      assertContinuous()
      mouse("pointerup",0,{timeStamp:500+span})
      assert.equal(read(17),0)
      assertContinuous()
      assert.equal(events.at(-1),"verticalRelease")
      mouse("click",0,{pointerId:0, pointerType:""})
      completeRelock()
      assert.deepEqual(motion(),[0,-646*sign])
      move(658,342,0,-1577*sign)
      assert.deepEqual(motion(),[0,1577*sign])
    }
  }
  for (const [x,y,span,full,agent] of [[0,0,5,false,opera],[6000,0,5,false,opera],[0,900,16,false,opera],
      [0,-900,5,true,opera],[0,900,5,false,"Chrome/159 Linux"],[0,900,5,false,"Windows OPR/142"]]) {
    browser.userAgent = agent
    document.fullscreenElement = full ? {} : null
    beginLock(mode)
    move(658,342,x,y)
    mouse("pointerdown",0,{timeStamp:500, clientY:342})
    mouse("pointerup",0,{timeStamp:500+span})
    mouse("click")
    assertContinuous()
    assert.deepEqual(motion(),[x,-y || 0])
  }
}
const warning = {hidden:true}
const order = []
let resolveScreen, rejectScreen
document.getElementById = id => id === "screen-warning" ? warning : null
document.fullscreenEnabled = true
document.documentElement = {
  requestFullscreen() {
    order.push("screen")
    return {then(ok, fail) { resolveScreen = ok; rejectScreen = fail }}
  }
}
document.exitFullscreen = () => {
  document.fullscreenElement = null
  document.emit("fullscreenchange")
}
canvas.requestPointerLock = () => { order.push("lock") }
const windowed = () => {
  api.AbyssMode(0)
  api.AbyssScreen(-1)
  if (document.pointerLockElement) changeLock(false)
  order.length = 0
  assert.equal(read(20),0)
  assert.equal(read(0),0)
}
const confirmScreen = () => {
  document.fullscreenElement = document.documentElement
  resolveScreen()
  document.emit("fullscreenchange")
}
for (const mode of [1,2]) {
  windowed()
  click()
  assert.deepEqual(order,[])
  assert.equal(api.AbyssScreen(1),0)
  assert.equal(api.AbyssScreen(1),-1)
  assert.deepEqual(order,["lock","screen"])
  changeLock(true)
  assert.equal(api.AbyssScreen(0),0)
  move(702,422,100,-45)
  click()
  confirmScreen()
  assert.equal(api.AbyssScreen(0),1)
  api.AbyssMode(mode)
  assert.equal(read(20),1)
  assert.equal(read(0),1)
  assert.equal(read(16),0)
  assert.deepEqual(motion(),[0,0])
  move(702,422,56,70)
  assert.deepEqual(motion(),[56,-70])
  assert.deepEqual(order,["lock","screen"])
  if (mode === 1) key("Escape")
  else document.exitFullscreen()
  assert.equal(read(1),1)
  windowed()
  api.AbyssScreen(1)
  changeLock(true)
  rejectScreen()
  changeLock(false)
  assert.equal(warning.hidden,false)
  assert.equal(api.AbyssScreen(0),-1)
  api.AbyssScreen(1)
  assert.equal(warning.hidden,true)
  changeLock(true)
  confirmScreen()
  api.AbyssMode(mode)
  assert.equal(read(0),1)
  assert.equal(read(1),0)
}
windowed()
api.AbyssScreen(2)
confirmScreen()
assert.equal(api.AbyssScreen(0),1)
api.AbyssMode(0)
assert.deepEqual(order,["screen"])
assert.equal(read(20),1)
assert.equal(read(0),0)
document.exitFullscreen()
assert.equal(read(20),0)
windowed()
api.AbyssScreen(1)
windowed()
confirmScreen()
changeLock(true)
assert.equal(api.AbyssScreen(0),-1)
assert.equal(read(20),0)
assert.equal(read(0),0)
windowed()
const shortcuts = []
browser.keyboard = {
  lock(keys) { shortcuts.push([...keys]); return Promise.resolve() },
  unlock() { shortcuts.push([]) }
}
for (const mode of [1,2]) {
  shortcuts.length = 0
  api.AbyssScreen(1)
  changeLock(true)
  confirmScreen()
  api.AbyssMode(mode)
  mouse("pointerdown")
  if (mode === 1) key("Escape")
  else window.emit("blur")
  assert.equal(read(1),1)
  changeLock(false)
  api.AbyssMode(0)
  window.emit("focus")
  assert.equal(read(20),1)
  assert.equal(read(0),0)
  assert.equal(read(17),0)
  assert.deepEqual(shortcuts,[["Escape"]])
  assert.deepEqual(order,["lock","screen"])
  assert.equal(api.AbyssScreen(1),0)
  assert.equal(api.AbyssScreen(0),1)
  changeLock(true)
  api.AbyssMode(mode)
  assert.equal(read(0),1)
  assert.deepEqual(order,["lock","screen","lock"])
  api.AbyssMode(0)
  changeLock(false)
  assert.equal(read(20),1)
  windowed()
  assert.deepEqual(shortcuts,[["Escape"],["Escape"],[]])
}
browser.keyboard.lock = () => Promise.reject(new Error("Denied"))
api.AbyssScreen(1)
changeLock(true)
confirmScreen()
api.AbyssMode(2)
assert.equal(read(0),1)
document.exitFullscreen()
assert.equal(read(1),1)
windowed()
delete browser.keyboard
document.fullscreenEnabled = false
assert.equal(api.AbyssScreen(1),-1)
assert.equal(warning.hidden,false)
assert.deepEqual(order,[])
console.log("Проверены полный экран, пауза, отказы, захват, жесты и движение обеих камер на модели событий.")
