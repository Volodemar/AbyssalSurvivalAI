mergeInto(LibraryManager.library, {
  AbyssTraceFrame: function(frame, dt, dx, dy, sx, sy, oldYaw, oldPitch, yaw, pitch, ax, ay, hover, held, action, flags) {
    var trace = window.abyssInputTrace;
    if (trace) trace.frame(Module.abyssPointer, frame, dt, dx, dy, sx, sy, oldYaw, oldPitch, yaw, pitch,
                           ax, ay, hover, held, action, flags);
  },
  AbyssMode: function(mode) {
    var canvas = Module.canvas;
    var state = Module.abyssPointer;
    if (!state) {
      state = Module.abyssPointer = { mode: 0, pending: false, locked: false, pause: false, x: 0, y: 0, edge: false, pointer: null };
      state.center = function() {
        state.panX = state.panY = 0;
      };
      state.resetTracking = function() {
        state.drifting = false;
        state.lockX = state.lockY = null;
        state.moved = 0;
      };
      state.sync = function() {
        var locked = document.pointerLockElement === canvas;
        if (state.locked !== locked) {
          if (!locked && state.mode !== 0 && !state.repair) state.pause = true;
          state.repair = false;
          state.locked = locked;
          state.resetTracking();
          state.center();
          state.x = state.y = 0;
          state.edge = false;
        }
        return locked && !state.drifting;
      };
      state.request = function() {
        state.sync();
        if (state.mode === 0 || state.pause || state.locked || !canvas.requestPointerLock ||
            document.hidden || !document.hasFocus()) return;
        if (state.pending && performance.now() - state.pending < 1500) return;
        if (document.activeElement !== canvas) canvas.focus({preventScroll:true});
        var request = state.pending = performance.now();
        if (window.abyssInputTrace) window.abyssInputTrace.event("request", state);
        var failed = function(reason) {
          if (window.abyssInputTrace) window.abyssInputTrace.event("denied", state, reason && reason.name);
          if (state.pending === request) state.pending = false;
        };
        try {
          var result = canvas.requestPointerLock();
          if (result && result.catch) result.catch(failed);
        } catch (error) {
          failed();
        }
      };
      document.addEventListener("pointerlockerror", function() { state.pending = false; });
      document.addEventListener("pointerlockchange", function() {
        state.pending = false;
        if (state.sync() && state.mode === 0) document.exitPointerLock();
      });
      window.addEventListener("keydown", function(e) {
        if (e.repeat || e.altKey || e.ctrlKey || e.metaKey || state.mode === 0) return;
        if (e.code === "Tab") {
          e.preventDefault();
          if (state.mode === 1) {
            state.fromTab = true;
            state.request();
          }
        }
        if (e.code === "Escape") state.pause = true;
      }, true);
      window.addEventListener("pointerdown", function(e) {
        if (state.mode === 0 || state.pause || e.pointerType !== "mouse") return;
        if (state.mode === 2) {
          e.preventDefault();
          if (document.activeElement !== canvas) canvas.focus({preventScroll:true});
        } else if (e.target !== canvas) return;
        if (state.sync()) return;
        if (e.isTrusted && e.button === 0 && state.locked && state.drifting) {
          state.repair = true;
          document.exitPointerLock();
        }
        if (e.button === 2) state.center();
        if (e.target === canvas && canvas.setPointerCapture && e.isTrusted && !state.pending && !state.locked) {
          try {
            canvas.setPointerCapture(e.pointerId);
            state.pointer = e.pointerId;
          } catch (error) {
            state.pointer = null;
          }
        }
      }, true);
      canvas.addEventListener("lostpointercapture", function() { state.pointer = null; });
      window.addEventListener("click", function(e) {
        if (state.mode === 0 || state.pause || e.button !== 0 || !e.isTrusted) return;
        if (state.mode === 2) e.preventDefault();
        else {
          var bounds = canvas.getBoundingClientRect();
          if (e.target !== canvas || e.clientX < bounds.left || e.clientX >= bounds.right ||
              e.clientY < bounds.top || e.clientY >= bounds.bottom) return;
        }
        state.request();
      }, true);
      var keepFocus = function(e) {
        if (state.mode === 2 && !state.pause) e.preventDefault();
      };
      window.addEventListener("mousedown", keepFocus, true);
      window.addEventListener("dragstart", keepFocus, true);
      window.addEventListener("auxclick", keepFocus, true);
      window.addEventListener("contextmenu", keepFocus, true);
      state.steer = function(axis, position, motion) {
        if (motion === 0) return;
        var outward = position * motion > 0;
        state[axis] = outward && Math.abs(position) >= .35 ? Math.max(-1, Math.min(1, position)) : 0;
      };
      canvas.addEventListener("mouseleave", function(e) {
        if (state.mode === 0 || state.fromTab || state.pause || !document.hasFocus()) return;
        var rect = canvas.getBoundingClientRect();
        var dx = (e.clientX - rect.left) * 2 / rect.width - 1;
        var dy = 1 - (e.clientY - rect.top) * 2 / rect.height;
        var extent = Math.max(Math.abs(dx), Math.abs(dy));
        if (state.sync()) {
          if (state.mode !== 2 || extent < .999 || state.lockX === null) return;
          state.drifting = true;
        }
        if (state.mode === 2) {
          if (!(e.buttons & 2)) {
            if (Math.abs(dx) >= .999) state.panX = Math.sign(dx);
            if (Math.abs(dy) >= .999) state.panY = Math.sign(dy);
          }
          return;
        }
        if (extent > 0) {
          state.edgeX = dx / extent;
          state.edgeY = dy / extent;
          state.edge = true;
        }
      });
      canvas.addEventListener("mouseenter", function() {
        state.edge = false;
        if (state.mode === 2 && !state.sync()) {
          state.panX = state.panY = 0;
        }
      });
      document.addEventListener("mousemove", function(e) {
        if (state.mode === 0 || state.pause) return;
        var captured = state.sync();
        if (state.mode === 2 && captured && e.isTrusted) {
          var shifted = state.lockX !== null && (state.lockX !== e.clientX || state.lockY !== e.clientY);
          state.moved = shifted ? state.moved + 1 : 0;
          if (state.moved >= 2) {
            state.drifting = true;
            captured = false;
          }
          state.lockX = e.clientX;
          state.lockY = e.clientY;
        }
        if (!captured && (e.buttons & 2)) return;
        var x = e.movementX || 0;
        var y = -(e.movementY || 0);
        if (state.mode === 2 && !captured) {
          var r = canvas.getBoundingClientRect();
          state.steer("panX", (e.clientX - r.left) * 2 / r.width - 1, x);
          state.steer("panY", 1 - (e.clientY - r.top) * 2 / r.height, y);
        }
        state.x += x;
        state.y += y;
      });
      var suspend = function() {
        state.edge = state.fromTab = false;
        state.x = state.y = 0;
        state.center();
        if (state.mode !== 0) state.pause = true;
      };
      window.addEventListener("blur", suspend);
      document.addEventListener("visibilitychange", function() {
        if (document.hidden) suspend();
      });
    }
    if (state.pointer !== null && canvas.hasPointerCapture(state.pointer))
      canvas.releasePointerCapture(state.pointer);
    state.mode = mode;
    if (mode === 0 || !state.locked) state.resetTracking();
    state.x = state.y = 0;
    state.edge = state.pause = false;
    state.center();
    canvas.classList.toggle("piloting", mode !== 0);
    document.body.classList.toggle("diving", mode === 2);
    if (window.abyssInputTrace) window.abyssInputTrace.event("mode", state);
    if (mode === 0) {
      state.pending = false;
      if (document.pointerLockElement === canvas) document.exitPointerLock();
    } else if (!state.fromTab) state.request();
    state.fromTab = false;
  },
  AbyssInput: function(axis) {
    var state = Module.abyssPointer;
    if (!state) return 0;
    if (axis === 0) return state.sync() ? 1 : 0;
    if (axis === 1) {
      state.sync();
      return state.pause ? 1 : 0;
    }
    if (axis === 4) return state.edge ? 1 : 0;
    if (axis === 5) return state.edgeX;
    if (axis === 6) return state.edgeY;
    if (axis === 7) return state.panX;
    if (axis === 8) return state.panY;
    var name = axis === 2 ? "x" : "y";
    var amount = state[name];
    state[name] = 0;
    return amount;
  }
});
