# Bedroom Flat Zone — Bedside Book Run

First playable setup in Greybox, beside the first bedroom's bed. Root: `Bedside Book Run`, position `(50, 0, 32)`, running west to `(-12, 0, 32)`. Reusable prefab: `Assets/_Game/Prefabs/Flat/BedsideBookRun.prefab`.

## Intended loop

- Clear the four bedroom monsters; wait for existing messages and celebrations to finish.
- At toy size, deliberately walk through the entry rift. Side approaches and reverse approaches remain in 3D, including the first visit.
- Climb three book steps, cross the ruler bridge or use the lower recovery path, jump the gap, descend to the bookmark ledge and final book.
- Collect five independently saved S-H-I-F-T letters. Completing the letters gives the existing charge reward. The optional `bedside-books` star waits until exit, the camera's return blend, and existing messages finish.
- Exit returns control to the bedroom without a return teleport. No new opening cinematic or tutorial prompt.

## Verified

- Nine structural checks passed: five letters, two gates, deliberate first entry, accepted invited entry, side/reverse rejection, no exit teleport, unique objective star, and low platform bounds.
- Fresh test save: bedroom gate closed, four monsters required, rifts disabled, no letters or star.
- Simulated cleared-monster save unlocked rifts.
- Real character movement through the entry trigger activated the flat rail and camera.
- Simulated five letter pickups saved all five and the completion reward; star stayed unearned while held.
- Exit released the player; star stayed unearned during the camera return, then awarded afterward.
- Clearing the test save relocked rifts and reset letters, completion reward, and star.
- All three player save slots were backed up and restored exactly after testing.
- Final live rendering showed the books and original yellow-shirt character clearly. Between renders the scene fog was restored to enabled with density `0.055`.

## Limits and next pass

This was an isolated course check, not a full first-loop playthrough. Combat completion and letter pickup sequence were simulated. The full jumping route, all five physical pickup heights, repeat entry after Continue, and the intended 30–45 second duration still need a traversal pass.

The current saved scene uses Gaia's FlyCam with the gameplay Main Camera inactive. Tests temporarily used the existing gameplay camera in Play Mode; the saved camera setup was preserved. The character model was unchanged.

The live view revealed dense scene fog hiding the course from its distant side camera. BedsideBookRun now suppresses fog only during this course camera's render (including its return blend), restoring the original fog afterward. No global fog asset or outdoor settings were edited.

Preview: `Logs/bedside-course-preview.png` (overview rendered with a temporary preview light). Live final view: `Logs/bedside-final-play.png`. Structural results: `Logs/bedside-setup-checks.txt`. Isolated test helper: `Logs/BedsideRuntime.cs`. Pre-placement scene backup: `Logs/Greybox-before-bedside.unity.bak`.
