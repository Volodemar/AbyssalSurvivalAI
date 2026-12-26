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
        state.x = state.y = state.buttons = 0;
        state.press = null;
        state.clickButton = null;
        state.edge = state.entered = state.trimEntry = state.recenter = state.placing = false;
        document.body.classList.remove("placing");
      };
      state.leave = function() {
        if (state.edge) return;
        state.edge = true;
        state.press = null;
        state.x = state.y = 0;
      };
      state.enter = function() {
        if (!state.edge) return;
        state.edge = false;
        state.entered = state.trimEntry = true;
        state.x = state.y = 0;
      };
      state.resetTracking = function() {
        state.drifting = state.resized = false;
        state.firstMove = true;
        state.lockX = state.lockY = null;
        state.moved = 0;
        state.sumX = state.sumY = 0;
        state.clickWatch = null;
      };
      state.startRelock = function(reason) {
        if (state.relock || state.pause || !state.mode || document.hidden || !document.hasFocus()) return;
        state.clickWatch = null;
        if (window.abyssInputTrace) window.abyssInputTrace.event(reason, state);
        if (!state.locked) {
          state.request();
          return;
        }
        var now = performance.now();
        var watch = reason === "clickRelock" ?
          { until:now + 750, last:now, first:true, x:state.sumX, y:state.sumY } : null;
        state.relock = { requested:false, until:now + 1500, watch:watch };
        try {
          document.exitPointerLock();
        } catch (error) {
          state.finishRelock(false);
        }
      };
      state.finishRelock = function(success) {
        if (!state.relock) return;
        var watch = state.relock.watch;
        state.relock = null;
        if (success) state.clickWatch = watch;
        else if (!watch && state.mode) state.pause = true;
        if (window.abyssInputTrace) window.abyssInputTrace.event(success ? "relocked" : "relockFailed", state);
      };
      state.sync = function() {
        var locked = document.pointerLockElement === canvas;
        if (state.locked !== locked) {
          if (!locked && state.mode !== 0 && !state.relock) state.pause = true;
          state.locked = locked;
          state.resetTracking();
          if (!state.relock) state.clear();
          else state.edge = state.entered = state.trimEntry = false;
        }
        if (state.relock) {
          if (state.pause || !state.mode || document.hidden || !document.hasFocus() ||
              performance.now() > state.relock.until) state.finishRelock(false);
          else if (locked && state.relock.requested) state.finishRelock(true);
        }
        return locked && !state.drifting;
      };
      state.request = function(retry) {
        state.sync();
        if (state.relock && !retry) return;
        if (state.mode === 0 || state.pause || state.locked || !canvas.requestPointerLock ||
            document.hidden || !document.hasFocus()) return;
        if (state.pending && performance.now() - state.pending < 1500) return;
        if (document.activeElement !== canvas) canvas.focus({preventScroll:true});
        var request = state.pending = performance.now();
        if (window.abyssInputTrace) window.abyssInputTrace.event("request", state);
        var failed = function(reason) {
          if (window.abyssInputTrace) window.abyssInputTrace.event("denied", state, reason && reason.name);
          if (state.pending === request) {
            state.pending = false;
            state.finishRelock(false);
          }
        };
        try {
          var result = canvas.requestPointerLock();
          if (result && result.catch) result.catch(failed);
        } catch (error) {
          failed(error);
        }
      };
      document.addEventListener("pointerlockerror", function() {
        state.pending = false;
        state.finishRelock(false);
      });
      document.addEventListener("pointerlockchange", function() {
        state.pending = false;
        if (state.sync()) {
          if (!state.mode || state.pause) document.exitPointerLock();
        } else if (state.relock && !state.relock.requested && !state.locked) {
          state.relock.requested = true;
          state.request(true);
        }
      });
      window.addEventListener("keydown", function(e) {
        if (e.repeat || e.altKey || e.ctrlKey || e.metaKey || state.mode === 0) return;
        if (e.code === "KeyR" && e.isTrusted && !e.shiftKey && !e.isComposing && !state.buttons) {
          state.sync();
          state.startRelock("manualRelock");
        }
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
        if (state.mode === 1 && e.target !== canvas) return;
        if (state.mode === 2) e.preventDefault();
        if (document.activeElement !== canvas) canvas.focus({preventScroll:true});
        var captured = state.sync();
        state.buttons = e.buttons;
        state.clickButton = e.isTrusted && !state.relock ? e.button : null;
        if (state.mode === 1 && state.clickButton === 0)
          state.press = { x:state.x, y:state.y };
        if (captured && state.mode === 1 && e.button === 2) state.recenter = true;
        if (captured || state.relock) return;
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
        if (e.pointerType === "mouse") state.buttons = e.buttons || 0;
        if (e.type === "pointercancel") state.press = state.clickButton = null;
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
      var finishClick = function(e) {
        if (!e.isTrusted || e.button !== state.clickButton) return;
        state.clickButton = null;
        if (!state.mode || state.pause || state.relock || e.buttons) return;
        var captured = state.sync();
        if (state.mode === 2) e.preventDefault();
        else {
          if (e.target !== canvas) return;
          if (!captured) {
            var bounds = canvas.getBoundingClientRect();
            if (e.clientX < bounds.left || e.clientX >= bounds.right ||
                e.clientY < bounds.top || e.clientY >= bounds.bottom) return;
          }
        }
        if (state.locked) state.startRelock("clickRelock");
        else if (e.button === 0) state.request();
      };
      window.addEventListener("click", finishClick, true);
      window.addEventListener("auxclick", finishClick, true);
      var keepFocus = function(e) {
        if (!state.pause && (state.mode === 2 || (state.mode === 1 && e.target === canvas))) e.preventDefault();
      };
      window.addEventListener("mousedown", keepFocus, true);
      window.addEventListener("dragstart", keepFocus, true);
      window.addEventListener("selectstart", keepFocus, true);
      window.addEventListener("resize", function() {
        if (state.mode && !state.pause && state.sync()) state.resized = true;
      });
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
        if (state.pause || state.relock) return;
        state.buttons = e.buttons;
        var x = e.movementX || 0;
        var y = -(e.movementY || 0);
        if (captured && e.isTrusted) {
          if ((state.firstMove || state.resized) && (x || y)) {
            var resized = state.resized;
            var first = state.firstMove;
            state.firstMove = state.resized = false;
            if (resized && (Math.abs(x) > Math.max(512, canvas.clientWidth * .5) ||
                            Math.abs(y) > Math.max(512, canvas.clientHeight * .5))) {
              if (window.abyssInputTrace) window.abyssInputTrace.event("resizeJump", state);
              return;
            }
            if (first && (Math.abs(x) > canvas.clientWidth || Math.abs(y) > canvas.clientHeight)) {
              var area = canvas.getBoundingClientRect();
              if (e.clientX < area.left || e.clientX >= area.right ||
                  e.clientY < area.top || e.clientY >= area.bottom) {
                if (window.abyssInputTrace) window.abyssInputTrace.event("marginJump", state);
                return;
              }
            }
          }
          state.sumX += x;
          state.sumY += y;
          var watch = state.clickWatch;
          if (watch && (x || y)) {
            var now = performance.now();
            var step = Math.max(Math.abs(x), Math.abs(y));
            var rest = Math.max(Math.abs(watch.x + state.sumX), Math.abs(watch.y + state.sumY));
            var reset = watch.first && step >= 512 && rest <= Math.min(32, step * .02);
            var delayed = now - watch.last >= 100 && step >= 1024 &&
              (Math.abs(x) > canvas.clientWidth || Math.abs(y) > canvas.clientHeight) &&
              rest <= Math.min(512, step * .1);
            if (now > watch.until || e.buttons) state.clickWatch = null;
            else if (reset || delayed) {
              state.sumX -= x;
              state.sumY -= y;
              state.clickWatch = null;
              if (window.abyssInputTrace)
                window.abyssInputTrace.event(reset ? "lockJump" : "delayedJump", state);
              return;
            } else {
              watch.last = now;
              watch.first = false;
            }
          }
          var shifted = state.lockX !== null && (state.lockX !== e.clientX || state.lockY !== e.clientY);
          state.moved = shifted ? state.moved + 1 : 0;
          if (state.moved >= 2) {
            state.drifting = true;
            captured = false;
          }
          state.lockX = e.clientX;
          state.lockY = e.clientY;
        }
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
    if (mode === 0) state.finishRelock(false);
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
    if (axis === 10 || axis === 11) {
      var direction = axis === 10 ? "x" : "y";
      return state.press ? state[direction] - state.press[direction] : 0;
    }
    if (axis === 3) state.press = null;
    var name = axis === 2 ? "x" : "y";
    var amount = state[name];
    state[name] = 0;
    return amount;
  }
});
