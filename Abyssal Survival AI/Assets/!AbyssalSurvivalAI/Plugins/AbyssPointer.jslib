mergeInto(LibraryManager.library, {
  AbyssMode: function(mode) {
    var canvas = Module.canvas;
    var state = Module.abyssPointer;
    if (!state) {
      state = Module.abyssPointer = { mode: 0, pending: false, locked: false, pause: false, x: 0, y: 0, edge: false, pointer: null };
      state.request = function() {
        if (state.pending || state.locked || !canvas.requestPointerLock) return;
        state.pending = true;
        var failed = function() { state.pending = false; };
        try {
          var result = canvas.requestPointerLock();
          if (result && result.catch) result.catch(failed);
        } catch (error) {
          failed();
        }
      };
      document.addEventListener("pointerlockerror", function() { state.pending = false; });
      document.addEventListener("pointerlockchange", function() {
        var locked = document.pointerLockElement === canvas;
        if (state.locked && !locked && state.mode !== 0) state.pause = true;
        state.locked = locked;
        state.pending = false;
        state.x = state.y = 0;
        if (locked && state.mode === 0) document.exitPointerLock();
      });
      window.addEventListener("keydown", function(e) {
        if (e.repeat || e.altKey || e.ctrlKey || e.metaKey) return;
        if (e.code === "Tab" && state.mode !== 0) {
          e.preventDefault();
          if (state.mode === 1 && document.activeElement === canvas) {
            state.fromTab = true;
            state.request();
          }
        }
        if (e.code === "Escape" && state.mode !== 0) state.pause = true;
      }, true);
      canvas.addEventListener("pointerdown", function(e) {
        if (state.mode === 0 || state.locked || e.pointerType !== "mouse") return;
        if (canvas.setPointerCapture && e.isTrusted) {
          try {
            canvas.setPointerCapture(e.pointerId);
            state.pointer = e.pointerId;
          } catch (error) {
            state.pointer = null;
          }
        }
        if (e.button === 0) state.request();
      });
      canvas.addEventListener("lostpointercapture", function() { state.pointer = null; });
      canvas.addEventListener("mouseleave", function(e) {
        if (state.mode !== 1 || state.fromTab || state.locked || !document.hasFocus()) return;
        var rect = canvas.getBoundingClientRect();
        var dx = (e.clientX - rect.left) * 2 / rect.width - 1;
        var dy = 1 - (e.clientY - rect.top) * 2 / rect.height;
        var extent = Math.max(Math.abs(dx), Math.abs(dy));
        if (extent > 0) {
          state.edgeX = dx / extent;
          state.edgeY = dy / extent;
          state.edge = true;
        }
      });
      canvas.addEventListener("mouseenter", function() { state.edge = false; });
      document.addEventListener("mousemove", function(e) {
        if (state.mode === 0 || (!state.locked && (e.buttons & 2))) return;
        state.x += e.movementX || 0;
        state.y -= e.movementY || 0;
      });
      window.addEventListener("blur", function() {
        state.edge = false;
        state.x = state.y = 0;
        if (state.mode !== 0) state.pause = true;
      });
    }
    if (state.pointer !== null && canvas.hasPointerCapture(state.pointer))
      canvas.releasePointerCapture(state.pointer);
    state.mode = mode;
    state.x = state.y = 0;
    state.edge = state.pause = false;
    canvas.classList.toggle("piloting", mode !== 0);
    if (mode !== 0) {
      if (!state.fromTab && document.hasFocus()) state.request();
    } else if (document.pointerLockElement === canvas) document.exitPointerLock();
    state.fromTab = false;
  },
  AbyssInput: function(axis) {
    var state = Module.abyssPointer;
    if (!state) return 0;
    if (axis === 0) return state.locked ? 1 : 0;
    if (axis === 1) return state.pause ? 1 : 0;
    if (axis === 4) return state.edge ? 1 : 0;
    if (axis === 5) return state.edgeX;
    if (axis === 6) return state.edgeY;
    var name = axis === 2 ? "x" : "y";
    var amount = state[name];
    state[name] = 0;
    return amount;
  }
});
