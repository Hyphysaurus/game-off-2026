// D-0402: web builds only (a .jspre runs before the game's code, in every WebGL build).
// The game locks the mouse (Cursor.lockState = Locked) in about 20 places, some of them not inside a click or key press.
// Browsers refuse a pointer lock asked for outside a user's input and REJECT the promise requestPointerLock returns;
// Unity's page turns that unhandled rejection into an alert box ("NotAllowedError: Element.requestPointerLock() was not
// called from inside a short running user-generated event handler"). The refusal changes nothing (the lock comes with
// the player's next click), so it is caught here and the alert never shows.
(function () {
  if (typeof Element === "undefined" || !Element.prototype.requestPointerLock) return;
  var original = Element.prototype.requestPointerLock;
  if (original.shiftJamQuiet) return;
  var quiet = function () {
    var result;
    try { result = original.apply(this, arguments); }
    catch (e) { return undefined; }
    if (result && typeof result.catch === "function") result.catch(function () {});
    return result;
  };
  quiet.shiftJamQuiet = true;
  Element.prototype.requestPointerLock = quiet;
})();
