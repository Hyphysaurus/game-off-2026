// D-0404: web builds only (a .jspre runs before the game's code, in every WebGL build).
// Unity's web audio plays compressed clips (the music, set to Streaming) through <audio> elements fed from a blob URL of
// the clip's data. When a clip is unloaded (a scene change), Unity revokes that URL; a channel that still points at it and
// is then started gets play() rejected with NotSupportedError ("Failed to load because no supported source was found").
// Unity's own handler lets only NotAllowedError pass and throws the rest again, and its page turns that unhandled
// rejection into an alert box. The clip's data is already gone, so there is nothing to play: the refusal is caught here,
// noted in the console, and the alert never shows. Every other error goes through as before.
(function () {
  if (typeof HTMLMediaElement === "undefined" || !HTMLMediaElement.prototype.play) return;
  var original = HTMLMediaElement.prototype.play;
  if (original.shiftJamQuiet) return;
  var quiet = function () {
    var result = original.apply(this, arguments);
    if (!result || typeof result.catch !== "function") return result;
    var element = this;
    return result.catch(function (error) {
      if (error && error.name === "NotSupportedError") {
        console.warn("SHIFTBOX: a sound could not play (its data was unloaded): " + (element.currentSrc || element.src || "no source"));
        return undefined;
      }
      throw error;
    });
  };
  quiet.shiftJamQuiet = true;
  HTMLMediaElement.prototype.play = quiet;
})();
