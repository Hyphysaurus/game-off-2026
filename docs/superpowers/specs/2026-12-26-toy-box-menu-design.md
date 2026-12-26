# The toy box as the one menu (design, 26 Dec 2026)

Status: look and the three choices approved 26 Dec 2026 ("this is good for now, and yes, follow your suggestions").
Design approved the same day ("yes, build the lid and the stars side"). Steps 1 and 2 are built; steps 3 and 4 wait for
his play.
Mockup: `docs/menu/2026-12-26-toy-box-menu-mockup.html`.

## Why
His note: "we need to begin designing a proper in game menu". Today the menus are five separate things: the pause
slabs, the toy box, the 3D map, the Sticker Chart and Options. For Steam the Options also lack a resolution, separate
music and sound volumes, and key changes.

## Goals
- One menu in play: the toy box, with five sides.
- Everything the pause menu does today still works, everywhere it works today.
- The settings Steam players look for.
- Easier to read: each side has its own material, and gold always means "the thing you are on".

## Not in this piece
- Zone maps, the compass and following a star. They have their own approved design
  (`2026-12-26-zone-maps-and-compass-design.md`) and come right after. Until then the Map side shows today's 3D map
  and the Stars side has no "Follow it".
- The title screen. It keeps its slabs and guns.
- **Text size.** It is in the mockup, but every HUD panel is laid out for one letter size. That is a job of its own.

## His choices
| Question | Choice |
|---|---|
| What Esc opens | Always the lid |
| Following a star | Only with that zone's compass |
| The slabs you shoot at | Title screen only |

## Approaches
| Approach | Trade-off | |
|---|---|---|
| The toy box gets a lid side and takes over from the pause slabs | One menu, one look; the box must learn to open where it cannot today | Picked |
| Keep the pause slabs, add a door to the box | Little work; still two menus that look nothing alike | Not picked |
| A new flat menu | Clean start; throws away the box he likes | Not picked |

## The five sides
| Side | Opens with | What is on it |
|---|---|---|
| Paused (the lid), wood | Esc, Start | Resume, Options, Keys, I Am Stuck, Title Screen, Quit; a card for the save |
| Gear, teal | I, a tap on View | As today |
| Weapons, raspberry | turn | As today |
| Map, paper | M | As today; M again opens it in full |
| Stars, night blue | a tap on Tab | Every room with its count, and that room's stars |

- The key that opened a side also closes the box. Esc closes it from any side; from Options it goes back to the lid.
- **Tab held** stays the quick look at the current goal, as now. Only a short tap opens the box.
- Title Screen and Quit ask once more. They say the truth: you carry on from your last flag, stars and finds are kept.
  The game does not save where you stand, and this design does not change that.
- The save card shows the view you paused on, the slot, the room, the size, the stars and when it was saved.

## Where it opens
The pause menu works in every scene, in a car and online. The toy box works in the house, alone. So:

| Where | What shows |
|---|---|
| The house, alone | All five sides |
| Other scenes, or in a car | The lid, plus the sides that work there |
| Online | The lid only. The game goes on for the others, as now. Title Screen reads Leave Party |

With one side there is nothing to turn to, so the Q and E buttons are not shown. Esc keeps its other jobs first: out of
Build Mode, first person, a bench or a mini game.

## Options
| Page | Rows (new ones in bold) |
|---|---|
| Sound | Everything, **Music**, **Sounds**, **Mute in the background** |
| Picture | Window, **Resolution**, Graphics, **Frame limit**, **Field of view** |
| Controls | Look speed, Invert, **Rumble**, Darts |
| Keys | **Every key, changeable, and one row that puts all back** |
| Comfort | Gold outlines, **Camera shake**, Body, Credits |

- **Field of view** adds to the designed views (on foot, armed, aiming, life size, first person) and does not replace
  them, so aiming still zooms. It is shown as wider or narrower, not as one number.
- **Resolution** in full screen starts as "your screen's own size", which is what the game picks by itself today
  (D-0559). A choice of his own is kept and no longer put right.
- **Changing a key to one in use** swaps the two and says so. Esc, Enter and the arrows cannot be changed.
- The web version hides Resolution, Frame limit and Quit.
- The title's Options stay on slabs with today's rows for now; both read the same saved settings.

## How it is built (builder's part)
- `ToyBoxView` has four walls on a cube and `Side` picks one by quarter turns. Only two walls are ever seen in a turn,
  so five sides are dressed onto the cube's faces as it turns. Side list, colours and which sides are live become data
  in `Resources/ToyBox`.
- New partial files for the lid, options and stars pages; `ToyBoxView.Sides.cs` (668 lines) does not grow.
- `PauseMenu` keeps what it does well (time, sound, input, mouse, ad break, party) and hands the drawing to the box.
- Options rows are data over `PlayerOptions`: name, words, kind, get, set. One list, so a new setting is one entry.
- **Music apart from sounds** without a mixer: 84 scripts make sound sources and nothing is routed. The few music
  sources ignore the listener's volume and carry the music setting themselves; the listener carries the sounds.
- **Keys:** 14 actions are already bindable. Keys read straight in code (the item swap, flashlight, grenade, first
  person, next darts, I, M, Tab, rescue) become actions first. Changes are saved as binding overrides. The key sheet
  already reads the bindings; every prompt that prints a fixed letter has to as well, and a check looks for those left.
- **Off switch:** `Resources/ToyBox` > Lid Is Pause. Off = today's pause slabs. The old code goes after he has played it.
- Words are placeholders for him to rewrite.

## Order of work
1. The lid, the five sides, the new colours, Options with today's settings, all places in the table above.
2. The Stars side with its room list, and Tab.
3. The new sound, picture and comfort settings.
4. Key changes.

Each step compiles, is checked with stills without a window, ends in a local commit, and leaves the game playable. He
plays after step 2 and after step 4.

## Largest unknowns
- How many prompts print a fixed letter.
- The box online and in a car: it has never opened there.
