# Breadcrumb coins (D-0291), staged 30 Nov 2026

Nothing here is in the project yet. Copy the five `.cs` files into the same paths under the project's `Assets/`
(no `.meta` files: Unity makes them).

## Files
| File | What it does |
|---|---|
| `Assets/_Game/Scripts/Room/Collectible.cs` | One coin. Spins and bobs (each coin a step behind the one before, like a wave). When this PC's player gets close it flies to them, pops (gold spark puff + sound) and is saved on the slot as `coin:<trail>:<number>` in SaveGame's seen list. New Game / another slot brings coins back (listens to `SaveGame.Changed`). No collider: the player is found by distance from their capsule, and coins sit on Ignore Raycast. The model is made at scene start from the settings; ithappy's own spin/bob/pulse scripts and any colliders on it are removed. Gold gizmo ring in the Scene view. |
| `Assets/_Game/Scripts/UI/CollectibleHud.cs` | The counter chip, top right: a pixel coin + "12 / 40" (collected on this slot / coins in the scene). Pops on each coin. Makes itself at game start (no scene or prefab edits). Pixel look = PixelKit Reward frame; plain look = the objectives card's cream sticker. |
| `Assets/_Game/Scripts/Data/CollectibleSettings.cs` | ScriptableObject on `Resources/CollectibleSettings` (defaults when missing): model, spin, bob, toy/kid magnet + pickup reach, fly time, sound + streak pitch, spark puff, HUD mode. |
| `Assets/_Game/Scripts/Data/CollectibleTrails.cs` | ScriptableObject at `Data/CollectibleTrails.asset`: the trails (name, zone, waypoints, perSegment, lift, size, loop). Edit it and land again. |
| `Assets/_Game/Scripts/Debug/CollectibleBuilder.cs` | Editor only. Menu **Shift Jam > Collectibles > Land Coins**, and `public static string Land(Scene scene)` (returns the report). |

## Landing
1. Copy the 5 files in, let Unity compile (0 errors expected; checked: see below).
2. Open `Greybox`, Edit mode (not Play). **Shift Jam > Collectibles > Land Coins**. The Console shows the report: coins per trail, every skipped spot and why, totals per zone.
3. First run makes `Assets/_Game/Resources/CollectibleSettings.asset` (Model = `_Imports/ithappy/Battle_Stadium/Prefabs/Props/coin_001.prefab`, Pickup Sound = `_Imports/ShiftJamMix/stadium_pickup (GameBurp Collect Beep 13).wav`) and `Assets/_Game/Data/CollectibleTrails.asset` with the starter trails.
4. Save the scene (the builder marks it changed, does not save).
5. Headless: open the scene with `EditorSceneManager.OpenScene`, `Debug.Log(CollectibleBuilder.Land(scene))`, `EditorSceneManager.SaveScene(scene)`.

Re-running deletes every `Coins (D-0291)` child of every zone under `Environment/Zones` and places them again. It touches nothing else but the two assets (settings: only fills an EMPTY model or sound; trails: only written when the asset is first made).

## Behaviour choices
- **Online: coins hide** (and the HUD). Nothing networked; no saves online (same rule as `Objectives.Live`).
- Not collectable on the title, under the end card (`GameFlow.ShowingCard`), during the credits, in Build Mode. HUD also hides under the pause menu, key sheet, Sticker Chart, a star celebration and a race (the race panel owns the top right).
- Reach scales with size: every distance slides from the toy number to the kid number by the Shifter's scale (`ScaleOf(Toy)..ScaleOf(Kid)`), measured from the side of the player's capsule (first-person body's capsule when in first person). Kid default magnet 40 sweeps toy coins up.
- Coin id is its number along the trail counted over ALL spots (skipped ones too), so a skip does not renumber the rest. Renaming a trail or changing its waypoints / perSegment makes its coins new on every slot.
- To use the UI fallback sound instead of the clip: set Pickup Sound volume to 0 (clearing the clip gets it refilled by the next Land).
- HUD: `Hud Always` on by default (always visible while the scene has coins). Untick to make it slide in only after a coin (his D-0224 "hidden until news" style).

## Starter trails (all need a look in the editor)
Placed from positions read out of the scene file and `GroundsLayout.asset`, not from playing. Garden ground is about y -160; garden spots are written at y -140 and dropped.
| Trail | Zone | Coins | Confidence |
|---|---|---|---|
| garden_main: CP_landing > CP_pond > CP_fence > CP_gate (stone path 1) | R0_Outside | 25 | solid (checkpoint paths, verified in ObjectiveSet / scene) |
| garden_loop: the long loop path round the garden (path 2 of GroundsLayout), ends near the trampoline | R0_Outside | 66 | GUESS on heights (terrain shape unknown); trees/benches near the path may skip a few |
| garden_picnic: along the picnic row (coins on / between the tables) | R0_Outside | 5 | GUESS |
| garden_playground: along the playground's north edge | R0_Outside | 7 | GUESS |
| bedroom_toy: from the book stack to the toy door | R1_Bedroom | 13 | GUESS (literal spots; keeps clear of the box) |
| bedroom_kid: kid lap past the shelf | R1_Bedroom | 11 | GUESS |
| hallway_run: CP_afterHop .. CP_tall | R2_FlatzoneHallway | 29 | solid paths; gaps (the sprint drop) will be reported as skipped, which is intended |
| playroom_toy: BackToHallway > toward the fort | R3_Playroom | 15 | GUESS (stops short of the ArmyBeat fort) |
| playroom_kid: by CoreA > CP_table | R3_Playroom | 7 | GUESS (the last coins may land on the table top) |
| fort_ring: ring inside the downstairs blanket fort | Downstairs | 12 | GUESS |
About 190 coins, ~100 in the garden. Expect some skips in the first report; tune `CollectibleTrails.asset` and land again.

## Checked
- Every external call read against the source: `SaveGame.Slot / MarkSeen / Changed / SeenVersion / CopySeenIds` (same use as `HouseAtlasDiscovery`), `Objectives.Resolve / Format`, `ShiftCharge.HasHud`, `Shifter.Scale / ScaleOf / Settings`, `FirstPersonMode.Active.Body.Capsule`, `NetSession.InParty`, `TitleMenu/PauseMenu/KeyHelp/StickerChart.IsOpen`, `GameFlow.ShowingCard`, `CreditsRoll.Blocking`, `StarGot.Playing`, `RaceState.Running`, `GameMode.Current`, `PixelKit.*`, `BuildUiKit.Rect`, `HudShapes.RoundedImage`, `UiAudio.Play`, `CourseSounds.Cue`, `Layers.Seen`.
- Compiled outside Unity with Unity 6000.3.10f1's Roslyn against the project's current `Library/ScriptAssemblies` (with and without `UNITY_EDITOR`): the only errors were the three `internal` SaveGame members, which are visible once the files are inside Assembly-CSharp. Runtime files use no UnityEditor.

## Unsure / risks
- **Each coin = one `SaveGame.MarkSeen`** = `PlayerPrefs.Save()` + `SaveGame.Changed` (Objectives, the Flat Zone letters and the atlas re-read). Fine for single coins; a kid sweeping 10 at once does 10 saves in a few frames. If that hitches, batch the marks.
- The coin model lives in `_Imports/` (gitignored, public repo). A clone without the pack gets plain discs from `CreatePrimitive`; I am not sure that primitive's default material renders correctly in a URP player build (in his editor it does not matter: the model is there).
- `autoStand` assumes the coin file lies flat; if the face points the wrong way, set `Model Turn`.
- Coins inside a zone that is switched off at start do not count toward the total until it switches on (registered on enable). No zone is switched off today as far as I found.
- D-0291 is the next free number after D-0290 in DECISIONS.md; the DECISIONS / STATUS entries are not written (docs are outside this stage).
