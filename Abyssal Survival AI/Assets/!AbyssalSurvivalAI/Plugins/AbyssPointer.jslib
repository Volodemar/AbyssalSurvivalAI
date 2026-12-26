mergeInto(LibraryManager.library, {
  AbyssMode: function(mode) {
    var canvas = Module.canvas;
    var state = Module.abyssPointer;
    if (!state) {
      state = Module.abyssPointer = { mode: 0, pending: false, locked: false, pause: false, x: 0, y: 0 };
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
        if (state.locked && !locked && state.mode === 2) state.pause = true;
        state.locked = locked;
        state.pending = false;
        state.x = state.y = 0;
        if (locked && state.mode === 0) document.exitPointerLock();
      });
      window.addEventListener("keydown", function(e) {
        if (e.repeat || e.altKey || e.ctrlKey || e.metaKey) return;
        if (e.code === "Tab" && state.mode !== 0) {
          e.preventDefault();
          if (state.mode === 1 && document.activeElement === canvas) state.request();
        }
        if (e.code === "Escape" && state.mode !== 0) state.pause = true;
      }, true);
      canvas.addEventListener("mousedown", function() {
        if (state.mode === 2 && !state.locked) state.request();
      });
      document.addEventListener("mousemove", function(e) {
        if (state.mode !== 2) return;
        if (state.locked) {
          state.x += e.movementX || 0;
          state.y -= e.movementY || 0;
        } else {
          var bounds = canvas.getBoundingClientRect();
          state.x = (e.clientX - bounds.left) * 2 / bounds.width - 1;
          state.y = 1 - (e.clientY - bounds.top) * 2 / bounds.height;
        }
      });
      window.addEventListener("blur", function() {
        if (state.mode === 2) state.pause = true;
      });
    }
    state.mode = mode;
    state.x = state.y = 0;
    state.pause = false;
    if (mode === 2) state.request();
    else if (document.pointerLockElement === canvas) document.exitPointerLock();
  },
  AbyssInput: function(axis) {
    var state = Module.abyssPointer;
    if (!state) return 0;
    if (axis === 0) return state.locked ? 1 : 0;
    if (axis === 1) return state.pause ? 1 : 0;
    var name = axis === 2 ? "x" : "y";
    var amount = state[name];
    if (state.locked) state[name] = 0;
    return amount;
  }
});
