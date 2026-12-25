# BACKLOG — to the Game Off deadline (written 3 Nov; Game Off 2026 closes 1 Dec, four weeks)

Order = priority. "His" = editor / feel / art / audio; "mine" = scripts, builder runs, docs. One playable loop
first, then juice, then the page. Nothing here is a deadline pressure, it is the order to pick from.

## HIS IDEAS, 25 Nov 2026 evening (from his 19:20 play; NOT decided, NOT built; jam or post-jam still his call)
- **The end goal: outside, or the first floor.** His later word (19:5x): "the goal should be to get outside OR to the
  first floor". Earlier: "i think our end goal will be not the window but the backyard".
  Today's ending (DESIGN.md) is the toy back on the sill at dawn, looking at the garden it will never see again; the
  backyard was parked as post-jam (NORTH STAR below). A backyard goal turns the ending into an escape.
  **BUILT 25 Nov 22:0x (his "GET TO THE END OF THE GARDEN" + "proceed"): the backyard D-0239 and the breakable gate
  D-0240, landed headless.** Still open: his little-planet view from the sill (flattened for now), the
  lawn's colour, the kid's way out of the window (too small for him).
- **The Colour Corner and the Raceway joined without hallway sections.** His "figure out how to get the color corner
  and the raceway into a seamless transition mode between sections instead of a hallway per se" and "we can use
  rooms, but the house should start to feel more of a unified location". Today both are separate scenes loaded
  through playroom doors (a load and a cut).
- **Monsters with rarities, gacha style.** His "making it a gatcha style game with different rarities for the monsters
  or something like that". No real money, no paid pulls.
- **The HUD gives information away without its context.** His "it still gives a lot of information away without the
  context being clear or obvious" (with D-0162's steps 2 and 3 still unbuilt). A case in point: after a fall he took
  his flashlight for broken, because he did not recognise its slot in the HUD inventory.
- **In-game menus in his pixel menu style** (claw machine, armory, garage), from the 25 Nov UI plan.


## NORTH STAR (his words, 20 Nov 2026): "i sort of want this to feel like a GTA type toy world"
Post-jam direction, not jam scope. The house is the city (rooms are districts, the backyard and street beyond),
every toy vehicle can be driven, toys live their own routines, characters hand out errands, mischief has a response
(an escalating "mischief meter": the toy army, then the tank, then the helicopter), a radio in the cars, shops and a
garage for outfits and car parts. Tone: toy mischief, not crime. Local AI (LLMUnity, imported 20 Nov) is on the table
for words only (radio DJ, barks, errand flavour, select conversations) over deterministic game logic; Pixel Crushers
Love/Hate (imported) can be the toys' memory of what you did. Open questions before building toward it: rooms as
streamed (additive) scenes, store disclosure of live-generated text, and guardrails for what a small model says.
His call 20 Nov: the AI is the PLAYER'S OPT-IN ("could we perhaps set it so that players can opt to enable it or
not?"): off by default, an Options toggle, hand-written lines when off; the model (0.5-5 GB) downloads only when a
player turns it on; ideally the libraries too as an optional add-on (a free DLC depot on Steam, a separate download on
itch). Sizes measured 20 Nov: LLMUnity's Windows libraries are 491 MB in a default build (CPU, Vulkan, tinyblas; its
build step drops other platforms) or 1.7 GB with its NVIDIA-only CUDA option. "The rest is a go" (his word on the
north star).
**4 Dec 2026 (D-0396): LLMUnity removed from the project on his word ("feel free to remove the LLMunity"),
so the local AI above is parked. It sits in `D:\Backups\ShiftJam-LLMUnity-2026-12-04`; move it back to resume.**

## ROADMAP AGREED 20 Nov 2026 (his "yes" to all; supersedes the order below where they differ)
His words: shift in mid-air "sounds cool. Even moreso if we can get Fortnite or TOTK style glide and parachute down";
the dart hookshot with zip lines to bespoke targets "sounds AMAZING. Yes. Full yes"; the paper-plane glider "Yes";
"Yes to the rest as well. If needed, we can expand this to a whole HOUSE and even a backyard" (the PS1 Toy Story and
Rugrats games as the touchstone). More packs and tools are still coming in (Modular 3D Text among them).

The jam entry (submit 30 Nov) is a snapshot of this, not the end of it. One builder at a time, in this order:
1. **One house:** the tunnel (old R3) becomes the tutorial hallway (movement, then the gun taught there with ammo and
   targets, then the shift charge formally: a core fills it, F at the tunnel's tall end); the bedroom pistol stand
   comes out; the playroom is the hub with doors to the Workshop, the Raceway and Colour Corner (and back); size,
   gun, ammo and charge carry between rooms. First check each lab's player scale against the course's.
   BUILT 20 Nov (D-0090 to D-0092): the hallway, the Raceway garage door and the Colour Corner door (and
   back) with the carry; the Workshop folded in as the armory corner (his call; no Workshop door).
2. **Shift in mid-air + glide:** shrink while falling to drift, grow at a jump's top for reach; a glide / parachute
   (the paper plane as the toy's glider) to come down from height, TotK / Fortnite style.
3. **Dart hookshot + zip lines:** a device that fires a foam dart with a line; on a bespoke target (anchor) the line
   becomes a zip line or a pull-up. Targets placed for verticality (wardrobe, shelves, desk, bed).
   BUILT 23 and 24 Dec: the grappling hook and its places (D-0575), lines to ride on for both sizes (D-0581 to D-0585).
4. **Modular 3D Text** once imported: one information service (prompts, refusals, hints, toasts, end card) and
   in-world signs for the hallway lessons and the hub doors.
5. Then, in his order of interest: the toy train as the hub's ride (stops at the lab doors), ladders and ropes
   (Goblin's climbing reused), the toy tank (drive + foam balls), the claw machine (kid plays it / toy rides the claw),
   bouncy / sticky paint, the kid's gun as a toy's turret, D-0072 rifle / sniper / bubbles, a boss (truck or
   helicopter at kid scale).
6. After the jam: the whole house and a backyard. The project goes on past the jam; nearly everything in the pack
   inventory below is going in (his word, 20 Nov).
7. Later, past the jam: a room-decorating minigame, the player furnishing their own room from the modular packs
   (Cute Furniture, Christmas, Playroom). Head start: the game already has a build mode (`Scripts/Build/`: placing,
   moving, outlines, catalog, history/undo, layouts).


## What the packs give us (inventory 20 Nov 2026, read from the files; nothing placed yet)
- Easy (existing systems, mostly data / placement): music for the course from Claw Machine (4 tracks) and Playroom;
  kid melee from Weapons_FREE (baseball bat, hockey stick) as WeaponSpec rows (melee hold fix first); Battle Stadium
  inflatables (arches, bouncy shapes) as bounce pads like the pillow (PillowPad); Fraggo breakables (plates, cups, food);
  Feel feedbacks on our events (Feel is installed, no game script calls it); Polygon Arsenal FX for the hookshot line,
  zip line and glide.
- Medium: the playable claw machine (own scripts and input: map to ours); the toy train on Railway pieces (the Playroom
  pack's SplineSpeed follows a spline); pets from Animals_FREE (dog, kitty) walking the house, a hazard at toy size and
  harmless at kid size, patrolled with Battle Stadium's patrol / spline-patrol scripts; a chess board as a toy-scale
  arena (Chess_Pack_Free); Battle Stadium's obstacle kit (ladder, jump, teleport obstacles, bonus items) for ideas and
  props; Arcade Bike Physics (Ash Assets) as a ridable bike.
- The whole house (after the jam): Cute_Furniture_Free (bathroom, kitchen, bedroom, PC corner) and Christmas_Pack_FREE
  (living room with fireplace, kitchen, doors); Food_Free for a kitchen counter at toy scale. The backyard / street:
  Cartoon_City_Free, Animals_FREE (chicken, horse, deer), Fantasy_FREE trees.
- Later: Creative_Characters_FREE's customiser (outfits for the toy); Battle Stadium tanks (roadmap).
- Off-theme or a style clash: Apocalypse_Free (survivor car, characters), Synty POLYGON Generic / Starter (Synty style,
  keep the ithappy look). The free ithappy packs ship Built-In demo scenes and a Render_Pipeline_Convert folder: check
  their materials draw in URP before using them.

## Week 1 (to 10 Nov): the loop works end to end
1. His first walk of the course with docs/PLAYTEST.md; my fixes to the builder from his notes (re-run, re-walk).
2. Mine: Hazard on the pins (done 3 Nov evening, lands on the next builder run), a visible checkpoint marker (a small
   glow quad that lights when claimed), a respawn fade (0.2 s black) so a fall reads as a reset, not a glitch.
3. Mine: the end: GoalText on the sill + a fade to a title card ("Shift", his art) + restart. Also a start card.
4. His: tune jump (1.6), sprint (10), fall limit (14) by feel on R3; tune the ruler drop so the ramp reads.
5. His: Feel on the shift (timescale dip, shake, the URP lens punch on a Global Volume from ShiftSource.On Used).

## Week 2 (to 17 Nov): it looks like a game
6. His art: a proper orb mote (in), the three mockup sparks replaced, a warp art per direction (in), a title card.
7. Mine: walls/ceilings for R3 and R5 from pack modules instead of cubes where the pack has a fit (R5 = Wardrobe
   interior wood; R3 = inside-the-wall plaster). The window bay as a pack Wall with a cut-out if one exists.
8. Audio: SFX from the Asset Library (Case Portman Cute&Cozy UI for E/press/switch; a soft thump for the fall
   respawn; a whoosh for the warp). Music his. Mine: an AudioSource per event through the UnityEvents already there.
9. Mine: Mixamo-free fix for the walk slide: match walk speed to the Walk clip (4) or keep 5.5 and accept it. His call.
10. His: lighting pass per room (bedroom warm, lane cold, wardrobe dark, playroom bright, garden sunlit).

## Week 3 (to 24 Nov): polish and a build
11. Windows builds (v1-v5 made; v1-v4 deleted 9 Nov, only v5 on disk). WebGL check dropped 8 Nov (his: Unity builds only).
12. DONE 9 Nov (D-0044, v5): Options (sensitivity, invert Y, volume, fullscreen) + Pause (Esc / Start).
13. His: a 30-second trailer cut from a Play recording; screenshots for the page (both sizes in one frame).
14. Both: a stranger plays it once (a friend, no hints). Fix the three worst stumbles only.

## Week 4 (to 1 Dec): ship
15. Page copy (itch + the Game Off repo README): what it is, controls, credits (ithappy packs by licence, Feel/Shapes
    as tools, fonts), AI disclosure line as Game Off and itch require. No "hand-built" claims anywhere.
16. Submission 24 h early. The repo public (it is), packs stay out of it (they are).

## Parked (after the jam)
- Additive scenes per room; dark-room navigation with the carried light; the "kid arranges" verb with more
  carryables (boxes); the racing-track shortcut in R4; costumes as wardrobe clothes; a second house floor.
- **The SHIFTBOX (his idea, 25 Nov 2026, with the name):** "a box object that houses the shift orbs later down and can
  be activated instantly". The instant shift already exists (F spends a carried charge anywhere, D-0045), so the
  box's own job is holding several orbs, built on `ShiftCharge` (its `maxCharges`), not a second way to shift. Open
  choice for when it is picked up: (a) a later-game upgrade: you carry the box, each orb in it is one charge you can
  see; (b) a station along the course that refills the orbs; or both. Tie-in: the cardboard box the toy wakes in
  (`Room/BoxBurst.cs`) can be the first Shiftbox, so the title comes from the story. Watch: more charges means fewer
  reasons to visit cores; keep the orbs finite and place it after the core lessons.
- **The name:** SHIFTBOX is his favourite so far (25 Nov 2026; "SHIFT" alone is crowded on Steam: Shift Happens is a
  size-changing platformer). Not decided: check the Steam store and trademarks before the Coming Soon page.
- **Monster ideas (Dungeon Mason free packs, imported 25 Nov 2026 into `Assets/_Imports/DungeonMason/`; his "i like your
  suggestions").** Built for the jam: the monsters under the bed (D-0222) and the claw machine's prizes (D-0223). Parked:
  - Hallway: slimes as walkers on the 2D lane (jump on them or shoot them with the 2D aim, D-0216); kick the spiked shell
    into the skittles for the Skittle strike star; moths (Monster Minion Survivor critters) in the dark stretch, drawn to
    the flashlight.
  - Playroom: the Beholder as the army fort's lookout (a view cone like ToySoldier's; blind it with the flashlight); Party
    Monster Duo as friends who dance and cheer when you earn a star (or a boxing match); a block golem mini-boss (the
    Polyart Rock Golem recoloured in toy-block colours) beaten by the size flip: a giant to the toy, a toy to the kid.
  - Later: a plush dragon boss on the wardrobe (grow and tuck it into bed; the Free Dragons need a bright recolour, they
    are dark painted textures); the footman, grunt and lich as a toy castle set at war with the army men; shrink into the
    Tiny Fantasy Forest as a tabletop diorama; Tiny Bird Duo as skins for online parties; a mimic chest that holds a gold
    star (shine in its eye to open it).
  - Look test renders (25 Nov): the Polyart monsters match the ithappy toys; the Free Dragons and boars do not. Party Monster
    Duo and Dog Knight stayed in a T-pose in the preview (check their animators before use); the red Soul Eater did not
    show. Skip for enemies: Battle Royale Duo, RPG Hero, Tiny Hero Duo, Sci-Fi Warrior, the Wizards.

## After the jam (30 Nov 2026, from the Nintendo-style review; his "including some that are after the jam")
- Toy possession / riding at toy size (Odyssey's capture as inspiration; the cars are the start): a toy you take over keeps its own moves.
- Digging into couch cushions and blanket piles (DK Bananza's terrain as inspiration).
- Lock-on for dart combat (Ocarina of Time's targeting as inspiration).
- Each room as a "kingdom" with its own star list on the Sticker Chart (the chart zones hold most of it).
- A hallway first look that works with its Flat Zone (D-0294 left it out).
- The Castle back in the fort's Colour Corner (D-0292: too wide between the stool legs) at a smaller scale.
