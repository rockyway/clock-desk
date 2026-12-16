// Plays the app's own chime. The sound is only downloaded when someone asks to hear it.
(() => {
  const button = document.getElementById("play");
  const label = button.textContent;
  let sound;

  function show(text) {
    if (button.textContent !== text) button.textContent = text;
  }

  button.hidden = false;
  button.addEventListener("click", () => {
    if (!sound) {
      sound = new Audio("audio/three-oclock.mp3");
      sound.addEventListener("ended", () => show(label));
    }
    if (sound.paused) {
      sound.currentTime = 0;
      show("Stop");
      // Stopping before the sound has loaded also ends up here; only a real failure needs a message.
      sound.play().catch(e => show(e.name === "AbortError" ? label : "The sound could not be played"));
    } else {
      sound.pause();
      show(label);
    }
  });
})();
