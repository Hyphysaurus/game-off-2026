# Backyard play test, 2026-12-21 (D-0549, D-0550, D-0551)

Headless play mode in Greybox, player driven by a virtual keyboard (`Assets/_Game/Scripts/Debug/YardPlaytest.cs`, only acts with `-yardtest`). Scene not saved, nothing committed, no game code changed. Raw results and pictures: `Logs/yardtest/` (`results-run.txt`, `results-probe.txt`, `results-chain.txt`).

The player was teleported to each activity. Routes between them, feel, sound and real frame rate were not tested.

## Problems found
1. **Bridge 2 (woods end, about -470,-930) has a rock on it.** `Stream/TSP_Rock_Small_01A` covers x -481..-461, z -941..-920, up to 3.9 above the lawn (deck top 1.5). A jumping toy stopped there on the centre line and 8 to one side; only the other side (-8) got past. Picture: `bridge-probe-2.png`.
2. **A toy cannot walk onto either bridge.** The deck stands 1.5 above the lawn, so walking into the end stops dead; it takes a jump. Life size also failed both in the first run: stopped at the near end of bridge 1, and part way along bridge 2 (cause not checked).
3. **Life size can end up on top of the fence** after jumping out of the stream heading west at z -300 (stood 56 up on `TSP_Fence_Wood_01A`). Picture: `stream-kid-end.png`.
4. Looks only: tall grass clumps fill the camera near bridge 2 and hide much of the mushroom grove (`bridge-side-2.png`, `mushrooms-front.png`); the hollow log's sides are gappy, you can see out through them (`log-inside.png`).

## Checks
| Check | Result | Evidence |
|---|---|---|
| Cross the stream off the bridges, toy | Passed | x -300 to -387, lowest 11.7 below lawn, jumped out |
| Cross the stream, life size | Passed (see 3) | crossed, then ended on the fence |
| Bridge 1, walking | Failed | stopped at the near end on all three lines |
| Bridge 1, toy jumping | Passed | crossed on all three lines |
| Bridges 1 and 2, life size | Failed | see 2 |
| Bridge 2, walking | Failed | stopped at the near end on all three lines |
| Bridge 2, toy jumping | Failed on 2 of 3 lines | rock (see 1) |
| Stepping stones | Passed | 19 of 19 landed, no missed tries (a bot with exact aim; says nothing about difficulty) |
| Water returns the toy to the start | Passed | |
| Mushrooms: get onto cap 1 | Passed | jump from 5 to 7 units out; from 9 it falls short |
| Mushrooms: chain to the star | Passed | 8 of 15 timings; needs forward within about 0.3 s of the first bounce and release close to the next cap. The first run failed because the bot jumped too late |
| Lanterns fill from the held flashlight | Passed | 3 of 3 |
| Nest sleeps when all three are lit | Passed | |
| Slimes wake and come | Passed | 4 active, reached the toy |
| Soldiers notice and shoot | Passed | health 92 to 22 in 7 s |
| Camp counts as broken | Passed, partly | damage applied by script; shooting them was not tested |
| Plate: toy does not press it, life size does | Passed | shutter opens |
| Toy walks into the log to the star | Passed | |
| Five gems, chest star appears, chest reachable | Passed | |
| Kitten follows to the basket | Passed | longest gap 3; bot took a straight line |
| Three mascots collectable | Passed | |
| Errors logged during play | Passed | none caught |
| Stars awarded, star counts and sounds | Not reached | Objectives is off in batch mode |
| Frame time among the trees | Partly | one camera render and readback: lawn 7.6 ms, woods 16.5 ms (about 2x). Not a game frame rate |

## Save data
`reg` is blocked by Desktop Commander's settings, so the registry was not exported. The script instead kept the save keys (`ShiftJam.Save.v2.*`, `ShiftJam.Seen.v1.*`, `ShiftJam.Slot`) in a file, played in slot 3 and put them back at the end of each run. Copy of what was restored: `Logs/yardtest/prefs-restored.txt`. Other preferences (options, weapon tiers) were not backed up.

## After the fixes
- Ramps on both bridge ends, decks 24 → 40 wide, stream rocks cleared off them; fence panels no longer collide (seals do the blocking; life size could perch on a panel top); grass thinned at the mushrooms and by bridge 2; log sides closed.
- Retest: both bridges pass as toy and life size; nobody left on the fence at z -300; mushroom chain 8 of 15 timings. The simple mushroom walk-up still fails, as before the fix. Gate posts not tested as ledges; log not photographed from outside.
