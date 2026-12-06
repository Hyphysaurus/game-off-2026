// D-0410: web builds only (a .jspre runs before the game's code, in every WebGL build).
// Unity draws the canvas at the browser's pixel scale (Module.devicePixelRatio, else window.devicePixelRatio): on a
// laptop at 150% or a high-DPI screen that is 2 to 4 times the pixels of the page's own size, the browser build's
// heaviest cost. This caps it at CAP while leaving lower scales alone; it is read live, so moving the window to another
// screen still works. A page template that sets devicePixelRatio itself is left as it is.
(function () {
  var CAP = 1.25;
  if (typeof Module === "undefined" || typeof window === "undefined") return;
  if (Module.devicePixelRatio !== undefined || Module.shiftJamPixelCap) return;
  Module.shiftJamPixelCap = true;
  Object.defineProperty(Module, "devicePixelRatio", {
    configurable: true,
    get: function () { return Math.min(window.devicePixelRatio || 1, CAP); }
  });
})();
