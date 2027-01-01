mergeInto(LibraryManager.library, {
  AbyssTraceFrame: function(frame, dt, dx, dy, sx, sy, oldYaw, oldPitch, yaw, pitch, ax, ay, hover, held, action, flags) {
    var trace = window.abyssInputTrace;
    if (trace) trace.frame(Module.abyssPointer, frame, dt, dx, dy, sx, sy, oldYaw, oldPitch, yaw, pitch,
                           ax, ay, hover, held, action, flags);
  },
  AbyssScreen: function(command) {
    var state = Module.abyssPointer;
    return state ? state.screen(command) : -1;
  },
  AbyssMode: function(mode) {
    var canvas = Module.canvas;
    var state = Module.abyssPointer;
    if (!state) {
      state = Module.abyssPointer = { mode:0, phase:"ui", pause:false };
      var serial = 0, timer, promised, retryOnKey, watch, gesture, entry;
      var lastX, lastY, drift, sumX, sumY, resized, trimEntry;

      function trace(type, error) {
        if (window.abyssInputTrace) window.abyssInputTrace.event(type, state, error);
      }
      function owns() {
        return document.pointerLockElement === canvas;
      }
      function active() {
        return (state.mode || entry && entry.capture) && !state.pause && !document.hidden && document.hasFocus();
      }
      function inside(e, rect) {
        return e.clientX >= rect.left && e.clientX < rect.right && e.clientY >= rect.top && e.clientY < rect.bottom;
      }
      function beyondVerticalEdge(e) {
        if (state.phase !== "lock" || fullscreen || e.button !== 0 || lastY === null ||
            typeof navigator === "undefined" || !/Linux/.test(navigator.userAgent) ||
            !/OPR\//.test(navigator.userAgent) || /Android/.test(navigator.userAgent)) return false;
        var y = e.clientY - sumY;
        return sumY > 0 && y < 0 || sumY < 0 && y >= height;
      }
      function change(phase) {
        clearTimeout(timer);
        state.phase = phase;
        state.resetEdge = true;
        var id = ++serial;
        if (phase === "release" || phase === "restore" || phase === "request") {
          timer = setTimeout(function() {
            if (id === serial) sync(true, "Timeout");
          }, 1500);
        }
        return id;
      }
      function zero() {
        lastX = lastY = null;
        sumX = sumY = drift = 0;
        resized = state.edge = state.entered = trimEntry = false;
      }
      function clearMotion() {
        state.x = state.y = state.freeX = state.freeY = 0;
        state.press = state.released = null;
      }
      function holding() {
        return gesture && !gesture.up;
      }
      function cancel() {
        var g = gesture;
        gesture = null;
        state.held = false;
        if (g && canvas.hasPointerCapture && canvas.hasPointerCapture(g.id))
          canvas.releasePointerCapture(g.id);
      }
      function exitScreen() {
        if (!document.fullscreenElement || !document.exitFullscreen) return;
        var result = document.exitFullscreen();
        if (result && result.catch) result.catch(function() {});
      }
      function suspend() {
        if (entry) {
          clearTimeout(entry.timer);
          if (!entry.existing) exitScreen();
          entry = null;
        }
        state.pause = !!state.mode;
        var releasing = state.phase === "release";
        change("ui");
        retryOnKey = state.recenter = false;
        watch = null;
        cancel();
        clearMotion();
        zero();
        if (owns() && !releasing) document.exitPointerLock();
      }
      var originX, originY, width, height, fullscreen;
      function rememberWindow() {
        fullscreen = !!document.fullscreenElement;
        originX = window.screenX;
        originY = window.screenY;
        width = window.innerWidth;
        height = window.innerHeight;
      }
      function checkWindow() {
        if (!state.mode || state.pause) return;
        if (document.fullscreenElement) {
          fullscreen = true;
          return;
        }
        var reason;
        if (fullscreen) reason = "fullscreenLost";
        else if (state.phase !== "lock" || !owns()) return;
        else if (width !== window.innerWidth || height !== window.innerHeight) reason = "windowResized";
        else if (originX !== window.screenX || originY !== window.screenY) reason = "windowMoved";
        if (reason) {
          trace(reason);
          suspend();
        }
      }
      state.checkWindow = checkWindow;
      function updateEscape() {
        var keyboard = typeof navigator !== "undefined" && navigator.keyboard;
        if (!keyboard || !keyboard.lock || !keyboard.unlock) return;
        try {
          if (document.fullscreenElement) keyboard.lock(["Escape"]).catch(function() {});
          else keyboard.unlock();
        } catch (error) {}
      }
      document.addEventListener("fullscreenchange", function() {
        checkWindow();
        if (!document.fullscreenElement) updateEscape();
      });
      function request(restoring) {
        if (!active() || holding() || owns() || state.phase !== (restoring ? "release" : "free")) return;
        if (document.activeElement !== canvas) canvas.focus({preventScroll:true});
        var id = change(restoring ? "restore" : "request");
        promised = false;
        trace("request");
        function denied(error) {
          if (id === serial) sync(true, error && error.name);
        }
        try {
          var result = canvas.requestPointerLock();
          if (result && result.catch) {
            promised = true;
            result.catch(denied);
          }
        } catch (error) {
          denied(error);
        }
      }
      function sync(failed, error) {
        var phase = state.phase;
        if (!active()) {
          if (phase !== "ui" || owns()) suspend();
          return;
        }
        if (owns()) {
          if (phase === "lock" || (phase === "release" && !failed)) return;
          if (phase === "release") {
            watch = null;
            trace("relockFailed");
          }
          cancel();
          zero();
          retryOnKey = false;
          rememberWindow();
          change("lock");
          if (phase === "restore") {
            if (watch) watch.until = performance.now() + 750;
            trace("relocked");
          }
        } else if (phase === "release") {
          zero();
          request(true);
        } else if (phase === "lock") {
          suspend();
        } else if (failed && (phase === "request" || phase === "restore")) {
          watch = null;
          change("free");
          trace("denied", error);
          if (phase === "restore") trace("relockFailed");
        }
      }
      function watchJump(restarting) {
        var now = performance.now();
        watch = { x:restarting ? sumX : 0, y:restarting ? sumY : 0, first:true, last:now, until:now + 750 };
      }
      function recover() {
        if (!active() || state.phase !== "lock" || !owns()) return;
        if (holding()) {
          gesture.drift = true;
          return;
        }
        retryOnKey = true;
        watchJump(true);
        change("release");
        trace("driftRelock");
        try {
          document.exitPointerLock();
        } catch (error) {
          sync(true, error.name);
        }
      }
      state.screen = function(command) {
        if (command === 0) {
          if (!entry) return -1;
          if (!entry.ready) return 0;
          if (document.fullscreenElement) return 1;
          suspend();
          return -1;
        }
        var warning = document.getElementById("screen-warning");
        if (command < 0) {
          if (warning) warning.hidden = true;
          exitScreen();
          return 0;
        }
        if (entry || state.mode || !document.hasFocus() || document.hidden) return -1;
        if (warning) warning.hidden = true;
        var pending = entry = { capture:command === 1, ready:false, existing:!!document.fullscreenElement };
        function denied() {
          if (entry !== pending) return;
          suspend();
          if (warning) warning.hidden = false;
        }
        function ready() {
          if (entry !== pending) {
            if (!entry && !state.mode) exitScreen();
            return;
          }
          if (!document.fullscreenElement) return denied();
          clearTimeout(pending.timer);
          pending.ready = true;
          rememberWindow();
          updateEscape();
        }
        var root = document.documentElement;
        if (!document.fullscreenEnabled || !root.requestFullscreen) {
          denied();
          return -1;
        }
        if (pending.capture) {
          change("free");
          request(false);
        }
        try {
          if (document.fullscreenElement) ready();
          else {
            pending.timer = setTimeout(denied, 5000);
            root.requestFullscreen().then(ready, denied);
          }
        } catch (error) {
          denied();
        }
        return entry ? 0 : -1;
      };
      state.sync = sync;
      state.setMode = function(next) {
        var prepared = entry && entry.capture;
        if (entry) clearTimeout(entry.timer);
        entry = null;
        var suit = state.mode === 1 && next === 2 && gesture && gesture.button === 0;
        state.mode = next;
        state.pause = false;
        if (!next || !active()) suspend();
        else {
          if (!suit) cancel();
          clearMotion();
          state.recenter = state.entered = false;
          state.resetEdge = true;
          if (state.phase === "ui") {
            rememberWindow();
            zero();
            change("free");
          }
          sync();
          if (!prepared && !suit && state.phase === "free") request(false);
        }
        canvas.classList.toggle("piloting", next !== 0);
        document.body.classList.toggle("diving", next === 2);
        trace("mode");
      };
      document.addEventListener("pointerlockchange", function() { sync(); });
      document.addEventListener("pointerlockerror", function() {
        if (!promised && (state.phase === "request" || state.phase === "restore"))
          sync(true, "PointerLockError");
      });
      window.addEventListener("blur", suspend);
      document.addEventListener("visibilitychange", function() {
        if (document.hidden) suspend();
      });
      window.addEventListener("keydown", function(e) {
        if (!active() || !e.isTrusted || e.repeat || e.isComposing || e.altKey || e.ctrlKey || e.metaKey) return;
        if (e.code === "Escape") return suspend();
        if (e.code === "Tab") e.preventDefault();
        if (holding()) return;
        sync();
        if (retryOnKey && state.phase === "free" && document.activeElement === canvas &&
            /^(Key[WASDE]|Space|Arrow(Left|Right|Up|Down))$/.test(e.code)) {
          retryOnKey = false;
          trace("keyRetry");
          request(false);
        }
      }, true);

      window.addEventListener("pointerdown", function(e) {
        if (!state.mode || !active() || !e.isTrusted || e.pointerType !== "mouse" || e.button < 0 || e.button > 2) return;
        if (state.mode === 2 || (e.target === canvas && owns())) e.preventDefault();
        if (e.target !== canvas) return;
        sync();
        var free = state.phase === "free";
        if (!free && state.phase !== "lock") return;
        if (free && !inside(e, canvas.getBoundingClientRect())) return;
        if (holding()) {
          if (gesture.id !== e.pointerId) return;
          abort(gesture.id);
        }
        if (document.activeElement !== canvas) canvas.focus({preventScroll:true});
        gesture = { id:e.pointerId, button:e.button, up:false };
        if (beyondVerticalEdge(e)) gesture.started = e.timeStamp;
        if (state.mode === 1 && e.button === 0) {
          state.held = true;
          state.released = null;
          state.press = { x:state.x, y:state.y };
        }
        if (state.mode === 1 && e.button === 2) state.recenter = true;
        if (!free) return;
        if (canvas.setPointerCapture) {
          try { canvas.setPointerCapture(e.pointerId); } catch (error) {}
        }
      }, true);
      function abort(id) {
        if (!gesture || gesture.id !== id) return;
        cancel();
        clearMotion();
        state.recenter = false;
      }
      window.addEventListener("pointercancel", function(e) { abort(e.pointerId); }, true);
      canvas.addEventListener("lostpointercapture", function(e) {
        if (holding()) abort(e.pointerId);
      });
      window.addEventListener("pointerup", function(e) {
        if (!e.isTrusted || !gesture || gesture.id !== e.pointerId) return;
        if (gesture.button !== e.button || e.buttons) return abort(e.pointerId);
        gesture.up = true;
        if (gesture.started != null && e.timeStamp >= gesture.started && e.timeStamp - gesture.started < 16) {
          gesture.drift = true;
          trace("verticalRelease");
        }
        if (state.held) state.released = { x:state.x, y:state.y };
        state.held = false;
      }, true);
      function finishClick(e) {
        if (!e.isTrusted || !gesture) return;
        var anonymousClick = state.phase === "lock" && e.pointerId === 0 && !e.pointerType;
        if (!anonymousClick && e.pointerId != null && e.pointerId !== gesture.id) return;
        if (!gesture.up || e.buttons) return;
        var g = gesture;
        cancel();
        if (e.button !== g.button || e.target !== canvas || !active()) return;
        e.preventDefault();
        sync();
        if (state.phase === "lock") {
          if (g.drift) return recover();
          watchJump(false);
          trace("clickHeld");
        } else if (state.phase === "free" && e.button === 0 && inside(e, canvas.getBoundingClientRect())) {
          retryOnKey = true;
          request(false);
        }
      }
      window.addEventListener("click", finishClick, true);
      window.addEventListener("auxclick", finishClick, true);
      function keepFocus(e) {
        if (!state.pause && (state.mode === 2 || (state.mode === 1 && e.target === canvas))) e.preventDefault();
      }
      ["mousedown","dragstart","selectstart","auxclick","contextmenu"].forEach(function(type) {
        window.addEventListener(type, keepFocus, true);
      });
      window.addEventListener("resize", function() {
        checkWindow();
        if (owns()) resized = true;
      });
      function leave(e) {
        if (!active()) return;
        sync();
        if (state.phase === "lock") {
          if (lastX !== null && !inside(e, canvas.getBoundingClientRect())) recover();
        } else if (state.phase === "free") {
          state.edge = true;
          clearMotion();
        }
      }
      function enter() {
        if (!state.edge) return;
        state.edge = false;
        state.entered = trimEntry = true;
      }
      canvas.addEventListener("mouseleave", leave);
      window.addEventListener("mouseout", function(e) {
        if (e.relatedTarget === null) leave(e);
      }, true);
      canvas.addEventListener("mouseenter", enter);
      function jump(e, x, y) {
        var first = lastX === null || (watch && watch.first);
        var shifted = lastX !== null && !resized && (lastX !== e.clientX || lastY !== e.clientY);
        drift = shifted ? drift + 1 : 0;
        lastX = e.clientX;
        lastY = e.clientY;
        if (first || resized) {
          var size = Math.max(Math.abs(x) / canvas.clientWidth, Math.abs(y) / canvas.clientHeight);
          var resizeJump = resized && (Math.abs(x) > Math.max(512, canvas.clientWidth * .5) ||
                                       Math.abs(y) > Math.max(512, canvas.clientHeight * .5));
          resized = false;
          if (resizeJump) return "resizeJump";
          if (first && size > 1 && !inside(e, canvas.getBoundingClientRect())) return "marginJump";
        }
        if (!watch) return;
        var now = performance.now();
        if (now > watch.until || e.buttons) {
          watch = null;
          return;
        }
        var step = Math.max(Math.abs(x), Math.abs(y));
        var rest = Math.max(Math.abs(x + watch.x + sumX), Math.abs(y + watch.y + sumY));
        if (watch.first && step >= 512 && rest <= Math.min(32, step * .02)) return "lockJump";
        if (now - watch.last >= 100 && step >= 1024 && rest <= Math.min(512, step * .1) &&
            (Math.abs(x) > canvas.clientWidth || Math.abs(y) > canvas.clientHeight)) return "delayedJump";
        watch.first = false;
        watch.last = now;
      }
      document.addEventListener("mousemove", function(e) {
        if (!state.mode || state.pause || !e.isTrusted) return;
        sync();
        if (holding() && e.buttons === 0) abort(gesture.id);
        var x = e.movementX || 0;
        var y = -(e.movementY || 0);
        if (state.phase === "lock") {
          if (!x && !y) return;
          var skipped = jump(e, x, y);
          if (skipped) {
            watch = null;
            trace(skipped);
            return;
          }
          if (drift >= 2) {
            if (holding()) gesture.drift = true;
            else if (!e.buttons) return recover();
          }
          sumX += x;
          sumY += y;
        } else if (state.phase === "free") {
          var bounds = canvas.getBoundingClientRect();
          if (!inside(e, bounds)) return leave(e);
          enter();
          if (trimEntry) {
            trimEntry = false;
            var ratio = Math.min(1,
              x > 0 ? (e.clientX - bounds.left) / x : x < 0 ? (e.clientX - bounds.right) / x : 1,
              y > 0 ? (bounds.bottom - e.clientY) / y : y < 0 ? (bounds.top - e.clientY) / y : 1);
            x *= ratio;
            y *= ratio;
          }
          state.freeX += x;
          state.freeY += y;
        } else return;
        state.x += x;
        state.y += y;
      });
    }
    state.setMode(mode);
  },
  AbyssInput: function(axis) {
    var state = Module.abyssPointer;
    if (!state) return 0;
    if (axis === 1) state.checkWindow();
    if (axis === 0 || axis === 1) state.sync();
    if (axis === 0) return state.phase === "lock" ? 1 : 0;
    if (axis === 1) return state.pause ? 1 : 0;
    if (axis === 4) return state.edge ? 1 : 0;
    if (axis === 5 || axis === 6 || axis === 14) {
      var flag = axis === 5 ? "entered" : axis === 6 ? "recenter" : "resetEdge";
      var value = state[flag] ? 1 : 0;
      state[flag] = false;
      return value;
    }
    if (axis === 7) return Module.canvas.clientWidth;
    if (axis === 8) return Module.canvas.clientHeight;
    if (axis === 10) return state.press ? state.x - state.press.x : 0;
    if (axis === 11) return state.press ? state.y - state.press.y : 0;
    if (axis === 12) return state.freeX;
    if (axis === 13) return state.freeY;
    if (axis === 15) return state.phase === "free" ? 1 : 0;
    if (axis === 16) return state.press ? 1 : 0;
    if (axis === 17) return state.held ? 1 : 0;
    if (axis === 18) return state.released ? state.x - state.released.x : 0;
    if (axis === 19) return state.released ? state.y - state.released.y : 0;
    if (axis === 20) return document.fullscreenElement ? 1 : 0;
    if (axis === 2) return state.x;
    if (axis !== 3) return 0;
    var amount = state.y;
    state.x = state.y = state.freeX = state.freeY = 0;
    state.press = state.released = null;
    return amount;
  }
});
