(() => {
  if (location.hostname !== "127.0.0.1" || new URLSearchParams(location.search).get("trace") !== "1") return
  const canvas = document.querySelector("canvas")
  const session = Date.now().toString(36) + Math.random().toString(36).slice(2, 8)
  const title = document.title
  const controls = ["", "LeftMotor", "RightMotor", "Stop", "Cook", "Eat", "Ascend", "Descend",
                    "Scan", "Sonar", "Cruise", "Higher", "Lower"]
  const round = n => Math.round(n * 1000) / 1000
  const started = Date.now() - performance.now()
  let sequence = 0, mode = 0, state, last, lastAt = 0, lastWritten = 0, pendingClick = 0
  let zone = "unknown", position = null, buttons = 0, marks = 0
  let movement = [0, 0, 0, 0, 0], since = 0, first = null
  let queue = [], dropped = 0, interrupted = false
  let area = canvas.getBoundingClientRect()
  let returning = [false, false], clutch = false

  function banner() {
    document.title = (interrupted ? "Нет связи с журналом" : "● Запись ввода" + (marks ? " · F8 × " + marks : "")) + " | " + title
  }

  function flush() {
    if (!queue.length) return
    const batch = queue
    queue = []
    const payload = JSON.stringify({session, started: Math.round(started), rows: batch, dropped})
    dropped = 0
    if (payload.length > 56000) {
      dropped += batch.length
      return
    }
    fetch("/_input", {method:"POST", headers:{"Content-Type":"application/json"}, body:payload,
                      mode:"same-origin", credentials:"omit", keepalive:true})
      .then(reply => {
        if (!reply.ok) throw new Error()
        if (interrupted) { interrupted = false; banner() }
      }).catch(() => { dropped += batch.length; interrupted = true; banner() })
  }

  function write(type, details = {}) {
    const locked = document.pointerLockElement === canvas
    queue.push({
      n: ++sequence, ms: round(performance.now()), type, mode,
      zone: locked && !state?.drifting ? "locked" : zone, xy: position,
      focus: document.hasFocus(), visible: !document.hidden, active: document.activeElement === canvas,
      lock: locked, drift: !!state?.drifting, capture: state?.pointer != null, buttons, ...details
    })
    if (queue.length >= 48) flush()
  }

  function size() {
    area = canvas.getBoundingClientRect()
    write("bounds", {rect:[area.left, area.top, area.width, area.height].map(round),
                     view:[innerWidth, innerHeight, canvas.width, canvas.height]})
  }

  function locate(e) {
    position = [round(e.clientX), round(e.clientY)]
    buttons = e.buttons
    zone = e.clientX < 0 || e.clientY < 0 || e.clientX >= innerWidth || e.clientY >= innerHeight ? "outside" :
      e.clientX >= area.left && e.clientX < area.right && e.clientY >= area.top && e.clientY < area.bottom ?
      "canvas" : "margin"
  }

  function target() {
    return {frame:last?.frame, hover:last?.hover, held:last?.held, aim:last?.aim}
  }

  function takeMotion() {
    const raw = movement.map(round)
    const result = {raw, first, age:since ? round(performance.now() - since) : 0}
    movement = [0, 0, 0, 0, 0]
    since = 0
    first = null
    return result
  }

  function event(type, source, error) {
    state = source
    if (type === "mode") {
      mode = state.mode
      write(type, {...target(), ...takeMotion()})
      last = null
      returning = [false, false]
      clutch = false
      pendingClick = 0
      if (!mode) flush()
      else size()
      return
    }
    write(type, {...target(), error:error?.slice(0, 60)})
  }

  function frame(source, index, dt, dx, dy, sx, sy, oldYaw, oldPitch, yaw, pitch, ax, ay, hovered, held, acted, flags) {
    state = source
    mode = source.mode
    const now = performance.now()
    if (source.locked && !source.drifting) returning = [false, false]
    else if (position && mode === 2) {
      const offset = [(position[0] - area.left) * 2 / area.width - 1, 1 - (position[1] - area.top) * 2 / area.height]
      for (let i = 0; i < 2; i++) {
        if (last?.pan[i] * movement[i] < 0) returning[i] = true
        if (Math.abs(offset[i]) < .1 || offset[i] * movement[i] > 0) returning[i] = false
      }
    }
    const delta = [round(((yaw - oldYaw + 540) % 360) - 180), round(oldPitch - pitch)]
    const record = {
      frame:index, dt:round(dt * 1000), ...takeMotion(), filtered:[round(dx), round(dy)],
      command:[round(sx), round(sy)], look:[round(yaw), round(pitch)], delta, aim:[round(ax), round(ay)],
      pan:[round(state.panX), round(state.panY)], returning:returning.slice(), clutch,
      hover:controls[hovered], held:controls[held], action:controls[acted], flags
    }
    const issues = []
    const raw = record.raw
    clutch = false
    if (mode === 2) {
      for (let i = 0; i < 2; i++) {
        const axis = i ? "Y" : "X"
        if (Math.abs(delta[i]) > .003) continue
        if (i && Math.abs(pitch) >= 84.99 && Math.sign(sy) === -Math.sign(pitch)) continue
        if (!i && Math.abs(sx) > 180 && Math.abs(sx - 360 * Math.round(sx / 360)) < .01) continue
        if (Math.abs(record.command[i]) > .01) issues.push("turnMissing" + axis)
        else if (Math.abs(raw[i]) >= 2 && !record.clutch && !(buttons & 2)) {
          if (returning[i] || last?.returning[i] || last?.pan[i] * raw[i] < 0) issues.push("return" + axis)
          else if (!(flags & 32)) issues.push("filtered" + axis)
        }
      }
    } else if (mode === 1) {
      if (hovered && !held && (!source.locked || source.drifting) && zone !== "unknown" && zone !== "canvas")
        issues.push("hoverOutside")
      if (flags & 1) {
        if (!acted && hovered && !(flags & 8) && !held) issues.push("actionMissing")
        pendingClick = 0
      } else if (pendingClick && now - pendingClick > 240) {
        issues.push("pressMissing")
        pendingClick = 0
      }
      if (!held && !(flags & 16)) {
        if (Math.abs(sx) > .005 && Math.abs(yaw) < 115.99 && !delta[0]) issues.push("turnMissingX")
        if (Math.abs(sy) > .005 && pitch > -45.99 && pitch < 79.99 && !delta[1]) issues.push("turnMissingY")
      }
    }
    if (source.drifting && !last?.wasDrifting) issues.push("drifting")
    if (issues.length) record.notes = issues
    const changed = !last || last.hover !== record.hover || last.held !== record.held ||
      last.flags !== flags || last.notes?.join() !== record.notes?.join()
    if (raw[4] || changed || acted || now - lastWritten > 850 ||
        ((delta[0] || delta[1] || issues.length) && now - lastWritten > 100)) {
      write("frame", record)
      lastWritten = now
    }
    last = {...record, wasDrifting:source.drifting}
    lastAt = now
  }

  const watch = (node, type, fn) => node.addEventListener(type, fn, {capture:true, passive:true})
  watch(window, "mousemove", e => {
    if (!mode || document.hidden) return
    locate(e)
    if ((e.buttons & 2) && (!state?.locked || state?.drifting)) clutch = true
    if (!since) { since = performance.now(); first = position }
    movement[0] += e.movementX
    movement[1] -= e.movementY
    movement[2] += Math.abs(e.movementX)
    movement[3] += Math.abs(e.movementY)
    movement[4]++
  })
  for (const kind of ["pointerdown","pointerup","pointercancel","click","gotpointercapture","lostpointercapture"]) {
    watch(window, kind, e => {
      if (!mode || e.pointerType && e.pointerType !== "mouse") return
      if (kind !== "gotpointercapture" && kind !== "lostpointercapture") locate(e)
      const off = e.target !== canvas
      const past = zone !== "canvas" && !document.pointerLockElement
      if (mode === 1 && kind === "pointerdown" && e.button === 0 && !off) pendingClick = performance.now()
      write(kind, {...target(), button:e.button, hitCanvas:!off,
                   notes: (off || past) && kind === "pointerdown" ? [last?.hover ? "clickOffTarget" : "offCanvas"] :
                     past && last?.held && kind === "pointerup" ? ["releaseOutside"] : undefined})
    })
  }
  for (const name of ["mouseenter", "mouseleave"]) {
    canvas.addEventListener(name, e => {
      if (!mode) return
      area = canvas.getBoundingClientRect()
      locate(e)
      write(name, {...target(), notes: name === "mouseleave" && last?.hover && !last.held ? ["targetAtExit"] : undefined})
    })
  }
  for (const kind of ["mouseout", "mouseover"]) {
    watch(window, kind, e => {
      if (!mode || e.relatedTarget !== null) return
      locate(e)
      if (kind === "mouseout") zone = "outside"
      write(kind === "mouseout" ? "windowLeave" : "windowEnter", {...target(),
            notes: kind === "mouseout" && last?.hover && !last.held ? ["targetAtExit"] : undefined})
      if (kind === "mouseout") flush()
    })
  }
  for (const kind of ["focus", "blur"]) canvas.addEventListener(kind, () => {
    if (mode) write(kind === "focus" ? "canvasFocus" : "canvasBlur", target())
  })
  for (const kind of ["focus", "blur"]) window.addEventListener(kind, () => {
    if (kind === "blur" && zone !== "outside") zone = "unknown"
    write(kind, target())
    flush()
  })
  for (const kind of ["pointerlockchange","pointerlockerror","visibilitychange"]) {
    watch(document, kind, () => {
      if (kind === "pointerlockchange") { zone = "unknown"; position = null }
      write(kind, target())
      flush()
    })
  }
  watch(window, "keydown", e => {
    if (e.repeat || e.altKey || e.ctrlKey || e.metaKey || document.hidden) return
    if (e.code === "F8") {
      marks++
      write("mark", {...target(), mark:marks})
      banner()
      flush()
    } else if (mode && ["Tab","Escape","KeyE"].includes(e.code)) {
      write(e.code, target())
    }
  })
  watch(window, "resize", size)
  watch(window, "pagehide", () => { write("end", target()); flush() })
  setInterval(() => {
    if (mode && since && performance.now() - since > 400 && performance.now() - lastAt > 400)
      write("noFrame", {...target(), ...takeMotion()})
    flush()
  }, 600)
  window.abyssInputTrace = {event, frame}
  banner()
  size()
  write("start")
  flush()
})()
