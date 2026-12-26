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
      state.clear = function() {
        state.x = state.y = 0;
        state.edge = state.entered = state.trimEntry = state.recenter = state.placing = false;
        document.body.classList.remove("placing");
      };
      state.leave = function() {
        if (state.edge) return;
        state.edge = true;
        state.x = state.y = 0;
      };
      state.enter = function() {
        if (!state.edge) return;
        state.edge = false;
        state.entered = state.trimEntry = true;
        state.x = state.y = 0;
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
          state.clear();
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
        if (e.button === 2) {
          state.x = state.y = state.travel = 0;
          state.placing = true;
          document.body.classList.add("placing");
        }
        if (e.target === canvas && canvas.setPointerCapture && e.isTrusted && !state.pending && !state.locked) {
          try {
            canvas.setPointerCapture(e.pointerId);
            state.pointer = e.pointerId;
          } catch (error) {
            state.pointer = null;
          }
        }
      }, true);
      var finishPlacement = function(e) {
        if (!state.placing) return;
        if (e.type === "pointerup" && e.button === 2 && state.mode === 1 && !state.edge && state.travel < 5)
          state.recenter = true;
        state.placing = false;
        document.body.classList.remove("placing");
      };
      window.addEventListener("pointerup", finishPlacement, true);
      window.addEventListener("pointercancel", finishPlacement, true);
      canvas.addEventListener("lostpointercapture", function(e) {
        state.pointer = null;
        finishPlacement(e);
      });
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
      var leave = function(e) {
        if (!state.mode || state.fromTab || state.pause) return;
        if (state.sync()) {
          if (state.lockX === null) return;
          var rect = canvas.getBoundingClientRect();
          if (e.clientX > rect.left && e.clientX < rect.right - 1 &&
              e.clientY > rect.top && e.clientY < rect.bottom - 1) return;
          state.drifting = true;
        }
        state.leave();
      };
      canvas.addEventListener("mouseleave", leave);
      window.addEventListener("mouseout", function(e) {
        if (e.relatedTarget === null) leave(e);
      }, true);
      canvas.addEventListener("mouseenter", function() {
        if (state.mode && !state.sync()) state.enter();
      });
      document.addEventListener("mousemove", function(e) {
        if (state.mode === 0 || state.pause) return;
        var captured = state.sync();
        if (captured && e.isTrusted) {
          var shifted = state.lockX !== null && (state.lockX !== e.clientX || state.lockY !== e.clientY);
          state.moved = shifted ? state.moved + 1 : 0;
          if (state.moved >= 2) {
            state.drifting = true;
            captured = false;
          }
          state.lockX = e.clientX;
          state.lockY = e.clientY;
        }
        var x = e.movementX || 0;
        var y = -(e.movementY || 0);
        if (!captured) {
          var bounds = canvas.getBoundingClientRect();
          if (e.clientX < bounds.left || e.clientX >= bounds.right ||
              e.clientY < bounds.top || e.clientY >= bounds.bottom) {
            state.leave();
            return;
          }
          if (state.edge) state.enter();
          if (state.trimEntry) {
            state.trimEntry = false;
            var inside = 1;
            if (x > 0) inside = Math.min(inside, (e.clientX - bounds.left) / x);
            if (x < 0) inside = Math.min(inside, (e.clientX - bounds.right) / x);
            if (y > 0) inside = Math.min(inside, (bounds.bottom - e.clientY) / y);
            if (y < 0) inside = Math.min(inside, (bounds.top - e.clientY) / y);
            x *= inside;
            y *= inside;
          }
          if (state.placing || (e.buttons & 2)) {
            if (state.placing) {
              state.travel += Math.abs(x) + Math.abs(y);
              if (!(e.buttons & 2)) finishPlacement(e);
            }
            return;
          }
        }
        state.x += x;
        state.y += y;
      });
      var suspend = function() {
        state.fromTab = false;
        state.clear();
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
    state.clear();
    state.pause = false;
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
    if (axis === 5 || axis === 6) {
      var flag = axis === 5 ? "entered" : "recenter";
      var value = state[flag] ? 1 : 0;
      state[flag] = false;
      return value;
    }
    if (axis === 7) return Module.canvas.clientWidth;
    if (axis === 8) return Module.canvas.clientHeight;
    if (axis === 9) return state.placing ? 1 : 0;
    var name = axis === 2 ? "x" : "y";
    var amount = state[name];
    state[name] = 0;
    return amount;
  }
});
