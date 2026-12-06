# SHIFTBOX devlog

Newest first. Each entry says what changed in a build players can download from
[hyphysaurus.itch.io/shiftbox](https://hyphysaurus.itch.io/shiftbox). The full decision log is `docs/DECISIONS.md`.

## v31 — 6 Dec 2026: the post-jam update, on Windows and in the browser

This changes the game during Game Off voting, so here is what changed (the jam's FAQ asks for a note). **The jam
build was v27**, and its source is commit `c0bf78a` in this repository. Windows and the web version are both v31 now.

- **Movement:** you come down from a jump faster, steer more in the air, and walk and run faster.
- **Trampolines:** more of them around the house, including one that bounces you up onto the claw machine.
- **Warp flags:** touch a flag to add it to the map, then travel between flags from the map (M, Left/Right, Enter).
- **3D dollhouse map:** M shows the house as a model you can spin, tilt and zoom. Rooms you haven't visited are closed
  cardboard boxes, and your character is shown where you are.
- **Gold star toast:** finding a star shows SHINY! in block letters with the star's name, and the star's slot fills
  with gold among that room's stars.
- **Smaller polish:** fewer map labels, a solid travel bar, a one-line rope tip, and rotating menu hints.
- **Smoother frame rate:**
  - Windows now waits for your screen's refresh (vSync), so frames come evenly and the PC runs cooler.
  - On high-resolution screens the browser draws fewer pixels: the scale is capped at 1.25.
  - Faraway shadows end sooner, and soft shadows are one quality step lower.
- **Web only, unchanged from v28:** there's no online play or Quit button in the browser.

## 5 Dec 2026: SHIFTBOX plays in the browser (web v28)

The itch page has a web version now, beside the Windows download. The Windows download is still v27, the jam build.
The web version is v28: it is built from the post-jam work, so it already has a few changes the download does not.

- **New in v28 (web):** warp flags, the fold-out house map, trampolines, and movement feel changes made after the
  jam.
- **Left out in the browser:** online play (Online, Parties) and the Quit button. A browser tab has no Quit, and online
  play needs services the web version does not carry.
- **Lighter for the web:** textures are smaller, some long sounds are lower quality, and two outdoor things (the pond
  water and the far mountains) are not lit by nearby lamps. The download is about 146 MB.
- **Browser crashes fixed on the way:** early web builds turned grey after a few minutes in Firefox and Edge. That came
  from a graphics limit in the browsers' WebGL on Windows; the shaders that hit it are now built without the part that
  crossed it.
- **Best in:** a desktop browser (Firefox, Edge or Chrome) with keyboard and mouse or a gamepad. Phones are not
  supported.

## 2 Dec 2026: a correction to the project's notes (no new build)

Nothing in the game changed. The build on itch is still v27.

- **Removed: the "not played" and "not reviewed" tags in `docs/STATUS.md` and `docs/DECISIONS.md`.** The AI coding tool
  wrote those tags as it finished each piece of work, to mark what it had not itself seen run. Read from outside, they
  said the game went untested, and that was not true: Hyphysaurus has playtested it since the start of the jam, and not
  every play was written down. The notes now say only what each check covered (compiled, measured, the scene check's
  result). The lists of what to look at in a next play are still there.
- **The plays that were logged** are in `docs/PLAYLOG.md`: since 18 Nov the game writes a row for every play in the
  editor (162 rows so far). Plays before that date, and plays of the downloaded builds, are not in it.
- The same edit changed one comment and two log lines in three editor-only scripts. No game code, scene or asset
  changed.
- The earlier wording is still in this repository's history.

## v27 — 1 Dec 2026: the hallway trapdoor leads to the living room again

One critical fix, in the voting period (Game Off's FAQ asks for a note of what changed).

- **Fixed: the hallway trapdoor dropped you onto a roof.** v26 made the house's roofs solid. One of them lies between
  the hallway's floor and the living room's ceiling, straight under the trapdoor, so the drop ended there and the only
  way off was over its edge, into the garden. That roof is open under the trapdoor now, and the drop lands in the living
  room as it did before v26. Every other roof stays solid, and nothing looks different.

## v26 — 1 Dec 2026, after submissions closed: three fixes

Game Off's FAQ asks that changes during voting be critical bug fixes, with a note of what changed. This is that note.

- **Fixed: falling through the roof.** The house's outer roofs were drawn but had no collision. Walking on them at kid
  size, you dropped into the kitchen. The whole roof is solid now.
- **Fixed: bumps on the Stairway Run where a climb levels out.** Six crests at the top of the stairs and at the tunnel's
  climb out threw the car. An invisible smooth surface now carries it over them (sharpest bend 9.1° -> 1.3° and
  5.5° -> 0.5°, measured on the road).
- **Changed: the bedside book run is open from the start.** Its S-H-I-F-T letters used to wait until the monsters under the
  bed were dealt with. They no longer do. This one is a small design change, not a bug fix.

Not in this build (they are new features, and wait until voting ends): a ledge grab in the 3D rooms and the flat
zones, a double jump, a second flat zone with ropes in the bedroom.

## v22 to v25 — 1 Dec 2026, submission day

SHIFTBOX was submitted to GitHub Game Off 2026 (theme: SHIFT) at 13:06 PST, 31 minutes before the close.

- **v22** (12:04): the first build of the day's work: the nest under the bed and its three night-lights, the couch run,
  the blanket fort's cloth, paint blasts in the Colour Corner, a trapdoor in the hallway, teaching tips, a loading card,
  and a second playable character.
- **v23** (13:19): the couch run's first hurdle lowered; the night-lights quicker to light and brighter.
- **v24** (13:29): a ball too big for the space under the bed taken out.
- **v25** (13:32): the couch run's steps, bridge and landing lowered so the run can be climbed. This is the build that
  was live when submissions closed.

## How the game is made

The design, direction and playtesting are Hyphysaurus's. The code is written with Claude Code (Anthropic), an AI coding
tool, under his direction and review. Art, animation, music and sound come from the licensed packs in the README's
credits.
