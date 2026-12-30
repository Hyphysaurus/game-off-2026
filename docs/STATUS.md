# STATUS — Shift Jam
**Git (24 Dec 2026):** everything up to D-0585 is committed on `post-jam` and pushed to GitHub (his "commit and push and load for a playtest", 24 Dec 11:08, "commit and push them to github", 13:38, "commit and push", 14:47, and "yes" to committing and pushing the evening's work, 20:27). Looked through before the push, because the repo is public: no keys, nothing out of a bought pack. Where an entry below says "NOT committed", that was true when it was written. Left out: the hook's sounds (bought packs, see THIRD_PARTY.md) and what was never in git: `AgentScripts/`, `Marketing/`, the Bezi package, `Assets/_Recovery/`, `Assets/New Terrain 1.asset`, `Assets/Tree_Textures/`.

**Design handoff for Claude · 26 Dec 2026** — [Can life size carry 30 minutes of play?](superpowers/specs/2026-12-26-life-size-play-handoff.md) First playtest, marble course and a kid-shaped character comparison. Proposed experiments, pending playtest.

## 30 Dec 2026, 04:25 - D-0664 and D-0665: the hook moment, and juice for every move, local on `post-jam`, NOT committed

- Played by the autopilot in the hidden copy, no errors logged: banner climbed in 2.5 s, chest gives the hook, look round runs and hands back, he stays alive on the keep; crane's ring held, rope climbed from 7.6 to 10.8 and down to 7.2. All 16 moves showed theirs in one full run; looked at in pictures. After the last change to the dust two of three moves were run again: pound right, the kept-going roll and the dive were missed by the autopilot's timing that time.
- Not checked: how loud and how fitting the sounds are (nobody has listened), the pad's rumble, Continue.
- Seen on the way: on a pad, Crouch (right stick press) also lines up a grenade throw, so its arc shows during pounds and long jumps. Not changed, his call.
- Words of mine to rewrite: the rope tip in `Player/Grapple.cs`, the hint in Resources/Grapple ("It is in a chest on top of their castle.").
- Next: a wall run in the flat hallway, a picture for the old staircase, zone maps and compass. As it was before: `AgentScripts/before_20261230d`.

## 30 Dec 2026, 03:58 - D-0659 to D-0663: moves from the start, pound targets, grabbing, climbing pose, claw hatch, local on `post-jam`, NOT committed

- Played by the autopilot in the hidden copy, no errors logged: all body moves there on a fresh save, jumps 1.8 / 2.4 / 3.6 high; both lids give way and the door lets him out; nail in three, up the board on to the shelf; the ruler threw him 13.2 high and was ready again. Grabbing: 8 of 10 loose things chosen with the aim on them and as many beside them, the other two are cars, which are left out on purpose. Climbing looked at in nine pictures.
- Gutter ride stutters: 9 of the slowest 10 frames looked at were the editor itself or code being compiled the first time, one was memory being cleared (35 ms). Nothing in the game to fix there; a build should not have them, not measured in a build.
- Not checked: the stars and coins being taken, dropping in through the moved hatch, Continue, sounds' loudness, whether big jumps skip parts of locked rooms.
- Words of mine to rewrite: star titles "A box in a box", "Hit it on the head", "What goes up"; the note "Every box has a box in it."
- As it was before: `AgentScripts/before_20261230c`.

## 30 Dec 2026, 02:45 - D-0657 and D-0658: inline skates, both feet on the rail, quiet rails, local on `post-jam`, NOT committed

- Played in the hidden copy on a fresh save, no errors logged: the first rail does not hold without skates; the chest gives them and the save keeps them; on the rail they are on the feet, about a second after it the toy's own shoes are back; gutter and bunting to the end. Looked at: the pair on both rails, the chest scene, the toy box page with nine things.
- Not checked: Continue after quitting, the girl's body (her pair is made the same way), the chime's loudness.
- Words of mine to rewrite: Resources/Skates, Resources/Treasure/skates, the SKATES entry in Resources/ToyBox. Console: `skates` gives or takes them.
- He says traversal feels good (30 Dec, 02:19). Seen in his play of 02:04: 102 to 136 ms stutters four times on the gutter ride, cause not looked for. He wonders about rolling on the ground (heelys, inline) but fears too much traversal (02:55): nothing built, answered with a small version to try.
- Again: Shift Jam > House > Skates And Quiet Rails. As it was before: `AgentScripts/before_20261230a` (without skates), `before_20261230b` (with the sneakers).

## 29 Dec 2026, 23:35 - D-0656: the roofs under the wardrobe's window, committed on `post-jam`, not pushed

- Played by the autopilot in the hidden copy, no errors logged: lattice up from the balcony 8 s, landing from the window on the cushion, gutter and bunting down to the lawn 18 s (fastest 30), a walk up the slates into the nest. Not checked: the star "The crow's treasure" and the coins being taken, how the crows feel.
- Next: the hook moment in the playroom, a wall run in the flat hallway, the old staircase, the sneakers, zone maps. As it was before: `AgentScripts/before_20261229d`.

## 29 Dec 2026, 23:05 - D-0655: bed climb, washing lines, clubhouse boards, trapdoor, committed on `post-jam`, not pushed

- **Played by the autopilot in the hidden copy (fresh save, no errors logged):** trapdoor shut on the last letter, open once the garden counts as visited. Throw 6 s, headboard 3.4 s, plane from the headboard to 2 to 4 from the little door. Basket to the sheet, sheet to either line in two bounces, slack line > hangers > other end in one go. Clubhouse: through a gap on to the net, up the scarf, each of the three boards drops under a toy after about 1.8 s. Life size stands on the deck.
- **Not checked:** the star "Hung out to dry" and the coins being taken (stars do not run in the hidden copy); how it feels in his hands; the trapdoor's new line of text on screen.
- **Words of mine to rewrite:** "The wool holds! Push into it to climb.", "Something clicked under these boards... but they hold. For now.", the star's title.
- **Run it again** (Shift Jam > House > Climbs And Lines) after the Treehouse or the Grounds were laid anew: it narrows the deck's slabs, hides the washing among the hangers and lets the second line hang.
- His notes 16-56-25, 17-10-32 and 17-12-55 are "processed". Next in the queue: the hook moment in the playroom, a wall run in the flat hallway, the old staircase, the sneakers, zone maps.
- As it was before: `AgentScripts/before_20261229c`.

## 29 Dec 2026, 22:00 - D-0653 and D-0654: hallway notes, Play starts fast, gates shut on a New Game, committed on `post-jam`, not pushed

- **Fast Play:** Shift Jam > Fast Play is on. In the hidden copy Play was up in 7 to 8 s, about 30 before. Three Plays in a row had the same listeners (198) and one title menu, and the whole route ran in the third without an error. In his own editor not timed yet: the game view, the loading card, room shadows and the objective steps do not run in the hidden copy. If something behaves oddly only from the second Play on, switch it off there and see whether it goes away. Changing a script still loads everything, as before.
- **New Game over an old slot:** the bedroom door, the hallway gate and the net stood open when the slot had been in the playroom. Fixed, checked with a slot like that: the toy is stopped at the gate, the bedroom door is shut, both open once the playroom counts as visited. The log's shutter in the yard had the same fault: fixed the same way, not tried in Play.
- **Hallway:** five paper notes (light, first rail, core, room to grow, way out). Looked at each in Play. Again: Shift Jam > House > Hallway Notes, Lay Them Again; needed after a maker that lays one of those signs anew.

## 29 Dec 2026, 21:30 - D-0652, ChatGPT's route played live, and small notes fixed, local on post-jam

- The live test that D-0651 asked for ran in the hidden copy (Play Mode, fresh save, no errors logged). Passed: the hallway exit after its switch leads to the wardrobe start; the top of the climb leads to the roof; the reveal takes 7.1 s, never puts the camera inside anything, hands back to the toy and does not run twice; the string of lights opens the window at 70 %; the hole behind the safe leads to the wardrobe start; the window stays shut before the ride. The climb inside the wardrobe was not replayed there; he climbed it himself at 19:23.
- Found by that test and by his own 19:23 play: after the ride one walked into a gutter in the window frame. Fixed with a block beside the step and teal arrows up the ruler. Following the arrows on foot now ends outside.
- Fixed from his notes: bedroom door shut at the start, tower blocks touch, double arrows on the tunnel's boosts, wall run on the playroom's brick outer wall (20 along in Play, none without the mark), the stray grab edge on the ruler. All of it: Shift Jam > House > Notes of 29 Dec, Lay Them Again (`Debug/House/NotesDec29Lander.cs`).
- Not checked, needs a real window or his hands: grabbing and throwing, rope climb, how the trellis looks, the claw machine's hatch, crossing the downstairs road, step texts and star messages.
- The freezes at the start of Play (23, 11 and 3.8 s in his 19:23 play): see D-0654.
- D-0649 to D-0652 are committed on `post-jam` (his "yes, commit all to post jam", 29 Dec 21:19), not pushed. The notes he has not decided on are still "new" in `.devnotes`.

## 29 Dec 2026 - D-0651, wardrobe before playroom, local on post-jam

- From the tall shelf in the flat hallway, use the toy door. Expect the first scarf inside the wardrobe. Climb through the hangers to the lit opening. The first playroom reveal sweeps out from the roof and returns to the toy beside the arrows. Ride the string from the start past 70% to open the window to the garden.
- The fort, safe and desk are optional. A slot already on the playroom floor can reach the wardrobe from behind the safe. The step marker selects that entrance in the playroom. Slots that saw the playroom keep that flag and skip the reveal.
- Both assemblies compiled. Checked the serialized portals, hook receivers, objective paths, simulated prior progress, roof checkpoint, window lock and 501 camera positions. No intersections with the checked scene box colliders. Prefab geometry, movement and camera handoff still need Play Mode. Shift Jam > House > Check The Scene now reports all three wardrobe portals. Batch licensing was unavailable.

## 29 Dec 2026 - D-0650, upper hallway and prize hatch, local on post-jam

- Greybox > Environment > Zones > R2_FlatzoneHallway > Upper hallway (D-0650). Between x -20 and 66 the room is now 24 high and 24 wide. The front wall, toy lane at z -150, entrances, trapdoor, book stairs, ropes and low rail stay in place. The rope rack supports the original ropes at y 14. The camera uses Data/House/HallwayView for this zone only.
- From the entrance, hold Up at the gold lattice (x -16), climb to the top and jump right to the first shelf. The first three brass rings pass over the books. The cork board behind the last book (x 13.1) leads to the higher shelf. Jump right from the board and try the other three rings over the rope rack. The upper swings use the existing hook and its ownership rules. Try the old route on a save without it.
- TrellisPose alternates planted hands, pairs a moving foot with the opposite hand, limits reach prediction and transfers weight toward the support. The base clip and grip lift are softer. Also try the wardrobe holes, reverse direction and cross onto the underside of the roof.
- The bucket instance under Claw Star (D-0421) is disabled. Its old trigger now serves a red sliding hatch at (-98.55, 85.03, 105.24). At toy size press Interact near the seam. Moving away, shifting or starting a round cancels the slide. The drop, hunt, exit chute, cooldown and first-time message use the original game flow.
- Checked without Unity Play Mode. Both assemblies compiled. Checked changed scene records, ring reach and nominal 16:9 framing, both jump arcs, trellis step timing and hatch state transitions. Last batch launch could not connect to Unity licensing. Check actual body contact, view occlusion, hook chaining, landing on the grind rail and hatch art in Play Mode. Original playtest notes left open.

## 29 Dec 2026 - D-0649, local changes on post-jam, pending playtest

- The 16:16 Greybox session recorded 26 notes and 1,139 warnings. The editor log points to 559 pairs of velocity writes in SpringHold.Drive. Carryable used to freeze the body immediately after the spring took it. The spring now retains a dynamic body and the caller handles cleanup after a slip. Direct aim wins before the wider grab assist. The guide yields to the grabbed prop.
- The first three recorded hitches were 34.77, 15.85 and 4.82 seconds. The third had a 768 MB allocation sample. Cause still unknown. HitchCatcher now looks for additional render, script, job, loading and physics markers.
- Disabled the old sprint sign at x 56. On-foot controller ignores only the side guards on the downstairs StairwayRun Floor_ straights. Verify crossing at (195, -156, -104), then drive the same section. Preserve car containment.
- Grind shoes are automatic sole plates during a ride. Check alignment and the transition back to spring coils. While swinging, hold Sprint to shorten and Crouch to extend to the original safe limit. Check the wall swing, moving anchors, side view, jump release and a short ceiling catch.
- Compile passed for both C# assemblies. Isolated checks used simulated inputs and body state. Unity batch licensing failed before SceneCheck. Verify grabbing the safe, dropping, regrabbing, throwing, switching size, a forced slip, flashlight and first-person grab. Check the warning counts on a fresh run.
- Next work includes the roof entrance (ClawCaseDoor uses the bucket), trellis motion, hallway expansion and grapple anchors. The current hallway is 20 wide and 14 high below the ceiling. FlatZone_Hall spans x -23 to 81, with a camera ceiling of 16. Preserve toy entrances, the trapdoor event and the existing rail. No dev notes closed.

## 29 Dec 2026, 15:35 — Every move works side-on (D-0648), committed on `post-jam`, not pushed

His "we want ALL of those in 2D as well". Nothing new in the level; the block on Flat Zones is gone from every move that had it.

- **Jumps:** triple, long, backflip, side flip, ground pound, dive, rolling ball. Same heights and distances. In a backflip he keeps facing the way he was; the paper flip stays out of a side flip.
- **Ledge grab:** only edges across the lane. Up climbs (as does pushing at it), down lets go.
- **Climbing walls and trellises:** up and down on the stick climb, whether the wall stands across the lane or behind it. Jump with the stick away leaps off; off one behind the lane, Jump always leaves it, along the lane or straight up. Down lets go of a trellis roof.
- **Grappling hook:** aims at the mouse cursor or with the right stick; with neither, up ahead of him. Reach 13 there (56 in 3D), about what the picture shows. Pull, landing and swing are taken on to the lane. Numbers under Side-on in `Resources/Grapple.asset`.
- **Worked already:** air spin, wall run, wall kick, bars, rails, ropes, zip lines, plane.
- **Skates:** there is no such move in the game (only the skateboard stance on rails). Asked him what he means.
- **His notes:** the living room's camera shot plays only within 60 of the pillow fort, however long he takes (`ZoneReveal` Near). Console `tp` shrinks him first where life size does not fit.

**Checked (editor closed, nothing in Play):** compiles; the stick's meaning at both kinds of wall; the hook asked at 152 spots in the three zones, every pull and swing on the lane; the two grab edges in side-on zones lie across the lane with a top behind them; no zone has a gate the higher jumps would skip.
**Not covered:** how any of it feels or looks in motion, the camera on high jumps.
**Missing:** no side-on zone has a climbing wall, a trellis or a made hook place yet, so those have nothing to be used on there.
**Next:** the flat hallway taller and wider, with pieces for these moves.

## 29 Dec 2026, 13:52 — Act one, step 2: the flat hallway (D-0647), committed on `post-jam`, not pushed

Scene two teaches the grind. Maker `CourseBuilder.HallGrind`, menu Shift Jam > House > Hall Grind: Land. Numbers in `Data/House/HallGrindLayout.asset`. Root "House Hall Grind".

- **Side-on part:** a rail runs down from the last rope, over the slime, to the floor before the sprint gap.
- **Emptied stretch (x 99 to 154):** two rails up over the slimes, with a hop from the first to the second. A miss lands on the floor.
- **Big gap (x 172 to 206):** the same hop in the dark, in place of the five pencils. Under it a net with buttons to climb by at both ends. The net slides away for good once the save has been in the living room; its sign shows only then.
- **To the playroom's fort:** three skittles (their star works there, filed under Playroom), the dart sign, the dart rifle, the soldier and his box. The hall's own pistol and ammo are off: the playroom has both.
- **To the basement:** the Colour Belt (his note "this minigame is here too early"). Hallway Run stays for his keep/move/cut list.
- **Fixed on the way:** two slimes had the first slime's patch as their home and would have walked back to it (since D-0374); slimes could bump somebody high over their heads; "Follow the hallway to its tall end" also counts as done at the playroom's checkpoints.
- 23 coins on the rails. `RoadGate` can show things only while it is open.

**Checked (editor, nothing in Play):** compiles; the maker's own checks by calculation: the first rail lies exactly on the side-on lane, a let-go of the last rope at three speeds is caught, a jump from a run gets on every rail, the hop works both ways at cruise and sprint, every end lands on floor or net, the net covers all of the gap, moved things stand free, the skittles' star is still wired to all three; `DropCheck` 0; no console errors; still pictures looked at.
**Not covered:** the real controls, the side-on camera while grinding, the net's message and sliding, how bright the gap is, the slimes' new patches in motion.
**Open:** the trapdoor (his idea, D-0359) still drops one into the living room once all letters are found, and that skips the rest of act one.
**Next:** step 3, the bedroom's blanket climb, then the hook moment in the playroom.

## 29 Dec 2026, 12:44 — Act one, step 1: the wardrobe (D-0646), committed on `post-jam`, not pushed

His "proceed" to the act one plan (bedroom, flat hallway, playroom, wardrobe, window). The wardrobe comes first: act one's big movement level, toy size all through, no shifting inside. Maker `CourseBuilder.WardrobeClimb`, menu Shift Jam > House > Wardrobe Climb: Land. Numbers in `Data/House/WardrobeLayout.asset`. Root "House Wardrobe Climb".

- **From outside:** light in the crack of the doors, a Christmas sock hanging out, pale marks on the floor where the safe slides.
- **Up:** a knitted scarf to climb (39) · wall runs between five shoe boxes · two hat boxes with buttons to climb by · two rows of coat hangers in the dark, a hat to rest on between them, a torch to push on · a scarf that goes up and over · four more shoe boxes · hangers across a towel · two last hat boxes to the light.
- **Falls:** jumpers or a towel under every stretch, and from each of them a way back up.
- **Out:** on top of the wardrobe; arrows to a string of lights, a rail of 331 across the playroom (12 to 14 s) that ends on the window sill.
- **The window stays shut** until that string has been ridden (70% of it, begun near the top) or the save has been in the garden. It says so when one stands at it. `unlock` opens it, `relock` shuts it; in online play it is open.
- **Changed for it:** a climber goes over the top of an upright trellis on to what is behind it (`TrellisClimber`); `WindowOpening` can be locked; `RailRidden` is new.
- 48 coins; the star `top-shelf` is now "A hat in the dark", beside the second row of hangers. The steps `core-c` and `sill`, their lines and the arrival card say the new way.
- Switched off, not deleted: the old stairs, trampoline, boxes, torch, grow core and portal in "Playroom Wardrobe".

**Checked (editor, nothing in Play):** compiles; the maker's own checks: room for the body along both scarves, stamina for every climb (at most 43 of 100), the widest hanger gap 3.2 where a plain jump reaches 3.4, both box runs calculated with kicks after 0.35, 0.65 and 1 s, the string clear along its whole length and its end on the window's ramp at four speeds; `DropCheck` 0 (its area does not reach inside the wardrobe); still pictures looked at.
**Not covered:** the climb with the real controls, the lock and its message while playing, how dark the hangers are without the torch, frame rate in there (18 lamps, 114,000 triangles), a party.
**Next:** step 2, the flat hallway: fewer things in it, and a rail in place of the pencil bridge; first a check of grinding in the side-on view.

## 29 Dec 2026, 11:20 — Codes, old stairs for toys only, grinding (D-0643 to D-0645), committed on `post-jam`, not pushed

His "full rebuild" go-ahead, plus his notes from the 10:35 playtest. Five commits, `9cba1f2` to `1a171b0`.

- **Codes in the console (D-0643):** `unlock` opens every door and gate, `relock` shuts them all, `locks` puts them back to what the save has earned, `devices` gives everything for getting around. Four buttons too. Nothing is written to the save. Checked on copies: kitchen gate, 5 toy doors, 4 house doors. The 7 road gates, the bedroom gate and the stairway car lock were not part of that check.
- **Old stairs (D-0644):** life size has one staircase now, the great hall's. The old one is a toy way: wall across the landing, toy door in it. Couch has its room again, basement stairs got the missing railing. Maker `CourseBuilder.ToyStairs`, menu Shift Jam > House > Toy Stairs. `DropCheck` looks at the ground floor as well now (it missed that hole): 0.
- **Garage way:** pegs over the whole board that can be climbed; the running light on a rail fades before it reaches the view (that was the teal cylinder).
- **Grinding (D-0645):** sparks, hot streak, scrape and ring that rise with speed, wider view with speed, kick at the landing, buzz on the pad, a push when landing on a rail, Jump up to 0.16 s after the end still counts. `Player/GrindJuice`, numbers in `Resources/Grind`, off switch `Juice`. Sounds are generated (`docs/tools/grind_sounds.py`). Seen in still pictures only; sound and feel are his to judge.
- **His notes:** five closed, the stadium's distance is a question back to him.
- **Next on the plan page:** more open rooms, the lift, the highways. The corner map still shows the old floor plan. Slow frames (2.8 s once, 31 over 100 ms in 24 min) are not looked into.

## 29 Dec 2026, 01:37 — First hidden route and the battle stadium in the garden (D-0641, D-0642), committed on `post-jam`, not pushed

His "proceed" to building both, in that order. Neither needs the lift.

**Garage to playroom (D-0641), toy size, both ways.** Maker `CourseBuilder.GarageWay`, menu Shift Jam > House > Garage to Playroom Way: Land. Numbers in `Data/House/GarageWayLayout.asset`. Root "Garage to Playroom Way".
- **The way:** pegboards from the garage's top plank (six climbs, none over 11.5, so no fall there is the last) · copper pipe under the bedroom (289 long) · eight boards for wall runs inside the walls · second pipe under the playroom (287) · up through a hatch beside the playroom's fan. A second hatch is in the bedroom's corner.
- **Climb, trellis, bars, rails and wall run are on the game's player now** (`PlayerTravel.Give`, `Resources/Travel`). They work only on what is marked for them. The jump tricks stay in the Device Lab.
- **Boost rings** (the race track's) push whoever is on a rail, on a wall or in the air between two of them; bright holds on the climb give breath back and a pull up. Each one in a row is a note higher. `BoostPad` asks `PlayerTravel`, which asks the move (`ITravels`).
- **One sign for "here you can travel":** blue-green light that runs along the way, a hum, a chime in reach (`TravelCue`). 62 coins; speed never depends on them.
- **Hatches** are shut until this save has been in the garage (`RoadGate`, which now also knows rooms of the map, `MapRoom.Been`). The new wind blows 3.5 s and rests 3 s; while it rests it sets people down softly (`Updraft`: Blows, Rests, Lets Down).
- **Under the floors:** joists, undersides and backs of the bricks. From inside one looked through them into the rooms and the garden.
- No fall net under the bedroom any more (`HouseShellSettings` > No Nets): it would have caught everybody on the pipe.

**Battle stadium (D-0642).** Maker `CourseBuilder.MeadowStadium`, menu Shift Jam > House > Battle Stadium in the Meadow: Land. Numbers in `Data/House/MeadowStadiumLayout.asset`. In the house's scene it is one prefab, made from the Stadium scene, which is only read. Changed the arena? Run it again.
- Middle at (590, -159, -870): 20 further south than drawn, so the washing lines stay.
- Two gates cut through the bowl's foot, north and south; four practice soldiers, the pickups and the cover as in the arena; 8 coins; its name round the outside.
- The cut meshes come from the pack: `_Imports/Generated/Stadium`, not in git. A fresh copy of the project needs the maker once.
- Team matches stay in the Stadium scene.

**Checked (hidden Unity, nothing in Play):** compiles; the makers' own checks, among them both pipes clear for a standing toy, where one lands off each end with and without rings, the wall runs calculated both ways with early and late kicks, the way through both gates on foot; the player's own rail and boost code ridden by hand over both pipes, both ways; `DropCheck` 0; no missing scripts; pictures looked at.
**Not covered:** climbing and wall runs with the real controls, how the lights, hum and notes come across, frame rate and web build size with the stadium (318 parts, 194,000 triangles; its pieces are not drawn from afar), a party. Jumping off the pipe over the stair road's tunnel is a fall of up to 16 and ends at the checkpoint.
**Order after a change:** the garage's lander makes that ceiling anew; run the route's after it.

## 28 Dec 2026, 21:11 — Three notes and the stuck rescue fixed (D-0640), committed on `post-jam`, not pushed

- **"Phew! I was stuck." threw him to and fro across the house** (18 times, with a freeze of up to 1 s each; found in the play log). He was only pushing against walls: at life size the whole floor passed for a small pocket. `Player/WiggleFree`: a pocket ends within 3 body units at life size (24 at toy size), stairs count as a way, the hop goes no further than twice that and not back to where it was just stuck. `1738f0f`
- **"car dissapeared from lift here":** cars reset 80 below their start, so no car from upstairs could be downstairs, by the lift or by the stair road. `ArcadeCar` now resets only after 1 s in the air with no ground below. `8cda6cf`
- **"ios this a car elevator?":** a board over the lift's far end and LIFT on its platform (`CourseBuilder.CarLiftSign`, words and sizes in `RoadLoopLayout`; menu "Road Loop: Sign the Car Lift"). It takes a car stopped anywhere on the platform. Its pole no longer pushes the car aside at the bottom. `6fe36ab`
- **"floating box":** set down on the tool room's shelf.
- Checked in a hidden Unity: the 12 places from the play log, traps at both sizes, a race car ridden down from both ends of the platform, one dropped out of the world, pictures of the board and the box. The physics were stepped by hand, nothing ran in Play.
- **Open:** his F12 mark at 3:50 in the attic, (120.5, 116, -278.6), has no words. Hitches of 120 to 146 ms every 8 s late in that play are not looked into.
- 🔴 A test that sets `Physics.simulationMode` in the editor writes it to `ProjectSettings/DynamicsManager.asset` when the project is saved: put it back.

## 28 Dec 2026, 19:32 — His three notes from the great hall (D-0639)

Committed on `post-jam` together with the great hall (D-0638), local, not pushed.

- **"chimney placement is very awkward" / "we have two of them now, only need one":** my fireplace is out of the maker and the scene. The living room's brick one stays.
- **"no landings like this that might have a mistep and drop off":** the playroom's side door opened on to a doorstep 6.5 deep over the stairwell, with a board 3 high. It is walled up on both sides, the doorstep is gone, the railing runs on to the wall. Into the playroom one goes by the wide arch from the gallery. Maker: `CourseBuilder.SafeEdges`, menu Shift Jam > House > Safe Edges; root "House Safe Edges"; the old door is switched off. Run it again after Upstairs.
- **New check:** `DropCheck`, menu Shift Jam > House > Check: Drops Without a Railing. Every floor indoors above the ground floor, four directions, life size. Result: 0.
- **Also, seen in the pictures:** the new stairs were raw blocks from the side and from below. Straight white string, wooden boards to the floor, a smooth slope underneath, a wall where a head would no longer fit. A pale strip that flickered through the upstairs hall's floor is covered.
- **Checked (hidden Unity, nothing in Play):** all ten walks of the hall again; toys do not get over the railings; no missing scripts; pictures from the places of his notes.
- **Open:** the deck's gap with the plank (a jump into the garden, 112 deep) stays (his "yes", 28 Dec). His playthrough ran at 27 ms a frame on average, his third note at 44 ms: not looked into.

## 28 Dec 2026, 18:33 — The great hall and the long view (D-0638, step 2 of the house as a city)

His "yes" to starting it. Maker: `CourseBuilder.GreatHall`, menu Shift Jam > House > Great Hall: Land. Numbers in `Data/House/GreatHallLayout.asset`. New root "House Great Hall"; the cut ceiling hangs with the other ceilings (the house shell reads it there). What it replaces is switched off. Committed together with D-0639, local. Run it again after Upstairs, Stairs or the stair road were landed again.

- **Opening** between the front hall and the games room, 108 by 50, and beside it 72 by 24 over the toy road. A gallery with railings runs round it.
- **Stairs** from the front door: 16 steps, 50 wide, blue runner.
- **Toy bridge:** the stair road crosses the opening in the open, with red sides and a thin railing one sees through (a toy jumps 2, it stands 4 over the kerbs).
- **Long view:** an opening 48 by 100 from the bedroom through the hall to the playroom. A lattice stands in it and slides into the wall once this save has been in the playroom (`RoadGate` again), so the way out of the bedroom still comes first. Open in a party.
- **Chandelier:** the hall's lamp hangs over the opening now. (A second fireplace stood here for one playtest, out again: D-0639.)
- **Moved:** couch with its hidden find, Mancala, Reversi, Nine Men's Morris to the upstairs hall; Four in a Row, Shut the Box, Sum Run, Guess the Word, Twin Tiles and the Number Merge disc round the gallery; the bedside table with its find and its fog; one present; the front hall's star beside the stairs. `GameHomes`, `ThingHomes`, `MiniGamePlaces` and the makers' own numbers moved with them.
- **Garage door** turns 110 degrees instead of 95: open, it left 16 to the first step and a life-size body needs 21.
- **Gone until step 5:** the two gates of the front hall (10 stars). Their reward goes to the old bedroom door there. The front hall is open until then.
- **Checked (hidden Unity, nothing in Play):** compiles; landed over itself without a change in objects, lights or colliders; the player's own body walked at life size up, down and along both sides of the stairs, round the gallery, through the long view, both halls, the playroom's way in and into the living room; a toy that runs and jumps at every railing and both sides of the bridge does not get over; no hole in the gallery's floor; the road unbroken; nothing buried in the new parts; no game of the Games Room stands wrong; no missing scripts; pictures looked at.
- **Not covered:** frame rate on the web build; the lattice's movement was looked at shut and open, not in motion.
- **HIS TEST:** come in by the front door and walk up; stand at the bed and look through; drive the bridge; walk the gallery with the games. Look at: how steep the stairs feel (45 degrees), whether the gallery is wide enough with the camera behind you, light on the lower steps.

## 28 Dec 2026, 15:02 — The road loop is closed (D-0637, step 1 of the house as a city)

His "proceed". One road that comes back to where it began. Maker: `CourseBuilder.RoadLoop`, menu Shift Jam > House > Road Loop: Land. Numbers in `Data/House/RoadLoopLayout.asset`. New root "Road Loop"; cut walls and tiles stand beside the ones they replace, which are switched off. Committed as `621491b`, local.

- **Way through the wall:** 14 wide, 13 high, from the hallway's tall end into the playroom at z -181. A door of slats inside it slides up once this save has been in the playroom, so the climb over the shelf still comes first.
- **Up to the raceway:** 233 long, under the raceway's west bend, then up (15 degrees at most), joining just after the finish line.
- **Off to the car lift:** leaves the outside of the last bend. The planned ramp down to the floor would have been too steep, so the lift takes cars at raceway height (9.6) and goes down 169 to the kitchen in 7 seconds, turning the car round on the way. New `CarLift`: takes a driven car that stops on it, lets it go below, comes back up empty, waits when something is under it, F9 puts it back. It opens with `Gate_Kitchen` (6 stars).
- **New `RoadGate`:** one script for the wall's door, two barriers and the two strips of raceway side that open. Both roads shut during a race with rivals, and it says why. Leaving by the exit ends a lap driven alone.
- **Taped road** on the floor from the lift to the start of the stair road, with two boost arrows.
- **Moved a little:** eight playroom toys, a soldier, the Hallway warp sign.
- **Checked (hidden Unity, nothing in Play):** compiles; landed several times over itself; floor under the whole new route without a step over 0.35 and nothing in a car's way but the shut kitchen gate; raceway whole, nothing new in its lane; shaft open from top to kitchen; with the strips shut the raceway's side is where it was. The lift's whole trip stepped by hand with a car on it: locked, taken, down, turned, off, back up. Nothing lost from the scene, no missing scripts, pictures looked at.
- **Not covered:** the lift and gates are not synced in a party: each PC runs its own.
- **HIS TEST:** drive the loop once. Look at: joining at speed, whether the open side of the last bend throws you off in a solo lap, stopping on the lift, the drive off it below, a race with rivals (both roads shut), and the kitchen at life size with the pole in it.
- **Found on the way:** `PlayroomJamPolish.ValidatePlaced` looks for the playroom under its old scene name and stops with an error. Left as it is; its road check was run with the right name.

## 28 Dec 2026, 10:42 — The window no longer ends the game; trampoline, ladder, glow; a plan for the house (D-0636)

His "jumping back into the windo triggers the end game credits, lets remove that for now,then, do a environment and level design pass based on the intersection of play, assets, and aesthetics", and three of his notes from the play. One local commit each, D-0633 to D-0635 before them; none pushed.

- **Ending off** (`0a009c1`): HUD > Game Flow > Goal Ends Game. The Goal still gives its star. The switch starts off in every scene that has a Game Flow.
- **Trampoline in the playground** (`a28d85d`): it had no pad. Life size flies 3.5 of its own units (about 120), a toy 9. One maker for this one and the porch's (`ToyHopLander.Bounces`), height in `GroundsLayout`.
- **Treehouse ladder** (`53079e2`): the climb ended 3 over the boards, now 0.4.
- **Glow** (`0de6096`): two grades had the bloom at 5, the game's own look has 0.35. One volume over house and garden, 0.8, in `Data/Atmosphere/Glow.asset`.
- **In the cel look (`BotwCel.shader`, still uncommitted):** the bright end rolls off (Soft From 0.8, Soft Room 0.6), so sunlit colours keep their colour.
- **Checked:** compiles; made in a hidden Unity without graphics; pads touch a body standing on the bed, nothing in the way above; ladder end measured; shader without errors; no missing scripts. No pictures of the glow and the bright end yet: he was gaming.
- **Proposal, waits for his yes:** a great hall in the middle of the house (the Games Room's floor opened to the living room, main stairs from the front door, the toy road as a bridge across it), the landing as the garden balcony, doors 48 by 100, each room as a district. Drawn to scale on his private page "Shiftbox house plan" (source: `Dev/Claude outputs/shiftbox-house-plan`). The wider playroom door waits for this.
- **Layout approved (28 Dec, 14:00, his "looks good"); step 1, the road loop (D-0637), and step 2, the great hall (D-0638), are built, above; the other steps wait for his "proceed".** The plan page now has the whole house: one closed road loop (stair race road, opening in the playroom's west wall, Playroom Raceway, car lift to the kitchen, tape road back) with branches to garage, tool room, basement, garden and street; one train line on a shelf over the doors with the attic railway as top station; nine changes to the building; all 109 small games placed; build order, road loop first. No chimney upstairs (his word). Routes checked only against positions and box colliders in the scene file.

## 28 Dec 2026, 09:18 — The stairs opened up, a deck on the landing (D-0635, step 1 of the stairs as the model section)

His "i like these ideas, the whole point is to make the house and its environs feel like a world or city itself" and "feel free to expand the house layout ... opening walls". Maker: `CourseBuilder.StairsOpen`, menu Shift Jam > House > Stairs: Open Them Up. Numbers in `UpstairsLayout`. New root "House Stairs"; replaced parts are switched off, not deleted.

- **The brick wall on the steps was a fault, not a design:** when the basement was dug, two floor tiles were swapped for cut ones, and the house shell took that spot for the open air. `HouseTiles` counts such tiles as floor now. Compared face by face, that wall is the only brick of the shell that changed.
- **Lower flight:** open to the living room and the kitchen; the ceiling over its first half is 28 higher (from there on it was open already). Full 55 wide in the lower half; near the top a life-size body still has 32, because the playroom's floor lies over the rest.
- **Deck:** where the veranda's flat roof was, level with the landing, 88 by 59, through an opening 48 wide and 105 high (one window gave way). Railing with a 30 wide gap and a plank to jump into the garden. It is under the playroom's window: two glides out of that (falling 0.35 and 0.5) go over it freely, a third reaches the ground beyond.
- **Camera** (hidden Unity, wants 147), typical distance: stairs 45, landing 42, deck 91; with see-through walls (F11) 136, 131, 147. So the opening helps the look most, the camera still needs F11 on the stairs.
- **Checked:** compiles; run twice with the same result; a life-size body passes from landing to deck, across it and out of the gap; 564 coins as before; nothing lost from the scene but the parts named; nine pictures looked at. Not run in Play.
- **Next:** step 2 the climb (kicks for life size, rising air for the toy, vent and fan, banister slide, rope shortcut), step 3 the vehicles as the lines between the districts (train with stops, cars between floors, ice-cream van round the street).

## 28 Dec 2026, 09:03 — Two things to try against the cramped feeling: a smaller life size, walls you see through (D-0634)

His "proceed with your recomended options". Editor only, both off until ticked, nothing changes in a build.

- **To try:** in Play, **F10** = smaller life size (50 tall instead of 63), **F11** = see-through walls. Or the menu Shift Jam > Try, which keeps the ticks for the next Play. Each flip is written to the play log.
- **How the walls work:** at life size with empty hands, on foot, a wall behind him no longer pushes the camera into his back. The camera stays back and draws nothing nearer than just behind the body (`Camera/WallCut`, used in `ShoulderCamera`). No material or shader was changed. Looking up, or with a weapon drawn, it is as before.
- **Checked** with the game's own camera code in a hidden Unity, half of the views get this camera distance (it wants 147), before / see-through: stairs 34 / 122, landing 36 / 121, upper hall 71 / 147, clubhouse 37 / 128, study 62 / 145, woods 111 / 147, living room 101 / 147. The body stays in sight in 93 to 99 % of them (92 % on the deck with both on), the floor is never cut under him. On five walks the biggest jump of the camera in one frame was 13 with it, 138 without.
- **Seen in the pictures:** clubhouse and landing are clearly better. On the lower stairs one looks into the kitchen, the garden and the playroom at once: there the walls themselves have to go. Not checked in Play: how it feels, tools in the hand at the smaller size, the set places of the mini games.
- **Around the stairs (measured):** a solid wall (x 285 to 415, z 21, from the floor to the ceiling) shuts the lower stairs off from the living room and the kitchen; it leaves 39 between the walls. Next: the design for the stairs as the model section, for his yes.

## 28 Dec 2026, 08:48 — How much room life size has (measured; nothing changed)

His "a lot of spaces still feel very cramped and tight, especially as a larger model" (stairs, landings, inside the treehouse, the woods, the cul-de-sac) and "lets explore how we can make each section built so far feel like traversal playgrounds and puzzle challenges". Measured in a hidden Unity with the life-size body (63 tall, 21 wide) and the camera's own sweep (it wants 147 behind him).

- **Camera distance it really gets, half of the time:** stairs 34, landing 40, clubhouse 39, upper hall 72, attic 61, study 66, woods 120, street 147.
- **Headroom:** a full life-size jump needs 133. Rooms are 110 to 130 high, attic 86, clubhouse 92, so it fits in none of the measured rooms, only over the stairs and outside.
- **Way through:** stairs 54, landing 57, clubhouse 60, deck 40, woods 84 (trees are planted 62 and 70 apart), street 275.
- **The cul-de-sac is not blocked:** the round is about 400 across and a life-size sprint is 427 a second, so it is over in a second.
- **A smaller body, tried in the sums:** at scale 28 (50 tall) a full jump fits in 95 % or more of every room but attic and clubhouse. The camera on the stairs stays as bad: walls have to go or be seen through.
- **Open:** his call on the body's size, then a design. Nothing agreed.

## 28 Dec 2026, 08:33 — One height limit for the new moves, shelves and tins higher, climbing only on marked walls (D-0633)

His "yes proceed with your choices", and "lets check the edge cases you listed in climbing, hook, zipline, ledge grips, and bounces". Committed in `e2b9356`.

- **The limit:** no mix of the new moves lifts the toy more than 4.6 over where he last stood or held on (`mostUp` in `Data/MovementSettings`). Spin, pound flip and dive still stop a fall above that, they just lift nothing. A wall kick or the spring shoes count too once a new move has lifted him; without one everything is as before, and two facing walls are still kicked up as high as they go. `Player/AirRoom.cs`, asked by `PlayerMotor`.
- **The shoes' routes:** treehouse shelves and kitchen tins now 5.1 from step to step (were 4.3 and 4.4). Top shelf, its star and the jetpack's chest are 6.4 higher.
- **Climbing:** only what has a `ClimbFace` (`onlyMarked` in `Resources/Climb`). The lab's three walls are marked; nothing in the house is.
- **The five edge cases** (worked out on the measured rooms, hidden):
  - *Climbing* everywhere would open a lot of ground, about 25 up in one go. Hence marked walls only.
  - *Hook:* reach 56, so a higher jump changes little; no hook star was seen to open without it. The hook's own swing was read, not worked out.
  - *Ziplines, ropes:* letting go gives spin and pound back, but no star or chest opens by it.
  - *Ledge grips:* a grip can now be caught about 2.6 higher than with the plain jump. Coins, no star.
  - *Bounces:* pads throw a fixed height, so no gain there. But one place was missed before: the yard sale's game boxes (star `street-spring`, three steps of 4.3) can be done without the shoes. Left as it is: the shoes lie on the table right before them.
- **Two older faults put right:** 13 treehouse coins shared their save number with another, so taking one hid both (the zipline's coins are now 13 to 27). And building one part of a place again gave its coins new numbers and left its small things unjoined (`HookPlacesLander.SameCoins`, `MeshPile.Merge`).
- **Checked:** compiles outside and in the editor. Every order of moves at 30, 60 and 144 pictures a second: 4.64 at most without the shoes. The player's own collision body on the changed scenes: no mix lands on any shelf or the first three tins, the shoes land on all (first shelf 18 of 36 tries, the others 29 to 36). The fall rule: 102,564 falls, none lighter than the plain one. The house scene has the same objects as before. Stills of shelves and tins. Not run in Play by Claude.
- **Known:** by the sums the paper plane already got a toy to the top shelf before this, gliding from the oak's high boards, and may just still do. The shoes used on top of a pound jump add little (5.4 in all). The lab's 4.3 pound step can also be done with a backflip, spin and dive.
- **Next:** a garden route for the moves (short plan first).

## 28 Dec 2026, 07:55 — What the new moves open too early (a check; built the same day, see above)

House, yard, street and treehouse measured in a hidden Unity, then worked out what the toy gets up to with today's moves, with the new ones and with the spring shoes. The two routes below were then tried with the player's own collision body at 30, 60 and 144 pictures a second.

- **Two routes meant for the spring shoes open:** the treehouse shelves (star `tree-shelf`, the jetpack chest at the top, 7 coins) and the kitchen tins (star `kitchen-cake`, 2 coins).
- **Why:** the moves add up. Pound jump + spin + flip + dive rises 5.5 to 5.8, backflip + spin + flip + dive 4.9 to 5.2, the shoes 5.0 to 5.3. His body also gets over an edge about 0.3 above what he jumps. So steps of 4.8 alone keep nobody off, and the lab's 4.3 pound step can be done with a backflip, spin and flip.
- **Proposed, waits for his word:** no mix of moves lifts the toy higher than the pound's own 4.6, and both routes get steps of 5.1 (now 4.3 and 4.4 to 4.6). Tried: the pound jump with everything added lands on none of the shelves and not on the first three tins; the shoes land on all, but the first shelf is tighter (18 of 36 tries, now 36).
- **The other way, no building:** backflip and pound both 3.8 high with no mix going higher. Both routes stay shut as they are, but the pound then goes no higher than the third jump.
- **Smaller things that open:** the paper map in the bedroom (6 up, only with moves added up), about 25 coins on life-size trails and high finds, two ropes in the upstairs hallway. The mushroom grove star is unclear: two checks disagreed.
- **Limits:** climbing left out; the hook, lines, ledge grips, bounces and moving things are not in the sums. The other stars were not seen to open, which is no proof. The big map uses a grid of 0.5 to 1.

## 27 Dec 2026, 22:18 — The roll and the side flip go along his way (D-0632)

His words after playing D-0631: "side flip and rolling animations can be polished in their orientation a bit but otherwise feels good".

- **Rolling:** the roll's own clip goes over one shoulder: he began and ended it turned about 60 degrees off his way, and stood up between two rolls. Now he stays rolled up, square to his way, and goes round once per roll, twice from 18 up (`twiceFrom` in `Resources/Ball`). A jump out of it turns once more in the air and opens. The plain dodge from a stand and the roll out of a landing keep their clip.
- **Side flip:** he snapped round by 180 degrees in one frame and then turned over across his way. Now he goes over along it, side on in the middle, and is round to face it by the end.
- Only what is seen has changed: speeds, heights, rhythm and the moment in a roll in which nothing hurts are the same.
- **Files:** `FlipPose.Balls`, `Turns` with a yaw; `BallRoll`, `Acrobat`, `PlayerMoves.TurnBall`.
- Checked: compiles outside and in the editor, stills of both moves on both bodies from the side and from behind. Not run in Play by Claude.
- **His next wish:** go on with the moves, or see where they fit into the house as it is. Plan given in the chat, waits for his word.

## 27 Dec 2026, 21:56 — Flips, a rolling ball, a spin, and wall runs on marked walls only (D-0631)

**To see it:** Shift Jam > Device Lab > Open, Play. The lab was built again with it on 27 Dec, 21:51. The new course is to the right of the start.

- **Backflip:** stand still, hold C, Jump. 4 high, a little backwards.
- **Side flip:** run, turn right round, Jump within 0.45 s. 3.8 high, off the new way. Turning round at a run now skids (sound and dust).
- **Rolling:** Roll at a run no longer brakes him. Roll again near the end of each one keeps going, a little faster (13 up to 17). Down a slope it rolls by itself and gathers speed, up to 22. Jump leaps out of it with all the speed. The stick pulled back ends it. From a stand Roll is the plain dodge, as before.
- **Spin:** Roll in the air, once per trip through the air. Stops the fall for a moment and lifts 0.3, keeps 85% of the speed. A press just above the ground is still the roll out of the landing.
- **The fall rule stays:** a spin saves nobody from a deadly drop.
- **Wall runs only on marked walls** (his "considering bespoke wall running sections only but unsure", on trial): the blue-green ones in the lab. One tick to go back: `onlyMarked` in `Resources/WallRun`. Off, a dive still is not cut short by a plain wall. The main game has no marked walls yet: for wall runs there with Try The Moves, untick it, or put `RunWall` on a wall.
- **Ground pound:** he stays down on bent knees and a yellow ring bursts at his feet for as long as the high jump counts. The step is 4.3 (was 4.1), so a backflip cannot replace the pound; the blocks to break stand beside the sign.
- **The course:** a hill to roll down with a gap of 13.4 at its foot, a gap of 10.2 for the spin, a small stand with a tower 3.4 above it for the backflip, a step of 3.3 for the side flip.
- **Files:** `Player/{BallRoll,BallMotion,AirSpin,FlipPose}`, `Data/{BallSettings,SpinSettings}` (each with an off switch), `Room/RunWall`; the flips are in `Player/Acrobat` and `Resources/Acrobat`; `PlayerMotor.Whirl / Presses`, `PlayerMoves.GroundRoll / AirRoll / TurnBall`.
- Checked: compiles outside and in the editor. Sums at 30, 60 and 144 pictures a second: backflip 3.8 to 4.0, with a spin 4.25 at most, pound jump 4.35 to 4.55; spin gap 10.2: sprint jump 8.8, with a spin up to 12; hill gap 13.4: off the hill 16, off the flat 13.0 at most; over 1,400 drops each with a spin somewhere in them, none saved and none broken by it. In the editor: 0 missing scripts, 16 marked walls, every stand at its height and free above, gaps open, stills of the poses. Not run in Play by Claude.
- Seen while reading it through: the side flip hardly came off on a keyboard, because he brakes between letting one key go and pressing the other. The run is now remembered for 0.2 s.
- All words are placeholders.

## 27 Dec 2026, 21:12 — Ground pound and dive in the Device Lab (D-0630)

**To see it:** Shift Jam > Device Lab > Open, Play. The lab was built again with it on 27 Dec, 21:26.

- **Pound:** C in the air. He stops, flips and slams down. What is right under him breaks, light things around are tossed. Once per trip through the air; a line, a wall or a bounce pad gives it back. Works out of the jetpack's hover.
- **High jump:** Jump as he lands (0.4 s after, 0.25 before): 4.6 high. The third of three jumps goes 3.8.
- **Dive:** Jump during the flip. Forward at 15, or up to 17 if he came faster, then a roll that keeps the speed. The stick picks the way.
- **The fall rule stays:** the landing is judged by the height, as if he had just fallen. Above 14 he breaks. The parachute does not open during a pound, it can after a dive.
- **Close to the ground C is still a crouch**, so the long jump works as before.
- **The course:** far left, x -80, sign "Ground pound": three blocks to break, a step of 4.1, a gap of 14 (jump and dive), a gap of 18.5 (long jump and dive), ramps to try again.
- **Files:** `Player/GroundPound`, `Player/PoundMotion` (sums only), `Player/PoundPose`, `Data/PoundSettings` (with an off switch); `PlayerMotor.Owe / FirstTakeOff / PullIsItself / OnLine`, `PlayerMoves.NextLanding`, `KidStomp.Ring` (now shared).
- Checked: compiles outside Unity. Sums at 30, 60 and 144 pictures a second over about 2,200 drops each: never saved from a deadly fall, never broken by a soft one. Gap of 14: sprint jump 8.8, long jump 12.5, three jumps 13.8, jump and dive up to 17. Gap of 18.5: jump and dive 17.2, long jump and dive up to 21. In the editor: 0 missing scripts, stands and gaps free, the blocks have their health, stills of both poses on both bodies. Not run in Play by Claude.
- All words are placeholders.

## 27 Dec 2026, 20:41 — Jetpack hover, the jetpack's treasure chest, a trellis to climb (D-0628, D-0629)

**In the lab:** built and saved 27 Dec, 20:46 (Shift Jam > Device Lab > Open, Play): the trellis at the far end, the hover gap, the chest to try out by the jetpack stand. The real chest stands on the treehouse's top shelf (Greybox, 27 Dec, 21:26).

- **Jetpack:** the burst is 0.5 s (was 0.42), about 5.1 high. Keep Jump held and it hovers for 1 s after the top: sinks slowly, wins distance and no height. The flames shrink as it runs out and sputter at the end. A press just before landing is now the next jump and not a wasted burst. New at the end of the lab's course: a gap of 33 that needs a sprint, the burst and the hover (sums: 28.7 at best without it, 40 with it).
- **Having it:** it is found in a treasure chest, kept in the save slot, and B (D-pad held) takes it off or puts it on. Off, Jump opens the paper plane again. New Game takes it away.
- **Treasure chests:** `Room/TreasureChest`, `FX/TreasureGet`, `Data/TreasureItem`, items in `Resources/Treasure` (hook, plane, springs, jetpack, shiftbox). Interact finds a chest now (it had nothing to find before), and one whose item is already his stands open. Planned places: one to try out beside the lab's jetpack stand (opens every time, saves nothing) and the real one on the treehouse's top shelf. Console: `chest jetpack`, `all`.
- **Trellis:** one lattice up a wall, round the bend and back under a roof, with four holes to climb round. Jump at it or push against its foot, then any way the stick points; Sprint is faster, Space leaps, C lets go. Forward stays forward round the bend until the stick is let go. `Room/Trellis` (move its children to shape it), `Room/TrellisShape` + `Player/TrellisMotion` (sums only), `Player/TrellisClimber`, `Player/TrellisPose`, numbers in `Resources/Trellis` (made by Build Again), with an off switch.
- Checked: compiles outside and in the editor, 0 missing scripts in the lab, a body on the trellis is never inside anything (771 places), the lab's chest is solid and stands free, stills of both bodies on the wall, round the bend and under the roof. The climb as sums on the real shape: foot to end in 4.1 s, 2.9 s sprinting; the body stays clear of the lattice (0.05 at the bend); 60 random climbs of 30 s never left the lattice. At speed a holding hand was up to 0.73 short of its crossing; each hand now aims where the body will be when it lands (sums: 0.45 at most from the body, no picture since). Not run in Play by Claude.
- All words are placeholders.

## 27 Dec 2026, 12:25 — Device Lab: jetpack (D-0627)

- **Where:** Shift Jam > Device Lab > Open, then Play. Left of the start, sign "Jetpack": Interact at the stand puts it on, Interact again hangs it back. Behind it a course only the burst gets over: a step 5.5 high, a gap of 15, then 4.5 up across a gap of 12. In the main game: Play, then Shift Jam > Device Lab > Jetpack On Or Off.
- **How it plays:** worn, Jump in the air is one burst straight up, about 4.4 high (6.4 from the top of a jump). Let go early and it is a short one. A fall is caught first, at any speed. The ground fills it, and so do the hook, bars, rails and bounce pads. While it is on, Jump does not open the paper plane; the parachute's own button still works. Toy size only.
- **The look:** the jetpack out of ithappy's Funny Characters (Backpack_022), in the backpack's place. A small flame at each nozzle = ready, none = spent. In the burst both hands take its sticks and the legs hang and trail. Hands that hold a gun, a tool or the hook stay there.
- **Files:** `Player/Jetpack` (when and how long), `Player/JetpackLook` (model, flames, sound), `Player/HandsOn` (two hands on two grips that move with the body), `Characters/RestPose` (shared with `DangleLegs`), `Room/JetpackStand`, `PlayerMotor.SetLift/EndLift`. Numbers, sounds, words and an off switch: `Resources/Jetpack`. More bursts: `Bursts`.
- Checked: compiles outside and in the editor, 0 missing scripts in the lab, nothing in the course's way. Burst height at 30, 60 and 144 pictures a second: 4.2 to 4.6 from standing and from falls of 10, 20 and 30. Walking clears each gap with a burst, sprinting does not without one (sums). Stills of both bodies standing and in the burst; hands on the sticks. Not run in Play by Claude.
- The words are placeholders. The other backpacks in that pack are numbered only: 23 is a propeller, 05 a duck ring, 25 a speaker (all on the later list), 14 a wing pack.

## 27 Dec 2026, 11:56 — Monkey bars: the legs (D-0626, committed 32e7102)

- His note: the feet were wonky. The hanging clip twists these bodies' shins outwards until the feet point backwards. The legs are placed by code now (`Player/DangleLegs`): they hang from the hips, trail behind the swing, knees to the front, toes ahead and down. Tuning: `Resources/Bars` (the legs fields).
- Checked: both bodies, hanging, cruising, sprinting, throwing and stopping at 30 and 60 pictures a second; no foot or knee the wrong way round; stills. Not run in Play by Claude.

## 27 Dec 2026, 11:05 — Device Lab: monkey bars (D-0625)

- **Where:** Shift Jam > Device Lab > Open, then Play. Between the rails and the horse, sign "Monkey bars". Four parts: an even row, a row with wider and wider gaps, a row that climbs and turns round, and a wall to run along after the last bar. Also on the main game's player with "Try The Moves In The Game" ticked, but no room there has bars yet.
- **How it plays:** jump at a bar and he catches it. Forward goes hand over hand (gaps up to 2.5 by itself), Sprint is faster and skips bars, back turns round. Jump at the front of a swing throws him to the bar that is lit, up to about 5 away from a slow swing, farther when fast. No bar there: he leaps off, and hook, plane and wall run go on from it. C lets go. Going along uses stamina (5 a second, 4 a throw); hanging still does not, and it comes back.
- **The view** tilts to just under the bars while he is on them (`ShoulderCamera.Dip`), or they lie right across him. The mouse still works; it eases back after.
- **Files:** `Room/MonkeyBars` (a row; move its children to shape it; Every 0 = each child is a bar), `Player/BarSwinger` (the player), `Player/BarMotion` (the swing as sums only), `Player/BarPose` (hands, shoulders, legs on top of the hanging clip). Numbers: `Resources/Bars`, with an off switch.
- Checked: compiles outside and in the editor, 0 missing scripts in the lab. The swing sums over the real course at 30, 60 and 144 pictures a second: forward alone crosses the even row and the climbing row from a standstill, throws cross the wide one, turning back works. A Jump at a random moment is on time about 69 of 101 times cruising, 38 of 101 sprinting. Stills of the pose from the side and from the game's camera. Not run in Play by Claude: catching a bar, leaping off, the wall run after it, the feel.
- Not made: bars for life size (off in `Resources/Bars`), sounds of their own (they borrow the hook's).

## 27 Dec 2026, 08:25 — The lab's moves in the main game, as a switch; parachute look-ahead fixed (D-0624)

- **Switch:** Shift Jam > Device Lab > Try The Moves In The Game (`Debug/LabMoves`), then Play. Puts triple jump, long jump, wall run, climbing and rails on the main game's player. Off until ticked, editor only, never in a build; the player's prefab is untouched. The play log says "lab moves on". Rooms have short cuts with it on.
- **His play at 08:06 (12 min, main game):** the parachute opened by itself 3 times and he walked on each time. One reset at 11:36, flying fast into the castle off its crane: most likely a fall the parachute missed (the log did not give the reason).
- **Fixed:** the look-ahead gave up when a wall or a battlement's edge came first, and was thinner than the body. Now it follows the wall down, and is as wide as the body. Over 4255 made-up falls in Greybox that would break him, 23 got through before, 2 now; harmless falls it opened on: 22 and 23 of 523.
- The play log now says why there was a reset ("broke in a landing at 30", or "not by a fall").
- Checked: compiles outside and in the editor, no console errors, the menu tick is there and off. Not run in Play by Claude.
- He likes chaining hook, plane and parachute. Next: monkey bars in the lab (plan with him), then the jetpack.

## 27 Dec 2026, 08:10 — Parachute saves by itself; hook, plane and sprint tidied (D-0623)

- **Parachute:** opens by itself, late, only when the landing would break the toy. Not for falls he survives, nor over deep water, launch pads, soft falls, or while the hook is about to bite. X (pad B) opens it and lets go of it any time. Off switch and height: `Resources/Parachute` > Opens Itself, Opens Itself Spare.
- **No slot any more:** hook (Q) and parachute (X) both always answer; B does nothing. Back to the slot: `Resources/ItemSlot` > Must Equip.
- **Jump in the air opens only the paper plane**, and not within 0.3 s of letting go of the hook or a rope with Jump (`Plane Waits` in `Resources/Grapple` and `Resources/Rope`).
- **Paper plane:** one trip through the air costs one flight, however often it is opened; it is counted when the feet touch the ground.
- **Pad sprint:** one click of the left stick runs until the stick is let go, or a second click. Dives, rope climbing and car boost still need it held.
- The play log says "parachute, by itself" and counts "parachute saves".
- Checked: compiles outside and in the editor, no console errors; the fall sums at 60, 30 and 10 pictures a second (it misses a fall of exactly 14 at 10 a second). In his play at 08:06 it opened by itself once, over the house floor, and no reset followed. Not checked by Claude: water, launch pads, slopes, the pad.
- Left as it is: the console's `all` still says "B swaps it with the parachute" (that file has other open changes).

## 27 Dec 2026, 06:52 — Dev notes: flip legs, ladder climb, flat shift in the hallway (D-0620 to D-0622)

- **Flip (D-0622):** the triple jump's legs wobbled because the clip was read against a figure that was not standing in a T-pose. The flip, the hook swing and the hook hang were read again for both bodies. The clips live in `_Imports` (git leaves them out), so there is no code in this one.
- **Ladders (D-0620, 09384d1):** both rope ladders, up and down. Height drives the climb clip and each hand and foot holds a real rung. Speeds as before. Tuning: `Resources/Rope` (the ladder fields).
- **Flat shift (D-0621, 33d14a2):** the house's outside stood between the flat camera and the hallway. It is cut now, by the `FlatShell` marker on "House Outside".
- **Dragon lit up:** already fixed on 26 Dec at 20:36 (the cel look spread the eye glow over the whole body). A limit on the light was tried too and taken out: it made the player about a third darker. The cel look is still NOT committed.
- **Open:** the claw machine's bucket (proposal with him); the long freezes (cause not proven).
- Checked: compiles outside and in the editor; flip stills before and after; hands and feet measured against the rungs on copies of both ladders; the flat camera of the note rendered with and without the fix; the dragon rendered with the old bug and now. Not run in Play by Claude: getting onto a ladder from the top, the change to the ledge climb at the top, walking the flat hallway.

## 26 Dec 2026, 22:55 — Device Lab: climbing walls (D-0619, committed e7f57ca)

- `Player/ClimbWall` (`Resources/Climb`), only on the lab's player. Jump straight at a wall, or push against it for 0.35 s, and he climbs: up 3.6, sideways 2.8, down 4.5 a second, over the top by itself (the ledge grip's climb). Jump leaps 2 up or to the side; stick away + Jump jumps off; Crouch lets go.
- Stamina: 14 a second while moving, 12 a leap, nothing at rest (it does not come back up there either). Full is about 25 units of wall. Empty: he falls.
- What holds: everything but names with Glass, Metal, Tile, Plastic and so on (`Slick` in the settings): there the hands scrabble 0.6 s and slip off, once per jump. `Room/ClimbFace` on a thing overrules the name; the wall-run walls are set to Not.
- Lab "Climbing" course: wood wall 14 high, tile wall beside it, wood tower 28 high behind (rest on the first roof).
- Shared now: `WallFeeler` (wall run + climbing), `SurfaceName` (steps + climbing). The wall run and the climb let go when the hook's line pulls. The climb clip is the Playroom's ladder climb, copied by the builder into the folder git leaves out.
- Checked: compiles outside and in the editor, no console errors, 0 missing scripts or pieces, surface rule right on 7 walls, grip felt at 6 heights, both tops found with room to stand, tiles and the wood's free edge stop him, stills of the pose on the wood. Not run in Play by Claude.

## 26 Dec 2026, 22:41 — Device Lab: wall run reworked, triple jump, long jump, kept speed (D-0618, committed e7f57ca)

- From his play (play-20261226-222057): the parachute opened on Jump after a wall, the wall's end threw him behind it, kicks came 0.1 to 0.2 s after contact, runs began on signs and platform sides, no edge could be gripped.
- Wall run: no speed lost getting on, each further wall 1.2 faster (most 17), an early Jump waits 0.18 s for the feet, the end carries straight on and Jump still kicks for 0.18 s, no plane or parachute for 0.9 s, only walls 3.6 tall and 3 long.
- `Player/Acrobat` (`Resources/Acrobat`): triple jump 2 / 2.6 / 3.8 high, long jump (Crouch then Jump at a sprint) about 12 far, speed over the sprint kept 0.35 s after landing. A landing roll no longer halves that speed, and Jump leaves the roll.
- Lab: "Big jumps" course, 26 grip edges, sign cards without a collider. Only the lab's player has these moves; the hooks in PlayerMotor, PlayerStance, PlayerMoves and PlayerAntics do nothing without them.
- Checked: compiles outside and in the editor, no console errors, wall rule right at 13 of 13 spots, every grip has a top and room to hang, gaps worked out at the new speeds, stills. Not run in Play by Claude.
- His idea, climb most surfaces as in BotW: built next, see D-0619 above.

## 26 Dec 2026, 22:02 — Device Lab, and three moves on trial: wall run, rail grind, horse (D-0617, committed e7f57ca)

- `Assets/_Game/Scenes/DeviceLab.unity`: menu **Shift Jam > Device Lab > Open**, then Play (with the lab open, Play runs the lab, not the title). Not in Build Settings, so it never ships. **Build Again** remakes only what is under "Lab".
- Wall run `Player/WallRunner`, rail grind `Player/RailGrinder` + `Room/GrindRail`, horse `Room/HorseRide` (prefab `Pieces/Vehicles/Horse`). `Room/DeviceLab` puts the two moves on the lab's player at start: the main game's player does not have them.
- Tuning: `Resources/WallRun`, `Resources/Grind`, `Resources/HorseSettings`. Building again never writes over them. A rail follows its child points: move, add or remove them.
- Borrowed for now: hooves are the dragon's steps, a rail's landing is the hook's latch. No shooting from the horse.
- Checked: compiles in the editor, no missing references, still pictures of the lab and the poses, gaps and hops worked out against the game's speeds. Not run in Play by Claude.
- Next, after he has tried these: 2 movement devices (jetpack, propeller pack, iron boots, hover boots, push pins), 3 combat (zapper, boxing gloves, speaker pack, hockey stick), 4 general.

## 26 Dec: treasure chest get scene, and `all` in the console (NOT committed)

- `Room/TreasureChest` + `FX/TreasureGet`, one item file each in `Resources/Treasure` (hook, plane, springs, shiftbox). Try: console `chest hook` as a toy, close, press E. Never writes the save. `all` turns the hook, plane and spring shoes on.
- The shiftbox chest is a preview only: shifting works as before. No chest is placed in a scene yet.
- Checked: the game scripts compile outside the editor. Not run in the editor or in play.

## 26 Dec: BotW-style cel look on characters (every skinned (animated) body; rooms untouched)

- In `Assets/_Game/BotwLook` (URP port of atsaturn's MIT shader). Swapped in at run time; no prefab or material changed. Committed 29 Dec with everything else.
- Off switch and tuning: `Assets/_Game/BotwLook/Resources/BotwLook/BotwLookSettings.asset` (On, Rim, shadow colour). Rim is off on web.
- Checked: compiles and renders on one character in a headless editor shot. Not run in play mode or in a build.

## 26 Dec 2026, 16:08 — Faster loading and lighter rooms, nothing cut from the picture (D-0616). Committed locally, NOT pushed

- **His ask:** "further optimize performance, especially on loading". Steps 1 and 2 of four: measure, then the speed-ups that do not show. Visible cuts (step 3) wait for his word.
- **Loading (hidden editor run):** the first two frames of Play took 11.0 s, now 6.4 s. Gaia's painting tools (3.2 s) sleep while Play is on and are left out of a build; sounds load beside the game, those of 30 s and more are read as they play (`Data/LoadSettings`, `Debug/LoadLight`). Collision shapes are saved into a build.
- **Room shadows never worked in the house, in the editor or in a build:** `FX/RoomShadows` waited for a scene loaded as "Single", and the one Play starts with comes as neither. Every lamp drew the whole house at life size. Fixed: bedroom 36 to 24 ms, living room 23 to 15, kitchen 27 to 21, garden 23 to 16. v36's log shows the house comes as neither in a build too, so v35 and before had the fault.
- **Grouped drawing on** (GPU Resident Drawer): life size bedroom 22 to 15 ms, kitchen 20 to 17, garden 17 to 13, living room 15 to 13, street the same. Pictures with and without it, in all five places, have no differing pixel.
- **The processor is the limit, not the graphics card.** Smoothing, ambient shade, clouds, sky and after-effects are about 1 ms or less each, so cutting them would hardly help. No shadows at all: 2 to 5 ms at life size.
- **Windows build v36** (local, not uploaded): every scene ran without an error in the hidden check. The house comes up as fast as in v35 (about 4 s; first scene at 2.0 to 2.3 s, longest frame after it 0.7 s), with three days of new rooms, animals and the street in it. The check draws no window, so the freeze and the frame rate a player sees are for a real play. 1326 MB, v35 was 1032: 257 of it is new content, 9 is shaders for grouped drawing. The first build took 25 + 21 minutes for those shaders; they are kept for the next.
- Coins far off and out of sight rest a quarter second between looks (`CollectibleSettings` > Rest Beyond).
- Checked in hidden editor runs at 1920 x 1080 (`PerfCheck`), no new errors in the log. Times are the editor's; readings move by a few ms from run to run.

## 26 Dec 2026, 15:13 — The menu stays sharp in the 2D hallway (D-0615); stairs walked without the squat

- **His notes 14:02 ("major text issues"):** he stood in the 2D hallway, whose Pixel Look also ran over the menu, its small pictures and the maps. `Flat/PixelLook` now gives it to the game's own view only.
- **Stairs (D-0614):** the hips follow the way the flight climbs (`Resources/Feet` > Stairs Even), not each step. At full walk they move 0.10 in a frame at most (0.26 without the feet) and stand at 0.59 (0.63 on the flat).
- Checked in a hidden editor run, not in Play: `CheckRun.FeetAndMenu` (both picture checks, editor closed). With the look on, the menu's picture does not change; the game's view does.
- HIS TEST: the toy box in the 2D hallway; walk up and down the stairs.

## 26 Dec 2026, 13:06 — Feet on the ground, with Unity's own IK (D-0614)

Player and street neighbours: each foot finds the ground, lies along a slope, and the hips sink so both reach. A standing foot stays put while the body turns, then takes a small step. Feet go back to the animation toward a sprint, and in the air, on ropes, riding, swimming and in first person.

- Pieces: `FootPlant` (any human body), `PlayerFeet`, `CharacterFeet`, numbers on `Resources/Feet`. IK pass on in the base layer of three controllers (`FeetLander`; the builders keep it). Spring shoe coils use each foot's own ground.
- Checked in the editor, not in Play: compiles, scene not changed, before/after stills and gaps (`Shift Jam/Check/Pictures Of The Feet`, to `Logs/scene-check/feet`). Standing feet within about 0.02 of the ground on stairs, slopes, a book and an edge. Not checked by the tool: jump and landing, crouch, rope, dragon, plane, spring shoes, a neighbour knocked over.
- Known: at full walk up stairs the hips still go up in steps (0.24 in a frame, 0.26 before) and the legs bend more than before. Tune `hipsSinkWalking` and `hipsFollow`. The running foot slide is not touched. Not for other players online.
- HIS TEST: stand across stairs, on a book, on a slope, at an edge, toy and life size; turn on the spot; walk up and down stairs; then jump, crouch, rope, dragon, plane, spring shoes.
- OFF SWITCH: `Resources/Feet` > On, or Neighbours.

## 26 Dec 2026, 12:35 — The toy box is the pause menu now, with a Stars side (D-0612, D-0613, branch `post-jam`). Committed locally, NOT pushed
- **New, the lid:** Esc or Start opens the toy box on its lid: Resume, Options, Keys, I am stuck, Title screen, Quit, and a card with the slot, place, stars and last flag. Title screen and Quit ask once more. Options holds the settings the game already had, on four pages.
- **New, the Stars side:** a room list with counts and each room's stars. A quick tap of Tab opens it; holding Tab is still the look at the current goal.
- **New, five sides:** Paused, Gear, Weapons, Map, Stars, each in its own colour. Other scenes and cars show only the sides that work there. Online shows the lid only.
- **Checked this session, editor not in Play:** compiles, 0 errors; stills of every side and options page, looked at one by one (`Logs/scene-check/menu`, from Shift Jam > Check > Pictures Of The Menu). Keys, pad, mouse, the turning, changing an option, the real map, cars, other scenes and online were not tried in play.
- **HIS TEST:** Esc, then Q and E all the way round. Each option: does it change, and is it kept after a restart? Keys, then Esc back. I am stuck. Title screen: asked once, then the title loads. I opens gear. M opens the map, M again the full map, M a third time closes all. Tab tapped, Tab held. Esc in a car, and in the Raceway. Pad: Start, bumpers. Online: does the game go on behind the lid?
- **OFF SWITCH:** `Resources/ToyBox` > Lid Is Pause (off = the old slabs you shoot at). **Placeholders for him to rewrite:** all words in the same file.
- **Next, after his play:** new settings (music and sound apart, resolution, frame limit), then key changes.

## 26 Dec 2026, 12:10 — One in-game menu designed: the toy box (D-0612, branch `post-jam`). NOT built
- **Designed:** mockup `docs/menu/2026-12-26-toy-box-menu-mockup.html`, design `docs/superpowers/specs/2026-12-26-toy-box-menu-design.md`. He approved the look and the three choices; the written design waits for his yes.
- **Next, in order:** lid and options, Stars side, new Steam settings, key changes. Then the zone maps and the compass (own design, approved).
- **Found while reading:** the game saves only at flags and save points, not when you leave. The menu will say so. The Steam settings still missing today: resolution, music and sound apart, frame limit, key changes. `companyName` is still DefaultCompany.

## 26 Dec 2026, 11:33 — His play of `77240b7` (13:47 in Greybox, 0 errors), one note
- **Fixed:** "why does the chicken mesh end up so massive here?" The gold outline put an animal's scale on twice (`InteractionOutline`): the hen's was drawn 654 tall, she is 17. The cat had it too. Measured in the editor before and after the change to the bake; not looked at in play.
- **His next wish:** "we need to begin designing a proper in game menu". Being talked over, nothing decided.
- **Seen in the play log:** the plane crumpled after its flights and said so. Shift was refused 5 times for want of a charge, 3 of them up in the tree house within half a minute. About 37 frames a second on average in the editor, 20 in the garden when he took the note.

## 26 Dec 2026, 10:49 — An item slot, and paper planes that wear out (D-0610, D-0611, branch `post-jam`). Committed locally, NOT pushed
- **New, item slot:** a square right of the weapons shows the parachute or the hook, its key, and cyan while in use. Only what is in it answers its key. **B** swaps, in the air too (pad: hold D-pad down; a tap still drops a weapon). The toy box's gear wall swaps too. A hook just found goes straight in. The other one's key shakes the slot and says so.
- **New, paper planes:** three flights, then the plane crumples. Gold pips beside the slot count them. The four places a plane lay are paper stacks now and give a fresh one as often as wanted. A flight under 0.6 s is not counted, nor one ended by a menu, a car or a respawn. Old saves with a plane start with a full one. The Workshop's plane never wears out.
- **For him to place:** `Prefabs/Pieces/Traversal/PaperStack`, wherever a route needs a plane.
- **Checked this session, editor not in Play:** compiles; stills of the slots, a stack and the crumpled ball (`Logs/scene-check/item-slot.png`, `paper-stack.png`). Swapping, the save, the pad's hold and the crumple were not tried in play.
- **HIS TEST:** old save with the hook: parachute is in the slot, press B, hook something, B in the air, parachute. Press Q with the parachute in. Glide four times: gone after the third? Take a fresh one with one flight used. Leave and come back: same item, same flights. Pad: tap and hold D-pad down.
- **OFF SWITCHES:** `Resources/ItemSlot` > Must Equip; `Resources/Glide` > Flights 0. **Placeholders for him to rewrite:** the words in both.

## 26 Dec 2026, 10:34 — Signs share one look; neighbours talk on the speech card (D-0609, branch `post-jam`). Committed locally, NOT pushed
- **New:** 26 signs restyled (cream on purple, gold first line). The star gates' front and back words no longer show through each other. The race gates' numbers are no longer pulled wide. The "!" over a head is pixels now. Neighbours' names stand on the speech card.
- **Checked this session, editor not in Play:** compiles; stills before and after (`Logs/scene-check/signs-*.png`). The speech card and the "!" were not watched in play.
- **HIS TEST:** walk up to the 10 STARS gate, the armory, the desk's paper plane, a race gate. Talk to a neighbour. Is purple right, or too much?
- **Two Raceway signs** (`Hub_RACEWAY/Sign_Title`, `Sign_Toy`) are switched off in the scene; restyled, left off.

## 26 Dec 2026, 10:34 — Neighbours flop and get up, and fist-bump (D-0608, branch `post-jam`). Committed locally, NOT pushed
- **New:** punch = fist bump; dart, kick or blast = they go down, get up, complain, walk back. No damage. A hard knock-out now flings the funny soldiers.
- **Checked this session, editor not in Play:** compiles; the ragdoll run in a separate physics scene (settles in about 3 s, bones stay together); stills of lying, kneeling, standing. The blend, the bump and the lines were not watched in play.
- **HIS TEST:** on the street, punch a neighbour, dart them, kick them, throw a grenade near one, try to talk while they lie there (nothing should happen). Do they get back to their walk?
- **Placeholders for him to rewrite:** the lines in `Resources/CharacterFlop`. **LATER:** the player's own flop on very hard falls.

## 26 Dec 2026, 10:21 — Shooting feels heavier (D-0607, branch `post-jam`). Committed
- **New:** the crosshair kicks open as you fire and snaps shut on a hit; a spent foam cap hops out; a pale wisp of smoke after a burst; the last three rounds sound thinner and click; a miss sounds like what it hit (soft, metal, stone, toy, wood); a knock-down holds the picture for a blink (solo only).
- **Checked this session, editor not in Play:** compiles; stills of the caps and the smoke next to the pistol. Not watched or heard in play.
- **HIS TEST:** a few single shots, then hold the SMG down and let go (smoke). Empty a magazine. Shoot a pillow, a wall, something metal, a wooden shelf. Knock a soldier down. Is the crosshair too jumpy, are the caps too much?
- **All numbers:** `Resources/GunFeel`. Each piece goes off at 0: Bloom and Heat per gun, Caps, Last Shots, Down Freeze.
- **Plain walls and ceilings** match no material word, so there only the dart's own sound plays, as before.

## 26 Dec 2026 — The glide error is fixed (`GlideJuice`, branch `post-jam`). Compiled, committed locally, NOT pushed
- **Cause:** Feel's restore ran on a squash that had no target yet, and threw. **Also:** landing any jump before the first glide left the plane's snap open without a target for good, so it was skipped. Both squashes now get their target just before they play.
- **HIS TEST:** jump and land once, then glide: the plane snaps open, and the play log shows no `MMF_SquashAndStretch` errors.

## 26 Dec 2026, 09:45 — Four neighbours stand on the street (D-0606, branch `post-jam`). Committed locally, NOT pushed
- **Who:** Yard Seller (driveway of the yard sale), Lemonade Kid (by the stand), Private Plastic (toy soldier, near the dog), Bin Collector (by the lorry). All as tall as the toy player. Each walks between two or three spots, stops for a player who comes near, waves, talks on E, and says something else once the star by their place is won.
- **Checked this session, editor not in Play:** compiles; scene check 0 missing scripts, 0 missing paths, 175 stars; the ways between their spots are clear; stills of all four. The walking itself was not watched.
- **HIS TEST:** go to the Cul-de-sac flag, find each of the four, watch them walk, talk to them, win a star and talk again. Is toy size right, or too small to notice on a street this big?
- **Placeholders for him to rewrite:** all four names and every line (on each character under `Street Neighbours` in `Scenes/House/Street`). The outfits are rolled, except two hats.
- **NEXT:** more neighbours elsewhere if these feel alive; the Yard Seller hands over the street's map once maps exist.
- **PAUSED: zone maps and compass (D-0605).** He approved the design; defaults: three nearest stars, strip always on. Done: the tool that finds where each star is (Shift Jam > Stars > Gather Star Places), 171 of 175. No place yet: `raceway`, `colour`, `lost-toy`, `street-race`. 48 stars lie in another zone's box than the one they are listed under: look at those before the maps use them (list in `Logs/scene-check/stars.txt`).

## 26 Dec 2026, 09:13 — His play of D-0604 (`e15d0d3`): "these feel good, dragon riding feels fairly good too"
- Said of the HIS TEST lists below (weapons, monsters, street). The play log shows 3:23 in `Greybox`, with 5 errors: Feel squash with no target in `GlideJuice` when the glide first opens (also in older logs). Not fixed yet.

## 26 Dec 2026 — `DarkMonster` is in five files (D-0604, branch `post-jam`). Compiled and play-tested without a window, committed locally, NOT pushed
- **Files:** `DarkMonster.cs` (settings, setup, Update), `.Life`, `.Mind`, `.Hits`, `.Body`, all in `Scripts/Monsters/`. Code moved only. Still one class.
- **HIS TEST:** the monsters under the bed: a light on them, being chased and bumped, hitting one until it pops, the room's wall switch.

## 26 Dec 2026 — `WeaponHolder` is in five files (D-0603, branch `post-jam`). Compiled and play-tested without a window, committed locally, NOT pushed
- **Files:** `WeaponHolder.cs` (state, setup, trigger, Update), `.Carry`, `.Ammo`, `.Pose`, `.Puppet`, all in `Scripts/Combat/`. Code moved only; every line accounted for.
- **It is still one class.** Giving aiming and posing classes of their own is the next step for it, after his playtest.
- **HIS TEST:** pick up a weapon, aim, fire, reload, swap with 1/2 and the wheel, holster (X), drop (Z), a melee swing, first person.

## 26 Dec 2026 — 169 finished placer scripts removed (D-0602, branch `post-jam`). Compiled, scene-checked and play-tested without a window, committed locally, NOT pushed
- **Removed:** the scripts that put mini games, rooms and fix-ups into the scene. The things themselves stay. 17,381 lines. List: `docs/retire-list.md` (groups 1 and 2).
- **Kept on purpose:** the placers for the street, treehouse, high road, high finds and dragons (to retire after his playtest), and `SpringShoesLander` (the street placer uses it).
- **To get one back:** `git log --diff-filter=D -- "Assets/_Game/Scripts/Debug/NameLander.cs"`, then restore it from the commit before.
- Older entries and docs that name a removed menu item were true when written.
- **Still there:** 34 scripts that make prefabs, art or settings, and `CourseBuilder` (about 9,900 lines, to split).

## 26 Dec 2026 — The Street has its own scene file (D-0601, branch `post-jam`). Checked and play-tested without a window, committed locally, NOT pushed, NO playable build
- **Git:** everything up to D-0600 and the zone-map design is committed and pushed (`0e319ee`, his "commit and push"). Entries below that say "NOT committed" were true when written.
- **HIS TEST, Play in `Greybox`:** go out of the garden gate into the street: all there, the arrival card shows, the van rides, the flag raises; Continue from a save made at the street's flag.
- **Not checked:** a built game, online play (a late joiner), the frame rate.
- **To edit the street:** open `Greybox`, then add `Scenes/House/Street.unity` to the Hierarchy. `Shift Jam > House > Street > Build It Again` now refuses.
- **Check before and after any move:** `Shift Jam > House > Check The Scene` (report in `Logs/scene-check/`).
- **Next, asked for:** review of hard-coding and oversized scripts; then zone maps (`docs/superpowers/specs/2026-12-26-zone-maps-and-compass-design.md`, awaiting his yes).

## 25 Dec 2026, evening: backpack, guns, mini games, wider upstairs, roomier street, feet and falling toys one can hear, more to find up high (D-0590 to D-0600, branch `post-jam`). Built in the copy without a window, tried there by script, brought into the project with Unity closed. NOT committed, NO playable build
- **HIS TEST, Play in `Greybox`:** pick up two weapons and change between them while running: does the arm over the shoulder read, is it quick enough · the hookshot: a long swing, let go fast (flip), the hook off a wall · every blaster once, on a soldier and on a wall · any mini game: do the words help or do they get in the way · up the stairs at life size, round the rail, through the playroom's door, along the hall · the street: is it roomy enough now · walk on the carpet, the hall's boards, the kitchen's tiles and the lawn: are the steps too loud, too quick, right for a toy · drive a car into the blocks and tyres in the garage or the playroom · jump on the garden's trampoline as a toy · with the hookshot, wherever a brass ring and a line of coins hang in the air: up on the shelf, the wardrobe, the lamp, the shed; and in the street wait for the ice-cream van, catch its roof and ride round. Does he see the rings, is the van too fast to catch?
- **Nobody has heard any of it yet:** all sounds were chosen by measuring (length, loudness, how bright), not by ear. Switches to turn each part off: Resources/Antics, PlayerVoice, GunFeel, MiniGameJuice, Steps, Knocks.
- **Placeholders of mine, his to rewrite:** the mini games' words ("Nice!", "Great!", "Super!", "Wow!", "Amazing!", "You did it!", "Hooray!", "Champion!"), two star names (On top of the wardrobe, Extra sprinkles).
- **Moved upstairs:** the hall table with Spot the Difference, Mancala, Reversi; in the attic the moon landing (under the south window) and the exercise bike. **In the Stairway Run:** the tunnel bends the other way now and ends under the bedroom; the race is 70 shorter.
- **Known:** thin lines of light at two seams of the new landing's east wall; the guns look very bright in first person in the midday sun (as before).
- **To put it back as it was:** `AgentScripts/before_20261225d` holds every file that was changed; for the finds up high alone (D-0600) `AgentScripts/before_20261225e`.

## 25 Dec 2026, late afternoon: the dragons' limbs and moves (D-0589, branch `post-jam`). Built in the copy without a window, tried there by script, brought into the project with Unity closed. NOT committed, NO playable build
- **HIS TEST, Play in `Greybox`:** Meadow on the path by the deck: stand still for a moment, walk, Sprint, take off, dive, land on the bank of the lake (it should lean with the slope). Ember under the grill has the most room to run. Then Tide, Storm and Gale, who each move in their own way. Do they feel heavy enough, is the gallop too bouncy for the view, are the steps too loud?
- **Placeholders of mine:** the step sounds (`Audio/Own/Dragon_Step_01` to `03`, made by script).

## 25 Dec 2026, midday: the island, swimming, eight dragons to fly (D-0587, D-0588, branch `post-jam`). Built in the copy without a window, tried there by script, brought into the project with Unity closed. NOT committed, NO playable build
- **HIS TEST, Play in `Greybox`:** Meadow, the green dragon, stands on the path by the deck: E, then Jump. Does it feel like flying, is it too fast, too slow, does the view follow well, is Crouch right for diving? · then the other seven at their homes (D-0588) · the lake: call the turtle from the sailors' pier, swim, meet the shark, climb the island, take the line home.
- **Placeholders of mine, his to rewrite:** the dragons' names and the line each says of itself, the first tip on riding, the island's three star names (The crow's nest, What the sea left, The old lookout), all dragon sounds (`Audio/Own/Dragon_*`, made by script).
- **Only a real window shows these:** star cards, sound balance, the feel of flying, the frame rate over the whole garden from above.
- **Not in the project's repository until he says so:** everything of this section; Star's wings hold his painting.

## 24 Dec 2026, evening: treehouse, street, spring shoes, kitchen and living room course, five lines for the toy (D-0581 to D-0585, branch `post-jam`). Built in a copy without a window, every route played there by script, brought into the project with Unity closed, committed and pushed, NO playable build
- **HIS TEST, Play in `Greybox`** (console: the place buttons know "Cul-de-sac" now, `springs` gives the shoes): the oak by the garden gate, up the rope ladder as a kid and up the mushrooms as a toy, then down the line: is the crow fair, does he find out by himself that he can lean? · the street: does he see that the gate's lane goes on, does the yard sale say where to go · the shoes: do they feel like springs, too much, too little · kitchen: does the spoon ask to be sat on · "The floor is lava" on the coffee table's sign: is it clear when it begins · the clothes line from the balcony.
- **How dark:** the driveways lie in the houses' shade in the evening light. Judge it on his screen.
- **Placeholders of mine, his to rewrite:** the 14 star names (Up the old oak, The clubhouse, The top shelf, Over the fence, On top of the bin lorry, Chalk champion, Spring in your step, Fresh lemonade, Let sleeping dogs lie, The way home, Midnight snack, String of lights, The floor is lava, Off the balcony), the prompts on the lines, the signs and chalk drawings in `Art/Street`, the sounds in `Audio/Own` (crow, dog, ice cream van: made by script).
- **Only a real window shows these:** the star cards, the arrival card of the street, the feel of the lines, the frame rate at life size on the deck and in the street.
- **Seen on the way, repaired:** the cat (and now the dog) heard a walking toy as a running one after one long frame (`BigAnimal`).
- **Frames:** the new places cost next to nothing indoors and about a sixth in the garden at life size (numbers in D-0583). The slowest place is an old one: the living room at life size, 27 ms a picture, twice the kitchen. Worth a look next.
- **To put it back as it was:** `AgentScripts/before_20261224` holds every file that was changed (scene, two terrains, goals, toy box, bees, scripts), or git: the commit before is `6bb00c9`.
- **Seen on the way, not touched:** three red lines when his Play of 15:11 ended (`MMF_SquashAndStretch`, no target on three players of `Prefabs/FX/MonsterFeel`): harmless.

## 24 Dec 2026, 14:00: the bedroom's save flag (D-0580, branch `post-jam`). In his open editor, checked in Play by script, committed and pushed, NO playable build
- **HIS TEST, Play in `Greybox`:** Continue, slot 1: today's game with plane, map and pistol, by the open toy box · a new game: does the flag at the box's corner catch the eye as he grows, is "SAVED" enough · find the nine weapons and the gear (list in the chat; `tp attic` and the like in the console).
- **Open:** the other six flags still have to be walked into and sleep in the dark (hallway, playroom, living room, kitchen, front hall, garden); Study, Attic, Basement, Tool Room and Garage have none. The flashlight is not in the save.

## 24 Dec 2026, afternoon: sounds stay in their place, plane and parachute on two buttons (D-0578, D-0579, branch `post-jam`). In his open editor, checked in Play by script, committed and pushed, NO playable build
- **HIS TEST, Play in `Greybox`:** the toy box at the start: is the whoosh gone? Anything else heard where it does not belong: F4 there and then · Jump and X in the air, changing over from one to the other · from the garden into the house: does the music change at the door?
- **Quieter on purpose:** dangers reach 90 now (were 170). One that he hears too late: `Danger.Carries`.
- **Seen on the way, not touched:** his new game of today (20 min, plane, pistol, 2 stars) has no checkpoint yet. (Not for want of one, as it said here: D-0580.)

## 24 Dec 2026: the toy box (inventory), a hook in the garden (D-0576, D-0577, branch `post-jam`). Landed without a window, checked in Play by script, committed and pushed, NO playable build
- **HIS TEST, Play in `Greybox`:** I (pad: tap View) opens the toy box · take three or four weapons and arrange them, at both sizes · Look Closer · the map side, Enter opens the 3D map in full, M still does it directly · in the garden: does he find the pier by the red pennant, are the koi fair, is the first swing on the cattail fun?
- **Placeholders of mine, his to rewrite:** every word in `Resources/ToyBox` (the clues on the backs above all: all guns share one), the toy's hook thoughts in `Resources/Grapple`, the koi's line on `Prefabs/Dangers/LeapingKoi`. The eighth hollow on the gear side ("???") stands for something that does not exist yet: fill it, or take the last entry out of Gear.
- **Only a real window shows these:** messages on screen (the box's first tip, "No room in the toy box"), the feel of the turn, reading the pixel letters on his screen.

## 23 Dec 2026, late: places for the grappling hook, the console types again (D-0574, D-0575, branch `post-jam`). Landed without a window, every route flown in Play by script, NOT committed, NO playable build
- **HIS TEST, Play in `Greybox`:** console `hook`, then look up at the things that twinkle: does the gold mark come where he expects it? Feel of the haul, the swing, the rides · how hard: washing line (lean away from the sheets), the trolley's paint pots, the bats at the crow's nest · looking up 62 degrees with the hook, too much? · the console itself: typing, the place buttons.
- **Only a real window shows these, still open:** the airborne card's key picture · why card and arrow are missing in the first half minute of a new game · frame rate at life size with and without shadows by room.
- **Placeholders of mine:** the 12 star titles (Storm the shelf, A walk round Saturn, Over the books, All aboard, Going up, Hats off, Star on top, Out of the frying pan, End of the line, Washing day, Slam dunk, Hitch a ride) in `Resources/ObjectiveSet`, the hook's words in `Resources/Grapple`.
- **To move a place:** drag it under `Hook Places (D-0575)`. After the builders of the playroom, the downstairs or the fairground: Shift Jam > House > Hook Places > Put In What Is Missing.
- Checked too: release line with a flashlight and with a tool, parachute off the desk, stroking the cat, the way out of a small and a bigger pocket.

## 23 Dec 2026, evening: homes and dangers, the jam's five points, airborne card, parachute, grappling hook, air effects (D-0569 to D-0573, branch `post-jam`). In his open editor, NOT committed, NO playable build (his wish)
- The latest playable build is still v35 and has none of this, nor D-0567 and D-0568.
- **HIS TEST, Play in `Greybox`:** the hook (console `hook`, or by the castle in the playroom): Q / LB in the air · steering the parachute · the plane's new effects, too much or too little? · shrinking on the bed or the desk (feet stay where they are) · growing beside furniture · the first minutes of a new game: is it clear where to go · each danger: fair?
- **Placeholders of mine, his to rewrite:** the airborne words (`Resources/ShiftMoments`), the hook's (`Resources/Grapple`), the first steps' thoughts (`Resources/ObjectiveSet`), "Phew! I was stuck." (`WiggleFree`).
- **Still to measure:** shadows by room with and without (`AgentScripts/LagProbe`, `rooms=0`), the first look (`FirstLook`); why card and arrow are missing in the first half minute of a new game. The freeze on the shift itself only shows in a build.
- **Idea on the table, nothing built:** the inventory as the inside of the toy box (Gear, Weapons as a packed case, House Map, Stickers): https://claude.ai/artifact/9E8NGmXbgyD3Sk9WnfYHCn
- Git: nothing since 19 Dec is committed (asked, no answer yet).

## 23 Dec 2026 — Every game has a home, house and garden (D-0568, branch `post-jam`). LANDED in his open editor, checked in Play there, NOT committed, NO playable build (his wish: stay in the editor for now)
- The latest playable build is still v35 and has neither this nor D-0567. Next build when he asks: `ship.ps1 -NoUpload` = v36.
- **HIS TEST, Play in `Greybox`:** does each game look as if it belonged there, and is it easy to find? Which one still looks put down? · as a toy up the orange tracks and planks to games on furniture · the attic stairs beside the railing · the lantern between pitch and fair (862, 118) · frame rate at the fair.
- **To move something himself:** drag it in the scene, then Shift Jam > House > Game Homes > Keep It As It Stands. "Look For Rows and Misfits" says what looks laid out.
- **After the upstairs' builder** always `HouseSolidLander`, then doors, Game Homes, flicker: it takes their work away.
- Next by the same rule, if he wants it: cores, switches, pickups, launch pads.
- Also still open: everything under D-0567 below; Git: nothing since 19 Dec is committed (asked, no answer yet).

## 23 Dec 2026 — Four new rooms, an open stair hall, the hoop on the drive (D-0567, branch `post-jam`). LANDED, checked in headless Play, NOT committed, NO playable build (his wish: stay in the editor for now)
- The latest playable build is still v35 and has none of this. Next build when he asks: `ship.ps1 -NoUpload` = v36.
- **HIS TEST, Play in `Greybox`:** the stair hall and the arch from the games room into the playroom, at life size · Study (arch in the playroom's west wall), its stairs up to the Attic · Basement (stairs beside the ones that go up) · Tool Room (from the garage; its door opens into the living room) · as a toy, the blue runners: a draught carries you up · the hoop outside the garage door · how the songs of the new rooms sound.
- Is anything still too full, and which games did he not find again? Every place is in `MiniGamePlaces`; the 38 moves are in D-0567.
- **Room sizes and heights:** `Data/House/UpstairsLayout` for the hall; the constants at the top of `CourseBuilder.WestWing.cs` and `CourseBuilder.Basement.cs` for the rest. Then run the lander of that part (Shift Jam > House), then Land Map Rooms.
- **After any change to the house's walls or floors:** Shift Jam > House > No Two Faces in One Plane finds and settles flicker.
- Also still open: full screen (D-0559), walking the house at life size (D-0565), the flower bed as toy, frame rate in the yard.

## 23 Dec 2026 — The house's doors swing open (D-0566, branch `post-jam`). LANDED, checked in headless Play, NOT committed
- **v35 built 23 Dec 00:05** (`Builds/Windows/ShiftJam_v35`, 5 scenes headless, 0 errors), not uploaded anywhere.
- **v34 has the fault he met, use v35:** the bedroom's, the playroom's and the garage's door had a second leaf in the frame that stayed shut.
- **HIS TEST, at life size:** E at the garage's inner door, the bedroom's door from the hall, the playroom's from both sides (from inside he takes a step back) · does the swing look and feel right? Angle, seconds and overswing are on each door's `HouseDoor`.
- Also still open: everything under D-0565 below.
- `HouseDoorLander` can be run again at any time; it saves only if every check passes.

## 22 Dec 2026 23:14 — Inside the house: life size walks the stairs, the upper floor cleared (D-0565, branch `post-jam`). LANDED, checked in headless Play, NOT committed
- **v34 built 22 Dec 23:13** (`Builds/Windows/ShiftJam_v34`, 5 scenes headless, 0 errors), not uploaded anywhere; replaced by v35 (see above).
- **v33 has a fault, use v34:** a plain cream block lies across the landing of the inside stairs (D-0562's casing was solid).
- **HIS TEST, at life size and without jumping:** living room, stairs, landing, hall, then each door and back · does the step feel right among the toys on the playroom floor, or does he climb too much? Off switch: `MovementSettings` > Life Size Steps, console `tune lifeSizeSteps 0` · Puck Table and Tug of War: is the view free.
- **As the toy:** the boards round the stairwell by the playroom's door · the trampoline at a standing fan (its blades no longer hit).
- Still open from the last pass: full screen (D-0559), the flower bed (780, -300) as toy, frame rate in the yard.
- `HouseSolidLander` and `HouseOutsideLander` can be run again at any time; both save only if every check passes.

## 22 Dec 2026 — Outdoors: collisions, the house's outside, flowers, lanterns (D-0561 to D-0564, branch `post-jam`). LANDED, checked in headless Play, NOT committed
- **v33 built 22 Dec 17:16** (`Builds/Windows/ShiftJam_v33`, 5 scenes headless, 0 errors), not uploaded anywhere; replaced by v34 (see above). First build with the full screen fix (D-0559) and the brick out of the playroom (D-0560): full screen not seen in it yet.
- **HIS TEST:** walk round the house at both sizes (does anything stop you that you cannot see, can you still get inside anything) · the flower bed (780, -300) as toy · grow and shrink at a lantern: woods (-251, -1112), far meadow (610, -1030), stepping stones (-272, -165), behind the pond (288, 496), gate (1235, 340), swings (28, -717), picnic (856, -621) · frame rate in the yard.
- Colours of roofs, shutters and boards: `Data/House/Outside_*.mat`. Where the lanterns stand and what a refused shift says: `Data/Garden/GroundsLayout` > Lanterns, `Resources/ObjectiveSet` > Core Places.
- Earlier on 22 Dec, same branch, not committed either: D-0552 to D-0560 (calmer bedroom, music, garage and its climb, size locks, vehicles, full screen).

## 21 Dec 2026 — Backyard playtest fixes. LANDED headless, NOT committed
- Ramps on both bridge ends, decks 24 → 40 wide, stream rocks cleared off them; fence panels no longer collide (seals do the blocking; life size could perch on a panel top); grass thinned at the mushrooms and by bridge 2; log sides closed.
- Retest: both bridges pass as toy and life size; nobody left on the fence at z -300; mushroom chain 8 of 15 timings. The simple mushroom walk-up still fails, as before the fix. Gate posts not tested as ledges; log not photographed from outside.

## 21 Dec 2026 — Mushrooms, gem chest, kitten (D-0551, branch `post-jam`). LANDED headless, NOT committed
- **HIS TEST:** bounce up the mushrooms (-60, -1050) as toy · gems (-300, 440) (560, 660) (-390, -1160) (-170, -560) (340, -1200), chest (120, -950) · kitten (-437, -1064) to its basket (-60, -620).
- Mushrooms 002 and 003 have pointed caps; they may need swapping for flat ones. Rocks and logs not photographed.

## 21 Dec 2026 — Backyard mobs, puzzles, stars (D-0550, branch `post-jam`). LANDED headless, NOT committed
- Not run in play mode. Star titles and toast lines are placeholders for him to rewrite.
- **HIS TEST:** woods clearing (-350, -1180): do the slimes wake and do the three lanterns fill from the flashlight · camp (-225, -520) · stepping stones from (-300, -180): are the jumps fair, does falling put you back · plate (289, 547) as life size, then the log (430, 570) as toy · mascots (-455, -1215), (-229, 387), (600, 640).

## 21 Dec 2026 — Explorable backyard, stage one (D-0549, branch `post-jam`). LANDED headless, NOT committed
- Wavy fence, stream with two bridges, woods south-west and round the pond. Games not moved yet; no treehouse or zipline yet.
- **HIS TEST:** walk and cross the stream and both bridges, as toy and life size · go through the woods to the clearing (-350, -1180) · frame rate among the trees, web build above all.

## 19 Dec 2026 08:37 — Juice and feel, second pass (D-0547, branch `post-jam`). LANDED headless, COMMITTED locally, not pushed
- Pieces squash, pop or shiver with a puff where it happens; board cursors glide and tick; hits, goals and cleared boards that were only a sound now count for streaks and confetti; doors settle and rattle; fairground flags and balloon move.
- **HIS TEST, in this order:** stone skipping (220, 326) and raft race (360, 285) for the splashes · bell duel (750, 115) and can throw (715, 34) · any board game, for the cursor's glide and tick · the hall doors at both sizes.
- **Too much or too little?** `Resources/MiniGameJuice.asset`: `tapSize`, `sparkleSize`, `puffSize`, `splashSize`, `cursorSpeed`, and `step` for the tick's loudness. `on` switches all of it off.

## 19 Dec 2026 07:00 — F1 writes a note to Claude (D-0546, branch `post-jam`). COMMITTED locally, not pushed
- F1 = picture + note, Enter sends, Esc drops it. F3 = the readout (was F1). Then `/devnotes` in Claude Code fixes the waiting notes, one commit each.
- Checked in play: F1 opens it, time stops, the controls are off. Typing, saving and closing were not reached (details in D-0546).
- **HIS TEST, two minutes:** F1, write a line, Enter: does "Note saved" show, and can you walk on? F1 again, Esc: does the game go on without the pause menu? Then type `/devnotes`.
- Next, when he says so: live chat tab, then Hummingbird, then the Godot games, then console upgrades (test saves, sliders, unlock all, camera).

## 18 Dec 2026 16:15, last change 19 Dec 06:10 — Branch `post-jam`: mini games, upstairs route, fairground (D-0421 to D-0545). LANDED headless, COMMITTED locally, not pushed
- Nothing here was run in play mode by this session. Checked: the rules (robots in the landers), places and pictures headless, Windows player scripts compile. How each plays, its numbers and checks: docs/DECISIONS.md.
- Every game has a settings asset in `Resources/` with an `On` switch, and a lander under Shift Jam > Mini Games (safe to run again).
- **HIS TEST, room by room** (T = toy, L = life size; no letter = both). Numbers are x and z, read from the saved scene 19 Dec 2026 06:09:
  - **Upstairs route first (D-0542), L:** living room stairs up to step 18, turn left onto the new landing, eight steps up to the hall; E opens the doors to the Bedroom and the Playroom; the arch leads to the games room. Then T: ride the Stairway Run's road and glide out of the playroom window as before.
  - Games room (new): Dress Alike (153, 6) · Gear Table (161, -30) · Guess The Word (243, 4) · Mirror Picture (233, -66) · Nine Mens Morris (233, -30) · Ring Sorting (266, -50) · Shut The Box (197, -66) · Sliding Picture (192, 4) · Spot The Difference (197, -30) · Sum Run (230, 38) · Twin Tiles (161, -66) · Yarn (161, 42).
  - Fairground (new, D-0543), along the garden's stone path: Balloon Bounce (810, 223) · Bell Duel (750, 115) · Can Throw (715, 34) · Ring Toss (713, 100) · Sandwich Stand (695, 266) · Tug Of War (802, 84) · Waiter (779, 206).
  - Garden: Falling Stones disc (395, 143) · Barrel Hill (342, 153) · Bridges (344, 197) · Butterflies (603, 299) · Chicken Yard (432, 107) · Five Dice (595, 233) · Fruit Catch (594, 160) · Keep It Up (632, 167) · Koi Pond (514, 246) · Marble Solitaire (500, 175) · Memory Path (382, 177) · Mine Field (549, 175) · Paint Mixing (560, 140) · Penalty Kicks (475, 138) · Raft Race (360, 285) · Stone Skipping (220, 326) · Sumo Ring (553, 250) · Toy Yacht (423, 165) · Treasure Detector (560, 105) · Tumble Course (309, 252) · Water The Flowers (609, 195).
  - Bedroom and hallway: Cave Flyer disc (-22, 42) · Hungry Worm disc (80, -100) · Number Merge disc (53, 59) · Road Hop disc (-60, -100) · Catch the Rabbit (-55, -18) · claw machine: hop into the bucket on its roof (T), shove the star out of the corner, then win it with the claw (L); claw hunt: E on the gold ring in the case (T) · Colour Belt (-40, -149) · Colour Flood (-94, 63) · Copycat (-62, 46) · Crane (18, 69) · Cup Shuffle (-73, -49) · Dance Mat (30, 30) · Domino Line (66, -74) · Hallway Run (26, -145) · Light And Mirrors (-85, 5) · Marble Maze (10, -100) · Night Watch (-109, -114) · Picture By Numbers (7, -47) · Push Your Luck (-10, 95) · Rail Puzzle (40, -30) · Ring Tower (-41, 74) · Set the Clock (-24, -115) · Steady Hand (-40, -70).
  - Playroom: Brick Bounce disc (440, -60) · Moon Drop disc (480, -60) · family PC menu with the discs found · Block Shower (591, -75) · Bowling (554, -4) · Car Jump (359, -14) · Chick Line (493, 11) · Colour Call (575, -150) · Cross The Traffic (383, -149) · Drawing Pairs (637, -208) · Floor Golf (440, -190) · Four in a Row (329, -78) · hoop: E at the yellow throw line (L), dunk through it (T) · Hot Potato (490, -172) · Hurdle Race (382, -46) · Ice Slide (605, -190) · Jigsaw (453, -26) · Musical Chairs (553, -53) · Parking Jam (403, -180) · Pop-up Monsters (422, -125) · Shooting Gallery (366, -266), needs a weapon · Sliding Walls (456, -144) · Toy Guard (432, 11) · Who Is It (544, -118).
  - Downstairs: Block Fall disc (230, -310) · Bug Swarm disc (345, -45) · Crumb Chase disc (470, -300) · Mole Garden disc (500, -180) · Balloon Landing (230, -91) · Block Stack (262, -305) · chess, mate in one, checkers (405, -75) · Box Pushing (628, -290) · Bull Ring (616, -140) · Cannon Forts (595, -260) · Code Safe (440, -194) · Crumbling Floor (545, -92) · Darts (403, -231) · Floor Lights (602, -178) · Floor Piano (303, -264) · Goalkeeper (260, -68) · Helicopter (294, -217) · Keyboard Run (91, 35) · Mancala (96, -35) · Marble Ring (355, -245) · Matchstick Boxes (570, -200) · Odd Ball (301, -90) · Pinball (284, -165) · Puck Table (376, -124) · Reversi (357, -81) · Sea Battle (609, -105) · Shuffleboard (106, 0) · Sinking Blocks (512, -70) · Skip Bar (515, -285) · Slot Race (615, -69) · Spinning Tops (420, -128) · Statues (580, -141) · Tank Battle (420, -275) · Train (304, -126).
- **Feel (D-0541):** streaks, a miss, a win, the last five seconds. All of it: `Resources/MiniGameJuice.asset`, `On` switches it off.
- **Lost mascots: ten of them in quiet corners of five rooms, places in D-0493. Game books (D-0484)**, notebooks on a gold mat in the bedroom, playroom, living room and garden: all games room by room, which stars are won, and E puts a beam of light over one.
- **Quick way round:** debug console (` key): `game` stands you at the next mini game, `game list` shows them all, `game golf` goes to one by name. F8 changes size.
- **Look at first:** does E start each one (nothing else grabs it), does the camera come back after Esc, are the words readable, too easy or too hard.

## 17 Dec 2026 17:05 — GamePix DROPPED (his call: "too much of a hassle")
- No more GamePix work: the v35 test, the reply to Shane (Xsolla) and the Massimo thread are closed. The warble stays unsolved; itch web v31 is unaffected (GamePix's own audio caused it).
- D-0420's GamePix-only code (behind `SHIFTJAM_GAMEPIX`) is still uncommitted in the tree; his call whether to commit it or drop it.

## 11 Dec 2026 11:55 — GamePix v35 (D-0420): the music obeys Volume; F4 sound test. v35 .gpx READY for his upload (NOT committed)
- Xsolla (Shane, 10 Dec) asked 6 questions about the warble. His v34 console (Volume 0, set by him): every tracked sound 0.00 except **Music A at 0.44**; he hears music with pitch shifts plus a warble and "ethereal noises", several at once. GamePix's audio memory sits at 63.5..64.00 of 64 MB.
- Fixed (ours): `GamePixSpatialFade` left the streamed music out of the Volume (D-0414 thought Unity played it; GamePix does).
- New: **F4** stops every game sound (yellow banner); F4 again brings them back. Report lists every playing source.
- His recording: `D:\Videos\2026-12-11 11-47-58.mkv` (5 min); smaller copy for Xsolla in `D:\Videos\Shift Jam\gamepix-warble-2026-12-11\`.
- **HIS TEST (v35 preview):** Volume 0 = silent? Then Volume up, wait for the warble, press F4: silence, or still noise? Screenshot the console after F4.
- Reply to Shane: after his F4 result (draft in chat 11 Dec: Unity 6000.3.10f1, plugin 6.8, sdk.js 115.0.0, no soundOn/soundOff).
- **His upload:** `D:\ShiftJam-WebTest\Builds\GamePix\SHIFTBOX_gpx_v35\Hyphysaurus_Games_SHIFTBOX_35.gpx` (built 6.6 min, user name scrubbed: 6 hits in the packed Editor.log, 0 left; shader scan 0 over the limit; never the `.bak`).
- **Versions:** Windows v31 · web (itch) v31 · GamePix v34 uploaded, v35 ready.

## 7 Dec 2026 23:15 — The house's outer brick is solid (D-0419). LANDED headless, COMMITTED
- His note (screenshot, garden side): "no collision on some of the outdoor walls of the house". Cause: the house shell's skirts (D-0279: the brick under the upper rooms, the hallway's tall-end brick, the tunnel covers) were drawn only, no colliders; D-0389 made the roofs solid but never the walls.
- Survey from the garden (241,032 level rays, every 2 across and up, all four sides): 57,950 met brick with nothing solid behind it, all of them `House Shell (D-0279)/Skirts`. The ground floor's own walls were already solid.
- Fix: `HouseShellSettings` > Walls Solid (on) + Wall Thickness (1). `HouseShellBuilder.SolidWalls` puts a box behind each brick face under "House Shell (D-0279)/Walls Solid (D-0419)": 318 boxes, kept out of the Stairway Run's kept-clear space, overlapping a hair at the seams, open where they cross the trapdoor's drop (D-0390). The drawn brick is unchanged. Every Land House Shell run makes them too.
- Checked headless: open brick 57,950 -> 0 (the only other 2 rays are a wardrobe ceiling edge at y 170); boxes touch no Track piece; trapdoor re-run check: 517 + 517 falls all land in the living room, same as v27; scene has no zero tail.
- Effects: you can't walk or glide under the upper rooms from the garden anymore, and a glide out of the hallway's hop can't reach the lawn (D-0390's known issues 1 and 3).
- **HIS TEST:** walk into the brick from the garden (toy and life size) where the screenshot was; drive the Stairway Run past the covers; drop through the hallway trapdoor.

## 7 Dec 2026 15:52 — Ledge animations: hang, shimmy left/right, climb (D-0418). LANDED 18:18 (headless), COMMITTED a12776e, PUSHED 12/7 (post-jam now on GitHub)
- 18:18 **Landed headless** (Unity closed; `LedgeAnimLander.RunBatch`, 72 s, exit 0): 3 Mixamo FBX copied in, 4 clips made, the 4 states on PlayerMale + PlayerFemale controllers, Resources/Ledge measured (palms 1.54 over the feet, 0.43 in front; climb clip 1.13 s, played 1.26x toy / 0.87x life size). No scene opened or saved. His 17:28 play ran before this, so it showed no clips.
- Watch in his test: the shimmy clip covers only 0.23 a second; the toy shimmies at 2.2, which would need 9.4x, but playback is capped at 2.5x (`shimmyPlayback`), so expect hands/feet to slide along the edge. Fix if it reads badly: lower toy `shimmySpeed` or raise the cap.
- The log's one exception is FastScriptReload's welcome dialog in batch mode (button text over 64 characters), not ours.
- **Landed into his open editor** (out of Play): `Debug/LedgeAnimLander.cs` (new), `Player/LedgeGrip.cs`, `Player/PlayerAnimation.cs`, `Data/LedgeSettings.cs`, `Debug/PlayerPortBuilder.Controller.cs`. Compiled OUTSIDE Unity (0 errors); not yet compiled in the editor.
- **HIS STEP:** after the recompile, run **Shift Jam > Traversal > Land Ledge Animations (D-0418)**: copies the three Mixamo clips in, adds the 4 states to both controllers, measures the hang into Resources/Ledge. Opens no scene. Its report (LANDED or FAILED + why) is in the Console.
- **HIS TEST:** hang on a book edge: the braced hang pose; move left/right: the shimmy each way at the speed you move; Space: the climb clip up over the top, standing after; both bodies (Male/Female).
- The 14:05 entry's step (Land Grip Edges) still stands if not done.

## 7 Dec 2026 14:05 — Grip edges glow; six more edges picked (D-0417). COMMITTED a12776e
- **Landed into his open editor** (out of Play; it recompiles when he clicks into Unity): the glow paint in `Room/GripEdge.cs`, its rules in `Data/LedgeSettings.cs`, `MapPiece.Show` settable, `LedgeGrip` sets the viewer size, `Debug/GripEdgeLander.cs` makes the glow material + six new picks. Both assemblies compiled OUTSIDE Unity with its own compiler (0 errors); not yet compiled in the editor.
- **HIS STEP:** after the recompile, save Greybox if it says unsaved, then run **Shift Jam > Traversal > Land Grip Edges (D-0416)**: it makes `Resources/Ledge/GripGlow.mat` and re-lands all edges (10 + 6) and saves Greybox. Its report is in the Console.
- **HIS TEST:** press Play: the warm stripe + drip on the veranda deck, the claw shelf header, the bookshelf books, the step book, the shuttle book, the fridge door, the window ramp, Ramp1; shift to life size: the toy edges dim to faint; tune under Resources/Ledge > The glow paint.
- Dropped: the under-bed paper blocks (no straight edge). Next: bedroom prop climb route (dresser drawers to the bed), needs Unity closed or his go.

## 7 Dec 2026 12:10 — Branch `post-jam`: movement batch step 1, the ledge survey (D-0416). COMMITTED a12776e
- His calls: ledges are MARKED, not every edge ("find the most suitable ones, and consider how this plays out in toy mode and life sized mode"); the big size is the ADULT at life size (D-0415, language only; code names stay).
- New `Debug/LedgeSurvey.cs` (Shift Jam > Traversal > Survey Ledges; headless `ShiftJam.LedgeSurvey.RunBatch`, 103 s): writes `Logs/ledges/` (ledges.md, ledges.csv, a top-down picture per room). Nothing in the scene changes.
- Bands: toy = a top 2.1 to 3.6 above the standing place (jump 2.0, body 1.8); life size = 73 to 127.
- Finding: the house has very few grip-worthy edges as built. The courses keep every riser at or under a jump on purpose, and the big furniture (bed, desk, shelves, counter) is far above a toy's reach. Real toy candidates: the veranda deck's edge from the lawn (323 long, 3.4 rise), the Claw Prize Shelf's header board (bedroom), the bookshelf books in the playroom (2.4 to 2.7 rises), the safe, the couch run's box. The rest are round (lamps, globe, pond rocks), loose, or inside flat zones.
- Life size: no real candidates. Everything the survey finds is wall, door or window tops; the adult's 70 jump already reaches the furniture.
- 12:15 **The grip move is built (D-0416), on his "proceed":** `GripEdge` + `LedgeGrip` + `LedgeSettings` (Resources/Ledge) + stamina drain while hanging; 10 toy edges landed in Greybox by `GripEdgeLander` (deck x2, claw shelf header x2, books 11/07/05/02, safe, couch run box). Checked this session: compiled headless (0 errors), scene saved and checked whole. NOT COMMITTED. Greybox before this: `D:\Backups\ShiftJam\Greybox-before-D0416.unity`.
- **His test:** as the toy, (1) backyard: walk to the veranda from the lawn, jump at the deck's edge: the hands catch it; A/D shimmy, Space climbs up; again, back + Space kicks off. (2) Playroom bookshelf: jump at books 02 and 07 from the shelf below. (3) Bedroom: the Claw Prize Shelf header from the shelf below. (4) Open the paper plane somewhere higher than the deck and fly into its edge: the plane folds and the hands catch. (5) Hang until the stamina wheel runs out: the hands let go. (6) Walk off the deck's top: it must NOT grab. Check: the palms sit on the edge, the body is flat to the wall, the climb up does not snag. Tune on Resources/Ledge.
- **Next after his play:** the hang and climb clips (Mixamo, via PlayerPortBuilder), then the kitchen course with grip edges built in.
- Backup of the branch: `D:\Backups\ShiftJam\post-jam-2026-12-07.bundle`.
## 7 Dec 2026 10:25 — GamePix v34: the warble is still there; he emailed Massimo the preview link and is waiting for a reply
- His v34 preview (Firefox, on the title screen): the same "ethereal, glitchy, warbly" loops as v32/v33. The Volume slider at 0 does silence the music, but not the warble.
- His console log: master volume 0.00, and every sound GamePixSpatialFade tracks (orbs, ToyCar, ExitPortal, Ambience) is set to 0.00. So **the warble is a sound our report doesn't list**: not a tracked loop, and not the music.
- Correction to D-0414: music does NOT play through Unity's own audio on GamePix. GamePix decodes it too (`[sae] decoded sounds/23920c…mp3` = Music A). The slider still reaches it, so this isn't the bug, but the "(streamed, Unity's own audio)" label in the report is wrong.
- GamePix's audio memory sits at ~63.8 of 64 MB right after it decodes the sounds (`Memory usage` lines). Possibly related; not proven.
- From reading their sdk.js 115.0.0 audio code ("arl"): `setLoop` restarts a sound whenever its loop flag changes; `play` resets the channel (pitch back to 1) and starts nothing until the loop flag is set; a pitch change after start goes through only if their module has `_gpxSetPitch`; `releaseSound` does nothing. Leads for the warble: a sound restarted again and again, or a channel GamePix keeps playing after the game has let go of it. Neither is confirmed.
- Next: wait for Massimo's answer. If more work is needed: widen the console report to every playing source (not just loops) and count restarts per source, so the warbling sound can be named.
- **Versions:** Windows v31 · web (itch) v31 · GamePix v34 (uploaded).
## 6 Dec 2026 — Branch `post-jam`: GamePix v34 .gpx ready (D-0414): ambience stereo again, Volume option + ended sounds + staggered core hums under GamePix
- v33 console list: 3D fade works; the swirling sound = the house ambience folded to mono by webpatch (3 loops, now stereo; the itch web build has the same fold until its next update). GamePix also ignores the master volume, never notices a sound end, drops start points: handled in GamePixSpatialFade / ShiftOrb.
- **His upload:** `D:\ShiftJam-WebTest\Builds\GamePix\SHIFTBOX_gpx_v34\Hyphysaurus_Games_SHIFTBOX_34.gpx` (scrubbed, shader scan 0, the 3 loops checked stereo in the build data).
- **His v34 preview checklist:** title ambience smooth; Volume 0% silences all; Esc menu open/close (anything restart, carry on, stutter?); piano keys play different notes; ~10 min of play (sounds keep working); one console block (F12, filter GamePixSpatialFade).
- **Versions:** Windows v31 · web (itch) v31 · GamePix v34.
## 6 Dec 2026 19:xx — Branch `post-jam`: GamePix v33 .gpx ready (D-0413): 3D sounds fade by distance under GamePix
- v32 played in his GamePix preview (D-0412 held), but core and night-light hums played everywhere at full volume (GamePix's audio ignores 3D position). v33 fades every 3D sound by distance in script (GamePix build only) and logs looping sounds to the browser console (F12) every 5 s.
- **His upload:** `D:\ShiftJam-WebTest\Builds\GamePix\SHIFTBOX_gpx_v33\Hyphysaurus_Games_SHIFTBOX_33.gpx` (user name scrubbed, shader scan 0).
- **Versions:** Windows v31 · web (itch) v31 · GamePix v33.
## 6 Dec 2026 18:0x — Branch `post-jam`: GamePix v32 .gpx ready (D-0412): the v31 upload hung at "Starting the game" on a sound made at run time
- **Cause:** GamePix's player swaps in its own web audio, which throws on clips made by code (`JS_Sound_Load_PCM is not implemented`); ours (car engine, wind, skid, thump, drift cues, skittles' clack) are now baked .wav files on every platform. The GamePix build refuses to run if one comes back.
- **His upload:** `D:\ShiftJam-WebTest\Builds\GamePix\SHIFTBOX_gpx_v32\Hyphysaurus_Games_SHIFTBOX_32.gpx` (user name scrubbed, shader scan 0; never the `.bak`). Untick Multiplayer on the GamePix page.
- **His check in GamePix's preview:** reaches the title and plays; music plays (8 streamed tracks through GamePix's audio); a car's engine hum loops; skittles clack.
- **Versions:** Windows v31 · web (itch) v31 · GamePix v32. itch/Windows get the baked sounds at their next update.
## 6 Dec 2026 15:03 — Branch `post-jam`: v31 LIVE on BOTH itch channels (Windows #2621100, html5 #2620942) with the D-0410 performance pass; GamePix v31 .gpx ready for his upload (D-0411)
- **Versions (6 Dec):** Windows v31 · web v31 · GamePix v31 (built, not uploaded). Windows jumped from v27 (the jam build) on his call, during voting; the devlog entry at the top of docs/DEVLOG.md names what changed and points at v27's commit `c0bf78a`: HE posts it on itch.
- **GamePix upload (his):** `D:\ShiftJam-WebTest\Builds\GamePix\SHIFTBOX_gpx_v31\Hyphysaurus_Games_SHIFTBOX_31.gpx` (user name scrubbed; never the `.bak`).
- **GamePix kit (his to send / pick):** `D:\Videos\Shift Jam\gamepix-2026-12-06\`: icon-512-logo (pick) / icon-512-alt-kid, cover-1280x720-lawn (pick) / alt-couch, `listing.txt` (store text), `email-massimo.txt` (✍ lines: address, name, the Mikhail line). Sizes unconfirmed: the email asks.
- **Not checked in play:** D-0410 on either build (vSync, pixel cap, shadow reach). The F1 test build `SHIFTBOX_web_v30_test` is still on D: for measuring.
## 5 Dec 2026 11:5x — Branch `post-jam`: web v28 LIVE on itch (channel html5, build #2606547) beside the Windows v27 download (D-0402); GamePix v28 .gpx built. NOT committed (D-0400..D-0402)
- **Versions (5 Dec):** web v28 (html5) · Windows stays v27.
- **His, on the itch dashboard:** Kind of project = HTML; tick "This file will be played in the browser" on the html5 upload (until then it shows as a zip in the downloads); viewport 960x600, fullscreen button on; post the devlog (draft at the top of docs/DEVLOG.md).
- **His test (both web builds):** no pointer-lock alert; mouse locks on click; lighting as Windows; Firefox + Edge through the house and the pond; ad spots (GamePix one); menus.
- **GamePix upload:** `D:\ShiftJam-WebTest\Builds\GamePix\SHIFTBOX_gpx_v28\Hyphysaurus_Games_SHIFTBOX_28.gpx` once he has played it.
## 5 Dec 2026 10:3x — Branch `post-jam`: GamePix build 5 (D-0401) = Forward+ back (house lighting as on Windows), Firefox crash dodged per shader; scan 0 over the limit; served on localhost:8082. NOT committed (D-0400 + D-0401)
- **His test:** rooms as bright as Windows (under the bed); Firefox + Edge, through the house AND the garden pond (Water was over the limit) with no grey crash; the D-0400 ad spots; the D-0399 menu checks.
- **His ask (5 Dec): the web build on itch beside the download.** Plan given, waiting on his answers (see the session).
## 5 Dec 2026 09:10 — Branch `post-jam`: GamePix build 3 with ad breaks (D-0400) SUCCEEDED; served on localhost:8082. Ad work NOT committed
- **Upload:** `D:\ShiftJam-WebTest\Builds\GamePix\SHIFTBOX_gpx_v27\Hyphysaurus_Games_SHIFTBOX_27.gpx` (196.9 MB).
- **Ads:** interstitial at the end card's choice, Back to Title, and a sandbox from the title; one per 3 minutes at most; none in races, respawns or before play. Locally the plugin fakes them (the break carries on at once).
- **His test:** those three spots carry on cleanly (no frozen scene, no double load); plus the D-0399 checks (no Quit / Online / Parties, plays as build 9, small window + fullscreen).
- **Then:** support email (multiplayer code, desktop-only, whether ads are needed for approval), icon + cover (his), description (I draft), the logs-in-the-.gpx call, upload.
## 5 Dec 2026 07:02 — Branch `post-jam`: GamePix build 1 (D-0399) SUCCEEDED: a 187.8 MB .gpx; served on localhost:8082 for his play
- **Where:** `D:\ShiftJam-WebTest\Builds\GamePix\SHIFTBOX_gpx_v27\Hyphysaurus_Games_SHIFTBOX_27.gpx` (the upload; rebuilt 07:10 with company "Hyphysaurus Games", his pick of "Hyphysaurus Games or Hyphy Games", set in the web copy only) + the playable folder beside it.
- **Done:** web builds leave out Quit / Online / Parties (title) and Quit (pause); GamePix plugin 6.8 in the web copy only; `WebBuild.BuildGamePix` makes the .gpx with our texture/quality work kept. Scripts synced to the copy; NOT committed.
- **His test:** title shows no Quit / Online / Parties; pause has no Quit; plays as build 9 did (Firefox + Edge); a small window (640x480) and fullscreen.
- **Open, his calls:** the .gpx carries the plugin's logs (Editor.log with his user name in paths); icon + cover art; the description; ask support@gamepix.com whether Unity's multiplayer code in the build (never called) is OK; desktop-only listing.
## 5 Dec 2026 06:34 — Branch `post-jam`: build 9 PLAYS in Firefox (Firefox crash fixed, D-0398)
- Served on localhost:8080 (Windows python), opened in Firefox. **His words:** "looiks and feels way better now, i think i also neede to update my drivers. i made it to the outdoors ande xplored around and it looks good". Reached the outdoors with no grey-screen crash (builds 7-8 died during loading or in the bedroom). Whether he updated his GPU driver before this run is not known; the root cause was in ANGLE, not the driver. Edge on build 9 and the 4-light-per-object limit on room lamps: not reported this run.
- **Next (his call):** commit the web work (D-0395..D-0398, 43 changed files on `post-jam`); then the GamePix list: their SDK, hide online modes + quit buttons, replace Unity's page frame; optional size round (meshes 130 MB; target 100 MB).
## 4 Dec 2026 11:03 — Branch `post-jam`: web performance pass (D-0398): build 5 (test build) SUCCEEDED 11:29 at 110.3 MB; served on localhost:8080 for his play
- **Result:** `D:\ShiftJam-WebTest\Builds\WebGL\SHIFTBOX_web_v27_test`, 22.2 min, 0 shader errors. Download 110.3 MB (was 141.7) = 95.7 MB data + 14.4 MB code. Packed assets 190 MB (was 315): meshes 56 (was 130), sounds 29 (was 38), shaders 11 (was 18), other 7 (was 49), textures 82 (was 73: the title's colour sheets and two kit palettes are full again). Greybox 46 MB compressed, Stadium 37 MB. Errors: the same 14 from Gaia's editor-only Stamper.
- 🔴 **His play of build 5: "this build looks totally broken"** (in play: a bare brown floor to the horizon, dark slabs at odd angles, no walls or furniture) and, at the title, no SHIFTBOX letters over a grey, fog-washed model ("is it supposed to look like this in title?"). Build 4 had played ("its working!"). Build 5's only change to geometry: mesh compression Medium on 2238 kit models (2209 FBX reimported). Undone in the copy and dropped from `webpatch.py`; build 6 (= build 5 without mesh compression) started; build 4 served on localhost:8081 for him to compare the title. Not yet known whether the missing title letters are build 5's or were in build 4 too.
- **Build 6 SUCCEEDED 12:22** (12.5 min, imports from cache): 131.3 MB = 116.7 MB data + 14.4 MB code; meshes 130 MB again (compression off), shaders 0 errors; served on localhost:8080 for his look (does the house stand, are the title letters there).
- 🔴 **His words on build 6: "the previous build 4 did but bukld 6 looks broken still"** (build 4 had the SHIFTBOX title letters; build 6 still no house). So not (only) mesh compression. ROOT CAUSE (mine): the project sets WebGL's default quality to **Mobile** (`QualitySettings: WebGL: 0`, next to `Standalone: 1`); the copy had lost that list (`{}`), and webpatch step 4 then pinned WebGL to **PC** and excluded Mobile, so builds 5-6 were the first to draw with PC_Renderer (Forward+, HDR, depth/opaque copies) in a browser, and it draws the house broken. Build 4 ran on Mobile all along, so build 5's PC-asset lightening never touched what the web used.
- **Build 7 SUCCEEDED 12:45 (135.6 MB = 121.0 data + 14.4 code; shaders 18 MB and 'other' 49 MB again with Mobile back in and the compute shaders back: so the compute shaders were ~42 MB of build 5's 'other'), served on :8080 for his look.** Build 7 (started 12:29): the copy's QualitySettings = the project's again (WebGL: 0), PC_RPAsset original, SSAO on, MudBun/Lattice compute shaders back; kept: audio cuts, ShadowReach cap 500, point-filter texture fix, F1 readout (now also shows the quality level and pipeline asset). webpatch steps 3-4 removed, step 7 suspended.
- **His play of build 7 (4 Dec):** "character serlection looks very blurry" and the canvas went grey (music on) at the paper plane in Firefox (GPU-process crash report 13:20:56); in Edge "feels smoother" but grey "about the same point where i pick up the flashlight" (Edge Crashpad dump 13:35:10, gpu-process, NVIDIA r621 D3D11 driver loaded; no driver reset in the System log). So not Firefox's: both browsers' GPU processes (ANGLE over D3D11) die 5-7 min into a new game in the bedroom.
  - **Blur:** BodyPicker's bokeh (D-0360) reads depth; the web's Mobile level makes no depth texture, so the bodies blurred too. Fixed in code (`BodyPicker.Soften`: the picker camera asks for depth), synced to the copy, NOT yet built.
  - **Crash, open:** memory leak vs one effect at that moment. A recorder of Edge's GPU-process memory ran 13:38-14:03 but the game was not running then (flat 11 MB): no result yet. Next: re-run it while he plays to the flashlight; `edge://gpu` Log Messages after the crash.
  - **Recorded run 14:54 (Edge):** the GPU process died at 14:55:03, ~10 s into LOADING (private 258 -> 1002 MB, GPU dedicated 478 MB just before; Crashpad dump 14:55:00). So not tied to the flashlight or to minutes of play. Edge then refused the page ("not loading": Chromium blocks WebGL after repeated GPU crashes until a full restart).
  - **Software test:** a separate Edge profile with `--use-angle=gl` came up on WARP (`d3d11-warp-webgl`, CPU) and "didsnt kloasd"; it closed with no crash report. Inconclusive (software WebGL likely cannot run the game).
  - **Where it stands:** renders right (builds 4, 7) but the browser's GPU process (ANGLE over D3D11, NVIDIA RTX 4070, driver 32.0.16.2140) dies in both browsers, sometimes within seconds. Ways on: a debugger on the dumps (WinDbg, not installed), a second PC to rule the driver in or out, or test builds that each drop one suspect graphics feature.
  - 🔑 **ROOT CAUSE FOUND with WinDbg (installed via winget on his pick "Install a debugger"):** both Firefox GPU crashes (10:10, 13:20; Mozilla symbols) stop in ANGLE's D3D11 backend: `libGLESv2!rx::StateManager11::ViewCache<ID3D11ShaderResourceView>::update` <- `setShaderResourceInternal` <- `syncUniformBuffersForShader` <- `Context11::drawElementsInstanced` (c000001d = ANGLE's own fatal check). Edge's dumps are the same code (msedge.dll, no public symbols; crash on CrGpuMain). ANGLE binds certain uniform blocks (a single array of structs: Unity's per-instance data for GPU instancing) as D3D11 shader resource views, and that binding trips its check in an instanced draw. Not his NVIDIA driver.
  - **Instanced draws in the build:** Shapes (its materials are created with enableInstancing; immediate mode uses DrawMeshInstanced; Shapes Config `useImmediateModeInstancing: 1`), the two Greybox terrains (`m_DrawInstanced: 1`), 14 materials with GPU instancing (pond + Stylized Water, paint/damage FX, a Gaia terrain material, COZY demo grass, MicroSplat example). Linework draws procedurally (not instanced).
  - **Build 8 (his "proceed", started 15:24):** no GPU instancing on the web (WebNoInstancing + webpatch step 9: 2 terrains, Shapes immediate mode, 14 materials) + the BodyPicker blur fix. His test: restart Edge fully (Chromium blocks WebGL after GPU crashes), play past the flashlight.
  - **Build 8 SUCCEEDED 15:40** (133.0 MB; 2161 of 5317 shader variants left out as instancing). **Edge (fresh profile, hardware D3D11): "feeling tons smoother"; its GPU process ran from 15:40 until he closed the window, no crash report.** One alert seen in Edge: "NotSupportedError: Failed to load because no supported source was found" (an HTML <audio> element: Unity's web player plays Streaming / compressed clips that way; the 8 ithappy music tracks are Streaming); when and where it showed is not known yet.
  - **Firefox, build 8: still grey with music** ("io can hear musice but its jut grey"): GPU crash 17:52:36, ~18 s into loading, the SAME ANGLE signature (StateManager11::setShaderResourceInternal <- syncUniformBuffersForShader <- drawElementsInstanced). So the instancing theory was half right: the fault is ANGLE's uniform-buffer binding, but Unity's web player issues every draw as drawElementsInstanced, so leaving out instancing variants did not stop it in Firefox. Edge's build-7 crashes were in msedge.dll (no public symbols), a different spot; build 8 fixed those (or the 41% fewer variants did).
  - **His call (4 Dec): "hunt the firefox crash"** -> a 3-agent hunt (ANGLE source, the game's shader sources, the compiled GLSL pulled from build 8 with UnityPy in a scratch venv), read-only on the copy and the build.
  - 🔑 **FIREFOX CRASH, ROOT CAUSE (3-agent hunt, 17:57-18:36):** ANGLE's D3D11 backend turns a uniform block holding ONE array of 50+ elements into a StructuredBuffer and gives it the t-register after all the stage's samplers, but its per-stage SRV cache has only 16 entries (= texture units). A fragment program with 15-16 samplers puts the buffer at t16+, and Firefox's hardened STL traps the out-of-range vector index (ud2 = c000001d). Verified in Firefox 161's vendored ANGLE (rev 76fb6f48) and by running shaders through that translator; public Mozilla crash reports share the path; upstream ANGLE is still unfixed. In THIS build only two blocks qualify: URP Forward+'s cluster buffers `urp_ZBinBuffer { vec4 urp_ZBins[1024]; }` / `urp_TileBuffer { vec4 urp_Tiles[1024]; }`, and only URP Terrain/Lit (MountainBackdrop: normal-mapped Backdrop_Stone + SSAO + shadows = 16 samplers) pushes them past t15. Instancing was a red herring (Unity issues every draw as drawElementsInstanced); build 8's instancing strip stays for now (41% fewer variants, Edge smoother) but did not cause or cure this. Tools + extracted GLSL: scratchpad/tools, scratchpad/unitypy.
  - 🔴 **CORRECTION:** the web build has run the **PC level (Forward+)** at runtime all along: `PlayerOptions.ApplyAtStart` (BeforeSceneLoad, built games incl. WebGL) switches to "PC" unless the player saved Graphics=Low (HighGraphics defaults to 1). So "build 4 ran on Mobile all along" (written earlier today) was WRONG. Builds 5-6 broke from my PC-asset / quality-list changes (MSAA off, 2 cascades, soft shadows low, no extra-light shadows, SSAO off, Mobile excluded, LOD bias 1, level AA 0), not from "running PC"; which one is not known.
  - **Build 9 SUCCEEDED 22:11** (131.9 MB, 0 shader errors). Checked by extracting its GLSL (agent's scripts): 120 of 2865 programs still hold the cluster blocks, all `_FORWARD_PLUS` variants of 5 old ASE shaders (TSP_CustomToon, TSP_CustomToonVegetation, COZY demo grass/leaves, COZY Disabled Shader) that plain Forward never selects; no selectable program has them (build 8: 735). Opened in Firefox for his test. - **Build 9 (his "proceed", started 21:52):** webpatch step 10 = PC_Renderer plain Forward (not Forward+) in the copy, so no web shader carries the cluster blocks. Cost: per-object lamp limit (4). His test: Firefox + Edge, past the flashlight and into the garden; room lighting.
  - **His answer on "multiplayer build": "basically an expansion of multiplayer combat"** = a FEATURE for post-jam (more multiplayer combat), not a build type. To plan after the Firefox hunt (plan first, his proceed).
- **His words:** "its working! frames arent the best but its working"; then "i think it just crashed" / "screen went grey but i could hear audio still" = Firefox's GPU process crashed (crash report 10:10:18, ProcessType gpu, after "Video swapchain present is slow"); then "proceed" on the performance pass + round-2 size cuts.
- **In the copy (`docs/tools/webpatch.py` steps 3-8):** PC_RPAsset no MSAA, 2048 shadows, 2 cascades, low soft shadows, no extra-light shadows; SSAO off; web = PC level only (Mobile excludes WebGL, WebGL default PC, PC LOD bias 1, PC anti-aliasing 0); mesh compression Medium on 2238 kit models; 43 long sounds quality 0.5, 20 ambience mono with Normalize off; MudBun / Lattice compute shaders out of Resources; Player ShadowReach maxDistance 500.
- **In the project:** `ShadowReach.maxDistance` (0 = no cap, Windows unchanged); `WebBuild`: point-filtered textures skipped (the title's colour-set sheets had been capped by D-0397: fixed), test builds (`-webTest`) get `SHIFTJAM_WEB_TEST` and their own `_test` folder; `DebugConsole`: boots in a web test build, frame rate from smoothed frame time + worst frame, HUD only on repaint, checkpoint search once a second, `time` without a number no longer reads past the array.
- **Left out on purpose:** Unity's Optimize Mesh Data (the game swaps materials at runtime in ~100 places); the title image (NPOT 2048x953, uncompressed 7.5 MB: padding it is his art call).
- **Found, not mine to change:** Options > Graphics "Low" does nothing on Windows either (Mobile excludes Standalone, so `PlayerOptions.ApplyGraphics` finds no "Mobile"); F12 notes in a web build go into the browser's storage only.
- **Reviewed:** a two-reviewer pass before the build (8 + 8 findings; the should-fix ones are in the lists above), a dry run of webpatch.py twice on real file copies (all edits as meant, second run changes nothing).
## 4 Dec 2026 10:02 — Branch `post-jam`: web build 4 (size pass, D-0397) SUCCEEDED at 141.7 MB, down from 4.2 GB. Over the 100 MB aim
- **His word:** "proceed" (the size pass: drop LLMUnity, cap textures for web, fix the six shaders, rebuild once).
- **Result:** `D:\ShiftJam-WebTest\Builds\WebGL\SHIFTBOX_web_v27`, 25.6 min. Download 141.7 MB = 127.1 MB data + 14.4 MB code. Packed assets 315 MB (was 837): textures 73 MB (was 553), shaders 18 MB (was 61; URP's stripping works again), meshes 130 MB (unchanged, now the biggest), sounds 38 MB (unchanged), other 49 MB. Greybox 58 MB compressed (was 159), Stadium 61 MB (was 117).
- **What did it:** `WebBuild.ApplyWebImportSettings` (WebGL overrides, run by `WebBuild.Batch` before the build): 218 textures capped at 1024 and crunched, their Windows settings untouched. In the copy only (`docs/tools/webpatch.py`): the six Amplify shaders at target 3.5 (0 shader errors now) and the two Gaia sky/cloud features out of `PC_Renderer` (compiled out on web anyway; they made URP's shader prefilter throw).
- **Sounds did not shrink:** Unity 6000.3 refuses EVERY WebGL audio override (probe: any format, load type or quality, under "WebGL" or "Web"; Standalone accepts). My first version did not check the refusal and its report claimed 26 sounds set: fixed, the step now reads every setting back, and sounds are left out of it. A web-only sound change can only be a default setting in the copy.
- **Errors left (build passed):** 13 from Gaia's editor-only Stamper when `ClothBuilder.ReadableForBuild` opens the scenes in preview, 1 from it while Greybox builds. Nothing of Gaia's Stamper ships.
- **Checked by this session:** the build's report and Unity log; the import step rerun (0 set, 0 refused); the six shaders compile.
- **His play (4 Dec, served from localhost:8080):** "its working! frames arent the best but its working".
- **Next, his call:** open the build in a browser first (does it run: compute-only kits like MudBun and Lattice cannot run on WebGL2); then round 2 of cuts: mesh compression + strip unused mesh data in the copy, ambience to mono in the copy, compute shaders out of the copy, the title image padded to 2048x956 so it can compress (7.5 MB uncompressed today; that one touches his art file).
- 🔴 Not committed: `WebBuild.cs` (+ .meta), `BuildTools.cs`, `PartyBuilder.cs`, `docs/tools/ship.ps1`, new `docs/tools/webcopy.py` + `webpatch.py`, the docs.
## 4 Dec 2026 09:09 — Branch `post-jam`: LLMUnity REMOVED from the project (D-0396). NOT COMMITTED
- **His words:** "feel free to remove the LLMunity" (after the web build came out 4.2 GB, 3.96 GB of it LLMUnity's libraries).
- **Moved, not deleted** (git ignores both, so git could not bring them back): `Assets/LLMUnity` (211 files, 14 MB) and `Assets/StreamingAssets` (LlamaLib-v2.0.5, 116 files, 3961 MB; nothing else was in it), with their .meta files, now in `D:\Backups\ShiftJam-LLMUnity-2026-12-04\Assets`. To undo: move them back. The empty `LLMUnityBuild` temp folders are gone. C: gains ~4 GB.
- **Code:** the LLMUnity lines are out of `Debug/BuildTools.cs` (the `LLMBuilder.Reset` call and `DropUnusedLibraries`, D-0127, no longer needed), `Debug/PartyBuilder.cs` and `Debug/WebBuild.cs`; `docs/tools/ship.ps1` no longer looks for the "LLMUnity" report line. No scene, prefab or setting used LLMUnity.
- **Checked:** the same edits compiled clean in the web copy with LLMUnity deleted there too (batch, 69 s, exit 0, no errors); the project's three scripts match the copy's byte for byte; no code in Assets names LLMUnity. His editor recompiles without it the next time he opens the project.
- **Parks:** the opt-in local AI (radio DJ, barks) in BACKLOG's north star; the backup restores it.
- 🔴 Not committed: `BuildTools.cs`, `PartyBuilder.cs`, `ship.ps1` (modified), `WebBuild.cs` + .meta (new), and the docs.
## 4 Dec 2026 08:49 — Branch `post-jam`: first web (WebGL) test build for GamePix SUCCEEDED (D-0395). Far too big to ship as is
- **His words:** "lets test build but include the post-jam branch work since this is the next evolution of it".
- **Where:** `D:\ShiftJam-WebTest\Builds\WebGL\SHIFTBOX_web_v27` (index.html + Build + StreamingAssets). Built from a trimmed copy of the project at `D:\ShiftJam-WebTest` (3.2 GB of the 29 GB). His project only gained `Assets/_Game/Scripts/Debug/WebBuild.cs` (untracked, editor-only); his Windows build is untouched.
- **Result:** Succeeded after 108 min, 9 errors, 42 warnings. Report: `D:\ShiftJam-WebTest\Builds\WebGL\logs\SHIFTBOX_web_v27-build-report.txt`.
- **Size:** 4.2 GB as built, but 3.96 GB of it is LLMUnity's LlamaLib (native PC/Mac/phone libraries, useless in a browser). LLMUnity downloaded them again into the copy during import, and `WebBuild` does not yet run the step the Windows build uses to drop them (`BuildTools.DropUnusedLibraries`, D-0127). The game itself: 245 MB data + 14.6 MB code. Of 837 MB uncompressed assets, textures are 553 MB, meshes 130 MB, shaders 61 MB, sounds 38 MB. Greybox's own share is 159 MB, Stadium's 117 MB.
- **Errors (the build still passed):** six shaders do not compile for WebGL2 (they target 4.5, WebGL needs 3.5): COZY Stylized Fog (Stepped), Stylized Sky Desktop, Stylized Clouds (Soft); Toon Fantasy Nature TFF_CustomGrass, TFF_CustomToonVegetation, TFF_CustomToonOutline. Expect missing or pink sky, fog, clouds, grass and trees in the browser. URP's shader prefilter threw a NullReferenceException twice before the build (cause not found; the Windows v27 build never had it). Gaia's Stamper threw one while Greybox was built (editor-only object).
- **Checked by this session:** the build result, its report and the Unity log. Nothing else.
- **Next (his call, plan first):** drop LlamaLib from the web build; shrink textures for web; fix or swap the six shaders; then the GamePix list from the first look (their SDK/plugin, hide online modes and quit buttons, replace Unity's page frame).
## 2 Dec 2026 17:18 — Branch `post-jam`: warp flags (D-0393) and the dollhouse map (D-0394, all three passes) COMMITTED, `47be677`, on his "commit". Local only: the branch has no remote yet
- Left out of the commit, not this work's: `ShiftWarp.mat`, `HubCamera.prefab`, `HubHud.prefab`, the TMP fallback font asset (modified in the working tree), and the untracked strays (`Assets/_Recovery`, `Assets/Tree_Textures`, `New Terrain 1.asset`, `New Mesh.prefab`, `NewEmptyCSharpScript.cs`, `Marketing/`, `Packages/com.bezi.sidekick/`, `.erp`, `docs/footage/itch-female.json`).
- The entries below that say NOT COMMITTED predate this.
- **Next:** his play of the map's third pass (test list in the entry below); then the movement batch, plan first (what limits flight today; ledge grip; curtain ropes; smoothing).
## 2 Dec 2026 14:59 — Branch `post-jam`: dollhouse map, third pass: toy / life size / flat zones (D-0394). Compiled, pictured outside Play; NOT COMMITTED
- **His words:** "looks good, lets anticipate the details for toy mode and life sized mode AND flatzones"; then "proceed both batches methodically".
- **Toy:** opens close on the room; figure enlarged on a pin over the true spot; "YOU (TOY)"; close in, the room's small things show. **Life size:** opens on the storey; figure life size; "YOU (KID)"; a toy-only flag says so and the bar warns you arrive as a toy.
- **Icons:** fans, jump pads, portals, switches, shift cores, ropes, found by component (39 today); faint when the size in play cannot use them; letters on chips until his sprites go into `Resources/Map/MapIcons`; legend top right.
- **Flat zones:** a frame along each lane ("FLAT ZONE ?" pale until done, then pink with name and S-H-I-F-T letters); F / pad Y / a click swings side-on with the zone's own cutaway; opened from inside one, the map looks at it and the figure is flat.
- **My two calls, his to overrule:** an unfound flat zone shows as "?" once its room is visited (not hidden); a kid travelling to a toy-only flag still shrinks on arrival (not blocked).
- **His test:** M as a toy, then as a kid (opening zoom, plate, icons faint/lit). Zoom right in on the playroom: small toys appear. F cycles the flat zones; the hallway one should show the book stairs. Stand inside a flat zone and press M. Check: icon letters readable, legend not in the way, 39 icons not clutter.
- 🔴 Not committed (D-0393 + D-0394): everything in the two entries below, plus `Room/ISizeGated.cs`, `Room/MapIconSet.cs`, `Resources/Map/MapIcons.asset`, and one-line additions to `Updraft.cs`, `LaunchPad.cs`, `Portal.cs`, `Shift/Switch.cs`, `Flat/FlatZone.cs` (a Title and three read-only properties).
- **Next:** his verdict; his icon sprites and flag art; then the movement batch (aerial traversal, curtain ropes, ledge grip, smoothing), plan first.
## 2 Dec 2026 14:42 — Branch `post-jam`: dollhouse map, second pass after his first look (D-0394). Compiled, pictured outside Play; NOT COMMITTED
- **His words on the first look:** "decent attempt but needs work! the character model looks really silly, the upper portions are glitched out a bit"; then "actual characters would be cool, keep in mind we have two.. i meant all of the top portions".
- **Changed:** the player's marker is now their own character (the body in play of the two, baked in its pose when the map opens; a toy enlarged to 26 tall). Only walls, windows, doors and corner posts are cut at the room's height; furniture stands whole; lamps and wall cabinets that hung from the cut-away ceiling are left off. New `MapPiece` (Whole / Cut / Hide) overrules the guess per object; the living room staircase carries Whole.
- **His words on the trampolines (D-0392):** "i also got vertical up onto the claw machine for the first time and that was awesome".
- **His asks for the next movement batch (2 Dec):** "note the criticism on flight limits, we must find ways of expanding the aerial traversal, its really fun so far, plus, more hanging from ropes, such as the blind curtains, those can be climbed and held and swung on, our ledge grip, and more smoothing of movement". Not started; needs a plan first (what limits the flight today, where ropes and blinds go, what the ledge grip does).
- **His test:** M in Greybox. The marker is the character; tall furniture (wardrobe, tree, fireplace, claw machine, stairs) stands whole; wall tops are flat dark bands. Still to judge from the first pass: turn speed, zoom, text sizes, the hallway strip.
- 🔴 Not committed (D-0393 + D-0394): as listed in the entry below, plus `Room/MapPiece.cs`.
## 2 Dec 2026 14:23 — Branch `post-jam`: the house map is a 3D dollhouse (D-0394), on top of warp points (D-0393). Compiled, pictured outside Play; NOT COMMITTED
- His words: "I want it to feel fun and interactive, a lot like DK Bananzas map"; "keep in mind that the house might grow eventually"; then "lets get to the larger build".
- D-0394 built: M in Greybox now opens a model of the house made of its own meshes (walls cut low, no ceilings), one storey at a time. Unvisited rooms are closed cardboard boxes that open the first time the map shows them visited. Raised warp flags stand in it; travel is D-0393's.
- Rooms are scene data: `MapRoom` boxes under "Map Rooms (D-0394)" (Bedroom, Hallway, Playroom / Living Room, Front Hall, Kitchen, Backyard). A new room = one more MapRoom, no code. Scenes with no MapRoom keep the old drawn atlas.
- Controls: drag or Q/E turn and tilt, wheel zoom, WASD slide, Up/Down storey, Left/Right flag, Space back to you, Enter travel, M/Esc close (pad: right stick, triggers, left stick, d-pad, A, X, B).
- **His test:** in Greybox with the house map owned, press M. Spin, tilt, zoom, slide. Up/Down for the other storey. Console (`) `rooms` then M again: every box should open in turn; `warps` then M: Left/Right picks a flag, Enter travels. Check: text sizes, how fast it turns, whether the hallway strip reads, whether the room names sit well.
- His step-1 play (log `Playtests/play-20261202-135906.txt`, 4:35, 0 errors): the bedroom flag's toast showed, then he took the house map. The log does not show a travel.
- 🔴 Not committed (D-0393 + D-0394): Greybox.unity, WarpPoint.cs, WarpTravel.cs, WarpPointsLander.cs, WarpPoint.prefab, HouseFoldoutView.cs, PauseMenu.HouseFoldout.cs, DebugConsole.cs, MapRoom.cs, MapRoomTracker.cs, HouseDollhouse.cs, HouseDollhouseView.cs, MapRoomsLander.cs, Shaders/MapToy.shader, Resources/Map/MapToy.mat, docs.
- **Next:** his verdict on the map, then polish from it (icons, route lines, his flag art), then the level batches: kitchen course, living room loop, garden clothesline.
## 2 Dec 2026 13:57 — Branch `post-jam`: warp points + travel from the house map (D-0393). Compiled, flags placed by measure; NOT COMMITTED
- Trampolines batch 1 (D-0392) is COMMITTED (`144ef02`); he launched a play of it, no verdict in words yet.
- His design call: gates stay, but free exploring; "claimed rooms and warp points will be essential, once discovered"; the map "diegetic... like mario odyssey, Zelda, or DK Bananza maps"; "the house might grow eventually".
- D-0393 built: `WarpPoint` (a flag: raised once per slot, then the fall-return and the Continue spot each time it is walked into), `WarpTravel`, a travel bar on the house map (M; Left/Right choose, Enter travels), `WarpPoint.prefab` (placeholder flag), seven flags landed in Greybox (saved). Flags register themselves: a new room = drag the prefab in, type an Id and a Title.
- **His test:** walk into the bedroom's flag (south of the toy box) and watch it spring up; or console (`) `warps` raises all seven. Then M > Left/Right > Enter. Fall somewhere: he should come back at the last flag touched. Check: the gold bar sits under the map's drawing and reads well; each arrival is on clear floor.
- 🔴 Not committed: Greybox.unity, WarpPoint.cs, WarpTravel.cs, WarpPointsLander.cs, WarpPoint.prefab, HouseFoldoutView.cs, PauseMenu.HouseFoldout.cs, DebugConsole.cs, docs.
- **Next, agreed:** step 2 = the 3D dollhouse map (spin, tilt, zoom; floors as layers; closed boxes for unvisited rooms; data from the scene). Then the level batches: kitchen course, living room loop, garden clothesline. His art pick owed: the warp point's look.
## 2 Dec 2026 13:14 — The play and review tags are out of the docs (his word); PUSHED: main `4e56746` is public. The devlog notes it
- **Public, checked with no login:** github.com/Hyphysaurus/game-off-2026 is public; `docs/STATUS.md` and `docs/DECISIONS.md` there have 0 of the tags; `docs/DEVLOG.md` has the 2 Dec note (why the tags came out, no build changed) and the README links the devlog. This branch has main merged in (`3cdefa3`) and is NOT on GitHub.
- **His, on itch:** the page shows no devlog posts yet. Three texts wait in `D:\Videos\Shift Jam\demo-2026-12-01\itch\`: `devlog-v26.txt`, `devlog-v27.txt`, `devlog-2026-12-02-notes.txt` (today's note, in his voice: his to read and change before posting).
- The push went through the GitHub CLI's saved login (`git.exe -c credential.helper="!gh.exe auth git-credential" push origin main`): a plain `git.exe push` waits on a Credential Manager window.
- His words: the tags were "not really true, ive been playtesting since the start, its just i didnt always log them." 480 places in 10 files (STATUS, DECISIONS, four other docs, one plan, three editor-only log/comment lines). No game code or scene changed; the live build stays v27.
- **The rule from here:** an entry says what the session checked (compiled, measured headless, smoke results, a launch) and makes no claim about his play, his eyes or his review. "His test" lists stay. `docs/PLAYLOG.md` is the record of logged plays.
- Kept as they are: what a session's own check did not cover ("not run in Unity", "checked without Play", sounds picked by name "unheard"). Git history still holds the old wording (not rewritten: a public jam repo, in voting).
## 2 Dec 2026 12:35 — The LIVE v27 download checked as a stranger gets it: works. No code changed, nothing shipped
- `butler status`: v27, build #2569503, processed. `butler fetch` of the live build is byte-identical to `Builds/Windows/ShiftJam_v27` (292 files). Its `-smoketest`: 5 scenes, 0 errors. Launched windowed: the v27 menu, then Continue into the Playroom, 0 errors in its log.
- A rater's comment (searchlie, 12:2x): at the orb on the bed "I was able to use Shrink, but I don't think I could use Grow". That is the design, not a break: the bed core is ShrinkOnly (D-0083) and F grows anywhere with a charge. What reads as broken: a toy at that core gets NO prompt (its Wrong Size Prompt is empty). Not a critical fix, so not for a voting-period build. **His:** a reply to the comment; after voting, words for that prompt.
## 2 Dec 2026 11:15 — Branch `post-jam`: toy trampolines, batch 1 (D-0392). NOT COMMITTED. Movement feel (D-0391) is committed (`bbbde29`) and played
- His 10:02 play on the new movement (`Playtests/play-20261202-100241.txt`): 16 min, 11 stars, 0 errors; the book run, couch dive, couch run and Stairway race all done. No verdict in words yet.
- He could not get into the claw machine fan's wind: every standing fan's wind starts 23.5 up, the toy jumps 2 (three fans; broken in v27 too). His pick: trampolines.
- D-0392: `ToyTrampoline.prefab` (one piece, Height per copy, Soft Landing) + one beside each of the three fans, measured, Greybox saved. Pictures: `Logs/trampolines/placed0..2.png`.
- **His test:** as the toy, hop onto the trampoline by the claw machine's fan, hold toward the fan, ride the wind, step onto the lid: the "Claw machine summit" star. Same at the balcony's fan and the playroom's desk fan. Watch: the blades' tips on the way up; a missed landing must NOT send him back.
- 🔴 Not committed: Greybox.unity, LaunchPad.cs, the piece, TrampolineLander. Commit on `post-jam` (his word) before any `git checkout main`.
- **Agreed plan, one batch then his play:** (2) the kitchen course: stool hop, rope swing across the aisle, the counter as a flat zone, chair bounces, the hanging lamp's swing; (3) the living room loop: coffee table trampoline, the second couch, lamp-to-tree ropes, the mantel as a flat zone; (4) the garden's clothesline. The kitchen gate stays at 6 stars until he has played batch 2. Still open from the rating: more cars, the plane's handling, sound, the kid's lag.
## 2 Dec 2026 09:55 — Branch `post-jam`: movement feel (D-0391), from the first rating. NOT COMMITTED. The live build is still v27 (main)
- The first rating (cdcox): super fun, played to the end, "reminded me a lot of grounded"; praised the environment, gunplay, monsters, the shoot-to-select menu, the wind-up-key sprint meter. Flagged: platforming "a little syrupy", lag as the kid, wanted more cars to drive, the paper plane hard to fly, sound thin for the world's size, exploration "a little linear".
- D-0391 on `post-jam` (8 files): the jump falls 1.5 times quicker than it rises (same 2.0 peak), air control 0.5 -> 0.8, walk 7 -> 7.75, sprint 11 -> 12.2 (a jump on the flat reaches as far as before), worn out ends at 40 % of the meter (2.1 s of walking, was 4.1 s). Ropes' flings, wall kicks, fans and the plane are as built.
- **His test:** Play on `post-jam`; ` (backquote) opens the console, `feel` flips old / new in the same play. Look for: the couch run and the book run still completable, the Stairway gap, any spot reached by running off an edge with no jump (6 to 8 % shorter now), the landing roll, the fans, the pillow pads.
- 🔴 **Before any voting-period ship from main:** the eight files are uncommitted, and uncommitted changes follow a `git checkout main`. Commit them on `post-jam` first (his word), or main's next build carries this feel.
- Measured headless with the motor's own step, 0 faults, 0 compile errors (numbers in D-0391). The probe is deleted.
- Left from the rating, not started: more cars, the plane's handling, sound, the kid's lag (profile first), the gating (his design calls first).
## 1 Dec 2026 21:56 — **v27 is LIVE** (build #2569503, 5 scenes 0 errors): the hallway trapdoor's drop reaches the living room again (D-0390).
- His v26 play: "dropping thru the trapdoor brought me to the garden again instead of the living room". v26's solid roofs (D-0389) put the ground floor's roof across the drop, 30 under the hallway's floor. v27: that roof is not solid under the trapdoor (HouseShellSettings > Ways Down Through The Roofs); the picture is untouched, every other roof stays solid.
- Measured headless (`Debug/TrapdoorDropLander.cs`): before, 517 of 517 falls from the opening stopped on the roof; after, all 517 land in the living room (360 on its floor, 157 on the Christmas tree under the opening), and 517 more from 20 each way along the lane all land on its floor.
- Left as it was: a toy that opens the glider between the floors can still fly off sideways, onto the roof beside the opening or out to the garden (possible before v26 too).
- The voting-period note: `docs/DEVLOG.md` (v27) + the itch devlog text for HIM to post: D:\Videos\Shift Jam\demo-2026-12-01\itch\devlog-v27.txt.
- **Versions (1 Dec, after the close):** v26 16:17 (D-0389) · v27 21:56 (D-0390).
## 1 Dec 2026 16:17 — **v26 is LIVE** (build #2567323, 5 scenes 0 errors): the first patch in the voting period (D-0389).
- v26 = solid roofs (his fall into the kitchen), the Stairway Run's crests under smooth ribbons (9.1 -> 1.3 and 5.5 -> 0.5 degrees, measured not driven), the bedside book run off the bedroom gate. itch did not lock uploads during voting.
- Game Off FAQ: during voting "please avoid changing the game, except for critical bug fixes. If you do make fixes, leave a note explaining what changed." The note: `docs/DEVLOG.md` (started today) + an itch devlog post HE posts (text: D:\Videos\Shift Jam\demo-2026-12-01\itch\devlog-v26.txt).
- His v25 play: night-lights light, the couch run is climbable and fun with the ropes. The v22 "night-lights dark" report is closed (quicker fill in v23 did it, or it was never broken).
- **After voting (features, on a branch):** the ledge grab in 2D and 3D (plan given 1 Dec; his picks owed: any edge with opt-outs or marked edges; toy only or kid too), a double jump, the second flat zone with ropes in the bedroom. His rating queue: itch.io/jam/game-off-2026/unrated.
## 1 Dec 2026 13:33 — SUBMITTED to Game Off 2026. **v25 is LIVE** at https://hyphysaurus.itch.io/shiftbox (public). main = D-0388, pushed (147c28d + the version line)
- Submission: https://itch.io/jam/game-off-2026/rate/5417863 (about 13:06). The public repo matches the v25 scene (pushed 13:31).
- **Versions (1 Dec):** v22 12:04 (D-0386) · v23 13:19 (couch hurdle lowered, night-lights quicker, D-0387) · v24 13:29 (the ball under the bed out) · v25 13:32 (couch steps, bridge, landing lowered, D-0388). v23..v25 were YAML edits with Unity closed.
- **Open questions from his v22 play:** the night-lights "remain dark" in the build (cause never found; the same code lit all three in his 11:38 editor play). FIRST THING to check in the editor after the jam, on a fresh slot.
- **His asks, after the jam:** (1) the couch run made completable for real (measure the toy's jump; or crouch under / double jump / a bounce pad); (2) a second flat zone with ropes in the bedroom, at right angles to the book run; (3) the wall flicker fix made permanent in the Grounds builder (D-0382).
- **Media:** D:\Videos\Shift Jam\demo-2026-12-01 (shiftbox-trailer.mp4 = Remotion, music; reel.mp4; reddit cuts; itch\ cover, banner, background, screenshots). Remotion project: Dev\Claude outputs\shiftbox-trailer. 5 Dec: Instagram reel (D:\Videos\Shift Jam\instagram-2026-12-05, composition Reel/ReelSilent, jam clips, browser end card + caption kit) and post-jam demo (D:\Videos\Shift Jam\demo-2026-12-05, compositions Demo 16:9 + DemoVertical 9:16, 34 s, silent: menu darts, 3D map, Flat Zone ropes, car drift, wardrobe rope) cut from his web v28 recording D:\Videos\Shift Jam\2026-12-05 12-17-01.mp4 (Edge window capture came out dim: shots level-stretched; Edge title bar cropped). Web v28 bug seen while recording: alert 'NotSupportedError: Failed to load because no supported source was found' = a streamed music clip's <audio> play() rejection rethrown by Unity (8 ithappy music .wav set to Streaming load); not fixed yet. D-0403 (5 Dec): dollhouse map z-fighting at cut wall tops fixed in MapToy.shader (two passes, back faces offset), also in the web copy; he checked it in the editor ("looks good now"); needs web v29 + a fresh map clip for the demo reel. D-0404 (5 Dec): web music alert silenced (MediaPlayQuiet.jspre); web v29 (map fix + this) BUILT for itch html5 and GamePix (not pushed/uploaded). D-0405 (5 Dec): quick polish (map label declutter, solid travel bar, fading keys line, one-line rope tip, rotating menu hint) compiled, in the web copy, not in v29, not seen in play. D-0406 (5 Dec): block letters (Bungee baked to a pixel 3D picture font, Shift Jam > UI > Bake Block Letters) on the pixel big card + a new gold star toast (SHINY! in block letters, name, room pips, count); compiled, baked, render-checked, in the web copy, not seen in play, not in v29. D-0407: star toast no longer waits for the ride-along to end; the new star's grey slot fills with gold (he played it: "looks good"). D-0408: star toast rows centred. D-0409: web v30 LIVE on itch html5 (build #2609855, 5 Dec ~17:0x); GamePix v30 .gpx ready for his upload at D:\ShiftJam-WebTest\Builds\GamePix\SHIFTBOX_gpx_v30\Hyphysaurus_Games_SHIFTBOX_30.gpx (redacted; never the .bak). Versions: Windows v27, web v30. D-0410 (perf step 1: web pixel-scale cap 1.25, Windows vSync, shadow reach 300, soft shadows Medium) in both projects, NOT in the live v30, not seen in play; web test build (F1 readout) building for his measuring. D-0400..D-0410 NOT committed.
- **Page still to do (his):** Edit theme (colours + banner + background, values in the chat of 1 Dec), the trailer on YouTube into the page's video field.
## 1 Dec 2026 12:04 — SHIP DAY. **v22 is LIVE on itch** (build #2565030, 5 scenes 0 errors; the page is still Restricted). main = D-0386, pushed. Jam closes 13:37 PST
- Everything merged onto main (arsenal, build-up). Today, D-0353..D-0386: body picker soft focus, couch run fixed, hallway trapdoor, teaching beats, mini shift orb, blanket cloth (Magica), paint blasts, the under-bed NEST (three chick night-lights put it to sleep, D-0373/79/81/82/85), standing fans (D-0380), star lamp on the bed top, glide / drive with a tool in hand (D-0378), loading card (D-0375), coin trails to the book run and on the lamp ride (D-0383), gating audit (D-0386).
- **Played by him today, in pieces:** New Game, the bedroom, the nest (he saw the night-lights go dark again: fixed D-0385), the book run's approach. **For his test:** D-0385/86, the standing fans, the trapdoor's seamless doors, the loading card, glide/drive with the flashlight, the Reddit captions' wording.
- **Ship steps left (his):** edit the existing page hyphysaurus.itch.io/shift-jam-playtest (title SHIFTBOX, description from docs/ITCH_PAGE.md top or D:\\Videos\\Shift Jam\\demo-2026-12-01\\itch\\description.txt, cover + screenshots from that folder), set it Public, submit on the jam page before 13:37 PST. His call (1 Dec): the existing restricted page is the jam page, no new one.
- **12:46: the page is PUBLIC at https://hyphysaurus.itch.io/shiftbox** (his rename of shift-jam-playtest; the old address redirects; ship.ps1 targets hyphysaurus/shiftbox now). Left: HE submits it on the jam page.
- **13:19: v23 LIVE** (build #2565799): the couch hurdle lowered, night-lights quicker and brighter (D-0387). SUBMITTED to Game Off 2026 at ~13:06 (itch.io/jam/game-off-2026/rate/5417863).
- **Versions:** v23 = 1 Dec 2026 13:19 (D-0387); v22 = 1 Dec 2026 12:04 (D-0386, f9a0a9c + docs); v20 = 27 Nov; v21 never went up (check failed on Gaia's ScreenShotter).
- The itch playtest page (password) still has v20. The public repo rule is met (pushed 11:46).
- Reel: D:\Videos\Shift Jam\demo-2026-12-01 (reel.mp4, reddit-16x9.mp4, reddit-4x5.mp4). Shot lists in docs/footage (reel-*.json).
- Known, left: mid-play hitches of 1 to 4 s in the editor (unknown in a build); re-running the Grounds builder brings the bedroom wall flicker back (D-0382); Gaia's WindManager marks Greybox changed after a compile (harmless: reload before any lander).
## 30 Nov 2026 19:28 — Branch `arsenal` (D-0344..D-0351), his editor on it. main untouched at 4331d81 (unpushed)
- arsenal: grenade launcher + machine gun at the Colour Corner (D-0344/45), blast ragdolls (D-0346), colour heist cutscene + PAINT IT BACK (D-0347, sounds 2D), couch run flat zone turned 180 (D-0348: it faced the wrong way, the real "can't get through the rift" cause), rope body swing (D-0349), wall kick (D-0350), Flat Zone paper flip + squash (D-0351). D-0349..51 landed headless as script files only: his editor compiles them; .meta files for RopeBody/WallKick/FlatBody appear then and need committing.
- 🔴 JAM: D-0348's couch fix must be cherry-picked to main (main has the same broken zone). Then play main, push (his word), ship v22, submit by 13:37 PST 1 Dec.
- D-0352 weapon tiers (A) landed headless: TIER row at the Armory bench. .meta files for WeaponTier/TierMark appear on his next import.
- MagicBlend (KINEMATION): needs its rig asset built in the editor; to do when the editor is free (bridge or batch).
- Open: rooftops, double jump as a later unlock, side-on jump clip in Animation Workbench.

## 30 Nov 2026 20:xx — Late evening batch landed in his editor (D-0329..D-0340). main 12 ahead of origin
- Body pick stage, red menu crosshair, stars ride along, RELOADING fits, fans on their backs, garden never inside a room's floor plan, Stairway rivals (3 cars, one star "Stairway race" for first), couch dive / bounce / couch run flat zone. 21 stars. List: `docs/PLAYTEST_2026-11-30.md` "Late evening".
- Not committed: `Art/Bedroom/AmmoGlint.mat` (_EMISSION turned on by something in play; not ours).
- Asked, after the jam: tiered weapon upgrades (pack tiers; grenade launcher models AR4/6/7), paper plane reveal (suggestions given), Dart Line progression, window hub.

## 30 Nov 2026 18:4x — His 17:25 play stopped on a bug: fixed (D-0323). Then D-0324..D-0328 landed in his open editor.
- D-0323 garden only under open sky (the hallway drop showed GARDEN); D-0324 character fill light; D-0325 "Who are you?" body pick at the first New Game; D-0326 under-bed fog/dust/glow/toys/coins + bedside rift seen from the room; D-0327 claw machine summit (fan, lid, star, coins); D-0328 lamp ride (moving book, star). 19 stars on main. Commits ea1d15f..8a3cecc, local (main 9 ahead of origin).
- His test: `docs/PLAYTEST_2026-11-30.md` last section. Branch build-up (star gates) unchanged.

## 30 Nov 2026 16:xx — CHECKPOINT: build-up on main (D-0314..D-0321), star gates on branch build-up (D-0322).
- **main** (local 2 ahead of origin 9ac2f6b: d2b653a, 54a3206 + this): soft polish (area music/beds, monster + window sounds, Ember over the head; pushed), then D-0317 coin purse + coins from broken toys + claw costs 10, D-0318 light pushes monsters, D-0319 Stairway Run timer + 'stairway-sprint' star (17 stars), D-0320 prize perks (COIN MAGNET / LANTERN), D-0321 updraft fan north of the balcony.
- **branch build-up** (22658f5, local only): D-0322 star gates (kitchen 6 stars, front hall 10) + 2 stars behind them. Merge only after he plays it.
- **Open, his decisions needed:** window from inside / ending redesign (the sill Goal ends the game); ability-gated routes; garden flat zone + bigger garden; COZY time of day. All after the jam.
- **Tomorrow before 13:37 PST:** play `docs/PLAYTEST_2026-11-30.md` (New Game, one Continue after the bedroom gate), fix only what breaks, push (his word), `ship.ps1 -NoUpload` for v22, then upload, make the jam page public, submit.

## 30 Nov 2026 14:00 — After his 12:59 play: A + B + most of C landed (D-0297..D-0313), committed locally 7f83061 / 6e7e869 / b76eb96. NOT PUSHED
- **His 12:59 play** (recording `Videos/Screen Recordings/Screen Recording 2026-11-30 131129.mp4`, log `Playtests/play-20261130-125908.txt`): 14 frames over 100 ms (was 51/87), load hitch 9.7 s. Pain points: his list + the garden zone firing in the house (D-0297), the stale end card (D-0298), monsters met before their reveal (D-0305).
- **Landed:** D-0297 zones from the body's middle; D-0298 end card; D-0299 plane prompt; D-0300 stale count tips; D-0301 ammo pips by the aim; D-0302 toned coins; D-0303 toys pop on knockout; D-0304 melee combo/wind-up/lunge; D-0305 the snatch reveal first; D-0306 popped stay gone per save; D-0307 5 weapon stands + 4 ammo + 2 cores; D-0308 way-back star (16 stars); D-0309 ground fog (8 patches); D-0310 bedside run (ruler thinned, shuttle, pins, secret); D-0311 tunnel boosts/strips/windows/hops + 5 seam fairings; D-0312 clean window burst; D-0313 shelf snap help.
- **Not landed:** Foam Finger stand (spot blocked at (522, 0, -78)); fog "Tunnel east leg"; Stairway Run crests (6, need new track pieces) and banks.
- **After the jam (his call kept):** the window as a pathway / unlock-driven progression; a full sound pass (findings in chat 30 Nov 14:0x); Lattice squash.
- **His test:** `docs/PLAYTEST_2026-11-30.md` section "After the 12:59 play".

## 30 Nov 2026 11:xx — D-0296 LANDED (window gust + throw/window juice) in his open editor while he was in WoW. NOT COMMITTED
- Files in `%TEMP%\shiftjam-stage\juice` (manifest.tsv): ClothDresser, ClothSettings, LaunchPad, WindowLatch (changed), Data/MomentJuiceSettings + FX/MomentJuice (new).
- **Landed** (editor in Edit mode, checked first): six scripts in (originals in `Dev\_backups\shiftjam-d0296-2026-11-30`), Unity compiled with 0 console errors, `Resources/MomentJuiceSettings.asset` made with Energy Nova Yellow Impact, Unlock_02 and the launch twang. No scene change. Uncommitted (his word).
- **His test:** bounce on the garden trampoline as the kid (twang, dust ring, view kick); open the bedroom window from the balcony (chime, yellow burst, view kick + shake, the curtain blows into the room then settles). Tune on `Resources/MomentJuiceSettings` and `ClothSettings > An opening window gusts the cloth`.
- Also found: MudBun is in the credits but used by nothing in the game (no script, scene or prefab); its Resources folder still ships. His call: use it or drop it from credits/build.

## 30 Nov 2026 10:4x — While he plays WoW: playtest list, credits publishers, repo vs jam rules (text only, no Unity)
- **One playtest list:** `docs/PLAYTEST_2026-11-30.md` (every item since 29 Nov 23:45, in route order). Use it for the next play.
- **Credits filled** in `Resources/Credits.txt` + `Marketing/ItchPage/Jam/description.html`: SICS Games (TOON packs), Snow Star Games (Gaia spawner presets), Amazing Assets (Curved World), Long Bunny Labs (MudBun), NOTT (URP Dissolve 2020 = `ShaderGraph_Dissolve`). Publishers read from the Asset Store cache folders. Made-with-AI lists gained "the paint splats" (65 images made by the testing zone's AI-written `make_paint_splats.gd`; they were missing).
- **Jam rules (GitHub blog, 2026):** public repo with the source, **code pushed** and the game submitted on itch by 1 Dec 13:37 PST; any licence or none (open source encouraged, not required). Repo check: tracked third-party = TextMesh Pro (Unity, free), fonts (OFL / Pixel Operator licence files present), Kenney CC0 + at-icons MIT prompts/icons; no paid pack files tracked.
- Uncommitted (his word to commit): these doc/credit edits.

## 30 Nov 2026 10:1x — PC crashed at 10:06 during the v22 practice build; work verified intact.
- **D-0295 committed before the crash** (a370ee3, 09:56): fort grey (camera Volume Mask), paint leaves with the fort, ColourCornerZone box check, stomp skips RC cars + switches, credits height, ZoneReveal waits, Gaia ScreenShotter off in Greybox. `git fsck` clean; D-0291..D-0295 files match their commits; no NUL-filled files.
- **Shader patch (52 files, git-ignored) intact:** every patched file equals its backup in `Dev\_backups\shiftjam-shaders-2026-11-30` with only `EncodeMeshRenderingLayer(renderingLayers)` -> `()` changed. Not patched: COZY Horizon's 4 Sky Layers shaders (not in manifest, not used by the game; leave unless a build logs them).
- **v22 build died mid shader compile** (log ends at 11/128 variants, ~5 min in). `Builds/Windows/ShiftJam_v22` is a HALF build: never upload it. Nothing went to itch (itch = v20). Re-run `docs/tools/ship.ps1 -NoUpload` when he's off the PC.
- **Uncommitted, all benign:** Stadium.unity + bundleVersion 22 (the ship's own remake), HubCamera Volume Mask 1 -> 5 (D-0295's fix), HubHud gained a CanvasRenderer (Unity), ShiftWarp.mat shrink art/direction (from before today), five licence .txt files (line endings only). Strays still to sort: NewEmptyCSharpScript, New Terrain 1, Core/New Mesh.prefab, _Recovery/, .erp.
- Unity's Library was not checked (needs the editor): the first open after the crash may re-import for a while.
- origin/main = 2d4811d; 4 commits local (D-0291..D-0295), push needs his word.

## 30 Nov 2026 09:4x — Nintendo borrowings landed: stomp (D-0291), fort Colour Corner (D-0292), coins (D-0293), first looks (D-0294).
- **HIS PLAYTEST (all new, in this order):** (8) at kid size jump off a bed/table near breakable toys: they break, the camera shakes, a thud (a plain jump on the flat must NOT stomp); (9) coins: the chip top right counts them, they pull in and pop; the garden has the most; a New Game brings them back; (10) the living room: the first time you arrive, a 3.5 s camera move to the blanket fort (any key skips); (11) walk under the fort as the toy: the Colour Corner readout shows, your blaster loads PAINT (T switches), the fort looks grey, paint the toys and the rug back, the soldiers rub it off; walk out: readout gone, darts back; (12) the garden: once landed, a 4 s look at the house, the trampoline and the window; (13) the fort's cushions bounce again and its pennant flies (they had stopped since the 29 Nov refactor). Plus items 1–7 below.
- Tune by eye: `Resources/StompSettings` (drop, radius, shake), `Data/CollectibleTrails` then Shift Jam > Collectibles > Land Coins, the reveal keys (children of `Reveal_*` objects), `BlanketFort/Colour Corner (D-0292)` via Shift Jam > House > Land Fort Colour Corner.
- After-jam ideas are in BACKLOG ("After the jam").

## 30 Nov 2026 09:xx — Credits in the game (D-0290) + the jam page kit.
- **Credits:** `Resources/Credits.txt` (the words) rolls after the ending (5 s after the end card) and from a new Credits slab beside Back on the Options page (title and pause menu). Compiled headless, layout numbers checked. HIS TEST (7): Options > Credits, Esc back; finish the game and let them roll.
- **Jam page kit:** `Marketing/ItchPage/Jam/` (description.html with credits + Made with AI, page-fields.json, CHECKLIST.md). Target = the playtest page, made public by him near the deadline; credited as Hyphysaurus (his word). Not finalised (his call).
- **Pushed** 30 Nov 08:3x: origin/main = 4456045 (his "push"). Everything after it is local.

## 30 Nov 2026 08:2x — Porch pots fit (D-0288), the garden step finishes on arrival (D-0289).
- **Landed headless** (Unity closed; one batch, Land Grounds NOT re-run; 0 compile errors; scene save checked, no trailing zeros): the four porch pots resized to 40 across, square to their porch, clear of the posts (Bedroom Porch (-99, 169), (99, 169); Veranda (171, 88), (509, 88)); the veranda's facing fixed in the yard maker; the 'sill' step and star also finish on entering the garden zone.
- **HIS TEST (add to the list below):** (5) look at both porches' pots: planters on the deck, not in the posts; (6) reach the garden any way you like (as the kid off the playroom sill, too): the card should change to "Climb back up to the bedroom window".
- Step 1's other two items were already fixed on 29 Nov (docs/FIRST_LOOP_FOLLOWUP_2026-11-29.md): the outline material's GUID and the flashlight's floating label.
- The three combat / enemies / collectibles audits died at the 03:27 usage limit with nothing written; not re-run (deadline first: play, push, v19).

## 30 Nov 2026 00:33 — Views, mountains, atmospheres, house shell, grounds committed (D-0276..D-0280); flat-zone first-person fix + under-floor nets landed (D-0212 update, D-0282).
- **30 Nov 03:16, after his 02:45 play (he finished the new ending: Window Goal at 8:43; Unity closed 02:57):** landed headless, commit 115055b: D-0284 the car track kept clear of the house shell (12 brick faces stood across the Stairway Run: "brick walls I can drive through", no view up the stairs); D-0285 the house wears its own grade (`Data/Atmosphere/House_Grade.asset`, Gaia's tonemapping/bloom/colour without its sky: his "not as processed as before"); D-0286 Rope_HallBooks 11 long, catchable from the floor (his "A WAY BACK UP ITS INITIAL ROUTE"); D-0287 the pickup card in the pixel look, a loose flashlight in its own colours (his "why is our flashlight gold?"). HIS FOUR MOVED FLOWER POTS (commit 13fcfb6: (1078, 108), (997, 575), (51, 594), (-227.6, 593.7)) are only in the scene: the yard maker (Land Grounds) would put pots back at the porch corners and lose his, so it is NOT re-run until they are in the layout data (ask him what they are for). Open: his "polish up combat feel where possible, explore adding more collectibles and enemies, especially in the outdoor segment" (three read-only audits ran; proposals to pick from). Also seen in that play: Gaia's PhysicallyBasedSkyURP.Create NRE once at play start, set off by the Inspector (an object selected); 37.9 s and 19.4 s hitches at load, not yet profiled; he reached the playroom sill as a kid without the wardrobe, so the objective card was stale in the garden ("Go into the hole under the wardrobe").
- **HIS TEST (next play):** (1) as the toy, walk into the hallway IN first person (V): it should switch to third person, go side-on ("FLAT SHIFT"), and give first person back once you leave the box or go out the exit; (2) drop into the hop (the gap just past CP_afterHop) and open the glider at once: you should be reset after a short drop, never glide out under the house; (3) drive the Stairway Run tunnel end to end: no resets in it (the nets stop 2 above it); (4) the title, the camera and the garden as in your 29 Nov 23:45 play.
- **Committed (local, NOT PUSHED):** d651452 / d14f0f0 / 8c5419b views system + 32 scripts off Camera.main (D-0276); 087362d mountain backdrop (D-0277) + house/garden atmospheres (D-0278); 345daad house shell (D-0279) + grounds from his sketch (D-0280); a24e785 the yard's edge-lift seam fix.
- **Committed fefc611 (local, NOT PUSHED):** `Flat/FlatZone.cs` (D-0212 update); `Debug/HouseTiles.cs`, `Debug/HouseNetsBuilder.cs`, `Room/PitReset.cs`, `Data/HouseShellSettings.cs` (Nets), `Debug/HouseShellBuilder.cs`, `Atmosphere/AtmosphereWiring.cs`, `Debug/Grounds/GroundsBuilder.cs` (D-0282); the grounds re-run (edge fix, shell unchanged at 284/111, nets hung: hallway x -60..30 y -6..-14); Shelf2 moved (below). Greybox saved.
- **Staged, NOT landed:** `%TEMP%\shiftjam-stage\connect\`: house openings for the doors/porch work (`DoorHandle`, `PetFlap`, `HouseOpenings`, `OpeningsLedger`, `HouseOpeningsBuilder`). The `entryHallOpen` switch staged there (StairwaySettings + CourseBuilder.StairwayRun) is DROPPED: the front hall stays behind its baby gates, so no door reachable from inside leads to the garden. D-0281 is meant for this work.
- **Open:**
  - Porch + bedroom-window main objective: BUILT 30 Nov 02:4x (D-0281, 8bb0185). HIS TEST: glide into the garden as the toy, touch Core_Garden by the landing (510, 140) to become the kid, bounce on the trampoline north of the bedroom porch onto the balcony, the window swings open, jump onto the sill: the end card. Also: the gate (CP_gate) now gives the "Through the back fence" star instead of ending the game; the tunnel covers and the tall end's brick from outside.
  - Playroom `Shelf2` (with Book_01/04/07 and the NightLamp) pokes through the playroom's south wall (x 652..674, z -359..-296); it comes from the old CourseBuilder.cs line 389 ("30 south of the wardrobe"), which can no longer run (it still looks for Room/Course/R4_Playroom). FIXED 30 Nov (fefc611): it stood 56 of its 63 units outside the room (the playroom's south wall is at z -303); turned a quarter with its books and lamp, its back on that wall at x 545..608, z -302..-280, west of the safe; nothing else in its place.
  - Seen from outside: the Stairway Run tunnel and the tall end: DONE (D-0281): the veranda's roof and three shell covers hide the tunnel, the tall end has brick and a roof.
  - COZY: after the jam (his "should we go with cozy just keep what we have now"; recommendation: keep Gaia's sky and our atmospheres, D-0278).
  - Stylized Water 3 on the pond: DONE 30 Nov 01:5x (D-0283): `Garden_Pond_Water.mat` (Clear, scaled to 50 units a metre, teal), kit > Pond Water, PC_RPAsset opaque downsampling None, the water shader's fog pinned to Unity's. Mobile_RPAsset still has depth/opaque off.
  - Backlog: Portal should hand the player to RoomReveal, PauseMenu's hold should ask the menu's own rig, CarWreck's party shake (D-0276); Gaia's ScreenShotter (F12) still in the scene; Gaia's WindManager marks the scene changed; the play-mode entry hitch (72.8 s just after Greybox loaded and 19.8 s at 0:40 in his 23:45 play).
- **Deadline:** GAME OFF closes Tue 1 Dec 13:37 PST. Nothing pushed (each push needs his word).

## 29 Nov 2026 21:33 — Gaia backyard landed (D-0275), Greybox saved.
- **HIS TEST:** as the toy, reach the playroom window sill (it opens), take the spare plane, glide down to the lawn; walk the stone path past the pond (left), picnic (right), clothesline (back) to the open gate in the back fence: the Goal past it ends the run. Also walk out of the living room onto the lawn at its back wall.
- **Watch for:** the window not opening (its fade was rewired to the refactored PlayroomWindow/Window), falling through at the house seam, the kid getting over the fence (seals 400 high), lime grass, the Stairway Run tunnel roof that sticks out over the yard (old, untouched).
- Stills: Logs/gaia-yard/*.png; report: Logs/gaia-yard/land.txt. Re-run: Shift Jam > House > Land Gaia Backyard (D-0275) after changing Resources/GaiaYardSettings.
- Still owed before a build: Gaia Lighting/fog over the indoor rooms (bedroom must stay dark); a commit (his word).

## 29 Nov 2026 20:56 — Refactor follow-through (Claude): packs, objective paths. Backyard + Gaia NEXT
- SICS Toon Adventure Island + Toon Fantasy Nature were only their installer .unitypackages: installed the URP ones headless. Gaia spawner presets (Assets/ThirdParty/SnowStarGames/.../SICS Games) now 0 missing refs (were 117). Audit: Logs/sics-gaia-audit.txt.
- .gitignore: Toon Adventure Island, Toon Fantasy Nature, Toon Desert, ToonScapes, M Studio, Gaia User Data (paid / generated; repo is PUBLIC).
- Refactor moved Room -> Environment/Zones (R0_Outside, R1_Bedroom, R2_FlatzoneHallway, R3_Playroom, Downstairs). Remapped 75 scene paths in ObjectiveSet.asset, ObjectiveSet.cs defaults, OnlineWorld.cs spawns; checked headless with Objectives.Resolve: 40/44 resolve, the 4 misses are the backyard (CP_landing, Goal, Gate Panel), which the refactor removed (R0_Outside holds only GardenSun; old yard in git ec2e35f + Assets/_Recovery/0 (4).unity).
- Still open (backyard + FlyCam done in D-0275 above): Gaia Lighting + its fog apply to the whole house; editor makers in Scripts/Debug still use Room/ paths (only matter when re-run). Backups of touched files: Dev/_backups/shiftjam-refactor-2026-11-29. Nothing committed (checkpoint commit was blocked; needs his word).

## 29 Nov 2026 — Simulated opening playtest and readability review
- Ran three editor Play Mode reviews, including two 1080p passes. New Game, first growth, delayed monster timing, pause, pickup state, synthetic older-save progression and skip/reset checks completed. Saves restored and verified after every run; Play Mode stopped.
- Final assertions: 26 passes, 2 failures. Confirmed interaction-outline material cannot load (invalid 33-character GUID); flashlight floating discovery label missing at a tested position where normal pickup succeeds. Visual review also found the monster reveal obstructed by cardboard and the bed plane too dark beside its core.
- Existing pacing changes passed the tested route: one toast card at a time, growth lesson before under-bed objective, at least 12 eligible seconds before monster, no pause-time accumulation or shift-lesson interruption. This is scripted testing with direct setup, not proof of natural first-time discoverability or a complete game playthrough.
- Findings and patch order: docs/ONBOARDING_REVIEW_2026-11-29.md. Assertions, timeline and screenshots in Logs/onboarding-*. Test tooling added under Assets/Editor; gameplay fixes intentionally left for assessment.

## 28 Nov 2026 — Final best-clips demo reel
- Finalized Marketing/DemoReel/out/SHIFTBOX-final-demo-2026-11-28.mp4: 42 seconds, 1920x1080, 30 fps, H.264/AAC, 37.8 MB. Smaller 720p copy: SHIFTBOX-final-demo-720p.mp4, 7.7 MB.
- Combined the strongest earlier clips with fresh scale-change and star-reward captures: core, flashlight/dart, claw prize, toy-car entry/drift, standalone Raceway boost/loop, paper-plane glide, Flat Zone books/rope, and the clear STAR COLLECTED finale. Only current yellow-shirt character footage or vehicle-only shots; soldier footage excluded.
- Unified framing, trimmed legacy debug/HUD edges, added short scene labels, arranged the original procedural score to 42 seconds, and closed with a three-second SHIFTBOX card. Previous reels and source recordings preserved.
- Reviewed one-second frames across the entire final export. Master has exactly 1260 frames; both exports decode without errors. AAC audio peak -3.7 dB. Edit provenance and validation reports saved beside exports. Rebuild instructions: Marketing/DemoReel/FINAL-REEL.md.
- Local media work only; no Unity changes, release build, or Reddit post in this pass.

## 28 Nov 2026 — Reddit demonstration reel captured and exported
- User ended AOE4 and authorized full editor/CPU access. Restored the existing Unity editor to Normal priority and affinity 4095 (all 12 logical processors).
- Export: Marketing/DemoReel/out/SHIFTBOX-reddit-2026-11-28.mp4, 36 seconds, 1920x1080, 30 fps, H.264/AAC. Smaller 720p copy alongside it. Includes size-changing, under-bed play, Flat Zone books/rope, gliding over the integrated playroom Raceway, racing into its loop, and actual star collection. Original procedural score reused at a slower tempo.
- Fresh automated in-engine takes in Builds/Footage/2026-11-28/reddit-gameplay-0258 and reddit-pickups-0301; under-bed/Flat Zone selects reused. Shot setup repositions the player between takes, then uses normal interactions, glider deployment and car physics. Rejected the obstructed first size-change angle and the failed reward shot from the combined take.
- Star title now always appears on the reward card. Editor frame capture uses a fixed reward timeline so rendering cost cannot shorten the celebration. Fresh lamp interaction earned Light up the bedroom, showing 1 / 13 STARS; sampled settled frames keep the caption border at the same screen coordinates.
- Extended the editor-only recorder with drop, glide, race and drive actions. Unity compiled without errors. All eight edit sources cover their trim windows; exported frames reviewed across the entire timeline. Final cut uses RedditDemo.jsx and reddit-edit.json; rebuild with npm run render:reddit from Marketing/DemoReel.
- Recorder cleanup verified: Greybox saved, Play Mode off, no pending save backup, capture clock reset. ShiftWarp and DartGunGlint materials match their pre-recording copies. No release build or Reddit post made.

## 28 Nov 2026 — Star reward readability and next reel preparation
- Star card explicitly says STAR COLLECTED! with the earned title and star total. Removed the per-frame star overlap logic that flipped or hid the caption. The card stays fixed, fits within the canvas, fades in gently, and no longer rotates, overshoots, or grows on exit.
- Reward hold is 3.4 seconds plus a 0.65-second return; a fresh Enter/Space/gamepad south press may skip after 2.6 seconds. Movement, mouse clicks and other buttons no longer skip. Camera entry takes 0.7 seconds, the steady shot holds its distance, and the star spins more slowly.
- Unity compilation passed with no errors or warnings; scoped diff whitespace checks passed. Play Mode readability, camera transitions and controller behavior remain to be checked. CPU restriction retained.
- Prepared Marketing/DemoReel/reddit-plan.json: a 36-second gameplay-led cut with size change, exploration, Flat Zone, integrated Raceway and an actual star reward. Existing reel/selects located. Fresh capture/render pending the user's AOE4/recording answer; no new video exported or posted.

## 28 Nov 2026 — Small QoL pass
- Pause now offers Return to checkpoint on foot in solo play, using the existing respawn and retaining collected progress. Both the model menu and fallback canvas include it; online play hides it and driving disables it.
- Blocked car interactions explain size, occupied/wrecked state, or carried items. Both camera modes omit the misleading E action for unavailable cars. Refusal messages stay readable for 1.6 seconds.
- Third-person target changes have a 0.12-second grace period only while the previous target remains valid, in reach, and visible.
- During a rival race, hold R / LB for one second to recover to the last checkpoint using existing safe-placement logic. The driving HUD shows the hold/progress and Key Help lists it. Releasing is required before another recovery; menus reset the hold.
- Normal/Strong interactable outlines are saved in player preferences and exposed in both Options menus. Strong remains the default. A collision-free instruction sign is saved beside the playroom Raceway steps.
- No full build or Play Mode run while background CPU is constrained. Check menu navigation, recovery while stuck/overturned, saved outline preference, and prompt stability in Play Mode.

## 28 Nov 2026 — Playroom Raceway and life-size interaction polish
- Copied the standalone Raceway gameplay into Greybox as `Playroom Raceway`, at (480, 0, -130), keeping its source scene intact. Replaced the old playroom circuits by disabling them. Moved three obstructing props, preserving the fan and its wind column together; retained the old return arrival ID.
- Translated the rivals' baked road points, scoped checkpoints to this circuit, restricted grid starts to nearby cars, and preserved the existing Raceway completion star.
- Added a gold selection outline with a dark edge, camera-aware life-size targeting and 20% extra life-size reach. Separate activity triggers point at their visible controls. Pillow and Baseball Bat weapons are unavailable and their bedroom stands disabled; decorative pillows and jump pads remain.
- Validation: Unity script compilation completed without errors. All 664 road samples hit the copied track; no existing playroom collider obstructs the sampled driving lane; four cars, three gates, one grid. No full build or Play Mode test (background CPU kept low at the user's request). Test outlines at both sizes, activity controls, race countdown/rivals/rescue/completion, and return travel in Play Mode.

## D-0274 — Backyard seam and hallway descent landed in Greybox
- Lawn and living-room floor meet at y=-160, z=60; no enabled stair-track collider overlaps the lawn. SprintGapDrop bound at (70.75,-1,-150). Entry assist + scoped tall-end retry. Unity compiled; test the descent, crash/retry and stair climb in Play Mode. Separate follow-up: previously generated outdoor maze/checkpoint remain well above the lawn. No living-room replacement or map repaint made.

## D-0273 — Opening dialogue waits until the first cutscene ends
- Check New Game and Skip: no wake dialogue during the get-up; first line after handoff, then the goal line. Existing speech assets and timing reused. Not playtested.

## D-0272 — Bedroom paper map unlocks the HUD
- Greybox: use Interact on the printed HOUSE MAP on the carpet southeast of the opening toy box. Ownership is per slot. Map and frame saved inactive; runtime gates check gameplay, ownership and controls. Printed prop visually checked. Title preview still showed a map despite both roots being inactive; fresh-launch, pickup, pause/resume and Continue/New Game need playtesting.

## D-0271 — Minimap character and camera headings
- Cyan inner dart: body facing. Gold outer chevron: camera facing. Both rendered in the Greybox Edit Mode Game View; independent rotation while orbiting still needs a Play Mode check.



## D-0270 — Greybox HUD minimap repaired and skinned
- Existing scan rebound; pink stepped frame, Pixel Operator MAP tab and outlined cyan pin verified in the Edit Mode Game View. One frame, map and pin in the saved scene. Player movement and menu visibility in Play Mode not tested.

Truth for what is BUILT vs DESIGNED. Newest entry first. Versions log at the end.
## D-0269 — Four optional Life Sized activities: all four placed and verified in the saved Greybox; NOT PLAYTESTED. The scene also has unrelated local edits, so it is left in the working tree.
- Greybox House makers: Land Family Computer (Paddle Rally), Land Stairway Stunt, Land Claw Prize Shelf, Land House Skittles. Separate from the Raceway update and main objectives.
- Test first: at kid size, play Paddle Rally to three, retry and exit; check the desk also reads from toy height. Launch the spare car twice without moving the progression car. Place and retrieve a won prize. Roll and re-rack the wooden pins. No footage or release build claimed.


## 26 Nov 2026 15:2x — THE GAME IS SHIFTBOX; D-0253..D-0264 LANDED.
- **Fresh saves:** the product name is now SHIFTBOX, so every save and seen-flag starts empty (his call, D-0264).
- **HIS TEST, in order:**
  1. Title menu: the pixel SHIFTBOX (flat) and its 8 3D letters (smaller than the old SHIFT: MenuPieces.ShiftBoxPixel).
     Start card shows SHIFTBOX. Back: Shift Jam > Title > Back to the SHIFT Title.
  2. The toy box: E on the dark core = the toy's thought, no orders (D-0253). Light it: the core stays awake for good
     and fills the charge (D-0261); grow: "Did I just... transform?!", then the gun snatch on the FIRST growth with the
     monster in view past the cardboard (D-0259), then the two dream lines.
  3. The HUD: 3 hearts in quarters + 1.5 lilac shield hearts, one shift orb, the stamina ring when sprinting/gliding;
     empty = walk and the glide folds (D-0257, D-0260). First refill from a core: the realization line + F/RB chip.
  4. Gold stars: the SHINY! moment (slow-mo, front camera, cheer, his star in the zone's colour, card, fanfare;
     D-0263); stars no longer refill the charge (D-0261).
  5. Light on things: sparkles, hum, rumble, pop (D-0254). Cars: headlights in the dark, run over monsters (D-0255).
  6. Melee: chains, finishers, roll cancel, the pillow on the bed and the bat by the bed (hold to charge), x2 on
     light-dazed monsters (D-0258). Breaks sound like toys (D-0256). His graffiti SHIFT on the bedroom wall (D-0260).
- **Known:** the glint materials (DartGunGlint, AmmoGlint, PaperPlaneGlint) lose `_EMISSION` in the file after Play
  (Unity's material check, not game code; LightGlow turns it back on at start, so play is fine): restore with
  `git checkout --` or ignore. Pillow/bat inventory pictures: Workshop > Build Catalog, then Land Melee Polish.
- **Reel:** 13 picks from his recording in ~/dev/shiftjam-trailer/public/clips/rec1 (STATE.md); opener = pixel
  SHIFTBOX, end card SHIFTBOX; cuts.json not yet re-cut with the new picks.

## 26 Nov 2026 13:5x — CARDS FIXED (D-0250), UNDER THE BED DARK + SKIRT + PLANE ON BED + SHIFT MOMENTS (D-0251), GLIDER FASTER + JUICE (D-0252).
- **HIS TEST:** (1) the HUD cards: one pink outline, "SHIFT" inside the panel, empty shift cells visible, "0 / 3" inside
  the card. (2) From the bedroom floor, look at the bed: a skirt on three sides; through the way in only glows (eyes,
  gun, ammo, lamp dome); go under as the toy: the dark lifts to the cave's own dark. (3) First shift: the toy's line.
  (4) As the kid, jump: the SHIFT row flashes red; shrink anyway: the toy breaks, then the line about the plane on the
  bed. (5) The kid near the bed's way in: the "too big" line. (6) Take the plane on the bed, glide: faster, whoosh,
  trails, view widens in a dive, dust on landing.
- **Off switches:** BedroomGateSettings > Shade On / Skirt On / Ammo Glint / Plane On Bed (re-run Land Under Bed Dark);
  ShiftMoments asset > each line's On, Warn On; Glide.asset > Juice On; ClothSettings > Skirt On.
- **Left dirty, NOT committed:** DartGunGlint.mat (lost _EMISSION again) and Data/ShiftWarp.mat (written during Play):
  restore with `git checkout --` (my checkout was blocked by the auto-mode guard).
- **Open question for him:** the BedFlashlight lying under the bed has its beam on; its glowing cone shows through the
  way in. Keep it (it guides the toy) or have it off until picked up?

## 26 Nov 2026 01:5x — THE PIXEL HUD (D-0243) LANDED; THE DEMO REEL FILMED AND CUT (D-0242).
- **HIS TEST:** play: the status panel bottom right (HP and SHIFT cells), pixel slots bottom left, the key-glyph
  footer bottom centre (never over the slots), pixel toasts and speech cards, the objective card, Tab for the sticker
  chart, the claw panel, the menus' words in Pixel Operator. Resources/PixelKit > Pixel On off = the old look back.
- **Faults to watch:** the old white prompt line still showing; gaps where icons go (Land Menu Icons not run); pixel
  words shimmering on the tilted menu slabs (untick Menu Words); bold words in toasts not bold.
- **The reel:** cut, in D:\Videos\Shift Jam\demo-2026-11-26: trailer.mp4 (30 s, 1080p), vertical.mp4 (1080x1920),
  trailer-discord.mp4 (720p, under 10 MB), itch.gif (under 3 MB). Made in ~/dev/shiftjam-trailer (Remotion: his title
  art, the ithappy title track at 132 BPM with cuts on the beat, end card "SHIFT / GitHub Game Off 2026"), from the take
  Builds/Footage/2026-11-26/greybox-0148 (11 shots, 61 s). Left out: the snatch (foggy, the monster a speck) and the
  grown kid after the shift (the recorder's camera sits too low for him: his head leaves the frame).
- **Bugs found, not fixed:** the shift vortex writes Data/ShiftWarp.mat during Play; DartGunGlint.mat lost _EMISSION;
  in the take, toast cards and the snatch's speech sticker showed with no words (blank bars): check in play.
- **His notes on the reel (26 Nov 06:5x):** the outdoors needs polish (his words: "especially the outdoors").
  The flashlight's glow shows through the cardboard box: the beam's cone (Room/BeamShaft.cs, D-0140) is a fixed
  length (range 350 x its share) and runs on through walls, drawn outside the box. FIXED: D-0244, landed 08:0x.
  His test: the opening seen from outside the toy box shows no glow past the cardboard; beams fade out
  softly at walls; a beam on a core still passes round it. Off switch: Flashlight > Shaft Stops.
- **The first goal line (his words, 08:3x):** the objective card's goal now says "Figure out what happened" (was
  "Get to the end of the garden", which pointed at the garden from the start): ObjectiveSet + BackyardSettings.
- **The dart gun under the bed (D-0245, 08:4x):** now 10 past the bed's edge, in view from where the slime goes
  in (was 55 in at the back wall), with a slow glint every 2.2 s even without a beam. The lamp's sweep now stuns through
  the bed and the table. His test: after the snatch, shrink, go to the bed's edge where the slime went in, look
  a little left: the gun should glint. Off switches: Pickup Near Mouth, Glint Idle Peak 0, Sweep Through Furniture.
- **The star lamp under the bed (D-0247, 09:0x):** off the bedside table, onto the floor under the bed (12 past the
  edge, down from where the gun waits, toward the bed's foot), shrunk to fit; shine the flashlight on it and its stars sweep
  the floor and stun the monsters (it reaches all 4 spots now). Off: BedroomGateSettings > Lamp Under Bed (then
  put it back by the report's numbers).
- **Monster juice and sounds (D-0246, landed 09:2x, NOT in v19):** a dart hit flashes, squashes, slides it
  back, splats goo in its colour and holds the game a blink; a knock-down pops bigger and kicks the camera; dizzy = gold stars
  circling; a bump = grumble, boing, shake, pink screen edges; getting up = a lilac puff and a pop; new GameBurp sounds
  for spotting, wind-up, bump, hit, knock-down, dizzy, getting up. His test list: stage monsterjuice/NOTES.md (end). Faults to
  watch: the game staying frozen after a hit (untick Juice > Hit Stop On), the pink edge staying on, a slime sliding through
  a wall. Off: MonsterSettings > Juice > Juice On.
- **Speech card larger, bolder, lower + "Monsters Under the Bed" (D-0249, 10:0x):** the toy's lines are 32 px,
  drawn twice 2 px apart, low in the middle above the key prompts, tail pointing up; the objective card's heading for the
  bedroom reads MONSTERS UNDER THE BED. Settings: Resources/PixelKit > Speech Size / Heavier / At Bottom / Bottom.
- **Monster juice on Feel (D-0248, landed 11:0x):** the same moments now on Feel players with his Polygon
  Arsenal goo, stars and puff; tune them on Prefabs/FX/MonsterFeel in Feel's inspector. Faults to watch: the game staying
  frozen after a hit (untick the Hit Stop player), a slime staying squashed, the pink edge staying on, goo in the wrong colour.
  His test list: stage feeljuice/NOTES.md (end). Off: MonsterSettings > Juice > Feel Juice On.

## 26 Nov 2026 00:3x — THE START HUB'S NEW ORDER (D-0241), LANDED, Greybox saved.
- **HIS TEST (New Game):** the second toast says "Am I in a box?"; turn the light onto the core and grow: a monster
  runs out and drags the dart gun under the bed. Shrink, go under the bed as the toy, take the gun (it glints in your
  beam). The shelf switch, the light switch and the claw machine say "Not yet" until each of the four monsters has been
  knocked out once by a dart ("n of 4"); a beam stuns them; they get up after 5 s and never calm. Then the room opens:
  lights, claw, the little door.
- **Faults to watch:** an empty-handed snatch; the view stuck after the snatch; a monster frozen in the room lights; the
  gate opening on punches; a dart pressing the shelf switch while shut; the star lamp's sweep stunning nothing (measured:
  the bed hides the cave from it).
- **Open, his call:** the lamp's place (low by the bed's mouth?) or a sweep through the bed; monster damage (push only).
- Also tonight: the pixel HUD and menus mockup (artifact "SHIFT pixel HUD and menus", 6 boards; the build is next after
  his OK); the Remotion project paused at `~/dev/shiftjam-trailer` (STATE.md); his demo reel is next.

## 25 Nov 2026 22:0x — THE BACKYARD (D-0239) AND THE BREAKABLE GATE (D-0240), LANDED HEADLESS, Greybox saved.
- **HIS TEST:**
  - As the toy, reach the end window's sill: the glass fades. Walk out onto the ledge, take the spare paper plane and
    glide down to the lawn.
  - The reed maze at toy size, the pond's log, the flowerbed's lost teddy (a gold star), then slip between the back
    wall's slats into the strip past it: the end card and the balloons.
  - Grow at the core by the back wall, then punch or kick the gate in the arch as the kid: it bursts into pieces; walk
    through. Step well away and wait 30 s: its slats fly back in.
- **Faults to watch:** the glass not fading, or invisible glass; the toy stuck on the step or the ramp; a reset on
  landing; a way round the maze; a reset while on the log; an invisible slab at the back wall; the kid getting over or
  through the wall before he breaks the gate; white or pink pieces; black squares round leaves; the gate building
  itself back round a player.
- **Open, his call:** the little-planet view from the sill (flat for now; bend the garden and unroll it as you step
  out?); the lawn reads mustard-yellow under the new warm sun; the kid cannot fit through the window (kept: he grows at
  the garden's core); SICS pieces placed by hand keep the pack's broken shaders until a swap menu exists.
- Landing: four hidden low-priority batch runs (about 2.5 min each); the maker's fixes are listed in D-0239.

## 25 Nov 2026 20:0x — THE BEDROOM WINDOW IN A REAL OPENING (D-0237), AIMING THE CLAW (D-0238).
- **HIS TEST:**
  - The bedroom: the window sits in the north wall with the outdoors behind its glass, the blind hanging over it.
  - The claw machine: while steering, a dashed line drops from the claw to a ring under it. The ring is white over
    the floor, amber over a prize too far off its middle, and green when a drop can take it. Grabs should come far
    more often (the reach went to 0.17).
- **Faults to watch:** a gap or seam at the window wall's edges; the ring sinking into a prize or floating high; a
  green ring that misses, or an amber one that grabs (they work from the same numbers, so either is a bug).
- **Next, his call:** the goal (his "get outside OR to the first floor"), then the rest of BACKLOG's 25 Nov list.

## 25 Nov 2026 19:5x — FIXES FROM HIS 19:20 PLAY: THE CLOTH BUILDS, THE CLAW COMES DOWN BY THE SIDES.
- **HIS TEST:** the console shows 12 "[Cloth D-0233] ... built in t s" lines and no "stays still"; the bedroom's blind
  cord and the fort flags move. At the claw machine, a drop near the left or right side comes down.
- **Waiting on him:** what "my flashlight broke on fall" looked like (his 19:20 play, the reset at 6:49; nothing in the
  play log records the flashlight); the claw's aiming (a landing ring, a looser reach, a higher view); the bedroom
  window sunk 3.7 inside its wall (the kit's window-hole wall as the fix); his new ideas (BACKLOG top: the backyard
  ending, the Raceway and Colour Corner joined into one house, monster rarities, the HUD's context).

## 25 Nov 2026 19:1x — MAGICA CLOTH (D-0233) LANDED (his "2": the flags plus the blinds), Greybox saved.
- **HIS TEST:**
  - Press Play: the console shows 12 "[Cloth D-0233] ... built in t s" lines (10 blinds, 2 flags).
  - The bedroom: a folded blind high on the north wall, its pull cord hanging beside the sill and swaying a little.
    Walk the kid past it: the cord swings away and back. Jump the toy through it, and shoot it: it swings.
  - The fort flags (the playroom's, the Tan Splinter's) ripple; the kid's feet and darts push them.
  - First person: the same pushes.
- **Faults to watch:**
  - a blind inside a wall or floating off it (the R6 one has a 2.6 gap behind its brackets, known);
  - a cord dead still, stretching or flying off, or swinging in slow motion (then set Units Per Metre to 1 and tell me);
  - the slats moving; a flag hanging straight down or peeling off its pole;
  - a long freeze at start.

## 25 Nov 2026 18:3x — THE CLAW MACHINE YOU CAN PLAY (D-0229) LANDED, Greybox saved. CLOTH HELD FOR HIS CALL.
- **HIS TEST:**
  - As the kid at the machine's front: "E Play". The view swings to the glass; WASD or the stick steers; E or Space
    drops; Esc gives up; after 20 s it drops by itself.
  - A win: the prize goes to the chute, the flap opens, it rolls out, a toast names it, and the first win gives the gold
    star "Claw champ". Try it in first person too. The toy gets no prompt.
- **Faults to watch:** the camera in a wall or the case cut off; the claw going through a prize or the floor; a prize
  floating after a miss; the prize falling visibly through the cabinet; the pause menu opening on Esc.
- **Cloth (D-0233) is staged, NOT landed:** the Playroom "curtain" turned out to be a raised blind whose only moving part
  is its pull cord. His call: flags only (recommended), flags and the blinds, or flags and script-made drapes.

## 25 Nov 2026 17:3x — GRABBIT PART 2 (D-0236) LANDED, Greybox saved. WAVE 2 BUILDING.
- **HIS TEST:**
  - Under the bed with the flashlight: lost toys in the far half (alphabet blocks, toppled chess pieces, a gamepad, a
    car, a log train). Hide behind a block: a monster loses sight of you.
  - The claw machine: the prizes lie tumbled at angles on the case floor, none floating or through the glass.
- **Faults to watch:** a toy floating or sunk into the floor; a monster stuck on a block; the train's wheels turning.
- **Building now (wave 2, his "proceed" with the one-run-a-window rule knowingly overridden):** the playable claw
  machine (D-0229) and Magica Cloth curtains and flags (D-0233).

## 25 Nov 2026 17:2x — FIRST-PERSON FIXES (D-0234 invisible body, D-0235 reach), MONSTERS REWORK (D-0228), ARTIFICER (D-0230) LANDED, Greybox saved.
- **HIS TEST, first person:**
  - As the kid in a tight spot with a gun out, go into first person and back: the body shows.
  - In first person, E works on the exit switch, cores and pickups by your feet without exact aiming; the words under
    the dot say what E will do.
- **HIS TEST, monsters:** type `bedroom reset` in the console first (` then type it). Your slot has the star lamp on, so
  without it they are sleepy.
  - In the dark as the toy: a monster stares, a "!" pops, a squeak, red eyes and glow. It chases, then rears back about
    half a second before the bump; step away to dodge.
  - The flashlight: it runs, and after a second of beam it wobbles, dizzy (green).
  - Two darts, or one while dizzy, knock it down for the visit. All four down: the gold star "Monsters under the bed".
  - The star lamp makes them sleepy (awake, slow). The wall switch freezes them into toys that tip over when hit.
- **HIS TEST, Artificer:**
  - Start the game: the title flies together (any key skips), then the menu.
  - Fall or reset: the toy bursts, the shift warp sweeps to the checkpoint, the pieces fly back, then you move
    (about 2.3 s).
  - Find a Flat Zone letter: it bursts.
- **Faults to watch:**
  - the title's pieces looking like flat tiles and thin strips instead of cubes (it can build real cubes instead);
  - a monster in the way to the flashlight, T-poses, the wind-up looking like a freeze;
  - the reset feeling slow (BuildFx numbers, or Rebuild On off);
  - a body still invisible after first person.
- **Next:** wave 2, Magica Cloth curtains and flags (D-0233) and the playable claw machine (D-0229); both briefs are
  ready. Then Grabbit's clutter under the bed and the prize heap.

## 25 Nov 2026 16:3x — MENU ICONS (D-0226), INSTANT SHOTS BY DEFAULT (D-0227), THE SWITCH'S CAMERA TURN IN FIRST PERSON (D-0231), GRABBIT TOY SHAPES (D-0232) LANDED, Greybox saved.
- **HIS TEST:**
  - Menus: icons on the title and pause slabs, the Sticker Chart heading, the Move / Select / Back prompt bar (keys or pad).
  - Options > Shots: "Instant" (the new default) or "Foam darts". The Stadium stays Instant for everyone.
  - First person: the shelf switch turns the camera to the small door opening, as it does in third person.
  - Playroom: shove the cars, the skateboard and the dumbbell, roll the two balls, bowl the skittles. They should roll
    and tip like their shapes (the balls smoothly, the dumbbell on its weights).
- **Faults to watch:** a skittle tipping over on its own at the start; a toy sinking or hopping when play starts; a
  toy the toy can't shove any more.
- **Building now (wave 1):** the monsters rework (D-0228: readable, alive, beatable, a new star) and Artificer (D-0230:
  the title builds itself, the toy rebuilds itself at a reset). Then wave 2: Magica Cloth 2 and the playable claw
  machine (D-0229).
- **Grabbit, after wave 1 lands:** clutter dropped under the bed (cover in the monsters' cave), and the claw prizes
  tumbled into a heap. These wait because the monsters' maker re-places the cave monsters and the prizes.

## 25 Nov 2026 15:2x — THE STICKER CHART (D-0224) LANDED, Greybox saved. HIS IMPORTS MADE SAFE (D-0225).
- **HIS TEST:** New Game: the card slides in after the opening (goal, step, "0 / 1 Bedroom", "Tab: Sticker Chart"), then
  hides after 5 s. Hold Tab: the chart (the Bedroom row open, the rest "???"). The hallway: its arrival card and the card
  with "0 / 2 Hallway"; the chart's Hallway row opens. A star: the card pops and hides. Esc: the "Sticker Chart" slab
  above Resume; Esc / B back. Title: each slot ends with "n / 10 stars". Continue keeps visited zones; New Game resets.
- **HIS CALL:** the pad's peek. D-pad up is the flashlight (hold) and next ammo (tap), so a pad opens the chart from the
  pause menu; ObjectiveSet > Pad Peek turns D-pad up on anyway (the light then comes on in a long peek).
- **Imports (D-0225):** the new packs are git-ignored; Grabbit's licence key is stripped from commits by the junglekey
  filter and blocked by a local pre-commit hook; DOTween Pro's missing-asset add-ons are off (Unity compiles again).
  C: 6.2 GB free.
- **Next build:** the menu and button icons (his "proceed"): at-icons (MIT) and Kenney Input Prompts (CC0) from his
  Asset Library, in his pixel menu mockup's style.

## 25 Nov 2026 14:4x — HELPERS + DOWNSTAIRS FIX (D-0221), MONSTERS UNDER THE BED (D-0222), CLAW MACHINE PRIZES (D-0223), LANDED, Greybox saved.
- **HIS TEST, bedroom:** New Game, walk from the toy box toward the bed: warm blinking eye glints under it. Step toward
  one: it creeps at you and bumps you back with a hop (no damage). Grab the flashlight (L) and shine it at one: a squeak,
  it runs to the back and cowers, comes home 3 s after. Two darts knock one down; it gets up after 5 s. The wall switch
  (as the kid) or the star lamp: every monster freezes, eyes out. The claw machine: 7 mini monsters idling in the glass,
  frozen once the room is lit. Faults to watch: a monster in the way to the flashlight, the toy flung far, T-poses,
  glints off the faces, prizes poking through the glass.
- **HIS TEST, helpers:** the THE HALLWAY card through the little door (once per slot); F with no charge names the nearest
  core ("on the desk", "in the army fort"); F in the hallway with charge: "The hallway's tall end has room."; a gold "!"
  over Gap, Pit and Dab until E, then the step line; 45 s idle: the goal card swells and a Tip repeats the step. Glide
  down from the hallway's pit: THE LIVING ROOM card, a warm light and an ammo crate at the landing, then rout the Tan
  Splinter ("9 to go"...) for the gold star.
- **Words:** every card, refusal and step line is a placeholder on Resources/ObjectiveSet for him to rewrite.
- **Still open for him:** the claw machine's own lamps glowing in the dark room; deleting the 7 unused Dungeon Mason
  packs (C: at 7.7 GB free; needs his explicit "delete"); enemies hurting the toy in the house (still off).

## 25 Nov 2026 13:5x — THE OBJECTIVE LAYER (D-0220) LANDED, Greybox saved. DUNGEON MASON PACKS IN (git-ignored).
- **HIS TEST (objectives):** New Game: the card top left ("BACK ON THE WINDOW SILL", a tick box and the current step, a
  gold star with 0 / 10); after the wake-up line, the second line "I need to get back up on that window sill."; wake the
  box core: the step ticks and the next slides in; light the bedroom (wall switch or star lamp): a gold star toast, the
  charge fills, the counter pops; the hallway Flat Zone: the card slides under the S-H-I-F-T strip; Esc hides it;
  Continue keeps steps and stars, New Game clears them; the end card shows "n of 10 gold stars". All words are his to
  rewrite on Resources/ObjectiveSet.
- **Dungeon Mason (his import, 25 Nov):** 20 free packs moved from the Assets root into `Assets/_Imports/DungeonMason/`
  (git-ignored; 1.87 GB on C:), no scripts in any of them, project settings untouched; 99 Built-in materials converted
  to URP Lit with URP's own converter. Still pink: the Polyart Wizard's 4 tint-shader materials (its URP version is the
  zip in `WizardPBR/SRP/`). Not placed anywhere in the game yet.
- **Still waiting on him:** the D-0216..D-0219 test list below, the claw machine's glow in the dark, enemies hurting the
  toy in the house (still off). **Next build:** D-0221 (helpers + the downstairs fix: ammo for the Tan Splinter star).

## 25 Nov 2026 13:2x — 2D AIM (D-0216), ONTO THE LANE AT ONCE (D-0217), THE STAR LAMP (D-0218), THE CLAW MACHINE (D-0219), LANDED, Greybox saved.
- **HIS TEST, hallway zone:** (1) flashlight on, move the mouse round the toy: the beam follows the cursor up, down,
  left, right; the toy turns to the cursor's side through facing the camera; a small reticle on the cursor; wake a
  sleeping core in 2D. (2) Draw the pistol in the zone (guns now stay out): darts fly toward the cursor; punches and
  kicks still work. (3) A pad: the right stick aims. (4) Leave the zone: the cursor locks and hides at once, mouse look
  works without a click; Esc inside: the pause menu as always, the cursor free again after Resume. (5) New slot, walk in
  beside the rift behind the books: drawn onto the lane in about half a second or popped onto a book top, never stuck.
- **HIS TEST, dark bedroom:** (6) the violet breathing glow on the bedside lamp; shine the flashlight on its dome for
  half a second (from the bed's top, or as the kid): a chime, stars rise over 2 s and turn, the room lifts to soft
  starlight; Continue and a respawn: awake; New Game: asleep; the wall switch after: the stars fade to a third. (7) The
  claw machine in the north half: solid, steals no keys, no HUD, camera or sound.
- **Look for:** stars glaring near the lamp (each spot 4000: NightLamp/StarProjector/Stars); the claw machine's lamps
  glowing at full brightness in the dark room (emission is not dimmed by a Dark Zone).
- **WAITING ON HIM:** the claw machine's glow in the dark (dark until the lights come on, always lit, or never lit);
  enemies hurting the toy in the house (still off). (The Dungeon Mason packs: in, see the entry above.)
- **Pushed:** origin/main = e0a8ebd. Everything after it is local.

## 25 Nov 2026 12:4x — THE DARK BEDROOM (D-0214) + THE HALLWAY'S DARK STRETCH AS A TEST (D-0215), LANDED, Greybox saved. Pixel Look ON (his).
- **HIS TEST:** New Game in the dark (beam, door glow, moonlight, the box core breathing and humming, a soft light on
  the toy); beam on the core, grow, the room stays dark; the warm switch glow beside the big door ("Lights", kid only);
  the lamps rise over 2.5 s and stay on; Continue keeps them on, New Game is dark again. Hallway: with the bed's flashlight
  the x 98 sign is hidden; the x 162 core has no hint until 20 s near it; a second sleeping orb past the bridge.
- **For his ear and eye:** the hum (Star_Light_Glow_Loop at 0.5), the moonlight and the toy's glow numbers, the lights-on
  sound (the switch's click only).

## 25 Nov 2026 12:4x — FLAT ZONES OPTIONAL AFTER THE FIRST RUN + LINKED RIFTS + A 3D ROUTE (D-0212), THE WAKE-UP LINE (D-0213), FIXES FROM HIS 12:26 PLAY. Local, not pushed.
- **His 12:26 play:** the mandatory first run and the exit worked; the link back carried him from x 85 to x -27; then
  the landing faced the hop's drop, he fell, grew during the reset and was put back as a kid onto the hallway's roof. Fixed:
  landing 11 past the rift (x -35), no shifting during a reset's black cut, no first person inside a Flat Zone.
- **HIS TEST NEXT:** the link back (lands past the hop, facing home); first person refused in the flat run (a toast);
  walking past beside the pixel rift on a done slot (3D through the stretch: books, box, the new steps, the ruler).
  Still unanswered by him: did the wake-up line show; were the letters hidden until the flat run; the pixel look.
- **Greybox has HIS unsaved changes** from his play (likely the Pixel Look tick): not saved by me.
- **Building now:** the dark bedroom (D-0214) and the hallway's dark stretch as a no-sign test (D-0215), staged.

## 25 Nov 2026 09:5x — MUSIC IN (D-0211), all from his bought ithappy Playroom pack.
- **HIS LISTEN, in order:** (1) the title: Toy Room Menu Music rises over 2.5 s; (2) Continue: it crossfades into
  Calm Adventure; (3) Back to Title, then New Game: the menu track fades, the opening has no music, Calm Adventure
  starts after it; (4) the playroom reveal (a slot that has not seen it): the house track sinks as the Secret Garden
  swell rises, and comes back after from where it stopped; (5) a pause: all sound stops and comes back; (6) each
  sandbox from the title: Workshop Toy Box, Raceway Treasure Hunt Time, Colours Happy Day; (7) the Stadium: silent.
- **Tuning:** CourseSounds > Music Volume / Title Music Volume / Music In, Out, Dip; a sandbox's Course Audio > Music
  Volume. An empty clip or a volume of 0 = silence there.
- **Fresh checkout:** run Shift Jam > Audio > Music Import Settings (the clips' .meta files are git-ignored).

## 25 Nov 2026 09:1x — SOUND PASS 2 IN (D-0210). Music: from his bought packs only (his word, 25 Nov).
- **HIS LISTEN:** a checkpoint, a refused door / can't-use, the goal and end choice, a door opening; a Stadium race
  (start, a gate, a lap, a missed gate, the finish); a jump pad and a car launch; a Nitro Star, a Repair Heart, a Shield
  Ring (on, a blocked hit, its end); a Car Cannon's fuse. Too loud / quiet: the clip's volume (course cues) or the
  copy in `Assets/_Imports/ShiftJamMix/` (made with ffmpeg from the pack file).
- **Music:** done, D-0211 (the block above).

## 25 Nov 2026 00:0x — S-H-I-F-T LETTERS IN THE HALLWAY (D-0208) + THE PIXEL LOOK, OFF (D-0209). Landed in a hidden batch run, Greybox SAVED.
- **HIS PLAYTEST (hallway):** the strip top left on the way in; S: jump from the fifth book; H, I, F: swing the ropes
  (30 degrees reaches them); T: the sprint jump over the gap; all five: "S-H-I-F-T!" and a charge; a respawn and a
  Continue: found letters stay ghosts. Then tick **Pixel Look** on FlatZone_Hall and run it again: too crunchy / not
  enough is FlatView > Pixel Rows (224) and Palette Strength.
- **WAITING ON HIM:** the second sound pass (audition folder `%TEMP%\shiftjam-stage\sound-audition\pass2`: 18
  folders, "proceed" = the a's, folder 18 the opening's spark only on his word), the music question, which Flat Zone
  spot next (survey: wardrobe tower first), his own rifts.
- **Pushed:** origin/main = e0a8ebd (24 Nov 23:3x). Everything after it is local.

## 24 Nov 2026 23:1x — PORTALS IN AND OUT OF THE FLAT ZONE (D-0203), PAUSE / OPTIONS / PARTIES IN THE NEW MENU STYLE (D-0204), NEW SOUNDS (D-0202). Checked without Play.
- **🔴 GREYBOX IS MARKED CHANGED AND UNSAVED:** FlatZone_Hall (with its two portals and the fill light) was placed again
  in his open scene. Ctrl+S keeps it; without saving, run **Shift Jam > Flat > Land Hallway Scroller** again.
- **HIS PLAYTEST:** (1) the hallway: the pink portal ahead of the book stairs, the warp and the big card as you run
  through, the toy bigger in the side-on view, the far wall lit, the cyan portal at the end seen from the side, run
  into it: warp, "BACK TO 3D", camera back behind; (2) Esc in the house: the pause menu as slabs; Options from there
  and from the title (values step left / right); Online > Parties; (3) the title: darts fall off the letters, the
  guns in cyan and magenta; (4) the sounds everywhere (D-0202): too loud / too soft / wrong, by name.
- **THE RIFTS ARE IN (D-0207), Claude's stand-ins:** the way in is a pixel rift (64 x 128, 16 frames) at the foot of the
  book stairs; the way out is a 3D crystal rift at the end, facing the side camera. His own versions later: see D-0207
  for the files to draw over and the menu items to run. Mock-ups: https://claude.ai/artifact/Exk6A2hcnCoZMrnr2chswk
- **WHERE NEXT FOR FLAT ZONES (a survey of the course, read from the builders' code; nothing built):**
  1. **The wardrobe tower (R5)**, a vertical climb inside the wardrobe (x 382.5..577.5, z -760..-640, floor 0,
     ceiling 170; Shelf_40 at (480,39,-670)): the 3D climb failed on depth (the pillow 'fell short every time',
     D-0081); side-on the only drift is along the lane. Medium. Risk: dark until the torch is on.
  2. **The hallway's second stretch (R3)**: the pencil bridge and the pin hop (same lane z -150, same south wall):
     the pins become jump timing. Small. Risks: the pins' hazard box is taller than the pin drawn; the Dart Line's
     way up from downstairs runs through it.
  3. **The paper plane's ring run (R4)**: off the desk, into the fan's column, side-on through the three rings (a
     zone turned 68 degrees down the ring line). Small, nothing to build. Risk: the zip line crosses the ring plane.
  4. **The drop into the living room**: a two-storey falling glide. Large (a void between storeys).
  - The survey's pick for the next zone: the wardrobe tower. The best place for his pixel rift: across the lane at
    x 168 before the pencil bridge, where the game first says no to a shift ("Too low in here").

## 24 Nov 2026 22:1x — PAINT BALL AMMO ON THE TITLE MENU (D-0201). In his editor, checked without Play.
- **IN:** T (pad: D-pad up) swaps the menu guns between darts and paint balls; a paint ball leaves a splat on the
  button it hits (under the caption, riding the slab) or on the wall; a title letter takes a cast of the colour.
- **HIS PLAYTEST (title):** (1) T: the hint changes; (2) shoot a button with paint: a small coloured ball, a splat on
  the button, the caption readable over it, and it still chooses; (3) Shift with splats on: they stay on their
  buttons; (4) a ball into empty space: the splat as bright as on a button (if it looks dark, tell me); (5) paint a
  title letter: it tints and fades back; (6) the LMG with paint: a spray, the oldest fading; change page; (7) the
  sounds. Off switches: empty `MenuDarts > Ammo` on `Resources/Titles/TitleMenuModel.prefab` (darts only);
  `MenuTitle > Cast` 0 (no tint on the letters).
- **🔴 STILL: Greybox holds `FlatZone_Hall` UNSAVED** (see the entry below): Ctrl+S keeps it.
- **NEXT:** his play of the title (letters, sounds, darts, paint) and of the hallway; cuts B and C of the Flat Zone
  only on his word after he has played A.

## 24 Nov 2026 21:5x — FLAT ZONE CUT A IS IN (D-0198 update): the hallway plays side-on. In his editor, checked without Play.
- **🔴 GREYBOX IS MARKED CHANGED AND NOT SAVED:** `FlatZone_Hall` was placed at the top level of his OPEN scene by
  **Shift Jam > Flat > Land Hallway Scroller**. Ctrl+S keeps it; closing without saving drops it (run the menu item
  again to bring it back). Off switch: untick `FlatZone_Hall`.
- **What it does:** from just past the hop (x -24) to the pennant (x 81) the camera swings out through the south wall
  to side-on, the wall is cut away, the toy keeps to the lane (A / D only), a card says "FLAT SHIFT"; tag the paper
  pennant on the pencil: it swings round, goes cyan, "BACK TO 3D", and the camera comes back behind the toy.
- **HIS PLAYTEST, in order (the faults each would show are in the builder's notes, copied to DECISIONS):** (1) walk in
  holding W: does the toy keep running as the camera swings; (2) let go, then A / D run, W / S do nothing; (3) jump,
  roll, sprint; (4) the book stairs to the box top; (5) the four ropes side-on; (6) fall in the sprint gap on
  purpose: back at the checkpoint, still side-on; (7) sprint the gap and tag the pennant; (8) Esc inside, V inside,
  X (a gun) inside, walk back in from the east; (9) untick the zone: the hallway as before; (10) F12 on anything odd.
- **Tune:** `Resources/FlatView` (frame height, lens, lead, blend, lane snap, keep stick) and the fields on
  `FlatZone_Hall` (the box, the rail's ends, floor and ceiling, the two texts). A re-run of the menu item puts the
  builder's numbers back on the zone (the two texts are carried over).
- **RUNNING NOW:** one builder on paintball ammo for the title menu (his "proceed" at 21:4x; workflow
  wf_c149237e-113), staged in `%TEMP%\shiftjam-stage\menu-paint` (BRIEF.md + NOTES.md); nothing of it in the project.
- **NEXT:** his play of the title (letters, sounds, darts) and of the hallway; land the paint when its builder is
  done; cuts B and C of the Flat Zone only on his word after he has played A.

## 24 Nov 2026 21:3x — THE TITLE IS FIVE TOY LETTERS (D-0200, playable menu step 4). In his editor, checked without Play.
- **IN:** `UI/MenuTitle.cs` (S, H, I, F, T as solid letters on the menu model: brush, pull, shoot them; a hit flashes a
  letter and a hard one changes its colour set), four hue-turned colour sets in `Art/Title/Sets/`, the letters' shapes
  in `Art/Title/Letters/`, five optional menu sounds (picked by file name), and the dart guns from 19:4x.
- **HE PLAYED the dart guns at 19:53** (1:30, 0 errors, got through the title). No word yet on how they feel.
- **HIS PLAYTEST (title):** (1) is the title there, the right colours, animated as before? (2) Shift: do the letters get
  sides and lean with the rest? (3) sweep the mouse over them, drag one, shoot one: does it wobble, flash, change
  colour? (4) the sounds: a boing on let-go, a chime on Shift, a page turn, a squeak on a letter: too much, too loud,
  wrong? (5) the dart: its size, where it leaves the gun, the pistol without its glass sight.
- **IF THE LETTERS LOOK WRONG:** remove the `MenuTitle` component from `Resources/Titles/TitleMenuModel.prefab` and the
  flat title is back. If the whole menu misbehaves: rename that prefab and the title draws itself the old way.
- **To change things:** a colour set = repaint `Art/Title/Sets/title_set_N.png` (never overwritten); sounds, flash,
  thresholds = on the prefab; the lettering itself redrawn = measure its columns again in `Debug/MenuPieces.cs` and
  run **Shift Jam > Menu > Build Title Menu Model**.
- **RUNNING NOW:** one builder on Flat Zone cut A (workflow wf_33e59908-90d), staged in
  `%TEMP%\shiftjam-stage\flat-cutA` (BRIEF.md + NOTES.md), nothing of it in the project yet.
- **NEXT:** land Flat Zone cut A when its builder is done (its builder script into Greybox, he plays); his word on
  the menu; cuts B (letters to collect) and C (pixel look) only after he has played A.

## 24 Nov 2026 19:4x — CHECKPOINT AT THE USAGE LIMIT. The dart guns are IN (D-0199 step 3); two builders were cut mid-work.
- **IN, compiled in his editor:** the dart blaster and the dart LMG on the title menu (`UI/MenuDarts.cs`,
  maker `Debug/MenuPieces.cs`, menu **Shift Jam > Menu > Build Title Menu Model**, run once: it added the two guns, the
  dart `Prefabs/Menu/MenuDart.prefab` and their sounds to `Resources/Titles/TitleMenuModel.prefab`). Read back in the
  editor: Pistol1 and MG1 both have their barrel along +Z, 3 firing and 3 landing sounds each.
- **Three fixes landed AFTER that read-back, compiled outside only (the editor compiles them at its next refresh):** the
  dart is drawn at 0.45 of its size (it was nearly as long as the pistol), darts leave from the front of the barrel, and
  a gun's see-through parts (glass, the sight's picture) are left out. The prefab's Dart Size and Sink were set by
  hand in the file (0.45 and 0.015).
- **HIS PLAYTEST (title):** click a button: a dart flies and chooses it; click the wall; hold and pull still stretches;
  G or right mouse swaps to the LMG (hold to spray, it chooses nothing); Shift for 3D; arrows / pad. If the menu
  misbehaves: rename `Resources/Titles/TitleMenuModel.prefab` and the title draws itself the old way.
- **CUT MID-WORK (workflow wf_6d4b87ad-b8c, two builders, nothing of theirs is in the project):** their folders are
  `%TEMP%\shiftjam-stage\menu-step4` (the title as five toy letters + the menu's sounds) and
  `%TEMP%\shiftjam-stage\flat-cutA` (Flat Zone cut A). Each holds `BRIEF.md` (the whole task) and the builder's
  `NOTES.md` and files so far. To go on: read NOTES.md, finish by hand or start ONE fresh builder told to continue from
  its folder. The menu builder's base was `shiftjam-stage\menu-step3`; the three fixes above are NOT in it:
  `diff -u menu-step3/X.cs <project>/X.cs | patch` onto its `MenuModel.cs` and `MenuDarts.cs` before landing.
- **NEXT:** his word on the dart guns > land step 4 > Flat Zone cut A (land, run its builder in Greybox, he plays).

## 24 Nov 2026 19:2x — PARKED FOR HIS PLAYTEST. The project compiles in his editor. Two things are half-way:
- **Flat Zones (D-0198), the Unity AI assistant's build, stopped when its credits ran out.** The lock on the player and
  the rail camera are in and do nothing yet; `Flat/FlatZone.cs` is held out of the build (`#if FLAT_ZONE_WIP`, read its
  first lines); letters, flagpole, pixel pass and the hallway builder are not started. Plan:
  `Assets/Plans/flat-zone-hallway-scroller.md`. Nothing of it is in a scene.
- **The playable menu (D-0199):** step 2 (springy slabs, the pull, the brush) is IN; step 3 (dart guns) is
  written and waits in `docs/parked/menu-step3/` (how to land it: DECISIONS D-0199); step 4 (the title as letters) is
  designed only.
- **HIS PLAYTEST NOW:** the title: Shift for 3D; sweep the mouse fast over the buttons; press a button and drag away,
  let go; click still chooses; arrows / pad. Then the house as usual: the player, the ropes and the camera were
  touched by the Flat Zone work (guarded), so walking, a rope swing and getting out of a car are worth
  a minute each.
- **IF THE MENU MISBEHAVES:** `git revert` the step 2 commit, or rename `Resources/Titles/TitleMenuModel.prefab` and the
  title draws itself the old way.
- **NEXT:** his word on step 2 > land step 3 > write step 4 > sounds. Flat Zones: finish `FlatZone.cs` first.

## 24 Nov 2026 19:1x — THE PLAYABLE MENU, STEP 1 (D-0197): ONE COLUMN ON PAGES + THE SHIFT FROM 2D TO 3D. IN HIS EDITOR
- **Design settled by him on two mock-ups** (links in the session; sources `docs/menu/shift-playable-menu-mock.html`
  and `shift-menu-3d-mock.html`): click = a dart that chooses, hold and pull = stretch, G = a dart LMG that only
  plays, Shift = the menu goes from flat to 3D, the title's letters shift colours when hit.
- **Built (step 1):** the paged model and its prefab; Main page = Continue, New Game, Online, Playground, Options,
  Quit; Saves, Online and Playground one step in; captions drawn on the slabs; wide frames; Shift (or F, or the
  pad's north button) takes the menu from flat to deep and back.
- **HIS TO LOOK AT (Play from the title):** are the words on the slabs, the right way round and a good size; press
  Shift: does the menu keep its size while the depth appears, does it lean with the mouse; mouse over and arrows;
  New Game > the slots > Back; Online (the name field on its slab); Playground; Options and Parties over it; Esc.
- **KNOWN:** the title art does not lean with the 3D view yet (it becomes five letters in the scene in step 4).
- **NEXT (his order):** step 2 springy slabs and the grab; 3 darts and the two guns; 4 the title's letters; 6 sounds.

## 24 Nov 2026 18:2x — THE TITLE MENU WEARS THE BLENDER MODEL (D-0196): COMPILED BY UNITY, LAYOUT CHECKED IN BATCH
- **His "wire now, proceed".** `TitleMenu` now lays its buttons and text over the model's slabs, drawn by a camera
  of their own over the live room. Same actions and words. The old code-drawn menu is the fallback (delete
  `Resources/Titles/TitleMenuModel.prefab` to get it back).
- **HIS TO LOOK AT (Play from the title):** do the slabs sit under the words; the mouse over a button, the arrow
  keys and the stick (one bright, slightly larger slab at a time); Continue dim with an empty slot and plain with a
  save; the pink frame on the slot in use; Options and Parties open and come back; the title art, now half its old
  size (the model leaves it 600 by 280).
- **18:19 SEEN IN PLAY (his "launch for me": I opened the editor and started Play; a capture of his screen,
  `docs/stills/menu_model_in_play_1819.png`):** the slabs are drawn over the dimmed room and sit under the game's own
  words; Continue is dim with the slot empty; Slot 1 has the pink frame; the button under the mouse (Online) is
  bright with the cyan frame; the title, the name field, the hint and the version are in their places. NOT seen:
  the arrow keys and the stick, Options and Parties over it, a narrow window, his verdict.
- **For the next export (ChatGPT):** every control in its PLAIN look (Continue came with a black face; worked round
  with `MenuModel > Drawn Like`); frames thick enough to read (now 1 to 2 pixels); icons if wanted. Same names: no
  code change.
- Stills: `docs/stills/menu_model_unity_camera.png` (Unity's menu camera), `menu_model_caption_preview.png` (the
  same with my stand-in captions drawn on: NOT the game's text).

## 24 Nov 2026 18:0x — THE BLENDER MENU MODEL IS IN (ChatGPT's, from my handoff prompt): CHECKED, NOT WIRED
- **Delivered 17:55:** `Assets/_Game/Art/Menu/Exports/ShiftJam_Menu.fbx` + `Reports/ShiftJam_Menu_Handoff.md` and
  `_Manifest.json` (its source `C:\ShiftJamMenu\menu.blend` is outside the repo and outside Dev).
- **Checked by me:** the hash matches the report; the only path inside the FBX is the neutral one; all 41 named
  objects are there (12 controls, each with a `_Frame` child and a `Label_` empty, 4 anchors, `Menu_Root`); six
  flat-colour materials; no animation, no textures. Rendered from the front: `docs/stills/menu_model_front_render.png`.
- **What it is:** twelve flat slabs with cut corners and a hairline frame, laid out at 1 m = 600 reference pixels. No
  icons, no thick pixel frames, no backdrop: the skeleton of his mock-up, not its look. The frame is about 1 to 2
  pixels wide at 1080p: too thin to carry the selected state for a gamepad on its own.
- **Small things:** the report gives the FBX's place as `Art/Menu/` (it is in `Art/Menu/Exports/`); it suggests the
  captions "Settings" and "Multiplayer" for Options and Online (his call; the game says Options and Online); the
  two report files sit inside `Assets` (they would go into the public repo as they are).
- **NOT DONE: the wiring.** Plan given, waiting for his word: TitleMenu keeps its actions and gets this model as its
  look (a menu camera over the room, live text and the real buttons laid over the slabs by name).
- Provenance for the itch page when it ships: the menu meshes were made by ChatGPT through Blender Python.

## 24 Nov 2026 17:3x — THE OTHER VERBS IN FIRST PERSON (D-0195): COMPILED BY UNITY
- **His words (17:2x):** "lets get all of those other verbs in as well". Built on D-0194 (Ride Player on):
  roll, punch, kick, block, hit reactions and the death clip in first person; the body drawn under the eye while a
  punch, a kick or a block lasts; E lets go of a heavy thing; E on a car leaves first person and gets in; a kid may
  pick the flashlight up. First person's hands with a prop in them keep the mouse (no punch, no kick, no roll).
- **HIS TO TRY (V, empty hands):** left mouse (punch: is the fist seen, does it land), right mouse (kick), Q held
  (block), the dodge key (roll: the view stays level), take a hit from a soldier (the stagger), fall to a death;
  with a prop in the hands: left mouse throws it and does not punch; E on the turntable from the floor then E again;
  E on a car; as a kid, E on the flashlight. F12 on anything odd.
- **STILL TO DO after his play:** retire the old first-person body (or keep it, his call); the machine gun and the
  grenade launcher; the two new guns in the house's armory corner.

## 24 Nov 2026 17:2x — FIRST PERSON ON THE PLAYER ITSELF, STEPS 1 AND 2 (D-0194): COMPILED BY UNITY. 🔴 IT IS ON
- **His "proceed" (17:1x).** Built: `FirstPersonSettings > Ride Player` (on by default): in first person the player's
  own motor and capsule stay on and move as in third person, the body facing wherever the eyes look; the old
  first-person body only stands in for the view and the hands. The rope and the glider accept first person.
- **🔴 Before a ship:** this is ON. To switch it off, untick `Data/FirstPersonSettings` >
  Ride Player (the old first person comes back exactly as it was).
- **HIS TO TRY (Greybox, toy size, V):** walk, strafe, sprint, crouch, jump; run into a rope (does it grab; what
  does the view do on it; Space lets go); jump off the bed's edge and press Space in the air (the paper plane);
  a gun out, aim, fire, reload while strafing (do the arms and the gun sit as before); E on a thing and carrying a
  prop; V back out anywhere, also on a rope; the Stadium online. Anything odd: F12.
- **Step 3's first half followed at 17:3x (D-0195, the entry above).** Left: retiring the old body.

## 24 Nov 2026 17:1x — THE DART RIFLE AND THE DART SNIPER (D-0193): BUILT, IN THE STADIUM. FIRST PERSON: HE PICKED THE BIG CHANGE, PLAN GIVEN
- **His words (17:0x):** "3, and yes, follow the logical plan for the rifle and sniper".
- **Built (Unity was closed: three hidden batch runs):** `Prefabs/Weapons/DartRifle` and `DartSniper`, their pickup
  stands, their pictures, the armory's list, the online player's weapon list (7), and the Stadium remade with a
  rifle stand in each lane by the ammo box and a sniper stand up on each far flank platform.
- **HIS TO TRY:** Stadium: take each; how the hands sit on them (the grip is measured, the fingers and the slide in
  the palm are guesses), the sniper's scope in first person (V, right mouse), the rifle's rate against the SMG's.
  In the house: drag `Prefabs/Pieces/Weapons/DartRiflePickup` or `DartSniperPickup` into the scene at the top level.
- **NOT DONE:** the machine gun and the grenade launcher; the two new stands in the house's armory corner.
- **FIRST PERSON (his pick: option 3, first person as a camera on the normal player, so ropes, the glider and the
  moves work in it).** Plan given, waiting for his "proceed": behind a switch in FirstPersonSettings (the old
  first-person body stays until the new one is played), in three steps: (1) the normal motor moves the player in
  first person and the view follows it; (2) the rope, the glider and the moves accept first person; (3) carrying
  and the hands, then the old body is retired. What changes in feel: first person moves like third person (the
  Half-Life-style speeding up and slowing down goes).

## 24 Nov 2026 16:5x — HIS "proceed": THE GRAB TRAP (D-0190), PICKUPS THAT TELL (D-0191), THE BOTS' FLOOR FOR BUILDS (D-0192). IN HIS EDITOR
- **Landed, compiled outside (editor + player) and in his editor (out of Play):**
  - **D-0190** no grab while standing on a thing ("Step off to grab it"); its collision comes back only once the
    grabber is clear. Checked on the real turntable out of Play at his logged places.
  - **D-0191** power-ups say what they gave ("+50 health") or why not ("Health is already full"); a weapon take
    says its name; pickups are in the play log. The play log also says whether the AMMO READ-OUT is on screen a
    second after a dart gun comes to hand (he does not see one; cause unknown).
  - **D-0192** `BotFloorMeshes`: 91 arena models set Read/Write so a built game can map the bots' floor; it runs
    before every build. Not tried in a build.
- **HIS TO TRY:** Greybox: stand on the turntable, E (refused), then from the floor (as before). Stadium match: walk
  through a heart at full health and hurt; take a weapon; then send or leave the play log: its "ammo read-out:"
  line says what the screen had. The Stadium load should log 0 read-access errors.
- **NOT DONE, from the same "proceed":** new weapons (assault rifle and sniper first, then the machine gun: rows in
  `Debug/WorkshopPieces.cs`, pickups, Stadium stands, the online weapon list, holds to check in stills).
- **NEW REPORT (his words, 16:4x):** "my FPS modes dont register some events, such as running into the ropes and
  grabbing them automatically or when jumping off a surface and activating the glider plane". Cause (read, not
  played): first person is its own body (`FirstPersonMode` parks the third-person player: motor and capsule off);
  the rope (`RopeRider`), the glider (`Glider`) and the special moves (`PlayerMoves`) all live on the parked player
  and test `GameMode.Play`. Nothing in first person can ride or glide. Needs his pick of how (plan given).

## 24 Nov 2026 16:4x — THE BOT MATCH IS PLAYED (his words below); FOUR THINGS FOUND, NOTHING FIXED YET (waiting for his "proceed")
- **His words (16:3x):** "i played bot match and it felt better! some of the pickups dont clearly register though,
  and i still dont see ammo tracking... plus theres only a few of the weapons in there". The match in the log is
  the 13:39 play (Stadium 2:49, D-0188): Blue 10, Orange 2 in 2:16, he held the shotgun, the knife and the SMG.
  So D-0182 and D-0188 are PLAYED. Earlier: "make sure i cant get stuck in the turntable wheel" (16:25 still).
- **Found, from the files (not fixed):**
  1. **The turntable trap.** E while standing ON a grabbable switches off its collision with the grabber: he fell
     through the wheel (log: height 2.3 to 2.5 on it, then 1.0 at 1.5 from its hub) and was inside it at let-go.
  2. **Pickups.** The power-ups (heart, shield ring, bomb, star) give one shared sound and vanish: no words, no
     number, no effect, no play-log line; one you cannot use (full health, full shield, most grenades, full charge)
     does nothing at all when walked through. The Stadium scene has NO `CourseAudio` (every other scene has one), so
     the weapon-taken sound and the other course sounds are silent there. Ammo boxes do show a toast.
  3. **Ammo.** `WeaponHud` draws "rounds / reserve" bottom left whenever a dart gun is out. He does not see it;
     why is NOT known (not seen on his screen; no still of a match with a gun out).
  4. **Weapons.** The game has five (pistol, SMG, shotgun, knife, foam finger) and the Stadium has all five. The
     weapons pack also has AR, MG, SR (sniper) and GL (grenade launcher) families: none is a weapon in the game.
- **🔴 ALSO IN THAT LOG: 42 "RuntimeNavMeshBuilder: Source mesh ... does not allow read access. This will work in
  playmode in the editor but not in player" errors as the Stadium loads.** `Bots/BotGround` maps the floor from the
  pack's collider meshes; in a BUILT game those pieces would be missing from the bots' floor. Not tried in a build.
- He also said ChatGPT is making the menu mock-ups in Blender (16:3x): the menu's look is not mine to touch.

## 24 Nov 2026 16:2x — HIS PIXEL TITLE IS ON THE TITLE MENU (D-0189). COMPILED IN HIS EDITOR, NOT COMMITTED
- **What he had made (13:35 to 15:34):** the lettering in Aseprite (`Dev\Art\pixel\shift_title`), recoloured pink to
  purple with a cyan rim and a light sweep (64 frames, `ShiftJamTitlePixelRiftCandySprite`), sliced in Unity with a
  new editor tool (`Assets/Editor/ShiftSpriteSheetSlicer.cs`, not mine, not committed), a clip, an Animator, and an
  object on the Greybox START card in place of its "Title" text (his scene change, saved 15:34, not committed).
- **What I did:** the title MENU now shows it (`TitleArt.Place` takes a prefab; `Resources/Titles/TitleMenuArt.prefab`
  made from his sheet and Animator); Animators on real time so the sweep runs while the menu holds the game; his
  three title files moved from the git-ignored `_Imports/ShiftJam/` to `Assets/_Game/Art/Title/`. The end card
  still shows his graffiti drawing.
- **HIS TO LOOK AT:** Play from the title. Size = the prefab's Width / Height (1200 x 560 now); the lettering sits
  higher and smaller than the drawing did, with about 210 px of air above Continue: say if it should be bigger or
  lower. The start card's own copy runs on normal time (fine there: the game is running).
- **16:19 he played with it in (play-20261124-161924):** his words after: "we replaced title menu artwork with the
  animated pixel art and we've audited the general architecture of the game itself for modular components" ("we" =
  he and Bezi, which he said is also working on the title menu). No verdict on size or height yet. The audit left no
  file in the project: its findings are not in these docs.
- **OPEN (his):** how the colours and the sweep were made, for the itch page's AI line (marked there); whether the
  start card should keep the title too; palettes for room titles (not built).

## 24 Nov 2026 13:37 — CHECKPOINT (the session hit its usage limit): BOTS HAVE BODIES (D-0187) AND A BRAIN (D-0188). COMPILED, STADIUM REBUILT, NOTHING PLAYED
- **Done and committed (local, not pushed):** funny soldiers with living bodies (D-0187, seen in stills on a test
  stand); `Bots/BotGround` (the floor mapped as a scene starts, checked on the Stadium); the bot brain
  (`Bots/BotBrain`, `BotPath`, `BotAim`, levels in `Resources/BotSkills.asset`: Easy, Normal, Hard; the host's **N**
  in warm-up goes to the next level); the Stadium scene rebuilt (13:36) with funny soldiers, brains and a BotGround.
- **NOT done:** no check of the rebuilt Stadium beyond the build's own log (no stills, no out-of-Play run of a
  brain: `BotBrain.Clock` is there for one); D-0188's entry in DECISIONS and the BotBrain / Bot Skills rows in
  ARCHITECTURE are not written; memory and the master doc are not updated.
- **Known fault to fix:** `Debug/BotPieces.MakeGround` makes its object with `ObjectFactory.CreateGameObject`, which
  marks the OPEN scene as changed: the rebuild then showed "Scene(s) Have Been Modified" in his editor and waited
  for a click (Greybox was not changed). The prefab exists now, so it does not happen again; in a fresh project it
  would. Make the object with `new GameObject` and `SceneManager.MoveGameObjectToScene` instead.
- **His to try:** title > Online, **M** in the Stadium (bots now walk, strafe, hunt, fall back); **N** in warm-up
  changes their level; the tally line each bot says at the end of a match is in the play log.
- **Still waiting:** characters stage 4 (the players' two body-sync faults): its design goes to him first.

## 24 Nov 2026 13:0x — A PIXEL TITLE IN THE ONION LETTERING'S STYLE: DESIGNED, HE DRAWS THE LETTERS. NOTHING IN THE GAME YET
- His ask: a new title in the style of the ONION lettering from his Aseprite onion piece (chunky 9-pixel letters, dark
  outline, a dithered gradient down each letter, a glow pulse). His picks: **the shift orb's colours for the title**
  (white > cyan > blue > purple, gold rim; option 7 on `docs/stills/title_pixel_mock_2.png`); the other palettes
  (teams, paint darts, inflatables, wooden toys, his title's pink and purple) **kept for rooms and sections later**;
  and **he draws S, H, I, F, T himself** (his choice over a script-drawn set).
- His file: `Dev\Art\pixel\shift_title\shift_title_75x35.aseprite` (outside this repo): five empty letter boxes,
  the orb palette, the ONION letters above as a stroke reference; he draws on `3 Letters`.
- **NOT BUILT:** the game side. Planned: the letter shapes from his picture, the colours from a list of palettes
  editable in the Inspector (so a room's card can use another palette), painted by `TitleArt` with crisp pixels and
  the pulse; his graffiti drawing stays on the end card. It waits for his saved letters, because what he draws
  (flat shapes or his own shading, the size) decides how the picture is read.
- When it lands: `docs/ITCH_PAGE.md` "Not AI" line must say the letters are his and the gradient, rim and pulse are
  code. Mock-ups (script-made, never to ship): `docs/stills/title_pixel_mock*.png|gif|py`, not committed.

## 24 Nov 2026 12:2x — HIS FIRST LOOK AT THE STADIUM (11:27); SINCE THEN: THE TITLE, THE GRENADE'S CHARGE, CHARACTERS STAGES 1 AND 2, A LEAK FIXED.
- **His play 11:27 (9:00; Stadium 1:36): NO MATCH WAS STARTED.** No match line in the Unity log, he was never moved to
  a base; the six knock-downs were the practice soldiers at their posts. His words after: "tdm is working", then
  "bot behavior definitely needs npolish, as well as our grenade throw, we should be able to increase distance of it
  thrown or reduce based on how long we hold iot", then (told the above) "proceed, and yes, their behaviour is
  pretty much non-existent".
- **Done since, each compiled clean in his open editor (out of Play), all local commits, not pushed:**
  - His updated title drawing is in (`Resources/Titles/title_shift_wide.png`, cut with `docs/tools/title_cut.py`).
  - Arriving in the Stadium now shows a toast, "Press M to start a team match"; the match's lines go to the play log.
  - **D-0184** the grenade is thrown as hard as G was held (tap = short lob, 0.9 s = further than before).
  - **D-0183** characters stage 1, the look system (`Scripts/Characters/`, FunnyBody prefab, the baked catalogue).
  - **D-0185** characters stage 2, house characters: Gap (by the gap), Pit (Raceway door), Dab (Colour Corner door)
    stand in Greybox; E talks to them. Placeholder names and lines.
  - **D-0186** stopping Play while online no longer leaves a NetworkManager and a NetSession in the open scene.
- **WAITING FOR HIS "proceed": THE BOT BEHAVIOUR PLAN** (given 12:0x): a bot brain for soldiers in a match: find their
  way (Unity's navigation, baked with the Stadium), go somewhere on purpose, fight on the move (strafe, bursts),
  chase and search, look after themselves when hurt, one difficulty setting; then the animated funny bodies (the
  characters' stage 3). I proposed doing it next, ahead of the players' body-sync fixes (stage 4).
- **HIS TO TRY:** hold G; the title; M in the Stadium (now with the toast); E on the three house characters.

## 24 Nov 2026 11:2x — CHECKPOINT: HIS "proceed with the funny characters plan" (11:1x). STAGE 1 (THE LOOK SYSTEM) IS BEING BUILT, NOTHING OF IT IN THE PROJECT YET
- His words: "these will be for bots, multiplayer characters, and for character npcs around th4e house", then
  "proceed with the funny characters plan". (Before it, away from the PC: "Im afk now, send me some stills": sent.)
- A hidden survey run settled what the file-only read could not (`%TEMP%\shiftjam-stage\chars\out`): all 543 parts
  swap cleanly onto the pack's one skeleton (bones and bind poses match after import); colour is a word in each
  part's name (Body has Blue and Orange: the two teams read at a glance); the game's own player clips sit well on
  these bodies; a swapped slot keeps the old part's culling box (must be set).
- THE PLAN, four stages, ONE builder at a time, each landed after my read and checked with stills from a hidden run
  (contract: `%TEMP%\shiftjam-stage\chars\CHARS_CONTRACT.md`):
  1. **The look system (D-0183; stage `chars1`; builder RUNNING since 11:1x, workflow `wf_69cc63a8-17e`):**
     `Scripts/Characters/` (catalogue of every part, a look = a part a slot rolled from a seed the same on every PC,
     rules, the body that wears it) + the editor builder `Debug/CharacterPieces.cs` (bakes
     `Resources/CharacterCatalog.asset`, makes `Prefabs/Characters/FunnyBody.prefab`).
  2. House characters: stand, idle, look at you, E = wave and say a line; the bare figure by the gap replaced.
  3. Bots wear them: a body under the toy soldier driven by the player's own animation controller, team colour by
     outfit (blue body and clothes, orange likewise), the same on every PC.
  4. Players: first the two faults the read found (a friend sees you in THEIR body choice; the network animator is
     bound to the Male body only). Funny bodies ON players wait for his call.
- IF A RUN DIES: its stage folder (`chars1`...) has `NOTES.md` and the staged files; nothing is in the project
  until I land it. Team deathmatch (D-0182) and the wider Stadium (D-0181) below are unchanged.

## 24 Nov 2026 05:0x — TEAM DEATHMATCH WITH BOTS IS BUILT AND IN THE SCENE (D-0182); THE STADIUM IS WIDER (D-0181).
- His words: "that stadium was feeling a bit small and cramped last i had played it, lets expand it then proceed
  with the TDM plan", and before it "lets get bots in". Both done; all local commits, NOT PUSHED (origin is still
  `9f2785a`, v18). His editor was closed the whole time; five short hidden Unity runs (about 50 s each, low
  priority; WoW was open) rebuilt and checked the scene.
- **TO PLAY IT:** title > Online > host. In the Stadium the top left says "Press M to start a team match". **M**:
  3-2-1 with "You are on BLUE", GO puts you at the Blue base as a toy. Alone: you + the Blue bot (it walks the
  centre lane) against two Orange bots. First to 10 or 5 minutes, a card, free roam again. The Unity console
  writes one "TeamMatch:" line at each step (phase, teams, score, bots in play).
- **WHAT TO LOOK AT (his verdicts):** (1) the field's size, 81 across (`StadiumLayout.Grow` 1.6, one number) and
  the cover's density; (2) the bots: too easy or too hard (sight 20, fire 16, reaction 0.8 s, damage 9), do they
  get stuck on their routes, do they read as blue and orange; (3) the screen: scores top left, countdown, the
  card; (4) the enemy name tag hidden behind cover (my call; one box on NetNameTag); (5) match numbers (10
  points, 5 minutes, teams of 2). **Tune on `Prefabs/Pieces/Online/TeamMatch.prefab`, not on the scene's copy:**
  the ship remakes the scene from the prefab.
- For a two-PC test: a match with a second PC (joining mid-match, the clock on a friend's PC, the order
  the GO message and the phase arrive in). Nothing online has been tried on two PCs since v11 (21 Nov).
- Known and left: see D-0182's last bullet. Stills of the wider field and of the match screen:
  `%TEMP%\shiftjam-stage\stadium2\out` and `%TEMP%\shiftjam-stage\tdm2\out`.
- **NEXT (his word needed):** the funny characters for bots, friends and house NPCs: the read is done
  (`%TEMP%\shiftjam-stage\chars`: pack.md, body.md, npc.md), the plan is given, nothing built. Order proposed:
  the look system (recipe + wearer + baked catalogue), house characters, bots wear them (team colour by outfit),
  then players (first fix two bugs the read found: a friend sees you in THEIR body choice, and a Female player
  probably slides in idle on a friend's screen). Also still his: v19 ship + push, the hit scan step 2, the
  corners and flinch verdicts.

## 24 Nov 2026 03:2x — CHECKPOINT: HIS GO: "lets expand it then proceed with the TDM plan". THE STADIUM'S GROWTH IS STAGED, NOT IN THE PROJECT YET
- His words (03:2x): "that stadium was feeling a bit small and cramped last i had played it, lets expand it then
  proceed with the TDM plan". Before it: "lets get bots in" (bots = the toy soldiers on teams first), and "these
  will be for bots, multiplayer characters, and for character npcs around th4e house" (the funny characters: a
  read-only look is running, `%TEMP%\shiftjam-stage\chars`; a plan follows, built after TDM unless he says otherwise).
- ORDER NOW: 1. the Stadium wider (D-0181), 2. TDM with bots (the plan in the entry below), 3. the characters.
- **The Stadium's growth, staged in `%TEMP%\shiftjam-stage\stadium2` (compiles; NOT landed: he is in Play):** in
  `StadiumLayout` the whole plan is spread 1.6 times (`Grow`): the field 81 across (51 before), the shell and what
  stands round it grown with it, the play pieces kept toy-sized. Things that belong together keep their
  distances (`By`): each base's blocks, flags and palms with its arch, a slide and a trampoline with their
  platform, the stage's walls, the pistol and the crate with the base, the soldiers beside their base. Eleven more
  cover pieces a half for the wider ground (given in the built field's units, `AsBuilt`): PROVISIONAL places, to be
  checked against a top-down still once the scene is rebuilt. `PartyBuilder`: the house door and the race gate sit
  on the rim by the field's radius, not at fixed numbers.
- 04:2x: **THE WIDER STADIUM IS BUILT (D-0181).** Scripts landed, the scene rebuilt in three hidden Unity
  runs and checked from above and from a toy's eye: the field 81 across, 11 more cover pieces a half placed from
  measured footprints, the rook towers back against their platforms, every ring spawn on open ground and facing
  it (two of them sat on top of the towers before, in v18 too). Stills: `%TEMP%\shiftjam-stage\stadium2\out`
  (`top.png`, `oblique.png`, `eye_base.png`...). To see it: Play from the title > Online (or open
  `Scenes/Stadium.unity`). His to judge: is 1.6 times the right size (one number, `Grow`), and the cover's density.
- His 03:14 play (33 min, about 2.5 at the keys): the FIRST SHIFT OF THE PLAY TOOK 0.11 s (it was 1.4 to 2.1 s
  before D-0178): the freeze is gone. Two rope rides, a grenade knock-down. No word from him on the corners or the
  soldier's flinch.
- TDM (D-0182), 04:5x: **STEPS 1 AND 2 ARE IN THE PROJECT AND THE SCENE IS REBUILT (`8039376`, local).**
  Step 1, the match for people (builder A1, 19 min, read by me, one fix of mine: every match variable now tells
  the screen of its change): `Core/TeamMatch.cs` (the part, made with the scene), `Player/NetMatch.cs` (what
  travels, on the online player), teams, team spawns + a landing point a base, friendly fire as one rule
  (`Damageable.Spares`), the clock on the server's time, the score, the end, toy-only, the shut doors, the soldiers
  put away for the match. Step 2, the screen (mine): `UI/MatchHud.cs` (scores + clock top left, the countdown and
  GO in the middle, the end card), the kill feed and Tab board in team colours, name tags in team colours with an
  enemy's tag hidden behind cover. Unity's own compile (with Netcode's code generator) is clean; the rebuilt scene
  has the part, its screen, 4 ring spawns + 1 landing a team; the NetPlayer has NetMatch.
  **TO TRY IT NOW (alone):** title > Online > host, in the Stadium press **M**: 3-2-1, you land at the Blue base,
  the clock runs 5:00, no enemies yet (the soldiers are put away).
  **Step 3, the bots (builder A2, stage `tdm3`, RUNNING since 04:50, workflow `wf_0b6d91a7-5f6`; brief
  `%TEMP%\shiftjam-stage\tdm\TDM_A2_BOTS.md`):** the four soldiers on teams by their half, filling each team to 2,
  walking two checked routes a half, team-coloured, scoring both ways. IF THE RUN DIES: `tdm3\NOTES.md` + the
  staged files; nothing of step 3 is in the project until I land it. After it: one more hidden rebuild
  (`weapons/run_probe.sh stadium2/probe/StadiumCheckProbe.cs ...` writes `match_report.txt`), docs, his play.

## 24 Nov 2026 02:5x — TEAM DEATHMATCH IN THE STADIUM: READ ONLY, A PLAN THAT WAITS FOR HIS "PROCEED". NOTHING BUILT
- His "begin the TDM plan". Read by three readers (the online code, the Stadium and its builders, the match flow
  and the screen, with his recorded picks); nothing run, nothing touched. Full findings:
  `%TEMP%\shiftjam-stage\tdm\readers_full.json` and the three notes files beside it.
- **What is there.** Up to 4 players in a party; the host is whoever made it. Each PC owns its own player: a hit
  goes from the shooter's PC to the victim's, the victim's PC decides the knock-out and who gets the credit, and
  tells everyone. Each PC then keeps its own tally for the kill feed and the Tab board (nothing is sent: a late
  joiner starts at zero). A knocked-out player is back in 2 s at the spawn furthest from everyone, teammates too.
  The Stadium is a round field 50.8 across in two matching halves, a base in each, 8 ring spawns that split 4
  and 4, one shared landing point on the middle stage, four practice soldiers that shoot everyone, gun stands
  each PC runs for itself. Shots there are hit scan (made by the builder since v18).
- **What is not there.** No team anywhere in the code. Nothing every PC agrees on that could run a match: no
  round state, no timer, no start, no end, no way to put everyone somewhere at once. Friendly fire is full damage.
  Name colours come from the join order. The Stadium's screen has no start or end card.
- **PLAN: the smallest real match (start, score, end, again), every scene piece made by the builders:**
  1. A match part in the Stadium, run by the host and seen by all: warm-up, countdown, playing, ended; team
     scores; time left. Its numbers on the part.
  2. Teams: the host puts each player on a team by arrival (a late joiner goes to the smaller one); team colour
     on name tags, the kill feed and the Tab board, and a marker so friend and foe read at a glance.
  3. Friendly fire off.
  4. Team spawns: the ring's two halves, a landing point in each base, a comeback at the own-team spawn furthest
     from the ENEMY.
  5. The score counted once, on the host, from knock-outs (and the Tab board by team, right for a late joiner).
  6. The match itself: free roam as today until the host starts it; 3, 2, 1; everyone at their base, whole and
     restocked; first team to the score or the clock runs out; a win / lose card on every PC; back to free roam,
     and the host can start the next.
  7. The screen: team score and clock at the top, the card at the end.
  8. Out of the way while a match runs: the practice soldiers, the doors, and growing (toy size only).
- **Defaults I will take unless he says otherwise:** two teams balanced by arrival (1 v 1, 2 v 1 and 2 v 2 all
  work); first to 10 knock-outs or 5 minutes; toy size only; people only, no bots; the host starts it with a key.
- **Not in the first slice:** bots, a team-picking or ready screen, a kill cam, a score board in the world, start
  gates, gun stands shared between PCs, vehicles in the match, CTF.
- **To know before saying yes:** each PC decides its own knock-outs, so this is for friends, not cheat-proof; the
  match ends if the host leaves; it needs two players to test (two copies of the game on one PC work); about two
  build sessions, one builder at a time, then his two-window test and a v19 for friends.
- **03:0x, his answer to the defaults: "lets get bots in".** So bots are in the first slice (they were under "not
  in the first slice"). Read for it: a toy soldier today only ever targets players (this PC's own, or on the host
  the one it can see), stands still to fire, walks a set route or wanders near its post, has no team and no path
  finding; the host already runs the Stadium's four and every PC already sees them move, fire and fall.
  Revised plan put to him (waits for "proceed"): **bots = the Stadium's toy soldiers on teams**, two a half as they
  already stand. Each team is topped up to its size (2) with them and one stands down when a person joins that
  team; they target the other team's players and soldiers and never their own; knocking one down scores, and one
  knocking a player out scores for its team; they get up at their own base; team colour on them. With bots a match
  can be played ALONE (one person, one bot against two), which is how he can test it and how a jam player without
  friends online can play it. Not in it: bots that are the toy character itself with the player's guns, jumps and
  pick-ups (several sessions: after the jam). Cost: about one more build session, three in all.

## 24 Nov 2026 02:2x — THE FIRST SHIFT'S FREEZE, CORNERS THAT TURN WITH THE STICK, A SOLDIER'S FLINCH (D-0178 to D-0180): IN THE PROJECT
- His "proceed with all then begin second feel batch" to the next-steps list. Pushed first (`48d35e4`). Then
  built: the freeze fix and the corners by me, the flinch by one builder whose changes I read before landing. All
  compiled outside both ways and in his open editor (not in Play, 0 errors). No reviewer.
- **The first shift of a play (D-0178).** It used to freeze for a second or two while the bend made its copies of
  the house's materials and swept the house in a wasteful way. The copies are now made as the scene starts and the
  sweep does each thing once. Not measured: he should see whether the freeze is gone.
- **Corners (D-0179).** On the ground the toy now turns with the stick and keeps its speed: a square corner at a
  sprint takes 0.13 s at full speed, where it took 0.27 s and dropped to 71 %. A turn-about still brakes and comes
  back; the air and first person are unchanged.
- **Soldiers flinch (D-0180).** Each hit jolts a toy soldier back, stops its walk a moment and holds its fire for
  0.45 s, so under steady fire it does not shoot back. The fourth pistol dart still knocks it down.
- HIS PLAYTEST (Greybox):
  1. Early in a play: grow at a core, then shift back to toy. No long freeze on that first shift back.
  2. Sprint and take square corners, weave, turn with the mouse while holding W: arcs that keep their speed, no
     sideways legs. W then S: still a stop and back. Stop on a narrow book.
  3. Shoot the hallway's soldier: it jolts back on each hit and does not fire while he keeps hitting it; stop, and
     its next dart comes about half a second later.
- Numbers (0 = as before): `Data/MovementSettings` > Steer Turn Speed 720 / Steer Reverse Angle 135; on a soldier's
  `ToySoldier` > Flinch Fire Delay 0.45 / Flinch Stop Seconds 0.25 / Flinch Degrees 10 / Flinch Seconds 0.3; on
  `WorldBend` > Make Copies At Start.
- Look for: corners too twitchy (Steer Turn Speed down); soldiers too easy to pin (Flinch Fire Delay down); a lean
  that pivots oddly; the scene taking longer to come up.
- **v18: BUILT AND CHECKED 02:29** at his "close it and run the build" (I closed his editor: Greybox had nothing
  unsaved): 5 scenes played headless, 0 errors, 3.3 min. **LIVE ON ITCH 02:36 at his "ship" (build #2486172).**
  Caught before building: the ship remakes the Stadium scene from code, and its hit scan rule had been placed by
  hand (D-0172), so v18 would have had foam darts there; the rule is made by `PartyBuilder.MakeStadium` now. His F9 try of the hit scan dart (D-0176) is still open, and with it step 2 of one kind of shot.
- Local commit, not pushed.

## 24 Nov 2026 02:0x — A MORE BUTTERY FEEL, FIRST BATCH (D-0177): IN THE PROJECT, PLAYED 02:03, HIS "feels good"
- **His verdict after the 02:03 play (3:04, on `f7b4726`): "feels good".** The play: 0 errors, four ropes in a row
  again, first person twice, the pistol out (8 shots landed, 47 darts stuck). No F9 in it (the flip is logged now),
  so the hit scan dart (D-0176) is still not tried. Two long frames in its first 8 s (3.6 s as the scene came up,
  0.7 s at 0:07), none after.
- His "proceed first back" (batch) to the plan in the entry below. Built by me, staged outside, compiled outside
  both ways and in his open editor (not in Play, 0 errors). No reviewer.
- **Camera (third person).** It now trails the body by a moment, never far: in height (steps, jumps and landings
  no longer jolt the picture) and across the floor (when the toy starts, stops or turns, the picture eases after
  it: at a stop the body halts in 0.14 s and the picture glides to rest in 0.23 s). Less with a weapon out, none
  with aim held, none on a rope, the glider or a line. A wall takes the camera in at once and it eases back out.
  The turn behind the player eases in and settles.
- **First person.** It stops in 0.67 units from a walk (it was 1.39 since last night; third person 0.49) and its
  bob is back at its old pace.
- **Combat.** Each shot gives the third-person camera a small kick, sized by the gun.
- HIS PLAYTEST (Greybox):
  1. No gun, wide view: walk, stop, start, change direction. The picture should glide, not stop with the toy.
  2. The book steps up and down, a jump on the flat, a drop: no jolt on the way up or at the landing.
  3. Walk past a table leg or back into a wall and away: the camera comes in at once and eases back out.
  4. Walk without touching the mouse: the turn behind eases in, and settles when lined up.
  5. A gun out: fire (a small kick, more with the shotgun); hold aim and strafe (the dot must not swim).
  6. V: stop from a walk and from a sprint in first person; the bob.
  7. A rope and the glider: as before (no give there).
- Numbers, all settings (0 = as before): `Data/CameraSettings` > Give Seconds 0.07 / Give Most 0.35 / Give Height
  Seconds 0.08 / Give Height Most 0.4 / Give Armed Share 0.4 / Wall Return Seconds 0.45 / Follow Ease Seconds 0.4 /
  Follow Settle Angle 30; `Resources/WeaponHold` > Camera Kick Fov 0.7 / Shake 0.05 / Seconds 0.14;
  `Data/FirstPersonSettings` > Friction 8 / Accelerate 16 / Bob Per Unit 0.22.
- Look for: too floaty (Give Seconds and Give Most down) or not enough (up); the body drifting from its place on
  screen at a sprint; the kick too much on the SMG; first person now stopping too sharply (Friction down).
- His to try, no code: the Game view's VSync box (frames are unpaced: 6 to 12 ms from one to the next).
- **Found and fixed on the way: the editor log was being flooded** (76,836 errors, 243 MB since 01:20): the
  rope's Scene view picture threw on every repaint after a script reload. Fixed in `Rope.cs` (D-0170 addendum);
  no errors since. It will have slowed his Scene view while it lasted.
- For his test: D-0176 (the hit scan dart, F9). Batch 2 waits on his word (list in the entry below).

## 24 Nov 2026 01:4x — "A MORE BUTTERY FEEL": READ ONLY, A PLAN THAT WAITS FOR HIS "PROCEED". NOTHING BUILT
- His words: "i want to improve movement feel a bit and aim for a more buttery feel and experience", then, asked
  which moments: "the camera and stopping, mostly, but also combat feel".
- Read by three readers (body and animation, cameras and first person, frame pacing; no Play, nothing touched) plus
  my own look at the combat code. Their full findings: `%TEMP%\shiftjam-stage\feel\readers_full.json` and the
  three notes files beside it.
- **What they found, in short.** The cameras and the motor are sound underneath (the camera moves after the body,
  mouse look is raw, the body starts in 0.12 s and stops in 0.14 s). The roughness is in things that are welded
  with no easing:
  - Third-person camera: its height is locked to the feet (every step, jump and landing jolts the whole view); it
    snaps back out from a wall in one frame; it follows the body on the flat with no give, so a stop or a turn of
    the body is a stop or a turn of the whole picture; the follow-behind turn starts and ends at full speed.
  - Stopping: first person coasts 1.44 units from a walk since D-0175 (0.89 before, third person 0.49); the
    first-person bob got quicker with the faster walk (2.2 a second, was 1.5). Third person stops crisply, but its
    legs cover only 39 % of the ground at a walk and 30 % at a sprint (one run clip, playback capped at 1.6), so
    the feet skate, most visibly as it starts and stops.
  - Combat: firing does nothing to the third-person camera (first person kicks the view); the first shot from the
    hip waits 0.11 s for the arm; a toy soldier takes four pistol darts and never flinches; in first person the
    gun is welded to the eye (no sway, no lag).
  - Frames: nothing paces them (vSync off, no cap: 6 to 12 ms from frame to frame); kid size is heavier (42 lamp
    shadow pictures a frame); the first kid-to-toy shift of a play freezes about 2 s (the bend re-skins the house).
- **PLAN, first batch (small, no input delay anywhere, every number a setting with 0 = as today):**
  1. Camera height eases (about 0.08 s, capped, not on a rope or the glider): steps, jumps, landings.
  2. Camera goes in from a wall at once and eases back out (about 0.45 s).
  3. Camera follows the body with a short, capped give on the flat, in the wide view; less with a weapon out, none
     with aim held (the dot stays tied to the hand).
  4. Follow-behind turn eases in and settles.
  5. First person stops in about 0.7 units (Friction 4 -> 8, Accelerate 10 -> 14) and its bob goes back to its
     old pace (Bob Per Unit 0.32 -> 0.22). Numbers only.
  6. A small camera kick per shot in third person, sized by the gun's Recoil.
  7. His to try, no code: the Game view's VSync box; then vSync on in builds.
- **Second batch, each on his word:** corners that turn with the stick instead of cutting across (the change the
  body reader rates highest); the first-person eye easing over steps and dipping on a landing; the first-person
  gun swaying and lagging a little; a soldier's flinch on each hit; legs' playback 1.6 -> 2.2 (his eye); the first
  shot from the hip leaving at once; the first shift's freeze paid at load; lamp shadows only in the room he is in.
- For his test: D-0176 (the hit scan dart). No verdict yet on the aim fixes (D-0174).

## 24 Nov 2026 01:2x — ONE KIND OF SHOT, STEP 1 (D-0176): THE HIT SCAN SHOT IS NOW SEEN AS A FLYING DART. IN THE PROJECT
- His words after playing the aim fixes: "i want to keep ONE but i love the look of the flying dart..", then
  "proceed". Plan agreed: one rule where the hit is decided at the click and a real dart flies to that spot and
  sticks; first built into the hit scan kind so F9 compares it with the foam dart; if he likes it, the foam rule and
  the F9 switch are removed (step 2).
- What changed: with F9 on ("Shots: HIT SCAN ..."), a shot is still decided at the click, on what is under the
  dot. In place of the thin line, the dart now leaves the gun, flies straight to that spot and sticks; the hit
  (damage, marker, knock-down) counts as it arrives. It follows a target that moves meanwhile. 10 units takes
  0.09 s, 20 units 0.18 s, anything past 27 units 0.25 s (the dart flies faster instead). Foam darts (F9 off) are
  as they were.
- HIS PLAYTEST (Greybox, the armory range): press F9 until the toast says HIT SCAN.
  1. Shoot the targets from about 5, 10, 20 and 40 units: the dart should be seen leaving the gun and landing on
     the dot, and stick there.
  2. A walking soldier: the dart should land on it wherever it has walked to, and stay stuck in it.
  3. The shotgun's spread and the SMG held down; first person through each sight.
  4. F9 again (FOAM DARTS) and compare the two looks at the same targets.
- Look for: is the dart easy enough to see, or too quick (Resources/WeaponAmmo > Flight Speed, 110: lower is
  showier and the hit comes later; Flight Most Seconds, 0.25, is the longest any hit waits); does the hit feel late
  at range; the streak behind the dart at long range (it is longer there); anything that should have stopped a dart
  and did not (a decided shot is not stopped by what moves into its path after the click).
- His calls: the two numbers; toy soldiers keep their slow flying darts (so theirs can be seen coming); step 2 on
  his verdict (the decided shot becomes the only rule: no F9, no foam kind).
- Landed with his editor open and not in Play; compiled there with 0 errors. No reviewer. Local commit, not pushed.

## 23 Nov 2026 23:3x — THE THREE AIM FIXES (D-0174) AND ONE SET OF SPEEDS FOR BOTH VIEWS (D-0175): IN THE PROJECT
- His word (18:46, the last before the usage limit cut the session): "lets go with the three aim fixes, proceed and
  push, and match speeds across fps and tps". Built at 23:1x with Unity closed: staged outside
  (`%TEMP%\shiftjam-stage\aim3`), compiled outside as the editor and as a built game (0 errors), landed. No reviewer
  (his rule: a review on his word). Details and numbers: DECISIONS D-0174, D-0175.
- **1. The click nudge is gone (the mouse is read once a frame).** The game counted part of the mouse's movement
  twice in any frame where a mouse button or a key went down or up while the mouse was moving: every click, and
  every WASD, jump, crouch or reload press while the view turned, turned it a little further. Now `PlayerInput`
  reads the mouse itself once a frame. All looking, both views, the cars' camera too.
- **2. The look slows as the view narrows for aim.** The same hand movement now carries a target across the screen
  at the same speed with aim held as without (it was 1.3 to 1.5 times faster on aim). Third person turns 0.68 of
  the usual at full aim; first person 0.73 pistol, 0.67 SMG, 0.77 shotgun. Slider: Aim Look Match on
  `Data/CameraSettings` and on `Data/FirstPersonSettings` (1 = this, 0 = as before).
- **3. Darts land on the dot.** A dart leaves a little above the line so that its arc passes through the point
  under the dot: before, 0.14 / 0.53 / 2.1 under at 10 / 20 / 40 units; now within 0.03 out to 40. Further off it
  still lands under (1.6 under at 60; it was 4.7). Number: `Resources/WeaponAmmo` > Drop Aim Within (40; 0 = off).
  The price of it: with the dot just off a near target and on something far behind, the dart passes up to 0.5 over
  the dot's line at the target. Instant shots (the Stadium, F9) are untouched.
- **4. First person moves at third person's numbers (D-0175).** Walk 7 (was 4.8), sprint 11 (was 8.1), crouched
  1.67, and third person's aim rule: 0.6 of the walk and no sprint while aim is held. Read from where third person
  keeps them, so the two views cannot drift apart again (`FirstPersonSettings` > Match Third Person, on).
- HIS PLAYTEST (Greybox, the armory range; foam darts, so no F9):
  1. Hold aim, track a target while stepping left and right with A / D, and click while sweeping across it: the
     view should no longer skip ahead on a click or a key.
  2. Sweep the dot across a target from the hip, then with aim held, with the same hand movement: the same speed
     on screen. In first person through each gun's sight too.
  3. With aim held, shoot a flat wall from about 10 and from about 20 units: the darts should stick on the dot, not
     under it. From 60 or more: a little under.
  4. V for first person: walk, sprint, crouch, aim-walk against third person; the book steps; stop on a narrow book.
- Look for: aim that now feels too slow (Aim Look Match down toward 0); a dart sailing over a target's shoulder when
  the dot was just off it (Drop Aim Within down); first person sliding on after the stick is let go (it coasts
  about 1.4 from a walk now, 0.9 before, third person 0.5: `FirstPersonSettings` > Friction up); the first-person
  bob (quicker at the faster walk: Bob Per Unit).
- Left as they were, his calls: toy soldiers still fire straight (their darts land low at range); the first-person
  crouch-jump still clears 2.9 against third person's 2.0; the dot shows only while aiming.
- With it: `Data/RopeSettings.cs` defaults now match `Resources/Rope.asset` (Catch Reach 1.5, Leave Reach 1.9).
- **His 20:09 play (8:55, on `c5f5798`, no word from him yet), from the log:** 4 rope rides. After the first he went
  rope to rope three times with no long hang: caught 12.8 up, let go after 0.6 s, caught the next 6.3 up, let go
  after 0.3 s at speed 7.5, caught the next 5.5 up, let go after 0.3 s at 11.1, down past the last rope. That is the
  wider catch (no E) working. Also in it: 23 frames over 100 ms, where his other plays today had 0 to 4: a run of
  frames of about 118 ms at 6:28 (just after the window came back) and another from 6:51 to 6:56 near
  (552, 8, -113) with the pistol out. Not looked into.
- **PLAYED 24 Nov 00:50 (13:56, about 5 of them at the keys; launched for him at his "launch the playtest"; on
  `1fd5d25`), no verdict from him yet.** Unity's own first compile of the 12 scripts: 0 errors. The play: 0 errors.
  From the log: rope to rope four times in a row (each next rope caught 0.1 to 0.2 s after the let-go, speeds 8 to
  16), the pistol, the shotgun, the SMG and the foam finger out, first person three times, 29 shots landed, 255 darts
  stuck, 7 knock-downs. 4 frames over 100 ms, the long one (1.04 s at 6:45) while the window was away. His
  question during it: "which is th ehit scan version" -> F9 flips foam darts / instant shots, a toast says which
  (the play log does not record the flip).
- STILL OWED: the rope's review (his "after i playtest"; both plays went well: one reviewer on `RopeRider`, the
  motor's fling, every way a ride ends, on his word). TDM in the Stadium (teams, score, spawns) is not built.
  Then a v18 build mid-week.

## 23 Nov 2026 18:5x — HIS VERDICTS: THE DARKER BOX, THE ROPES AND THE HANDS ARE GOOD; A ROPE NOW CATCHES WITHOUT E FROM FURTHER OFF
- His words: "darker box looks good, ropes and hands feel and look good but id like to be able to jump into a rope
  and not need to press E to grab it, jump into a rope should automatically grab".
- Why E was needed: in the air a rope caught by itself only within 1.0 of the hands' point, while E reaches about
  1.85 ahead. Now `Resources/Rope.asset`: Catch Reach 1 -> 1.5 (as far as E reaches in the air, and the whole body's
  height from the hands' point), Leave Reach 1.4 -> 1.9 (it must stay above the catch). Changed in the FILE while he
  was in Play (no editor command: the last one froze his game); it is live from his next play at the latest.
- Still to do when he is out of Play: the same two defaults in `Data/RopeSettings.cs` (1f, 1.4f), so a freshly made
  asset agrees.

## 23 Nov 2026 18:4x — FIRST PERSON CAN CLIMB THE BOOKS: ITS JUMP AND GRAVITY MATCH THIRD PERSON NOW (D-0173). LIVE IN HIS PLAY, NO VERDICT YET
- His "i cant jump up the book shelf ladder in First Person". The first-person body jumped 0.55 (the test room's
  number) against risers of 1.1. Now `FirstPersonSettings`: Jump Height 2, Gravity 25, as the third-person toy.
- Open: a first-person crouch-jump now clears 2.9 (third person 2.0); first person still runs 4.8 / sprints 8.1
  against third person's 7 / 11. His call whether to match those too.

## 23 Nov 2026 18:3x — INSTANT SHOTS TO TRY (D-0172): IN THE PROJECT, THE STADIUM USES THEM, F9 FLIPS THEM ANYWHERE.
- His "lets try the instant, TDM will go into the stadium scene weve been building". A scene part `ShotRules`
  (Foam Dart / Instant); the Stadium has one set to Instant; everywhere else shots are foam darts as before.
  F9 flips the kind by hand in any scene (a toast says which).
- HIS PLAYTEST: in the armory range (Greybox) take a gun, shoot the targets with foam darts, press F9, shoot again:
  the shot should land on the dot at once, with a thin line from the gun and the dart stuck at the mark. Try the
  SMG held down and the shotgun's spread. Then the same from first person through the sights.
- Look for: does it land exactly under the dot at every range; is the line easy to see or too much; cover: a shot
  with a box edge in front of the gun should hit the box, not what is behind it.
- The aim's other three faults (the click nudge, the faster mouse while aiming, darts landing low) are NOT fixed:
  they wait for his "proceed". The click nudge affects instant shots too.
- Next for TDM in the Stadium: the mode itself (teams, score, spawns) is not built.

## 23 Nov 2026 18:2x — ROPE ROUND 2 IS IN: BOTH HANDS ON THE ROPE, A CATCH BY WALKING OFF THE END, A LET-DOWN TO A SWINGING LENGTH, FOUR ROPES IN A ROW.
- From his play (entry below). One fixer, compiled outside both ways, landed through his open editor (not in Play):
  0 errors; the number update, the controller rebuild (every check passed) and the placement all logged OK.
- **The hands:** the cause was the hanging pose, not the hand code. The hang held the pack's tuck, whose body is
  turned 37 degrees to the right and set off to one side, so the right shoulder was turned away from a rope held in
  front of the capsule and the short arm could not reach. Now a hanging pose of its own (`Rope_Hang`, made by the
  controller builder: the idle's trunk and arms, the tuck's legs, square and upright), the hands a little lower
  (Hand Offset y 1.42), both hands' fingers closed round the rope. The rebuild checks the pose on both bodies.
- **Starting a swing:** walking or running off the end of the last book catches the rope in the air (Catch Reach
  1.0); a grab higher than Hang Hold (5) lets the toy down to it by itself, keeping its swing; Shift pressed on the
  rope still climbs. E in the air is the catch and keeps the speed. Also fixed on the way: the wait before the same
  rope can catch again restarted on every landing.
- **Four ropes** at the top level of Greybox, tied at the ceiling, z -150: `Rope_HallBooks` x 24.98 (3.6 past the
  book's end, was 1.0), `Rope_Hall2` 30.18, `Rope_Hall3` 35.38 (each 8 long), `Rope_Hall4` 40.58 (5 long: its
  let-go is short and lands before the checkpoint ahead of the sprint pit). 5.2 apart: one number in `RopePieces`.
- HIS PLAYTEST: 1. climb the books and walk or run off the far end toward the rope: it catches by itself. 2. wait a
  second: it lets itself down; then stick forward, back, forward. 3. Space on the way up with the stick forward:
  fly to the next rope; four in a row. 4. the hands: both on, right over left, fingers closed, the rope in front of
  the chest. 5. Shift climbs, C slides.
- PLAYED 18:27 (6:12), no word from him yet. The play log: 7 rope rides; caught in the air at 12.5 up after walking
  off the books, let go at speeds of 9 and 10, caught the NEXT rope 0.2 s later (rope to rope works), one let-go the
  instant it was caught (0.0 s), one let-go by switching to first person. The 2.49 s freeze at 4:07 of that play was
  MINE: an editor command sent while he was in Play (the first-person numbers).
- Known: E no longer reaches the first rope from the top (it is 3.6 out): walking off is the way on. Pumping
  forward and back turns the body round the rope at each reversal (his call if it reads badly). The light key on a
  rope toggles the stowed flashlight's light. Nothing here was played or reviewed; the rope's review is still owed.

## 23 Nov 2026 17:5x — HIS PLAY OF THE ROPE AND THE ROLL (17:40, 7:14): THE ROLL IS GOOD; THE ROPE NEEDS A ROUND; THE TOY BOX IS DARKER
- His words: "roll looks and feels good btw, same as the new jump". And on the rope: "its too close to the books and
  too high up so its a bit hard to start swings.. perhaps we set a series of ropes so we can jump between them,
  also, adjust the hand grip on them" (his still: only the left hand on the rope, the right raised and open, the
  body beside the rope). The play log agrees: "rope grabbed 13.6 up", let go after 68.5 s at speed 1.1.
- **Rope round 2 (running, outside the project):** one fixer, staged in `%TEMP%\shiftjam-stage\rope\fix1`
  (run `wf_dc284299-03a`): why the right hand ignores the rope and both hands on it; a catch in the air when
  walking or running off the book's end; a grab at the top lets itself down to a usable length; `PlaceHallRopes`:
  four ropes down the hallway, the first about 3.6 past the book's end. NOT in the project yet.
- **Toy box darker (his "definitely make it a bit darker", to make the light read):** placed `ToyBoxDark` at the
  top level of Greybox: a `DarkZone` over the inside of the box ((0, 14.6, -20), size 32 x 29.1 x 26.3), lights to
  0.35, ambient to 0.30; the big flashlight and the core's glow keep their brightness (DarkZone's own rule). The
  box's burst switches it off (`BoxBurst.onBurst` -> `ToyBoxDark.SetActive(false)`, wired in the scene), so the
  bedroom opens up bright. No code. ⚠ The wiring sits on `Room/ToyBox`, which the bedroom builder
  remakes: after a bedroom rebuild, wire it again. His to tune: the two sliders on `ToyBoxDark`.
- Seen in that play's log, not looked into: a 2.10 s freeze "just after a shift to Toy began" at 0:52.
- Still owed: the rope's review (his "after i playtest"), once this round is in.

## 23 Nov 2026 17:3x — THE FIRST ROPE (D-0170): IN THE PROJECT AND PLACED AT THE TOP OF THE HALLWAY'S BOOK STEPS. Review after his play (his call)
- What it is: a rope hangs from the hallway ceiling just past the end of the last book at the top of the book
  steps. Toy only, third person. E at the edge grabs it; the stick pushes the swing; Shift climbs, C slides; Space
  lets go and flings you down the hall. The gun hides while you hold on.
- In the project: 4 new scripts (`Room/Rope.cs`, `Player/RopeRider.cs`, `Data/RopeSettings.cs`,
  `Debug/RopePieces.cs`), edits to the motor, the animation driver, the weapon holder, the events, the controller
  builder; made by menus: `Resources/Rope.asset`, `Data/Rope.mat`, `Prefabs/Pieces/Traversal/Rope.prefab`; the
  rider on Player.prefab; both controllers rebuilt (a hanging pose state); `Rope_HallBooks` at the top level of
  Greybox at (22.376, 14, -150), length 8. All done through his open editor, not in Play; 0 errors.
- HIS PLAYTEST: 1. climb the books, walk to the far end of the last book facing down the hall: "E Grab rope";
  press E. 2. hold C to slide down, Shift to climb back; push the stick out, let it swing back, push again.
  3. swing back into the books: the toy should kick off them; does the swing build or die? 4. Space on the way up
  and out: where does it land, does the flight keep its speed (with the stick pushed it will likely roll out of
  the landing, D-0171)? 5. the hang: hands on the rope, the tuck, the rope's whip after the let-go, the camera
  under the ceiling.
- Known before playing: from the top, E is the way on (a run off the edge usually misses this rope); the head may
  brush the ceiling at the highest hold; the hands lie flat on the rope (no finger curl); the swing from rest only
  reaches about 39 degrees on the first push and builds with more pushes; the rope's chain may clip the book's
  end; no sounds. The rope's numbers are on `Resources/Rope.asset`.
- NEXT: his play, then the review he put off (a reviewer on `RopeRider`, the motor's fling, every way a ride
  ends), aimed at what he saw. Then a v18 build mid-week.

## 23 Nov 2026 17:0x — PUSHED TO GITHUB (269 COMMITS, THE FIRST PUSH SINCE 2 NOV) + A ROLL OUT OF A LANDING (D-0171): IN THE PROJECT
- **Push (his "start with 1"):** `origin/main` = `bce8236`, 0 unpushed at that moment. Checked first: no keys or
  tokens in the unpushed text; pack folders ignored; tracked binaries are his art, OFL fonts, TextMesh Pro's own
  files; the 3 tracked FBX carry no user path; the largest file is the Greybox scene (5.3 MB). Two older versions
  spell out his Windows user folder name in a path (the decision log, the title tool): removed from the current
  files (`bce8236`); his call on the history: "Push as it is". Pushed from WSL with the one-shot `gh` token helper.
  The try-out before it (`push --dry-run`) had already uploaded the 88 large-file objects (8.8 MB, his art and fonts):
  a dry run does not stop git-lfs.
- **The roll (his "proceed"):** come off something high with the stick pushed and the toy rolls out of the landing
  and comes up running; a roll press in the air is remembered for the landing. Details and numbers: DECISIONS
  D-0171. Landed with his editor open and not in Play; compiled there with 0 errors.
- HIS PLAYTEST: off the top of the book steps with the stick pushed (lands at 24.7); a smaller drop (about 4 to 6
  high); jump then Left Ctrl in the air on the flat; a jump pressed just before landing from a height (should hop,
  not roll); a drop while aiming or reloading (should not roll by itself).
- Look for: straight into the dive, or a flash of the run first; hands and feet slipping (PlayerMoves > Land Roll
  Most, 1.6 now: lower = less slip, more brake); rolling off something narrow; the body coming up running.
- 17:3x: the rope is in (entry above).
- Then a v18 build mid-week.

## 23 Nov 2026 16:1x — THE JUMP'S POSE FOLLOWS THE JUMP (D-0169): IN THE PROJECT, PLAYED 16:2x, HIS "the jump looks good"
- His word after playing (16:2x, the play I launched for him at his "launch the playtest"): "the jump looks good". Then:
  "are there any more animations we can include? perhaps a seamless jump from the top of the booksteps into a
  roll?" -> plan given (a roll out of a real drop, as the Goblin game's `LandingRoll`), waits for his "proceed".
- What changed: in the air the body used to hold one frozen tuck. Now it pushes off one foot, strides through the
  top and reaches down, and the frame is picked by how fast the body is rising or falling (the motor sets it), so a
  full jump, a cut jump and the book hops stay in step. Made from the old pack's running-jump clips (his "looks
  decent" of 2 Nov). The next jump can cut the landing blend short, so chained hops keep their take-off.
- Landed with Unity closed (he had shut it at 13:00): three scripts copied in, then Shift Jam > Player > Rebuild
  Clips + Controllers (D-0169) run hidden at low priority. Every check passed for both bodies; no scene opened;
  git shows the three scripts and the two controllers only. Numbers in DECISIONS D-0169.
- HIS PLAYTEST (Greybox, the hallway): the book stairs with Jump held and with Jump tapped; two hops in a row while
  running; a jump on the flat; a jump pad; walking off a ledge; the glider opened in mid-jump.
- Look for: does the body leap rather than sit in the air; the feet at landing on a higher book (they may still be
  a little up for a moment); a tap hop (it shows no push-off); any twist of the body that reads as a wobble; the
  first Play's Console for a line about `AirPhase` (there should be none).
- Not in it: squash and stretch; the first-person legs (they show no jump, as before).
- 🔴 Never run Shift Jam > Player > Build Player Port: it opens and saves four scenes (it asks first now).
- NEXT (running): the rope. Contract and its check are written (`%TEMP%\shiftjam-stage\rope\ROPE_CONTRACT.md`,
  `ROPE_CONTRACT_CHECK.md`, 12 corrections, 3 must). Found on the way: the top's east edge is the landing BOOK, which
  sticks 5.5 out of the box to x 21.4 with open air under it, so the first rope hangs at (22.4, 14, -150), 8 long.
  And: the walk is 7 since 22 Nov, so a walking jump carries 5.6 and the 5.5 "sprint gap" can probably be made
  without sprinting (not checked in play).

## 23 Nov 2026 15:5x — THE OPENING: HIS BRAINSTORM NOTES WEIGHED AGAINST THE PROJECT (READ ONLY, NOTHING BUILT, NOTHING PLAYED)
- His notes (with another assistant): a loose prop near spawn, a scale comparison, sound that changes with size, a
  clear first view after growing, a reason to glance back; their pick: one reactive prop + a stronger audio change.
- Found by reading code and the scene file: (1) no loose prop anywhere in the box or bedroom; inside the box it is a
  risk (a loose block jammed this puzzle in D-0158; anything between lens and core blocks the light; E goes to the
  arm-grab first): if wanted, three cubes on the bedroom floor for the kid. (2) The scale comparison exists: the
  giant flashlight (the toy walks its turntable, the kid picks it up) and the walls flat at the kid's feet. (3) Sound:
  one room loop, no footsteps, no filters; the burst's four wall thumps are 3D one-shots while the camera pulls far
  back, so the burst is LIKELY near silent but for the grow cue (his ears); `BoxBurst.onBurst` is empty: one placed 2D
  sound on it fixes that with no code. (4) First view: nothing turns the camera on the shift; facing the core, the
  shelf switch is about 150 degrees behind the camera (his eyes): choices are a hint line, a one-time camera turn,
  or the core on the box's west side. (5) Glance back: THIS WAY UP / FRAGILE inside, a label with blank lines outside.
- The awkward cases in code: repeated E fine; no way found to break the opening by leaving early; camera against
  cardboard and where the kid ends up by the core (he is wider than the gap to the turntable) need his play.
- Waiting on: his look at the first view and the burst's sound; his "proceed" for the burst sound.

## 23 Nov 2026 12:3x — PLANS WAITING FOR HIS "PROCEED": A ROPE AT THE HALLWAY BOOKS (HIS IDEA) AND THE JUMP ANIMATION. NOTHING BUILT
- His words: "in the hallway, we need a purpose for climbing up the books at the start of it... perhaps this our
  chance to polish up or find a better jumping animation?", then "maybe we can set up a rope up there and begin
  experimenting with those mechanics".
- **The climb, measured in his editor:** the stairs (12 books, x -22 to 21.4) are 12.7 wide and the box (x 4.4 to 15.9,
  top 12.2) 15 wide in a 20-wide hallway, so a 2.5 strip of clear floor runs along BOTH walls: a toy-sized sweep passes
  the box on either side. Nothing is on top. The headroom up there is 1.80, the toy's own height: no jump on the box.
- **The jump, seen frame by frame** (`docs/stills/jump_today_d0169.png`, `jump_oldbody_d0169.png`, local): in the air
  the body holds ONE pose for the whole of every jump (knees tucked, arms wide: the pack's Jump_Loop does not move in
  its first 0.8 s). No push-off, no change up or down; a landing while moving has no landing. That tuck is the
  "cannonball" D-0007 turned down on 2 Nov; it came back with the new body (D-0064). The old pack's running-jump clips
  (D-0007's choice) play well on the new body.
- **Jump plan, after the check** (two read-only checkers, 12:19 to 12:32; results in
  `%TEMP%\shiftjam-stage\salvage\hallway_plan_check_2026-11-23.json`): ONE jump made from the three old running-jump
  clips, its frame picked by where the body is on its way up or down (a number the motor sets), the clips' own lift
  taken out, the landing blend cut short by the next jump (chained hops keep their take-off). Long fall, standing
  landing, ledges, the zip line, pads, first person: as today. No net code. Squash later, through `FX/Squash.cs`.
  Three files (`PlayerPortBuilder.cs`, `PlayerPortBuilder.Controller.cs`, `PlayerMotor.cs`) and the two controllers.
  Two engine behaviours are unproven from the files (a state timed by a number; whether un-baking the height removes
  the lift): the new narrow menu checks both in the editor before he plays, and each has a fallback.
- 🔴 **Do NOT run Shift Jam > Player > Build Player Port**: it opens four scenes one after the other with no save
  prompt, changes the Player and saves them (`PlayerPortBuilder.Scenes.cs`), and still thinks there is no Player
  prefab. The jump work adds a narrow entry (clips + the two controllers only, refuses in Play).
- **Rope plan (his idea):** the Goblin game has a full rope (`My project/Assets/Scripts/Traversal/Rope.cs`,
  `RopeSwinger.cs`: grab with E or by flying into it, a pendulum the stick pushes, climb up / slide down, Jump lets
  go and flings, the rope bends and whips). Shift Jam has what it plugs into: the Dart Line's "a line moves the body"
  (`PlayerMotor.SetPull` / `EndPull`), hands on a thing (`CarryPose`), E prompts. First experiment: a Rope part
  (prefab, any scene), a rider on the player (toy only, third person, one player), one rope from the ceiling just
  past the box's far edge with its low end out of reach from the floor. It must sit at the TOP LEVEL of the
  Hierarchy (a hallway rebuild wipes what is inside R3). Limits: no jump on the box top (so E at the edge or step
  off into it); no hang clip in the pack (hands by IK, legs tucked, the ladder clip for climbing).
- **Also found by the check:** nothing that exists today works as a prize before the gun (x 89). Other answers kept
  for later: close the two strips with boxes (30 minutes, no code); armory charms as finds on climbs (one session);
  cut the stairs to 6 books and a box 6.6 high (an hour; gives 7 of headroom, so a running jump into a rope works).
- **12:40 his go: "IM IN WOW, can you automate for me".** Read as: build both (the jump first, then the rope) and do
  the editor steps myself through his open editor; no Play runs, nothing that takes focus; how it feels stays his.
- 16:1x: the jump is in (entry above). The rope contract is written and checked; its build is next.

## 23 Nov 2026 12:1x — ARMORY BENCH: HIS TWO MENUS RAN, THE BENCH IS PLACED IN GREYBOX (D-0167): IN THE SCENE
- He ran both menus at 12:06 and asked me to place the bench ("can you place them in for me?"). The bake logged what
  was expected: 10 skins, 24 parts (Charms: 24), 3 guns. The bench is the pack's Container_01 at twice its size:
  1.68 x 0.62 x 0.97 (knee height on the toy); the gun's copy turns 2.00 up, the sign is 2.90 up.
- Placed through his open editor (not in Play; Greybox had no unsaved changes): `WeaponBench` at the TOP LEVEL of
  Greybox at (289, 0, -250.5), turned 90, at the north end of the armory row, 7 past the supply crate. It touches
  only the floor. Scene saved; commit `f914318` (the scene, the prefab, `Resources/ArmoryCatalog`).
- His Scene view was in 2D mode (that is the "side view only" he saw). Switched off, view pointed at the bench.
- The 12:01 play (before the menus) ran with the armory code in the project: 0 errors.
- Look for: as in the entry below (steps 1 to 5 are done; step 6, the play, is his).

## 23 Nov 2026 11:0x — ARMORY LOOKS BENCH, BUILD 1 (D-0167): COMPILED OUTSIDE BOTH WAYS, IN THE PROJECT, NEEDS HIS STEPS
- His pick: "start with the base but if we can, we move towards working parts and full builds". This is the base.
- What it is: a workbench where a toy with a gun in hand presses E, a copy of the gun turns above it, and rows change
  the Skin (10) and the Charm (24 or none), live, saved per TYPE of gun (every one taken later comes the same way, also
  after quitting). A gun nobody changed is not touched. Six new scripts (`Scripts/Armory`, `Debug/ArmoryPieces`), one
  statement in `WeaponHolder.Equip`, a constant in `WorldBend`, one condition in `FirstPersonMode` (Esc at the bench
  no longer also leaves first person: found by the review).
- HIS STEPS (not in Play):
  1. Shift Jam > Armory > Bake Parts List. The Console should say "Baked 10 skins, 24 parts (Charms: 24), 3 guns
     (Pistol1, SMG1, Shotgun1)". Different numbers: tell me the line.
  2. Shift Jam > Armory > Make Workbench Prefab. Note the three size numbers it logs.
  3. Open Greybox; search Hub_Armory in the Hierarchy, click it, F over the Scene view; clear the search.
  4. Drag `Prefabs/Pieces/Weapons/WeaponBench` into the Scene view near the stands, a few steps clear of them.
  5. Check it sits at the TOP LEVEL of the Hierarchy, not inside Room (the builders wipe what is inside). Ctrl+S.
  6. Play as a toy: take a gun, E at the bench. W / S pick a row, A / D change it, Esc or Done closes.
- Look for: is the turning copy easy to see and a good size (in first person from close up it is likely above the top
  of the view: stand two or three steps back); is the bench a sensible size (it may be small); does WORKBENCH fit on
  its sign; does a charm poke into the hand or the view; does a fresh gun of the same type come in your look, also
  after stopping and playing again; first person: Esc closes the bench and you STAY in first person; refusals as a kid,
  with the gun holstered, with the knife.
- Not done: build 2 (the camera framing the copy, turning it by hand, the H sheet lines); the stands do not show your
  look; other players online do not see it. Working parts and stats come after this is played (the parts list
  already has the empty places for their numbers).
- The run: contract (designer + skeptic, 15 corrections) at 07:1x; one builder; two reviews; fixer; final check 16 of
  16. The usage limit paused it from 07:40 to 10:20 (it picked itself up).

## 23 Nov 2026 06:3x — ROOM LAMPS: THE SHADOW SIZE THEY WERE GETTING (D-0168): COMPILED OUTSIDE, IN THE PROJECT
- Seven room lamps cast shadows as point lights (six shadow pictures each); they asked for more than URP's shadow
  sheet holds, so URP halved them every frame and filled the log. They now ask for Medium (512), which fits.
- Look for: the Console no longer filling with "Reduced additional punctual light shadows resolution"; lamp shadows
  looking as before in the playroom and hallway (a little softer where only one or two lamps reach, e.g. downstairs);
  the flashlight's own shadow a little crisper near the lamps.
- Another scene showing the same line: open it, Shift Jam > House > Fit Room Shadow Sizes (D-0168), Ctrl+S.
- Step 2 (the real saving: only the room you are in casts lamp shadows) waits for his word and a profile.
- HIS PLAY 06:19 (5:49, D-0165 + D-0166 in, 0 errors): no word yet on the left hand or the sights. Unity imported the
  hand-written shader, materials and SightLook asset with no error.
- ARMORY BASE (D-0167), his "start with the base ... move towards working parts and full builds": design contract in
  progress (then one builder, staged outside).

## 23 Nov 2026 06:0x — SIGHTS YOU CAN SEE THROUGH (D-0166): COMPILED OUTSIDE, IN THE PROJECT, NOT YET OPENED IN UNITY
- His note: hard to see targets through the guns' reticles and sights. His go: "proceed on all".
- Now, in Play: every sight has a clear lens and a cyan reticle that is lit by itself (it shows in the dark stretch
  too): pistol a dot, SMG a ring with a dot, shotgun an open ring (its black scope picture and grey plate are gone).
  Aiming zooms less: 56 -> pistol 72, SMG 68, shotgun 75. The guns on the armory stands show the same look.
- FIRST THING when Unity opens: it imports a new shader, five materials and one asset that were written by hand. If a
  sight shows PINK, or the Console names `Data/Sights`, `SightOverlay` or `SightLook`, tell me: that is the one part
  that could not be checked here.
- Try (first person, each gun): aim at a target in the playroom, then in the hallway's dark stretch. Look for: can you
  see the target through the lens; is the reticle the right size and colour; does the zoom feel right; does anything
  look wrong on the stands.
- To tune, all in the Inspector: `Data/Sights/Reticle_*` (Colour, Size, Faces Drawn), `Sight_Glass_Clear` (Colour's
  alpha = how much lens you see); zoom = Sight Field Of View on each Dart prefab AND its row in WorkshopPieces (the
  builder owns those numbers). Out of Play the prefabs still show the pack's purple lens: the look is put on in Play.
- Not done, his calls: the SMG still rolls 45 degrees on aim (a level sight, or a top-rail sight on the SMG, are the
  ways out); the shotgun's sight stays 0.307 from the eye (0.40 would put the left hand past its reach).
- ARMORY IDEA (his: adjust builds at the armory, in game): studied, checked, written up in docs/ARMORY_FEASIBILITY.md.
  Feasible with limits. S = a looks bench (10 skins, 24 charms, live): 2 to 3 sessions, fits before the jam if started
  by 27 Nov. M = working parts (sights, muzzles, stocks, magazines, a gun light, a foregrip): 4 more sessions, after
  the jam. L = full builds (stats, saves, online, more guns): 6 to 10. NOTHING BUILT: it waits for his pick (8 calls
  in the report; the first is "S before the jam, or park it all?").

## 23 Nov 2026 05:5x — FIRST PERSON: THE LEFT HAND STAYS PUT ON THE GUN (D-0165): COMPILED OUTSIDE, IN THE PROJECT
- His note: in first person the left (grip) hand moved a little on the SMG while walking.
- Why: at the hip the hold was at the very end of the left arm, so it slid along the barrel with every shoulder
  movement (1 cm per cm). Now the body comes towards the gun until the left arm reaches (as it already did for the gun
  hand), so the hold has no reason to slide. One new number: WeaponHold > Support Reach (0.97).
- Try (first person, SMG then shotgun): walk and strafe at the hip; aim and walk; look up and down while walking. The
  left hand should hold its place on the gun. Look for: anything of the body coming into view when looking up (the new
  slide eases off between 40 and 60 degrees up: WeaponHold > Support Reach Look Up), how the arms look when the SMG is
  aimed (the body moves about 7 cm towards the gun there), the shotgun's hand against its pump.
- Still there, on purpose for now: a small wobble (under 1 cm) looking down past 30 degrees and with the shotgun aimed
  (the wrist's turn limits, a different change); the elbows move a few cm a step.
- Checked without Unity: outside compile 0 errors, a numeric copy of the arm code, one independent review (its catch,
  the body rising into view when looking steeply up, is in). The kept probes were not run (Unity closed, he is away).

## 23 Nov 2026 05:3x — CHECKPOINT: THE 04:55 WORKFLOW WAS CUT BY THE USAGE LIMIT AT 05:22 (NOTHING OF IT LANDED)
- His words since: "its not the trigger hand but the grip hand, the left hand"; the armory idea (adjust builds at the armory,
  in game); "proceed on all, keep the work light as ill be AFK in AOE4"; after the cut: "proceed, fable limit was reset".
- Run wf_78e7348c-085 (hand creep + armory study). Finished and kept (`%TEMP%\shiftjam-stage\salvage`): both armory
  readers, the hand "reach" analysis. Cut: two hand analysts, the armory report. Never started: design, build, reviews.
- Carried on leaner: the hand fix (D-0165) is built from the finished analysis, then checked by a small run; the armory
  report and the sights review restart as a small run. No Unity runs: the editor is closed and he is in another game.
- Hand cause, from that analysis's numeric copy of the arm code (it reproduces four 19 Nov probe readings): at the hip the
  SMG's support hold asks 99.9% of the left arm and the code allows 98.5%, so the hold slides back along the barrel on
  every frame, 1 cm per cm the shoulder moves; looking up adds about 0.5 cm per degree. The walk clip moves the
  shoulders because only the head is pinned to the eye. Fix chosen: in first person the body slides to the gun for the
  LEFT arm as it already does for the right (new Support Reach, 0.96 of the arm), so the hold never has to slide.
- Sights (D-0166): staged in `%TEMP%\shiftjam-stage\sights`, compiles outside; lands after the hand fix.
- D-0164 (turntable) WAS PLAYED by him at 04:46 (3:26, 0 errors, the toy-box core lit at 0:40); no word on the look.

## 23 Nov 2026 04:2x — TURNTABLE: HANDS ON THE RIM, HE WALKS IT ROUND (D-0164): COMPILED OUTSIDE, IN HIS EDITOR
- His note while playing: E on the turntable did not move the kid; he wants the kid to move with the wheel or at
  least have his arms on it.
- Now: both palms on the rim (top edge, else its face), he side-steps round with the disc facing the hub, the camera
  stays put; blocked by a wall or a block, the disc stops turning that way. A light in hand goes to its slot on the
  grab; the gun hides while holding. Any Grabbable gets the hands.
- Try: Greybox, toy size, E at the turntable's rim, A / D. Look at: where the palms land, the side-step, what happens
  against the toy box. Tune on the turntable's Grabbable: Hands Apart, Hands Fade, Block At, Turn Speed, Ease.
- Not checked by me: the look of it (no play run; palm marks not probed against the real disc). No lean into the push.
- Open from his playtest, plans owed (analysis done, awaiting his go): the SMG hand creeping on the gun in first
  person while walking; the aim sights are hard to see targets through.

## 23 Nov 2026 04:0x — GRENADE BURST GROWN TO THE TRUE REACH (D-0163, his pick "a"): COMPILED
- The visible burst read as about half the 4.5 reach (bits up a 60 degree cone at 40-100% speed, shrinking, falling).
- Now: a flat ground skirt of 36 bright bits reaches the full reach with the shockwave ring, a smoke skirt rolls to
  0.85 of it, and the spray is thrown further (Burst Reach 0.9 -> 1.3). Damage reach unchanged. Tune on the Grenade
  prefab: Burst Reach, Ground Bits, Ground Smoke, Ground Smoke Reach. Commit f0fc29f.
- Editor opened 04:07 on `Assets/_Recovery/0 (1).unity` (Unity's copy of an unsaved scene from 22:03 on 22 Nov: the
  editor was closed without saving). Greybox itself was not touched; his call whether the recovery copy holds wanted edits.
- PLAYED 22 Nov 21:52 (play log, 11 min on D-0162): the toasts and turntable have been played; no verdict heard.

## 22 Nov 2026 21:4x — TOASTS (D-0162, HUD step 1 of 3) + A / D TURNTABLE (D-0161): IN HIS EDITOR
- HUD mockups (7 directions + toast board): https://claude.ai/artifact/4gN4jHdwr4EJutcfVhmPrT. His pick: A+B, diegetic where possible.
- One toast system (Toy Box stickers, top middle, kinds + sounds, merged repeats, once-per-save tips); all old hint lines moved onto it; new: first pickups with keys, ammo box, core woke, first dazzle. Look over: Shift Jam/UI/Show Sample Toasts (Play).
- Turntable: grab (E), A / D turn, you stand still (committed 1a0d213).
- Next: step 2 light HUD (shared style + zones; ammo / health / hotbar / charge restyled), step 3 diegetic (E prompt tag on the object, Light Target ring, ammo tag at the gun).

## 22 Nov 2026 17:5x — LIGHT BEATS IN THE BEDROOM + HALLWAY, DAZZLE FX, GRENADE BURST, DOT ONLY WHEN AIMING (D-0152..0155): IN HIS EDITOR
- Toy box: its grow core starts dark; push the giant lit flashlight round until its beam wakes it (first puzzle).
- Under the bed: a dark cave with the player's own toy flashlight, darts, grenades and a note only light shows.
- Hallway dark stretch now really dark (D-0152); beam 20000 / 350 at kid size; soldiers show stun stars + cry when
  dazzled; grenade burst fills its reach + shockwave ring; the dot only while aiming or firing.
- Try: New Game -> push the light onto the box's core -> grow -> ... shrink -> under the bed with the light.
- Open: the toy-box push feel (weight, damping) needs his hands; the note's words are placeholder.

## 22 Nov 2026 16:0x — INDEPENDENT HANDS, THIRD + FIRST PERSON (D-0144, systems plan step 2): IN HIS EDITOR
- Flashlight in the LEFT hand, gun in the right, at once: click fires, aim (RMB/LT) raises both and focuses the light,
  L (pad: hold D-pad up) switches the light or takes it out. X holsters the gun first. A two-handed gun or plank puts the
  light away; it comes back after. Hotbar lights both slots. Rolls and blocks work with the light out.
- First person: the light stays in hand, held in the view body's left hand (no more lit torch left in the world).
- Try: pick up the bedroom torch, take the pistol out (both lit in the bar), aim and shoot with the light on; press L;
  V for first person and look round; take a rifle (light goes away) and put it away (light comes back).
- Not yet: others online don't see your light; a box grab needs the light put away first.
- PLAYED by him: "looks to be working now!".
- D-0145 (16:1x, step 3): tools go through the house's doors with you (bar order, light on/off, size, which
  hand, gun out or holstered). Try: flashlight in hand, pistol out, through the Colour Corner door and back.
- D-0146 (16:3x, step 4): Prefabs/Tools/Flashlight.prefab; both scene flashlights are copies of it (each kept its own
  values); Carryable Made At Toy for toy-sized placed tools.
- D-0147..0149 (16:4x): the light aims at the surface under the dot (and the dot shows when aiming it);
  hold G for a grenade arc + blast ring (let go to throw); LightTarget + LightReveal + LightGlow + ToySoldier Dazzle.
- D-0150 + D-0151 (16:5x, landed and placed): DarkZone part; the hallway's dark stretch from parts: a
  toy flashlight at x 98 + sign, DarkStretch x 112..234 (lantern kept lit), soldier LightTarget -> Dazzle, charge core
  dormant until lit. Try: walk the hallway from the start as the toy.
- Open, his call: the grenade ring is the true damage reach (4.5); the visible burst is smaller: (a) grow the burst, or
  (b) shrink the reach. Next: step 7 (catalog, mostly done) and whatever the playtest of the dark stretch says.

## 22 Nov 2026 15:2x — ONE PLAYER PREFAB (D-0143, systems plan step 1) + BULB GLOW (D-0142): IN HIS EDITOR
- Prefabs/Player/Player.prefab; Greybox, Workshop, Raceway, Colour Corner's Player each an instance of it, converted in
  place (camera targets hold, 0 broken references in all four scenes); the house's player gained SafeGround; Colour
  Corner keeps AmmoBelt + Loadout as its own. NetPlayer = a variant of it (network id stored 3123185403, in its list).
- Parts catalog started in docs/ARCHITECTURE.md ("Parts").
- PLAYED by him after the change: "aside from that, it feels pretty good". Found while playing: in first person the
  flashlight's slot key takes it out with the Carrier parked, so it lies lit where the hand last was ("LMB Light" shown);
  and first person has no tool hold at all. Both go into step 2 (the hands, first person included).
- Next: step 2, the hands model (independent left and right hands); design given, awaits his go.

## 22 Nov 2026 15:1x — AIM LIKE ALAN WAKE 2 + FLASHLIGHT FOCUS (D-0141): LANDED IN HIS EDITOR, NOT COMMITTED
- Not aiming: the body no longer turns to the aim; the waist twists toward it (up to 45 across / 50 out) and the arm
  reaches the rest. Aim held (right mouse / LT) with a gun or the flashlight: body faces the aim, walk any way at 0.6
  speed, over-the-shoulder aim camera. Flashlight aim = focus (narrow, 2.5x bright, 1.35x reach, brighter cone; turns
  on for the aim if off). Tune: WeaponHold > Waist twist; PlayerMoves > Aim Move Share; each Flashlight > Focus.
- See it: bedroom flashlight, walk while looking around (no body turn), then hold right mouse and strafe.

## 22 Nov 2026 14:4x — FLASHLIGHT FOR KID AND TOY + BEAM IN THE AIR, FASTER WALK, BOOK LADDER TOP (D-0138..0140): LANDED IN HIS EDITOR, NOT COMMITTED
- His "the light doesn't seem functional ... USE the light as kid AND toy, scale matches", then "a" (movement too slow).
- Found: the house flashlight's beam (Flashlight_01) was at brightness 5 (the wardrobe torch 3000): it lit nothing at a
  kid's size. And the flashlight was kid-only: greyed "too big" at toy size.
- Now: a tool in the bar takes the hand's size (picked up, taken out, after each shift): toy 1/35 of the kid's. The beam
  goes with it (reach with the size, brightness with its square), so it lights the same patch round you at either size.
  A toy can pick up a toy-sized flashlight; a kid picks up any (it grows). Beam brightness is the Flashlight's Beam
  Intensity (3000 at kid size, replacing the light's own). Walk 5.5 -> 7, sprint 8 -> 11 (Data/MovementSettings).
- D-0139 book ladder top flicker: the last two books of a ladder topped out level (UpStairs Book10/11); the landing
  book now sits 5 cm lower (builder + menu Shift Jam > House > Fix Book Ladder Tops, to run once with Greybox open).
- D-0140: while on, the beam shows in the air as a soft cone (BeamShaft; tune on the Flashlight: Shaft Length / Lens /
  Strength).
- Landed 14:48 (D-0138/0139) and 14:49 (D-0140). Ladder menu run by him 15:1x: UpStairs + Flight0 landings 5 cm under the last step (checked).

## 22 Nov 2026 09:5x — ARM KEPT OUT OF THE BODY AND FACE (D-0136, D-0137): COMPILED OUTSIDE + BATCH-PROBED, NOT IN A BUILD
- D-0137 (his "first pic still awkward"): pointing UP and across, the arm reaches less across (35 level -> 10 fully up) and the
  body turns sooner; the fist is kept out of a ball round the head. Probe: fist/torch nearest the face 16 -> 22 cm.
  Stills: docs/stills/arm_reach_up_d0137.jpg. Tune: WeaponHold > Max Turn Across Up, Head Centre Up, Head Clear.
- His F12 stills (21 Nov 23:17): pointing the flashlight behind him swung his right arm through his chest and neck.
- Now (flashlight and pistols): the right arm reaches only 35 degrees across the body (100 out to its side); past that
  the BODY turns toward the light; the elbow and forearm are kept in front of the chest.
- Probe against the kid's real torso: arm up to 15.5 cm inside the body before, 0.8 cm now. Stills:
  docs/stills/arm_reach_d0136.jpg. Numbers to tune: Resources/WeaponHold > Max Turn Across / Out, Body Turn Margin,
  Chest Half Width / Depth.
- See it: editor, the bedroom, pick up the flashlight, swing the camera round in front of him. Uncommitted (his call).

## 21 Nov 2026 22:4x — THE LARGE PASS (his "proceed"): D-0132..D-0135 IN v17 (BUILT + CHECKED 22:5x, 5 scenes, 0 errors; UPLOAD IS HIS)
- Hitch catcher: frames over 0.3 s go to Bug notes/hitches.txt (beside the F12 notes) with what was going on.
- The in-game HUD scales by screen height (his ultrawide shows it ~14% smaller); menus unchanged.
- Online, house doors take the whole party after a 5 s countdown (Colour Corner, and the garage door to the Stadium's
  race track); a new arch in the Stadium arena leads to the playroom. The Stadium keeps its Raceway copy (its cars are
  the networked ones). Online the course has no start or end card.
- Jam page rewritten (docs/ITCH_PAGE.md: what the game is now, online, controls from the real bindings, the AI
  disclosure corrected, credits from the v16 build log, the submit steps); README's controls, AI line and credits too.
  FLAG (his call): the old line "no models from AI generators ship" was no longer true (script-made orb, portal ring,
  nitro star; Claude-written on-screen text): both files now say so; his ✍ marks remain.
- Next: "ship" for v17, then his playtest: a solo run of the house, then two players (doors, soldiers, props, pickups).

## 21 Nov 2026 21:5x — FLASHLIGHT GRIP + SMALLER INVENTORY BAR (D-0132): COMPILED OUTSIDE
- His screenshot (21:34, v16 from Downloads): the flashlight's tube ran back out of the fist into his wrist. Now held
  at its handle end, tipped a little to the thumb's side (Resources/WeaponHold > Tool End In Fist 0.05, Tool Tilt 10).
- His "inventory bar pretty large": slots a third smaller (96 to 64); the shift batteries no longer sit on the bar.
- See it: editor, the house, pick up a flashlight (and look at the bar). Or "ship" for v17.

## 21 Nov 2026 20:4x — CO-OP STEP 2 (D-0131): THE HOST RUNS SOLDIERS, PROPS AND PICKUPS: v16 BUILT + CHECKED (5 scenes, 0 errors), UPLOAD IS HIS
- His "proceed with coop step 2": in a party (Stadium or house) the host's PC runs the toy soldiers, breakable props and
  pickups and everyone sees the same ones: anyone's shot hurts the same soldier, it falls on every screen, its darts
  hurt whoever they hit; a prop breaks for everyone and comes back when nobody stands there; a pickup goes to whoever
  touched it first and vanishes for all. Single player untouched.
- Done without touching his scenes: every PC numbers them the same way when the world loads (CoopWorld) and checks
  the numbering with the host's; messages ride the new NetWorld part on each player (PartyBuilder adds it).
- Fixed on the way: other players' copies "took" ammo boxes on your screen for nobody (since D-0128).
- v16 built on his "ship" (`ship.ps1 -NoUpload`; he runs `-Existing` to push). v15 went live 20:3x (he pushed it).
- Needs two players to see any of it.
- Old builds: v12 and v13 deleted (his "remove old builds"); v14 (live on itch, fallback) and v15 kept.

## 21 Nov 2026 19:14 — OTHER PLAYERS' RELOADS (D-0129), MELEE SWINGS + GRENADE-THROW ARMS (D-0130): v15 BUILT + CHECKED 20:15 (5 scenes, 0 errors), UPLOAD IS HIS
- His "Begin animating it" (v14's known limit): another player's reload now plays on your screen as it does on theirs:
  arm down, gun tipped in front of the chest, magazine out and back with the free hand, the two reload sounds from
  where they stand. NetCombat sends the reload's length; their look-only copy plays it with the owner's own reload code.
- Needs two PCs on the same new version to see it (v14 and v15 cannot join each other).
- The upload: auto mode refused ship.ps1's push to itch, so `ship.ps1 -NoUpload` built v15 and he runs
  `ship.ps1 -Existing -NoPause` (checks the newest build again, pushes it, waits until itch has it live).
- His "Yes proceed with all" (19:2x): other players' knife and foam-finger swings (with the swing sound) and their
  throwing arm (wind-up and throw; the grenade already flew) now show too, played by the owner's own code on the copy.
- Co-op step 2 still awaits his "proceed" (it was not in the message he answered).

## 21 Nov 2026 16:40 — D-0127 SHIP COMMAND (WORKS: v13 shipped with it end to end)
- `docs/tools/ship.ps1`: build -> check -> upload -> live in one go (he can right-click it; Unity must be closed).
  Builds now land in `Builds/Windows/ShiftJam_vN`, ready to ship (no share copy; LLMUnity's libraries dropped in the
  build); logs in `Builds/Windows/logs`. `-Status` shows what itch has live.
- Unifying the builds, agreed order: (1) ship command DONE, (2) co-op step 2: the host runs soldiers, breakables and
  pickups, (3) step 3: doors take the group (then the Raceway copy in the Stadium goes; Stadium and house joined by
  a door), (4) single player as "a party of one" (one player, one code path; his call owed: whose progress counts
  when a friend joins). Along the way: profile the 1-2 s hitches; the online code review (Workflow only on his ask).
- Disk: Builds/Windows holds 12 GB (v7-v12, each twice: vN + share copy), C: 16 GB free: prune on his OK.

## 21 Nov 2026 evening — CHECKPOINT: v11 ON ITCH, FIRST REAL TWO-PC TEST (HIS BROTHER) STARTING
- Online: Relay, Online/Parties, version-tagged parties, reconnect, Stadium + pickups + Raceway + online cars, shots,
  grenades, guns, name tags, kill feed, F12 notes, health/shield, the camera follows behind, the house as a co-op
  sandbox (Host House Party). itch: https://hyphysaurus.itch.io/shift-jam-playtest (Restricted, download keys),
  butler in C:\butler (logged in; his settings allow /mnt/c/butler/butler.exe). Push: see D-0123.
- NEXT (his OKs): co-op step 2 (host-run soldiers and breakables), step 3 (doors take the group), then the 12-item
  list (PvE Funny Characters, King of the Crown, TDM/CTF, synced races, emotes, pick a character, the visual pass
  rest: AO/look judged in Play, COZY, Kenney cursor, HUD, juice; the tank). His title art: he mentioned updated
  titles, location not given yet. The 8-agent code review was refused (his rule: workflows only by name).

## 21 Nov 2026 14:3x — VISUAL / SOUND / FEEL PASS STARTED (D-0119): THE LOOK APPLIED, GRAPHICS OPTION
- Head `342bb8b`. The look is in URP's global default profile (every scene); editor stills cannot show
  post-processing, so HE judges it in Play (too warm? bloom too much? vignette?). Undo = revert
  Assets/Settings/DefaultVolumeProfile.asset + PC_Renderer.asset.
- NEXT: sound (cheers on knock-outs, pickup/teleport/respawn/shield-break/hit sounds from the 2000 SFX pack under
  _Imports; a music player with a track per scene: HE picks the tracks by ear), then feel (hit flash + shake,
  respawn dissolve, pickup sparkle, knock-out confetti), then outlines and the Kenney cursor.
- Still owed before v7: his two-window test.

## 21 Nov 2026 14:2x — CHECKPOINT: FRIEND-BUILD PREP DONE (D-0117 shots/gun/names/grenades seen, D-0118 name box, scores, bug notes, ping): BUILT
- Head `9397db3`. His "proceed with all" on 12 items. DONE: 1 name box, 2 kill feed + Tab scores, 3 F12 bug notes
  (builds), 4 ping + lost connection. NEXT (in order): HIS two-window test -> the v7 build (BuildTools, plain) ->
  he plays v7 -> friends. Then: 5 PvE waves with Funny Characters (host-run enemies), 6 King of the Crown,
  7 TDM then CTF, 8 synced races, 9 emotes (Synty Emotes, owned), 10 pick a character (Funny Characters; rig risk),
  11 the visual pass (base look, COZY, Kenney cursor/crosshair, HUD set, juice), 12 the tank + gunner seat.
  Each of 5-12 gets a short plan for his OK first.
- HIS TWO-WINDOW TEST: names on tags (type one on the title), shoot each other (darts, the gun in hand, the tag's
  health bar), a grenade near the other (one hit, not two), Tab scores + the kill feed, drive a car while the
  other watches, try the other's car ("Taken"), stop the host window: the other should go back to the title with
  "Lost the connection".

## 21 Nov 2026 14:0x — PICKUPS + FLOOR + TITLE FIX (D-0115), RACE TRACK + ONLINE CARS (D-0116): BUILT
- He played the Stadium solo (Relay works after the Unity restart: code D69KDL): "it's working".
- Now: sand field, pickups spread, a gate east to the Raceway copy, 4 online cars. Stills: docs/stills/d0116_*.png.
- HIS PLAYTEST: solo: pickups (heart only when hurt, ring only when the shield is down), the east gate, drive a car,
  the gate back. Two windows (MPPM Player 2): one drives, the other watches; try to get into the other's car.
- Then the v7 build.

## 21 Nov 2026 13:2x — THE STADIUM HUB DRESSED (D-0113, visual pass step 3): BUILT
- Battle Stadium's ring and crowd round a field of inflatable cover, mirrored team sides, flank platforms with
  trampolines, a stage in the middle (the first spawn). Comebacks at the spawn furthest from everyone else.
  Stills: docs/stills/d0113_stadium_*.png. Next: the base look (post-processing) on every scene, then COZY.
- HIS PLAYTEST (MPPM, Host/Join): run the field as a toy: cover the right height? trampolines onto the platforms?
  anything you get stuck on or fall through?

## 21 Nov 2026 13:3x — HEALTH + SHIELD FOR EVERY PLAYER, FAST RESPAWN, HEALTH ONLINE (D-0112): BUILT
- Course too: soldiers' darts now hurt (D-0082 changed). Bars bottom right. Knocked out: Jump/Fire after 0.6 s skips
  the 2 s lie; back with full health, shield, guns and grenades. Numbers: make Resources/PlayerHealth (Create >
  Shift Jam > Player Health Settings) to tune; defaults play without it.
- HIS PLAYTEST: Greybox, the hallway soldier and the maze: is the damage fair? the bars readable? Get knocked out and
  skip back with Jump. Workshop: shoot yourself with a grenade. Online (MPPM Player 2): shoot each other.

## 21 Nov 2026 13:1x — ONLINE PARTY PLAY FIRST PASS (D-0111): HOST / JOIN BY CODE + THE STADIUM HUB, BUILT IN HIS EDITOR
- Friends on their own PCs with keyboard and mouse: online, via Unity Relay. Netcode 2.13.3 + Multiplayer Services
  2.4.1 installed (`e6545d0`). Title: Host (code copied) / Join (reads a copied code). Everyone lands at one spawn
  in the Stadium hub (a first cut: Battle Stadium's ring on a round field).
- HIS PLAYTEST (two players on this PC): Window > Multiplayer > Multiplayer Play Mode, tick Player 2, Play. In the
  main editor: Host (the code is copied; a party line shows at the bottom). In Player 2's window: Join. Both should
  stand in the Stadium; walk, jump, shift: does the other see it? Esc > back to title leaves.
  If Host fails with a Relay / sign-in error: the Unity dashboard may need Relay switched on for this project.
- Order agreed: shooting online -> the Stadium built properly (his "optimize to the assets") -> TDM -> FIRST FRIEND
  BUILD -> vehicles (+ gunner seat) -> CTF -> the hub / Raceway / Colour Corner online.
- `Assets/_Recovery/0.unity` (Unity made it on open) is byte-for-byte Greybox: safe to delete (his call).

## 21 Nov 2026 11:5x — PARTY PLAY FIRST PASS (D-0110) + D-0109 SCRIPTS LANDED + GLIDER ERROR FIXED: COMPILED OUTSIDE, NOT RUN (he was in WoW; Unity closed)
- Committed the 52 waiting files (`7b2ae27`, D-0102..D-0108). D-0109's scripts copied in from the stage (`129dbde`):
  🔴 still owed in the editor: Shift Jam / House / Land Downstairs, then Land Dart Line (they place the anchors and
  the gap toy's idle). Unity will make .meta files for the new scripts on open: commit them.
- Glider: the `Paper_Plane_01` vertex error (3 plays) fixed: the code reads only readable meshes, and the plane's
  import is set Read/Write (`_Imports` is not in git: a fresh pack import needs that box ticked again).
- D-0110 party seats: Start on a pad joins (up to 4), split screen, each player its own camera, aim and pad; seat 1
  = keyboard and mouse. Only in a scene with PartyJoin; the course is unchanged.
- HIS PLAYTEST (when back): 1) solo Greybox as before: does anything feel different? (it should not). 2) In the
  Playroom or Workshop, menu Shift Jam / Party / Add Party Join To Open Scene (don't save the scene), Play, Start on
  a pad: a second player appears, the screen splits; move, aim, shoot with each. How many pads does he have?
- Open: the 1-2 s hitches in every play since D-0102 (no single event before them; several right after the window
  lost focus: maybe editor only): a profiler capture with him there. Next party passes: per-seat HUD, the Foam
  Fight arena + score.

## 21 Nov 2026 02:5x — THE DART LINE (D-0109) + THE GAP TOY IDLE: WRITTEN AND COMPILED OUTSIDE, NOT LANDED (he was gaming)
- Staged: `%TEMP%\shiftjam-stage\pass15` (Dart Line, pulled motor state, glider fold, toy-only items) and
  `pass14` (the gap toy's idle). To land: copy in, refresh, then Land Downstairs, then Land Dart Line.
- HIS PLAYTEST after landing: take the Dart Line in the armory, the practice shelf, wardrobe pull-up then the zip to the
  desk, the bed, and up out of the living room through the hole.

## 21 Nov 2026 02:1x — GRIPS FIXED (D-0106) + THE INVENTORY BAR (D-0108): IN HIS EDITOR; NOT COMMITTED
- Grips: the torch now sits in a closed fist pointing ahead (the hidden glint had put its grip a hand's width off; the
  handle angle bent the wrist 90). Knife in the fist, swing moves the arm; foam finger worn. Checked in one still.
- Inventory: slots 1-4 (toy 2, kid 4), wheel / D-pad step; the flashlight is a slot item (stowed, not dropped, on a
  shift; greyed at toy size). Bar along the bottom with pictures. 1/2 are slot keys now, not weapon cycle.
- HIS PLAYTEST: pick up the torch as a kid, swap to the pistol and back, shrink and grow, swing the knife.
- Open: the T-posed toy by the gap; the book flicker (needs his "now"); tools not carried to other scenes or saved.

## 21 Nov 2026 01:0x — THE HUB CLEARED TO A PLAN (D-0107): IN HIS EDITOR; GRIPS (D-0106) STAGED, NOT LANDED; NOT COMMITTED
- Playroom: 195 loose floor things removed (579 -> 384), the rest gathered into a craft pile, a block pile and a puzzle;
  books on shelves only; mats one colour per cluster; six zone signs. Every beat untouched; the expressway is the ring road.
- D-0106 (melee and flashlight held in the fist, the swing moves the arm, foam finger worn, first-person hands on melee):
  written and compiled outside, waiting for his "go" to land. Staged at `%TEMP%\shiftjam-stage\pass10`.
- No backyard exists (post-jam in BACKLOG); the downstairs front door is dressing.
- HIS PLAYTEST: walk the hub as toy and kid: can you tell where things are and how to get there?

## 20 Nov 2026 21:5x — THE LIVING ROOM CLEANED UP AND GROWN (D-0105), GLIDER CONTROLS + BOOSTERS (D-0104), ENTRY-WAY FLICKER: IN HIS EDITOR; NOT COMMITTED
- Downstairs is 10 x 6 tiles: living room, entry hall with the front door, stairs up (gated), kitchen run + island,
  dining nook. Painted walls and trim, oak planks, kitchen tile, windows with daylight. Checked in stills only.
- 10 tan soldiers (an officer on the dining table), one gate for all 10.
- D-0104: dive (Sprint) / float (Crouch) on the glider, a desk fan and rings, the ring under the gap; the mouse hole back moved in front of the wall (checked by a ray).
- The hole's edge flicker fixed (shaft stops on the ceiling strips); fall-out height -200.
- HIS PLAYTEST: glide down through the gap ring, the fight across kitchen and nook, the room's look.
- Open: the T-posed toy by the gap; the book flicker he still sees (needs his "now" at the spot); the inventory plan
  awaits his answers.

## 20 Nov 2026 13:2x — CURVED WORLD BEATS (D-0102) + DOWNSTAIRS ARENA (D-0103), GLIDER LANDED AT LAST: IN HIS EDITOR; NOT COMMITTED
- Garden as a little planet from the window (0.8); the room pulses round the player on every shift.
- Under the pencil bridge: the living room / kitchen, the Tan Splinter's six soldiers, the toy door home on their rout.
- The glider is on the playroom desk (it never was before); the playroom mouse hole leads back to the hallway.
- A charge core at the tall end's mouth; the stair books no longer share side faces.
- HIS PLAYTEST: the whole loop (bridge look, the toy's words, desk plane, mouse hole back, glide down, clear the kitchen,
  door home); the shift pulse strength; the garden.
- Open: the T-posed toy by the gap; the downstairs wallpaper.

## 20 Nov 2026 12:4x — BREAKABLE PROPS (D-0101): LANDED IN HIS EDITOR; NOT COMMITTED
- 64 props break into Fraggo pieces that dissolve away; each comes back (dissolving in) after 20 s.
- HIS PLAYTEST: shoot blocks, cups and cubes in the playroom, the cover box in the hallway; judge how many darts, the
  pieces' fling, the dissolve's edge, the 20 s.
- Note: the pieces are made from the licensed pack and stay out of git; a fresh clone needs the menu run once.

## 20 Nov 2026 12:3x — UI AUDIO, SOLDIER ANSWERS A SHOT, HALLWAY DRESSED, BOOK FLICKER FIXED, PISTOL GLINT, CAR EXPLOSION ON TRIAL (D-0100): LANDED IN HIS EDITOR; NOT COMMITTED
- Every menu clicks, moves and backs out with the Playroom pack's UI sounds; toasts and laps chime.
- The hallway soldier faces the toy, sees 32, shoots 28, takes 8 darts; any soldier shot turns and answers.
- 34 lost things along the hallway walls; the book stairs no longer flicker; the pistol glints and has a light.
- Cars explode: fireball (A/B trial: wreck two cars, the console says which), flash, shove, boom.
- HIS PLAYTEST: menus by mouse and by pad; the hallway soldier; the dressing (density, anything in the way); blow up two
  cars and pick A or B.
- NEXT (agreed): Fraggo breakables + Dissolve (broken things come back after a while, like the soldiers); Curved World
  beats (the window's little planet, the shift's twist: his pick); then toy verbs or the hookshot.

## 20 Nov 2026 11:4x — TITLE ART BIGGER + ON THE END CARD, HALLWAY SIGNS ON TAPE, THE TOY DOOR OUT, NO INVISIBLE WALLS ON SHOTS (D-0099): LANDED IN HIS EDITOR; NOT COMMITTED
- Compiled outside Unity first, then landed between his plays; the hallway pass ran in his editor and saved Greybox.
- **Title:** his drawing about 23 % larger on the menu, pops in and breathes; every window shape uses it; on the end card
  above the words. Icon crops for his pick in `docs/stills/icon_option_*.png` (not set).
- **Hallway:** all six cards are marker on tape. The way out is the bedroom's puzzle again: a toy door on the shelf (it
  was hidden behind the playroom's wall, as was the old glow), a kid's switch on the shelf's front (or a dart).
- **RACEWAY card** slid 24 along the wall, clear of the hoop.
- **Darts and the camera** no longer stop on the Expressway's 106 invisible guards (layer 9 CarGuard).
- HIS PLAYTEST: the title (size, pop, breathing: too much?); the tall end from the floor as a kid (is the little door
  seen? the warm light in front of it), the switch by hand and by a dart, the door opening, the toy through it into the
  playroom; the tape signs reading (letters pop on as you come near); shooting along the Expressway.
- OPEN: the icon pick; delete the unused stacked title PNG?; the itch header (not made).

## 20 Nov 2026 10:1x — THE OPENING (D-0097) AND THE 3D LETTERING SAMPLE (D-0098): BUILT, CHECKED HIDDEN; NOT COMMITTED
- **The opening (D-0097):** New Game only. Dark, the flaps open, warm light and dust, a tiny shift orb swirls down onto the
  toy and strikes (flash, slow motion, shake), the toy gets up as the camera rises behind it, then the player's camera.
  Hold a key to skip, Esc skips at once. Continue starts standing. Sounds filled (CourseSounds: lidOpen, sparkFall,
  sparkHit, getUp). Numbers in `Data/OpeningSettings.cs` (no asset yet: the defaults play; make one with Create > Shift
  Jam > Opening Settings in a Resources folder to tune).
- **The lettering sample (D-0098):** Sign1_Move on packing tape with marker letters that pop on; THIS WAY UP / FRAGILE
  stamped inside the toy box, tumbling off on the burst; Text Animator on the charge notice and the E prompt. The tall
  end's sign reworded in the scene ("the glowing hole in the end wall, on the shelf").
- **Play starts from the title in the editor** (`Debug/PlayFromTitle.cs`, `4843efd` + `0008dda`; menu Shift Jam / Play From
  Title to turn off).
- **Checked hidden:** the opening probe 29 of 29 (title up and the toy standing behind it; New Game: lying, no control, HUD
  hidden, black; flaps open, the spark out, the strike starts the get-up with slow motion; over by itself in about 6 s,
  on its feet, control back, time 1, at the spawn, HUD back; the stamps and the tape sign made; the sign pops on near; the
  notice parses to its words; the burst sets every stamp letter loose; a second New Game skipped: over at once, all
  back). Stills (local): `%TEMP%\shiftjam-stage\opening\stills\` (sheet.jpg, sheet2.jpg, sheet3.jpg). The walk: 103 of 106,
  the two old fails (the kid's E on the R2 torch and the R4 ruler) and its sign check, which looked for card text only
  (fixed in the probe: Sign1_Move is lettering now; not re-run). It skips the opening on New Game.
- **Your calls:** (1) the opening's feel: timings, the spark's size (small in the stills), the light; (2) the tape sign's
  look: convert the other signs too?; (3) the HUD effects (shake, bounce) after you see them; (4) the first frame after a
  click is capped so a hitch never skips the dark.
- **Not committed:** the same files carry roadmap item 2 from a session at about 03:20 that left no write-up and no commit:
  shift in the air (D-0094), the paper-plane glider (D-0095), the fall rule by landing speed (D-0096), plus project
  settings and package changes. The walk (with its glide section) passes with it in. Commit it all together, or sort it
  first: his call.

## 20 Nov 2026 02:5x — ONE HOUSE: THE TUNNEL IS THE TUTORIAL HALLWAY, A GARAGE DOOR TO THE RACEWAY AND A DOOR TO THE COLOUR CORNER (AND BACK), THE ARMORY CORNER (D-0090 TO D-0093)
Roadmap item 1 (his "yes to the rest", "teach the gun in the hallway"; his calls during the build: "garage door to raceway
works", and the Workshop "fold it in, a corner or hub works"). Code written and compiled outside while the editor was
open; laid and checked once it was closed. Commits `0a592da` (carry + charge core), `520ebc5` (builder), `7b25396`
(scenes laid), `0fc871c` + `410baaa` (core B on the desk), and this docs commit.
- **First, the check he asked for:** the player in the Workshop, the Raceway and the Colour Corner is the course's own:
  the same body and capsule (1.8 high, 0.3 round), movement, shift (toy 1, kid 35), camera and first-person settings. The
  rooms are at the same scale and have no ceiling, so a kid fits in each: **a door keeps your size as it is.** Differences
  (kept): in those rooms the player can be hurt, has no title card or wake-up, starts with a full charge (the Raceway and
  the Colour Corner shift for free), and the Colour Corner hands out a pistol, an SMG and paint.
- **The hallway** (the old skirting run; toy only, 14 high; now x -60 to 281). Lesson by lesson, each with a short sign
  (plain card text for now; wording is a placeholder):
  1. **moving:** the hop, the book stairs onto the box, the sprint gap ("Too far to jump? Hold Shift to run, then jump");
  2. **darts:** the pistol on its stand, an ammo box, three skittles that tip over, a low box as cover, one toy soldier that
     shoots back ("Its darts only push you");
  3. **the shift charge:** a core that only fills the charge (E: "Take the shift charge"; when full: "Charge full"), and the
     sign: F shifts you anywhere there is room, too low in here, try it. F in the tunnel: "No room to grow";
  4. **the test:** the pencil bridge over the drop, the three pins;
  5. **the tall end:** a shaft where a kid fits. F grows you; jump up onto the shelf (40 high); its core makes you the toy
     up there; the hole at the shelf's level takes you into the playroom by the same mouse hole as before.
  **The bedroom's pistol stand is gone**; the switch still opens to the kid's E, or a dart if you come back with a gun.
- **The doors** (E at any size, a short fade): a toy's **garage door to the Raceway**, low in the playroom's west wall between
  the mouse hole and the hoop (a little door, a sign, two cones); a kid's **door to the Colour Corner** in the east wall
  between the sofa and the wardrobe (paint pots at its foot). In each room a **door home** stands behind where you start
  and brings you back in front of the same playroom door. **What goes through:** your size, the guns in your hands (the
  very same guns: the rounds in each and the reserve), and the shift charge. Not carried: the darts/paint choice, grenades.
  The playroom loads fresh when you come back (safe, soldiers, doors as at the start). No Workshop door (folded in).
- **The armory corner** (the Workshop folded in, D-0092): in the playroom's south-west corner, inside the expressway's
  curve, a stand for each weapon (pistol, SMG, shotgun, toy knife, foam finger), the supply crate (darts and grenades), and
  three targets down a short range along the south wall. The Workshop scene and its title button are unchanged.
- **Core B on the desk (D-0093), found on the way:** the walk's old "no prompt on core B" flake. On the desk a kid's search
  holds 72 colliders and the game read only 64 (core B came 67th in one run); read in full, the computer beside it won
  the E from every spot a kid can stand on. Now the search reads 128 and core B has a reach column (an invisible trigger
  up to a kid's chest): core B is the target from 4 of 4 spots, and from the floor it still says "Climb up to reach it".
- **Proof (the hidden walk, all rooms, the hallway lessons, the armory and both doors in and back):** 106 of 108 pass. The
  two fails are the old ones (the kid's E on the R2 torch and on the R4 ruler; the baseline was 79 of 81 with the same two).
  The walk was rewritten for the hallway (its old R3 checks are gone, as are the bedroom stand's). Numbers: hop 4.39; the
  12 book steps onto the 12.2 box; the 5.5 gap falls at a walk and is made at a sprint (6.39); 3 of 3 skittles down; the
  ammo box tops the reserve up (24 -> 36); the soldier's darts push the toy (0.28 in 5 s) and it goes down in 4 shots; the
  charge core fills 1 of 1 and does not shift; F in the tunnel: "No room to grow", charge kept; a drop is put back; the
  bridge and the pins pass, a pin touch is put back; in the shaft F grows the toy; from the floor the shelf core says "Climb
  up to reach it"; the kid gets onto the shelf (feet 40.0); E there makes the toy (charge refilled to 1); the hole brings
  it to the playroom entry. Armory: 5 stands, crate, 3 targets; the toy takes the SMG and tips a target 23 away. Doors: as a
  toy with the pistol (5 in) and SMG (8 in) and no charge, into the Raceway and back: the same size, guns, rounds, reserve
  and charge, standing at the Raceway's start, then in front of the garage door, no title card. As a kid with a charge into
  the Colour Corner and back: the same (its own supply crate by the start fills the reserve, 96 -> 216; that is the room's
  crate). Moves measured again: toy 4.40 / 6.40, 1.99 up; kid 121, 66.9 up.
- **Smoke:** Workshop, Raceway, Colour Corner 0 errors; Greybox 1, and it is not ours: the newly imported Animation
  Workbench (MotionLabs) shows a "Missing Dependencies" dialog when the editor loads (the first scene opened gets it). The
  walk counts it apart. Your pack to sort (it wants packages it does not have).
- **Stills** (local): `%TEMP%\shiftjam-stage\course\stills-house\` (sheet.jpg and 18 pictures: the hallway's lessons, the shaft as toy
  and kid, the shelf, the armory, both doors, both rooms' doors home, R4 arrival, the desk).
- **What to try:** New Game, through the toy door: read the hallway's signs in order, take the pistol, knock the skittles
  down, meet the soldier, take the charge and press F in the tunnel, the bridge and the pins, F in the shaft, jump onto the
  shelf, E on its core, into the hole. In the playroom: the little garage door low in the west wall (just south of where you
  come in), the Colour Corner door in the east wall, each and back; the armory in the south-west corner.
- **Your calls:** (1) the signs' wording and look (cards for now; the 3D text later); (2) the garage door is the pack's room
  door made small: a real toy garage when you pick one; the Colour Corner door has paint pots, no paint splashes yet;
  (3) the soldier in the hallway: one is plenty? (4) the shaft: is jumping onto a shelf and a second core clear enough,
  or should growing open the way out by itself (then you would reach the playroom as the kid and skip the maze's beat);
  (5) the melee holds (foam finger, knife) still clip, and their stands are in the armory; (6) the desk's computer vs core B
  (now the core wins; a general "cores first" rule is the wider fix).
- No Windows build. Workshop.unity untouched (his sandbox).

## 19 Nov 2026 22:4x — THE SLICE, NEXT PART: CORE B FROM THE DESK ONLY, THE SILENT MOMENTS GET SOUNDS, THE ROOMS GET THEIR OWN LIGHT (D-0087 TO D-0089)
His "yes proceed" (the slice plan's next three items). Built with the editor closed. Commits `0d025c2` (core B),
`b5a6a4b` (sounds), `182c752` (light), and this docs commit. Greybox laid again by `CourseBuilder.LandSlice`.
- **R4, core B (D-0087):** Stand Within 6, as the bed core and core D. From the floor beside the desk it says "Climb up to
  reach it" and E does nothing, standing or at the top of a jump (feet up to 67). On the desk it shrinks the kid (toy
  feet 36.0 on the 36.0 desk top), and the toy walks down the three ruler ramps to the floor (0 resets) and into the hole
  to R5. Set in `BuildPlayroom` too, so a rebuild keeps it.
- **Sounds (D-0088).** Every course moment, what plays now (new ones marked NEW; all picked by name from packs already
  in the project, nothing imported or moved; volumes kept low; your ear decides in `Data/CourseSounds`):

  | Moment | Sound |
  |---|---|
  | Core used: grow / shrink | `Star_Light_On` / `Star_Light_Off` (as before) |
  | A dark core wakes (torch beam) | `Star_Light_Activate` (as before) |
  | E refused: "Climb up to reach it", "Too small to reach", "Too big", a dark core | NEW `UI/Error_v1` 0.35 (was silent) |
  | Shift key refused | `UI/Error_v3` (as before) |
  | Checkpoint claimed | `UI_Notification_v1` (as before) |
  | Fall, put back | `Wooden_Toy_Drop_v2` (as before) |
  | Switch pressed, by E or by a dart | `Mouse_Click_v2` (as before; both go through the same press) + the dart's own hit |
  | Toy door / wardrobe doors open | `Castle_Gate_v1` (as before) |
  | Toy box bursts | `Paper_Rustle_v1` + `Books_Falling_v1` (as before) |
  | Pick up (torch, ruler, safe, box) | NEW `Props/Backpack_Pickup_v1` 0.45 |
  | Put down | NEW `Toys/Block_Fall_v1` 0.4 |
  | Pistol taken from a stand | NEW the ammo box's `pickup` (CasePortman weapons) 0.6 |
  | Soldier knocked down | `figure_down` (as before, Resources/WeaponAmmo) |
  | Soldier gets up | NEW `Toys/Chess_Move_v1` 0.3 |
  | Soldier fires | NEW: its dart's own fire sound (they fired silently: built with no clip) |
  | Goal reached / end card | `UI/Win_v1` (as before; the card comes up 1.2 s later, under it) |
  | End card choice (R / P) | NEW `UI/UI_Confirm_v1` 0.6, plays on past the scene change |
  | Jump / landing from high | `Book_Close` / `Chess_Fall_v2` (as before) |

  Still silent (not in the list, noted): going through a portal (the toy door, the mouse hole), switching a lamp on, the
  torch's own click (a woken core still sounds), a throw.
- **Music and ambience, per room, today:** no music anywhere in the course (`CourseSounds.music` is empty: yours). The
  playroom's arrival plays the opening of `A_Secret_Garden_Of_Light_v1` as a swell and fades it (RoomReveal). One room
  tone, `Room_Ambience_Loop_v2`, everywhere at 0.6 (flat, the same in every room); the lane's end hole hums
  `Room_Ambience_Loop_v1` (the playroom heard through it). **Candidates already in the project (Playroom pack):** music
  `Quiet_Walk`, `Calm_Adventure`, `Toy_Box`, `Happy_Day`, `Short_Journey`, `Treasure_Hunt_Time`,
  `Toy_Room_Menu_Music_v1/v2`, `A_Secret_Garden_Of_Light_v2`; room loops `Clock_Tick_Loop` (bedroom),
  `Light_Buzz_Loop_v1` (the lane), `Computer_Hum_Loop` (the desk), `Fan_Loop` (the updraft fan),
  `Toy_Millitary_Base_Ambience_Loop` (the soldiers' maze), `Toy_Castle_Ambience`. Note: CourseAudio plays one music and one
  room tone for the whole scene; a tone per room needs a small switch by room (not built, your call).
- **Light (D-0089), a starting point for your eye.** The lane and the wardrobe read flat because (1) one ambient lit every
  room, the default sky at full strength, (2) the plain course materials mirrored that bright sky on every wall, and (3)
  URP's lamps fall off with the square of the distance: at this size (a kid is 63 tall) the lamps as built (2 to 5) gave
  almost nothing. Now (set by `CourseBuilder.LightRooms`, which LandSlice runs):
  - whole scene: a fixed three-colour ambient (sky 0.30 0.30 0.34, middle 0.24 0.22 0.20, ground 0.12 0.10 0.09), the
    sky's reflection 0.2 (was 1), the sun 0.15 (was 0.2);
  - bedroom: the ceiling lamp warm (1, 0.85, 0.66) at 6000 (about 1.0 on the floor under it);
  - lane: three lamps cold (0.6, 0.72, 1) at 45 (x 0, 90, 250: pools with dark between), the warm lantern half-way (the
    Lantern prop at x 170) at 80 with shadows, the end glow warm at 30;
  - playroom: the lamp near white at 10800, its two fills 5000;
  - wardrobe: the night lamp over shelf 2 warm at 200 (range 120, shadows); the player carries a small warm ember (0.8,
    range 6; only shows in the dark rooms); the torch beam warm at 3000 with shadows (its settings had sat inside a
    comment since D-0081: white at 1, no shadows);
  - window: the garden sun 60000.
  Stills before / after and the sheet (local): `%TEMP%\shiftjam-stage\course\stills-light\` (before\, after\,
  sheet_after.jpg; iter1\ and iter1_sheet.jpg are quick room shots, r4_room / r5_wide among them).
- **Proof.** The hidden walk, all six rooms and the end card (P opens the Workshop): 79 of 81 pass, 0 errors. The two fails are the old ones, the kid's E on the R2 torch and on the R4 ruler (not touched). The 81 is the old 62 plus the core B checks and 14 sound checks. One earlier full run missed core B on the desk (the Interactor found nothing there after the floor jump); a short R2 + R4 run and the final full run both passed it; if you ever see no prompt on core B from the desk, that is the one to tell me. Sounds: every cue fired in the walk by name (batch runs are muted, so the walk counts what plays):
  grow, shrink, coreAwake, cantUse, switchPress, doorOpen, weaponTaken, checkpoint, reset, pickUp, putDown, goal,
  endChoice, jump; and in a short soldiers run soldierUp played 3 times (3 of 4 soldiers knocked down, all three got up). The beam still wakes core C (94.8 away, range 120). Smoke: Greybox, Workshop, Raceway, Colour Corner, 0 errors each.
- **What to listen for:** E on the bed core from the floor (the soft no); picking up and setting down the safe; the pistol
  stand; the soldiers' shots and getting up; R or P on the end card. Is `Error_v1` too close to the Shift key's
  `Error_v3`? Is the put-down too loud for the safe?
- **What to look at:** the lane (cold, the lantern half-way: dark enough? the gaps still read?), the wardrobe's first view
  (dark, the book flight lit by your ember), the bedroom (warmer and a little darker than before), the playroom, the
  garden through the window. Every lamp is one number in `CourseBuilder.Light.cs`; or change them in the scene.
- **Still open, your calls:** (1) the R2 torch pickup and the R4 ruler E (the probe's two old fails, not touched); (2) the
  ember on the player in every room (it shows as a small warm glow round the toy in the bright rooms too); (3) music and
  a room tone per room; (4) the toy's prompt at the switch still says "Too small to reach".
- No Windows build.

## 19 Nov 2026 21:0x — THE VERTICAL SLICE PICKS: CLIMB TO THE BED AND SILL CORES, THE STEP BOX, TWO WAYS TO THE SWITCH, THE PLAYROOM CHOICE (D-0083 TO D-0086)
His "proceed with your recommended picks, lets begin optimizing towards a vertical slice". Built with the editor
closed. Commits `ddc8446` and `22621d7` (and this docs commit). Laid into Greybox by `CourseBuilder.LandSlice`.
- **R2, the bed core (D-0083):** the kid could use it from the floor, so the bed's way down was skipped. Now a core can
  ask the player to stand up where it is (`ShiftSource` Stand Within): from the floor it says "Climb up to reach it"
  and E does nothing, also at the top of a jump. The core moved onto the mattress beside the step box (83.6, 24.1, 12).
- **R2, the step box:** there was a slot about 2 wide between the box and the mattress, down to the floor. The box and
  its three books slid 2.2 east; the box's top now meets the mattress. The way down: mattress 21.6, box 18.8, books
  8.6, 4.7, 2.0, floor.
- **R6, core D (D-0084):** works only from the sill now, so the toy is made on the sill and walks into the goal.
- **R2, two ways to the switch (D-0085):** E by the kid as before, or a dart: the switch has a Damageable and any hit
  presses it. A dart pistol stand is at the foot of the step books (27.6, 0, -5.4). **The switch moved:** off the
  shelf to the bare wall just past it (z 4.3), and down from 56 to 22. Over the shelf no dart from the floor could
  reach it, and the third-person camera looks up 25 degrees at most, so a toy's dart cannot climb past about 36
  anywhere. At 22 a toy hits it from 60 to 90 away. Your call if 22 reads wrong for a wall switch.
- **End card (D-0086):** "R / A play again    P / Y the playroom is open". P or pad Y loads the Workshop; R or pad A
  plays again (pad A is new). Both count only once the card is up. The key sheet has a small END CARD section (the
  ON FOOT column was full: one more line cut off its last line).
- **COURSE.md:** the numbers table is the measured one now (toy jump 4.40 / 6.40, 1.99 high; kid 121, 67; walk / sprint
  5.5 / 8 toy, 192.5 / 280 kid; the fall rule 14), dated 19 Nov.
- **Proof (the hidden walk, all six rooms, R1 to R6 and the end card):** 60 of 62 checks pass, 0 errors. From the
  floor, E on the bed core and on core D does nothing (two spots each, standing and at the top of a jump); on the bed
  it shrinks the kid on the mattress (feet 21.5); the toy walks onto the box (feet 19.0) and down the books to the
  floor, 0 resets; takes the pistol 17.6 from the last book; from the floor 75 out it shoots the switch and the toy
  door opens (2 shots); through the toy door into the skirting run. R6: the kid jumps onto the sill, E shrinks it there
  (toy feet 41.2 on a 41.1 sill), the toy walks into the goal (no warp), the end card comes up, P opens the Workshop.
  The kid's E on the switch still opens the door. The two fails are the old ones: the kid's E on the R2 torch and on
  the R4 ruler (both reported 19 Nov 18:5x, not touched). Moves measured again: toy 4.40 / 6.42 far, 1.99 up; kid 121,
  66.9 up.
- **Smoke:** Greybox, Workshop, Raceway, Colour Corner: 0 errors each. Shot and dart checks not run (no projectile or
  hit code changed; the switch only listens to its Damageable).
- **Stills** (local): `%TEMP%\shiftjam-stage\course\stills-slice\` (r2_on_bed, r2_step_box, r2_switch_shot, r6_window,
  r6_end, sheet.jpg).
- **What to try:** New Game. In the bedroom, try E on the bed core from the floor (it should say "Climb up to reach
  it"), climb on, shrink, walk down the box and books. Take the pistol at their foot and shoot the switch from the
  floor (or press it as the kid first). At the window, the sill core only from the sill. On the end card press P.
- **Still open, your calls:** (1) core B in the playroom is used from the floor beside the desk the same way (the walk
  shows it: toy made on the floor, the desk's way down skipped); Stand Within on it is a one-line change in the
  builder, not done (not in the picks); (2) the switch's new height (22) and place; (3) the toy's prompt at the switch
  still says "Too small to reach" (a hint to shoot it could go there); (4) the R2 torch pickup in the probe.
- No Windows build.

## 19 Nov 2026 18:5x — THE LEVEL PLAN: COURSE WALK CHECK, ITS FIXES (D-0081), AND THE PLAYROOM'S SOLDIERS BEAT (D-0082)
His "proceed with the level plan" (the three parts of the jam's level plan). Built with the editor closed the whole
time. Commits `98d6aed` (the fixes) and `358c6f7` (the soldiers beat). Nothing else from LEVEL_BRAINSTORM was built.
- **The walk check.** A hidden probe walked R1 to R6 in Greybox on today's code, on the real keys (W, Shift, Space, E,
  X), beat by beat, and read what happened (size, resets, portals, doors, what is held). It is kept outside the project:
  `%TEMP%\shiftjam-stage\course\probe\CourseWalkProbe.cs` (run with `run_probe.sh` there; `-walkOnly 1J23` / `456` /
  `S` for parts, `-walkStills` for pictures). Your save slots are put back as they were after each run.
- **The moves, measured:** toy jump 4.40 far at a walk, 6.40 at a sprint, 1.99 high; kid 121 far, 67 high. (COURSE.md's
  table still says jump 1.6 and sprint 10: it was designed before D-0039.)
- **FOUND, per room, and what was done** (the numbers are before -> after):
  - **R1 toy box:** works. Walk to the core, E: the toy grows and the box bursts.
  - **R2 bedroom:** the switch opens the toy door; the kid gets onto the bed; the bed core shrinks; the toy door takes the
    toy into the skirting run. Not fixed, for your eye: (a) the kid reaches the bed core from the floor (the kid's reach
    is 60 up), so the toy usually starts on the floor and the bed descent is skipped; (b) from the mattress, the step
    box stands about 4 off the bed's edge: the toy drops 11 onto the top book instead (under the 14 fall rule, no
    reset); (c) E on the torch shows "Pick up", but in the probe the torch never came into the hand. Not found why; it
    may be the probe (the grab takes E first). Please try it.
  - **R3 skirting run:** BROKEN, FIXED. The book stairs' risers were 2.0, 1.8, 2.3, 1.1 ... 2.4 (2.3 and 2.4 are over the
    jump) and they began at the hop gap's far edge, so the hop landed on a book 2 high and fell back in. Now: even
    risers 1.1 (1.1, 2.2 ... 12.2), the stairs start at 110 after a clear landing with its checkpoint. The 4.5 "sprint
    gap" was made at a walk (4.55): now 5.5 (a walk falls in, a sprint makes it, 6.2). Pencil bridge, pins, the pit
    rule and the exit to R4 all work.
  - **R4 playroom:** BROKEN, FIXED. The toy hopped the sandbag maze (a sandbag is 1.57 high, the toy jumps 2.0): both
    rings are now two sandbags high (3.1); the probe can no longer hop in, and walks the maze to core A in 27 s. Core A
    grows, the kid carries the safe off the hole, the kid hops onto the desk and core B shrinks him there, the toy walks
    down the three ruler ramps, the hole takes the toy to R5. Also fixed: beside the desk, core B was never the E
    target (the search read only 24 things and the keyboard's 20 keys filled it: now 64). Not fixed, for your call: the
    ruler beside the stool is hard to pick up as the kid, because core B on the desk is nearer to the chest and wins
    the E (the ruler is not needed: the ramps are there). The kid could not reach anything lying flat on the floor:
    the search now reaches the floor.
  - **R5 wardrobe:** BROKEN, FIXED, three ways. (1) The book flight ran along the back wall UNDER shelf 1, so its top
    books met the shelf's underside: it now stands in front of the shelf's edge, the toy walks up its 35 books to 40.
    (2) The trampoline pillow sat 18 in front of shelf 2's lip; launched straight up, the toy drifts about 14 at a
    sprint while above the shelf, so it always fell back (top 91, landed 41): moved to 8 from the lip, lands at 80.
    (3) The torch's beam (range 90) never reached core C (94.8 away): range 120, the core wakes. And (4) the kid was
    shut inside: grown at core C, the kid grows into the top portal while still shifting, and the portal only listened
    for the moment of entering, which it turned away; it now also lets through someone already inside once they are
    the right size. The kid comes out in front of the wardrobe and its doors open.
  - **R6 window:** works: the kid jumps onto the sill (feet 42.8 on a 41.1 sill), core D shrinks, the toy walks into
    the goal, the end card. Note: core D can also be pressed from the floor; a toy shrunk on the floor cannot reach the
    sill (41 high). Not fixed: your call (a lower sill, or the core further back on the sill).
  - Also: the toy's straight sprint from the mouse hole to the maze stops at the clutter after about 280 of 330 (it
    has to be walked round, as a player does); not a fault.
- **The soldiers beat (D-0082), as built:** a dart pistol on its stand 12 in from the mouse hole toward the Hoop
  (304, 0.7, -153.5), in the toy's first view; four toy soldiers (the Workshop's ToySoldier) in the maze, one at each
  turn of the walk round the rings and one beside core A; an ammo box at the maze's east gap. The course player now
  has a WeaponHolder (E on the stand: "Take Dart Pistol"). No Damageable: the soldiers' darts only shove the toy (0.2
  to 0.3 each), never hurt it, so core A can always be won. **Measured:** with all four soldiers up, the probe walked
  the maze to core A in 27 s and grew there; shooting from 10 away, 3 of 4 soldiers went down (the probe's aim, not
  the gun). A soldier is 1.60 tall, the kid 63: ankle-high, as planned. The sandbags (now 3.1) are cover: a soldier's
  eye is at its chest (1.0).
- **Checks:** four-scene smoke 0 errors in each scene; hold 81 of 81; first person 156 of 160 (the same four lines as
  before: the sight distances on purpose since D-0078, and the SMG support hand 7.3 cm); shot 64 of 64. Not re-run
  (no weapon code changed): ammo, dart, grenade, body-hit. The probes' runs played
  the game in a hidden editor; a shift in play writes `ShiftWarp.mat`, so it was put back to its committed state.
- **Stills** (local only): `%TEMP%\shiftjam-stage\course\stills-before\` (the first runs) and `stills-after\`
  (r1_start, r1_grown, r2_on_bed, r3_start, r3_exit, r4_arrival, r4_maze, r4_desk_kid, r4_desk_toy, r4_hole,
  r4_soldiers, r5_start, r5_shelf2, r6_window).
- **What to try:** New Game and play the course end to end: R3's stairs and the 5.5 gap (does Shift feel needed and
  fair?), R4's maze now two bags high, the pistol at the hole and the soldiers (do the shoves feel like anything?),
  R5's flight, the pillow to shelf 2, the torch beam, growing out of the wardrobe; R2's torch in the hand.
- **His calls:** (1) soldiers: a knock only (as built) or a hurt and a respawn (needs a Damageable on the course player
  and a checkpoint at the maze); (2) R2: the kid reaches the bed core from the floor (keep, or move the core); (3) R6:
  core D works from the floor and strands a toy below the sill; (4) the ruler beside core B; (5) COURSE.md's numbers.
- Not done: no Windows build (v7 later, on your word).

## 19 Nov 2026 13:5x — CHECKPOINT: THE FOAM FINGER AND TOY KNIFE HOLDS (no change kept, nothing built)
Asked to fit the two melee weapons' hold numbers (Hand, GripCurl) the way D-0078 fitted the guns, so the fist stops
sinking into the foam hand's cuff and the knife's handle. **Tried, measured, thrown out. The game is as it was at
`346dca7`.** The editor was closed the whole time.
- **Measured now** (third person, the D-0078 probe's way, deepest point of the hand inside the weapon). Toy and Kid
  read the same within 0.03 cm. Foam Finger: rest 3.13, swing up to 3.48 cm (about 156 hand points inside). Toy
  Knife: rest 1.37, swing up to 1.82 cm (16 to 65 points inside).
- **Why the numbers alone can't do it.**
  1. A melee weapon is not turned by the hand. It points along the arm's flat heading, tipped up 35 degrees
     (`WeaponHolder.Pose`, last branch), with its grip at the palm point. The swing spins it round that point while
     the hand stays still. So the handle never lines up with the fist.
  2. The fingers never close on melee. `GripCurl` only works while `_grip` is above 0, and that happens only for a
     gun held by the arm or in first person. Melee keeps the Arms-layer clip's hand. (I tried closing it: a small
     change in `WeaponHolder`. It was not enough on its own.)
  3. The models are flat and thick. The foam hand is 6.7 cm thick and 48 cm wide at the cuff, so a closed fist can't
     go round it. The knife's handle is 3.4 cm thick. Any hand point inside reads about half that thickness, so the
     depth hardly moves until no point is inside.
- **What the sweeps found** (probe at `%TEMP%\shiftjam-stage\weapons\melee\`, logs and stills there). Finger bend,
  turn in the hand and small slides (up to 4 cm) change nothing: worst 3.2 to 3.5 cm and 1.6 to 1.8 cm. Large slides
  get 0 cm, but only by taking the weapon out of the hand. The foam (slid 8 cm up and 11 cm forward) floats above
  the fist. The knife (7 cm sideways, 7 cm back) goes behind the wrist with its ring in the belly. Sheet:
  `docs/stills/melee_holds.jpg` (local only, docs/stills is git-ignored; the knife's two pictures are from opposite sides).
- **His call / next (needs a plan and his proceed, it is code):** hold melee in the fist like the guns. The handle
  runs through the fist (`FistTurn`) with the fingers closed by the weapon's own `GripCurl`, and the swing turns the
  arm and wrist instead of spinning the weapon round the palm. Then fit Hand / GripCurl with the same probe. The foam
  finger may need its own idea (worn on the hand, the fist hidden inside the cuff), because no fist closes round 6.7 cm.
- Checks not re-run: nothing changed.

## 19 Nov 2026 12:3x — THE HANDS ON THE GUNS: LESS CLIPPING, AND THE GUN HAND SHOWS WHEN AIMED (D-0078)
His words: "i couldnt see the hand holding either pistol or smg" (his play of 17 Nov, which was before D-0074 put
arms in first person at all) and "some of the hands and clothing clip into the gun slightly" (the first-person
stills). Started by a builder the usage limit cut at 11:13; finished by a second one. Built with the editor closed.
- **Aimed in first person, the pistol is held out further** (its sight 0.55 from the eye, was 0.307), so the hand
  on the grip shows at the bottom of the view. The SMG goes out a little (0.46). The gun looks smaller when aimed.
  The shotgun is unchanged (held out, its gun hand still sits behind the gun).
- **Fewer fingers inside the guns.** Each gun now has its own grip slide, finger bends, support-hand spot and how
  far round the barrel the support palm sits. All of it is numbers on the gun, written by the Workshop builder
  (new menu: Shift Jam > Workshop > Fit Weapon Holds). A new gun sets the same numbers (weapons NOTES, "HANDS ON THE
  GUNS").
- **MEASURED against the drawn meshes** (the probe knows none of the numbers above). Deepest point of a hand,
  sleeve or body inside the gun, cm, before -> after:
  - Third person. Pistol: rest 1.25 -> 0.97, aim 1.02 -> 0.97, walk 1.53 -> 1.02, reload 0.95.
    SMG: rest 1.93 -> 1.50, aim 1.69 -> 1.66, walk 1.94 -> 1.50, reload 1.51.
    Shotgun: rest 2.46 -> 2.05, aim 2.65 -> 1.23, walk 2.75 -> 1.54, reload 1.33.
    Foam Finger 3.13 -> 3.13, Toy Knife 1.37 -> 1.38 (not worked on: the fist goes through the foam hand's
    cuff and the knife's ring; that is the melee arm pose, not the hold).
  - First person. Pistol: every pose 1.0 or a little under (was 0.97 to 1.05). SMG: hip 1.69 -> 1.51, aim 1.64 ->
    1.50, walk 1.96 -> 1.54, run 2.07 -> 1.55; **worse: looking 45 up 1.69 -> 1.95 and aimed while walking 1.65 ->
    1.91** (the support palm into the magazine). Shotgun: hip 2.96 -> 1.21, aim 2.78 -> 1.56, walk 3.29 -> 3.05,
    run 3.30 -> 2.55. Reloads (no before reading): pistol 1.00, SMG 1.79, shotgun 1.50.
  - The gun hand in the view when aimed in first person (share of the hand in the frame / not hidden by the gun):
    pistol 0 / 0 % -> 30 / 9 %; SMG 0 / 0 % -> 10 / 7 %; shotgun 0 / 0 % (unchanged).
- **Checks:** first person 156 of 160: three are the sight-distance line (pistol toy and kid, SMG: "the sight sits
  0.307 in front of the eye", the test room's number, now each gun's own on purpose) and one is real: aimed, the
  SMG's support palm is 7.3 cm from its hold point (the check asks under 7; its arm runs out of reach). Hold 81 of
  81, ammo 210 of 212 (the same two SMG lines as before), four scenes 0 errors.
- **Seen in the stills** (`docs/stills/hands_d0078.jpg`): the pistol hand shows at the bottom when aimed. On the SMG
  only a sliver of the gun hand shows, and its folding stock comes into the bottom left. Shotgun side view: the
  support hand sits on the fore-end. Stills do not show any clipping a person would notice at the game's size.
- **His calls:** is the smaller aimed pistol worth the hand in view (0.55; set back to 0 = the test room's 0.307);
  the SMG: further out (more hand, stock in view, support hand slides back) or back to 0.307; the SMG's 45-degree
  roll on aim (unchanged, it decides where the SMG hand lands); the ammo probe's two SMG lines (unchanged);
  third person is not worse anywhere.
- Not done: nothing played; the Foam Finger and Toy Knife; the full Workshop rebuild was not run (the narrow Fit
  Weapon Holds was).

## 19 Nov 2026 10:4x — DARTS LAND ON THE DRAWN BODY, AND THE DART IS A FOAM DART (D-0080)
His pick of 19 Nov from the D-0079 list: the hover in front of figures (way 1 of the two), and the dart's shape.
Built with the editor closed the whole time.
- **Shots land on what is drawn.** On the four figure targets (practice skittle, practice bear, toy soldier,
  mischief soldier) a dart, a shotgun pellet, a paint ball and a paint drop land on the drawn body itself and fly
  on where nothing is drawn. The crosshair does the same: a blaster aims at the drawn body, not at the capsule.
- **How.** Each of the four has a new part, Hit Shapes (`Combat/HitShapes.cs`), which names its hit shape: the
  drawn mesh itself, as a mesh collider on the model (the pack ships one on every model; our builders had it
  switched off). The test room fits a box to each body part, at 0.9 of the part's size, because its dummy bends
  at the joints. Ours are rigid toys, so the mesh itself is the fit: no box corners, nothing to tune. The hit shape
  sits on the model, so it rocks with the bear and tips over with a soldier.
- **What you bump into is the same as before.** The bear's and the skittle's capsule and the soldiers' walking
  capsule are still there, and they are all that the player, cars, crates and the soldier's own legs feel. A hit
  shape touches nothing (it is shut out of every contact on the collider itself: no new layer, nothing under
  ProjectSettings). A shot tells the two apart by the Hit Shapes part: the capsule of a thing that has hit shapes
  is "body only", and shots go through it.
- **While a target is down** its hit shapes are off (the test room's rule): a shot passes over it, as before.
  They are back when it stands up, or at F9.
- **New, and worth a look in play:** a soldier's rifle, hands and boots are drawn, so they can be hit now (a dart
  sticks in the rifle, and it counts as a hit). Before, a shot at the rifle flew through, and a shot beside the
  legs landed on thin air. On the bear the ears and the feet reach outside the capsule: they can be hit too.
- **The dart is the test room's own foam dart:** a blue foam body (0.24 long, 0.075 thick) and a round orange
  head (0.107 across, 0.079 high), both glowing a little as in the test room. It is made of Unity's plain cylinder
  and ball, so it is there in any copy of the project (the red shell came from the pack). **No toy foam dart is
  in what we own:** looked through the ithappy packs in the project and the Asset Library catalogue (bullets,
  shells, a foam finger, pencils, a wooden rocket; nothing that is a dart). Its two colours are two materials
  (`Data/FoamDartBody.mat`, `Data/FoamDartHead.mat`). The streak in flight is unchanged. The old capsule is still
  in the prefab, off; it shows only if the shape is taken away.
- **MEASURED against the drawn meshes** (probe kept: `%TEMP%\shiftjam-stage\weapons\bodyhit\probe-keep\BodyHitProbe.cs`,
  run with a graphics device; it reads each figure's triangles before play and knows nothing of the hit shapes).
  The number is where a stuck dart sits against the drawn surface on its own line, with a plain wall's own
  distance taken off (measured: its middle 0.1485 out from a wall). Above 0 = that far out in the air in front
  of the body. Four shots a figure: chest, head, low and off the middle (a leg), chest from 45 degrees.
  - Skittle: before +0.216, +0.201, -0.007, +0.215. After 0.000 on all four.
  - Bear: before +0.325, +0.293, -0.038, +0.367. After 0.000 on all four.
  - Toy soldier: before +0.035, -0.066 (the head: too deep), -0.011, +0.016. After 0.000 on all four.
  - Mischief soldier: before +0.035, -0.067, -0.011, +0.016. After 0.000 on all four.
  - A near miss, 0.11 to 0.13 beside the drawn outline (a dart's own radius is 0.06): before, on all four, the
    dart STUCK in thin air. After, on all four, it flew on.
  - The point each dart is stuck by, after: within 0.0002 of the nearest drawn triangle, all 16.
  - The whole probe: **37 of 57 before, 57 of 57 after.** (One of the after-runs read 56 of 57: the probe's own
    line test slipped between two triangles on the seam down the bear's middle and read the back of its head,
    0.539. The dart was on the surface. Fixed in the probe; the runs after that: 57 of 57.)
- **The same before and after, in the same runs:** the player, pushed straight at each target, stops 0.731
  (skittle), 0.959 (bear) and 0.587 (each soldier) from its middle. The player walks across a soldier's front
  through where the rifle is drawn (3.00 in a second, as before). A soldier's body pushed forward goes 3.30 in
  1.5 s. A toy soldier left alone for 6 s wanders 5.27 before, 5.28 after. A grenade 1.5 away takes 60.3 of the
  skittle's 120, 60.6 of the bear's, all 60 of the toy soldier's and all 45 of the mischief soldier's. One dart
  with all its health in it knocks each of the four down: down, the burst shown once, the shooter told once (the
  hit marker's event), the dart rides it to the floor. While it lies there a dart on the same line passes. Stood
  up again by the reset, a dart at the chest sticks 0.000 from the drawn surface (before: 0.03 to 0.33 out).
- **Paint on a figure:** a paint ball at the chest counts and lands on the drawn surface: 0.000 on each soldier
  (before 0.033 out), and within 0.03 on the skittle and the bear, read while they were still rocking from the
  hit (before 0.197 and 0.342 out). Paint on a figure now sits as it does on any model in the room: a thin coat
  on the surface it hit. Not looked at in a picture.
- **Kept checks after:** the dart check 50 of 50 (with a graphics device), the shot check 64 of 64, the grenade
  check 38 of 38, the four-scene smoke run 0 errors in each scene. One line of the dart check was changed with the shape: it
  now expects the new dart (nose 0.1822 ahead of its middle, 0.3010 long over all; it was the shell's 0.1683 and
  0.2376). Its copy as it was is in `bodyhit\snapshot\DartProbe.d0079.cs`.
- **SEEN IN THE STILLS** (`docs/stills/darts_d0080.jpg`, before beside after; stills are not in git): before, the
  darts hang in the air in front of the skittle and the bear, and beside a soldier's leg. After, every dart's
  orange head is in the body: forehead, nose, belly and foot of the bear; face, rifle hand, arm, belly, thigh and
  shin of a soldier. **Faults I see:** (1) a stuck dart shows mostly its blue body; only a thin ring of the orange
  head stays out of the surface (the test room's numbers do that). (2) On a soldier the dart is big: its body is
  about as thick as his arm (it is the test room's size, and the same size as on the bear). (3) The orange head
  looks dull brown-orange in the close-ups, not bright. (4) The dart's back end is a flat blue disc. (5) From
  over the shoulder, 6 away, a stuck dart is a small blue dot: easier to pick out than the red shell was, still
  small. The grey block behind the skittle in its two stills is the probe's own wall, far behind.
- **Where each thing is.** The hit shapes: each target's prefab > Hit Shapes (Shapes = the model's mesh collider;
  Off While Down). Made by Shift Jam > Workshop > Fit Hit Shapes (targets) (`Debug/HitShapePieces.cs`), which
  changes the four prefabs in place; the full builders call the same code. The dart's sizes: `Debug/DartPieces.cs`
  (BodyLength, BodyRadius, HeadAhead, HeadRadii), written to `Prefabs/Combat/FoamDart.prefab` > Shape > Body and
  Head by Build Foam Dart (a rebuild writes them over the prefab's: change both). The two colours: on the two
  materials (a rebuild keeps them).
- **NOT CHECKED:** nothing was played, seen moving, or heard. No shot through a real gun at a WALKING soldier
  (the hit shape follows it a physics step late, as its capsule always did). Shotgun pellets and the SMG on the
  new shapes only through the kept dart check's bear and soldiers. Paint on a figure not seen in a picture. A
  Windows build (a mesh collider on a pack model that is squashed for a moment has not been run in a build; the
  room's furniture uses the same kind of collider). A project without the packs (there the hit shapes are empty
  and shots land on the capsule as before: read from the code, not run). The full Workshop rebuild (it now calls
  the hit-shape fitter: compiled, not run; the two narrow builders were run). First person, kid size, a real pad.
- **KNOWN, LEFT AS IT IS, HIS CALL (read from the code, none of it run or seen):** (1) checks that are not shots
  still see a hit shape where it reaches out of the capsule (a soldier's rifle and boots, the bear's ears and
  feet): the camera can pull in for a rifle between it and the player; a grenade can bounce off a rifle; a knife
  or a fist can connect with the rifle. The player's own "is there room" checks (standing up, growing, stepping
  out of a car, first person) were told to skip hit shapes, so a rifle should never block those: one line in
  each of five files, compiled, not run. (2) A hit on the rifle counts as a hit on the soldier.
- **FOR HIS EYE (each is one number or one line):** how deep the head sits when stuck (Tip Length 0.1485 on the
  prefab; about 0.10 would leave the whole head outside); the dart's size on a soldier; blue and orange against
  the old red; the glow; whether a hit on the rifle should count.
- **TO PLAY:** Workshop or Colour Corner. Shoot the bear in the belly, the head and a foot, and just past its
  side. Shoot a soldier in the chest, the helmet and the rifle. Walk into each. Knock one down and shoot where it
  lies. T to paint and hit the bear. Throw a grenade at a soldier.

## 19 Nov 2026 09:5x — HIS PLAY OF 18 NOV 21:53 READ; THE FOAM FINGER'S DROP ERROR FIXED (`f73a895`, one file, no decision number) — COMPILED OUTSIDE, NOT RUN IN UNITY
- **The play** (`docs/PLAYLOG.md`, `Playtests/play-20261118-215304.txt`): 1:08:11 on D-0079, the window away for
  1:01:22 of it; the Workshop and 1:11 of the Greybox; 127 darts stuck, 3 grenades, 6 reloads, 4 shifts, 2 races
  started, first person once; 5.7 ms a frame on average, one frame over 100 ms; no F12 notes. He has not said how
  the stuck darts looked. So D-0079 is PLAYED; what he thought of it is not known.
- **Its one error** (66:54.7): "Concave Mesh Colliders are not supported when used with dynamic Rigidbody
  GameObjects", in the same tenth of a second as taking the Dart Shotgun with both hands full. The gun in hand was
  the Foam Finger, dropped to make room. Its pack model (`_Imports/ithappy/Battle_Stadium/Prefabs/Other/
  foam_finger_001.prefab`) carries a concave mesh collider, which the weapon prefab has switched off; but
  `WeaponLooks.SetLoose` switched on every collider under a dropped weapon. Unity ignores such a collider on a
  moving body, so the game went on as normal (the finger landed on its own box): the only harm was the error line.
- **Fix:** `Combat/WeaponLooks.cs`: on a dropped weapon a concave mesh collider stays off; a weapon with nothing
  else still gets the fallback box. The other four weapons' models carry no mesh collider.
- **Checked:** compiles outside Unity, 0 errors. Not run in Unity by itself (C: had 3.2 GB free at the time, so no
  run was started); D-0080's runs an hour later compiled it in Unity with the rest, and its four-scene smoke check
  had 0 errors, but no check drops the Foam Finger. To see it: Workshop, Foam Finger in hand with a second weapon
  carried, take a third: no red line in the Console.
- **The disk:** C: had fallen to 3.2 GB free (his OBS drawing recordings). November's recordings are now in
  `D:\Videos` and OBS records there; C: has 37 GB free. Old builds `Builds/Windows/v5` (0.5 GB) and `v6` (0.4 GB)
  are still on disk; v5 is on the list of things he may let go.

## 18 Nov 2026 13:5x — DARTS STICK, AND MORE AT THE LANDING (D-0079)
His "the missing foam darts and lack of juice when landing darts or paintballs", "proceed". Built with the editor
closed (it was open until about 13:25; nothing was written into the project before it closed).
- **Darts, the test room's rule.** A dart stays where it lands for 8 s, its front end 2 cm into the surface,
  pointing the way it flew, and it rides with what it hit: it rocks and topples with the practice bear, tips over
  with a soldier, flies off with a loose crate. When its time is up it drops off.
- **Darts, ours on top.** It quivers as it lands (12 degrees about its tip, three swings, still after 0.4 s). It
  drops off instead of vanishing: backs out, falls and shrinks away over 0.35 s (the test room's just vanishes).
  No more than 40 are stuck at once: one more, and the oldest lets go. It lets go when what it rode is destroyed,
  switched off or hidden (a wrecked car's body). It does not stick to a player: a dart in your own body would
  hang in front of the first-person view, so on you it is gone at the hit, as before. Nothing on a stuck dart
  can be hit or stood on. F9 in the Workshop and the paint's clear take every stuck dart.
- **The dart's shape** is the pack's `Bullet_Shotgun` (`_Imports/ithappy/Cartoon_Weapons/Prefabs/Bullets`), one
  shape for every gun, as the child "Shape" of `Prefabs/Combat/FoamDart.prefab` (a per-gun shape is a prefab
  change). **Seen in Unity it is a red shell with a grey rim**, not the "grey body with a striped head" the 12:2x
  entry below said (that was a Blender render with the texture laid on by hand: wrong). Scaled 3.725 times: 0.24
  long (the test room's dart body; the capsule was 0.18), 0.05 thick, the rim 0.067 across. **The grey rim leads
  in flight and is the end in the wall**: it reads as a toy dart's rubber head; on a real shell that is the back
  end. One line flips it (`Debug/DartPieces.cs` > `WideEndLeads`, then Shift Jam > Workshop > Build Foam Dart).
  The old capsule is still in the prefab, switched off: a project without the pack (a fresh clone) shows it
  instead. It is red, not glowing orange as the capsule was: from behind the gun a dart stuck 14 away is a few
  pixels. The streak in flight is unchanged.
- **FOUND HERE, FIXED IN D-0080 (19 Nov, above): a dart hovers in front of a figure.** A dart sticks on the surface of the thing's
  hit shape. The bear's, the skittle's and both soldiers' hit shape is one capsule, wider than the drawn body.
  From the stills, by eye: about 0.25 to 0.5 in front of the bear, 0.05 to 0.2 in front of a soldier. On walls,
  floors and crates it is exact (measured: 0.0000 from the wall's face). The test room has no such gap because
  its dummy's hit boxes are fitted to each body part (`dummy.gd`, `box_fit` 0.9). Two ways: (1) port that: hit
  shapes fitted to the drawn body on the four targets, so shots also stop landing on thin air beside them; it
  changes what the player bumps into, and a soldier's walking capsule has to be kept out of the shots' way;
  (2) leave the hit shapes and give darts alone a coarse map of each drawn body. I would do 1, as its own piece.
- **More at the landing (ours, unless said).**
  1. **At your ear:** a short sound when one of your shots lands on something with health, and another, bigger
     one for the hit that knocks it down. Not placed in the room, so it is as clear at any range. A shotgun's 8
     pellets make one sound (hits less than 0.05 s apart count as one). Paint and a grenade's blast count too.
  2. **Bits:** on something with health a dart throws 14 warm yellow bits of 0.05 in place of the wall's 8 pale
     blue ones of 0.035, and a white ring of 16 small bits widens from the spot to 0.35 in 0.18 s, flat across
     the shot so you see it face on.
  3. **A target going down** (bear, skittle, toy soldier, mischief soldier; whatever knocks it down: dart, paint,
     grenade, fist): a burst of 16 yellow bits thrown up from the last hit, a squash of 0.30 in place of its
     usual 0.15 or 0.10 (one squash, not two), and a thud where it stands. **The thud is the test room's**:
     found while building, its dummy and its target crate each play a sound as they go down (`dummy.gd`,
     `target.gd`: `down_sound`). The 12:2x entry said the test room had no more at a landing than Shift Jam: wrong
     on this one.
  4. **Paint:** a splat was already spreading from 35 % to its full size in 0.08 s (the test room's), with no
     overshoot. Now it swells to 115 % and settles back in 0.12 s, and so does its shell. Paint keeps its own
     splat, bits and sounds: no ring, nothing sticks.
  5. **The camera, on a knock-down only:** third person, a brief shake (0.3 of the strongest, 0.2 s: measured up
     to 0.33 degrees off its line); first person, the view kicks up and springs back (measured 1.09 degrees; a
     pistol shot's own kick is 1.2 on the dial). No freeze-frames.
  6. **The play log** writes "ammo loaded: Paint" when T changes the kind (once a frame at most) and counts
     "darts stuck" (yours only).
- **Where each number is.**
  - The dart: `Prefabs/Combat/FoamDart.prefab` > Foam Dart: Stick Seconds 8, Tip Length 0.1485 (the test room's
    0.15 x 0.99), Quiver Degrees / Seconds / Swings, Most Stuck 40, Let Go Seconds 0.35, Let Go Fall 9; and under
    Feedback: Target Burst Amount 14 / Colour / Speed 4 / Size 0.05, Ring Amount 16 / Colour / Reach 0.35 / Size
    0.02 / Seconds 0.18. 0 switches each off. The shape's size (0.2376 long, nose 0.1683 ahead) is in the
    builder, `Debug/DartPieces.cs`. **A rebuild writes the builder's numbers over the prefab's**: change both.
  - The ear, the nudge, the knock-down: `Resources/WeaponAmmo.asset` > "A shot landing on something with health"
    (Landed Clips, Landed Volume 0.5, Downed Clips, Downed Volume 0.8, Landed Pitch Spread 1.06, Landed Gap 0.05,
    Down Nudge 0.3, Down Nudge Seconds 0.2, Down View Punch 1.5) and "A target going down" (Down Bits 16, their
    colour, speed 6, size 0.08, fall 9, seconds 0.5; Down Squash 0.3 over 0.3 s; Figure Down Clip, Target Down
    Clip, Down Volume 1).
  - The splat's pop: `Resources/PaintSettings.asset` > The splat > Spread Pop 0.15, Spread Settle 0.12 (they show
    in the Inspector; the file itself gets the two lines the next time Unity saves it).
- **Sounds: picked by name and by length, NOT by ear.** Case Portman's two packs, copied to the git-ignored
  `Assets/_Imports/CasePortman/Weapons`: `ear_hit_1`, `ear_hit_2` = Highlight_01, _02 (Cute & Cozy UI; 0.08 and
  0.09 s); `ear_down_1`, `ear_down_2` = Currency_02, _03 (the test room's score sounds; 0.37 and 0.42 s);
  `figure_down` = Impact_Body_01 (the test room's dummy_down); `target_down` = Impact_Powerful_01 (its
  crate_down). A project without them is silent at these points and runs the same.
- **CHECKED** with a temporary probe (kept: `%TEMP%\shiftjam-stage\weapons\darts\probe-keep\DartProbe.cs`), Colour
  Corner, a bare floor, hidden: **50 of 50; on the code before, 11 of 47** (3 checks need the sounds, which were
  not in the project yet). Measured: a dart still in the scene 1.05 s after landing, its middle 0.1483 back from
  the wall, its nose 0.0219 in and its tail 0.22 out, 0.17 degrees off the way it flew; the quiver up to 10.1
  degrees with the tip not moving; still stuck at 7.6 s, gone at 8.35 s after dropping 0.55 and shrinking to
  nothing; a second dart down the same line lands on the wall 0.011 from the first (its own fall); 6 shotgun
  blasts = 48 darts stuck in all, never more than 40 at once, none of the first blast's 8 left; an SMG magazine =
  20 hits, 20 stuck, 20 sounds at the ear; a blast of 8 pellets = 1 sound; on a loose thing that went 5.05 in
  0.6 s the dart went 5.05 and moved 0.00000 on it; switched off or destroyed, the dart lets go; on a thing
  (5, 4, 0.5) squashed to half its height the dart keeps its size (1, 1, 1) and its tip follows; on the bear's
  rocking part 0.0006 of drift, and 0.0001 after it toppled 90 degrees (the dart 1.56 from where it stuck); the
  same on both soldiers; ClearAll and the paint clear leave 0; a dart on the player does not stick; a kid's dart
  is 35 times the size and sits 0.1483 kid sizes back; with its shape taken away the capsule shows and it still
  sticks; 8 bits on a wall, 14 and a 16-bit ring on health (ring 0.348 wide, flat within 0.0003); the bear down:
  30 bits, squashed to 0.70, 1 sound at the ear and no hit sound, 2 in the room, 1 nudge, the marker orange;
  each soldier down by a blow: 16 bits, 0.70, 1 thud, nothing at the ear; the splat 1.150 of its size at its
  peak; 0 errors. Kept probes after: shot 64 of 64 (no check of it had to change), grenade 38 of 38, hold 81 of 81, ammo 210 of 212 (the same two SMG lines, word for word), first person 160 of 160, four-scene smoke 0 errors: each the same as before this piece (the counts of 09:4x today).
- **NOT CHECKED:** nothing was played, seen moving, or heard (every run hidden and muted). The play log's two
  lines (a hidden run records nothing: compiled only). A grenade's blast heard at the ear (the same
  listener, not run). A project without the pack: only "the shape taken away"
  was run, not Unity loading the prefab with the pack's model missing. A full rebuild through Shift Jam >
  Workshop > Build Combat & Vehicle Pieces (it now calls the dart's own maker: compiled, not run; Build Foam Dart
  itself was run). Darts on cars, on the skittle, on a grenade in flight, on a soldier walking. The ring and the
  bits at kid size. A real pad. First person beyond the view kick (a dart seen landing from the eyes). The
  leftovers probe of D-0075 (it picks "the dart in the scene" and may now pick a stuck one) was not re-run.
- **TO PLAY:** Colour Corner or the Workshop. Shoot a wall from the side and up close; empty an SMG magazine into
  the bear; knock the bear and a soldier down; shotgun a wall; T to paint and hit a soldier; first person (V) and
  knock something down.
- **FOR HIS EYE AND EAR (each is one number or one line):** which end of the shell leads (the grey rim now); the
  dart's size (0.24 long) and colour (red, no glow); the hover in front of figures (above); the cap of 40; the
  drop-off (0.35 s) against vanishing; no darts on the player; the quiver; the six clips, none heard; the two
  volumes (0.5, 0.8); three sounds at once on a knock-down (the dart's landing, the thud, the one at your ear);
  the nudge's size in both views; the yellow of the bits and whether the ring reads; the splat's 115 %.
- **Stills** (outside the repo): `%TEMP%\shiftjam-stage\weapons\darts\stills` (19): the dart in flight from the
  side, darts in a wall, the shotgun's pattern, a landing on a wall and on the bear, the bear's knock-down, darts
  on the bear and on a soldier from the side (the hover), a kid's dart.

## 18 Nov 2026 12:2x — CHECKPOINT: the usage limit cut "darts stick + more at the landing" BEFORE ANY CODE (his "proceed"; nothing built, nothing in Assets touched)
- **His play, 12:01 (the play log's first real row, `docs/PLAYLOG.md`):** 9:38, about 2 minutes active in Colour Corner; first person twice, 5 grenades, 10 SMG reloads, 5 knock-downs, 0 errors, 0 frames over 100 ms. His words: "those feel better" (read as the throw, the reload and the hands), and what stood out: "the missing foam darts and lack of juice when landing darts or paintballs".
- **Found by reading:** a dart goes back to its pool at the hit (`Projectile.Update` > `Recycle`); the test room's sticks 8 s and rides with what it hit (`foam_dart.gd`: `stick_time` 8, `tip_length` 0.15, a target's `stick_parent`). The dart's shape is Unity's capsule, 0.05 x 0.18. A landing shows 8 bits of 0.035 for 0.45 s, a placed sound, four ticks, a squash of 0.1 to 0.15. The T key (ammo kinds) IS in Colour Corner (`AmmoBelt`); only bubbles are missing.
- **The plan he said "proceed" to (A and B together, one builder):** A. darts stick 8 s, tip in, ride with what was hit, a quiver on landing (ours), a cap on stuck darts with the oldest gone first (ours), a real dart shape. B. (all ours) a sound at the player's ear for a hit on a target and a bigger one for a knock-down; bigger, brighter bits on a target than on a wall and a short ring; a burst and a pop when a target goes down; the paint splat popping in (check first whether it already does); a small camera nudge on a knock-down only; no freeze-frames. Every amount a number on the ammo.
- **His "we might have the assets already in the ithappy packs": checked.** `_Imports/ithappy/Cartoon_Weapons/Prefabs/Bullets` holds seven toy bullets (Bullet_Pistol, _SMG, _Shotgun, _AR, _MG, _SR, _FlareGun), one material `Bullets.mat`, striped orange and tan heads. Real-bullet size (the pistol's is 8.5 mm across and 7.8 long; the shotgun's 17 x 64 mm, a grey body with a striped head, the most dart-like; the flare gun's 31 x 108 mm), so they need scaling up to read. No foam dart by name in any ithappy pack; `Foam.mat` in the weapons pack is used by none of its prefabs. Rendered in Blender, not seen in Unity: `%TEMP%\claude-dart\bullets.png`.
- **NOT DONE:** everything in A and B. No probe written, no builder started. The editor was open (Workshop) at 12:11.
- **Still open behind this:** D-0078 first-person hands clipping (plan given, kept on the list); the walk and run sheet with a long gun; one set of movement numbers for both views (not compared); D-0072 rifle, sniper, bubbles.

## 18 Nov 2026 09:4x — HIDDEN CHECK RUNS ARE SILENT NOW (his "why do i keep hearing some shift jam sfx?"; no decision number, one line of the game)
- **What he heard:** the headless checks of today's grenade build, on his speakers. Each check mutes itself as the
  play starts; `PlayerOptions` sets the saved volume back in the same start-up step, and Unity runs the two in no
  fixed order. So every headless check of this game could be heard, not only today's.
- **Fixed in the game:** `Core/PlayerOptions.cs` keeps the listener at 0 in any batch run (and the smoke test, as
  before). His own plays and a build are untouched: they use the saved volume.
- **CHECKED** with a probe that does not mute itself (kept: `%TEMP%\shiftjam-stage\mute\probe-keep\MuteProbe.cs`):
  the listener's volume one second into a hidden play was 1.00 before, 0.00 after. Not checked by ear.

## 18 Nov 2026 09:4x — GRENADES, THE TEST ROOM'S (D-0077)
His "Testing Zone ... has grenades", "1" (port them), "proceed". Built headless, no editor open.
- **What you get.** G throws a grenade with the free (left) hand. The arm swings up and forward over 0.4 s; the
  grenade leaves 0.18 s in, from just in front of the chest, tilted up a little above where you look, and it takes
  your own speed with it. 0.8 s between throws. 3 carried, 3 the most. It bounces, skids, rolls, and goes off 1.5 s
  after it leaves the hand. Works with a gun out or with empty hands, in third and first person. Not while a move
  is under way (roll, block, hit), not with a prop in the hands, not in Build Mode, not in a car.
- **The blast:** 90 at the middle (the test room's 6), falling to nothing at 4.5 away. A body made of several
  parts is hit once, by its closest part. Loose things are thrown outward and up, the same speed whatever they
  weigh (9 at the middle). Two bursts of bits (bright, then smoke), a flash of light that fades in 0.18 s, the
  boom. A hit on something with health flashes the hit marker. As in the test room: it reaches through walls, it
  hurts you too if you stand in it (you have 100), and it throws loose things only (it does not shove a player).
- **More grenades:** a supply crate fills them to 3 (the Colour Corner has one). An ammo box gives none (the test
  room's rule). F9 in the Workshop gives the 3 back (ours: the Workshop has no crate).
- **On screen:** "Grenades  3" above the rounds on the weapon read-out, dimmed at 0. **It shows only while a
  blaster is out**, like the rest of that read-out, and so does the hit marker. The test room shows the count
  always. His call.
- **Size.** A kid's grenade leaves from the kid's chest, is 35 times as big and as fast and falls 35 times as
  fast, so the arc is the same shape and takes the same time. The fuse and the damage stay. Its blast reaches 35
  times as far: 157 units (the test room's kid is 6 times, so 27 m there). Loose things are thrown the square root
  of 35 harder (5.9 times). **The 157 is flagged for his veto** (`Grenade` > Size To Thrower turns all of it off).
- **The flight is worked out in our own code, not by the physics engine** (`Combat/BallFlight.cs`). Tried the
  engine first, three ways, and measured each beside the test room's ball run headless in Godot: it went off 8.2
  away (the ball sank into the floor and came out spinning backwards), 14.3 (it bounced without the floor
  gripping it) and 12.7; the test room's goes 10.7. Now: 10.67 at toy size, 10.60 body sizes at kid size, the same
  whatever `Physics.gravity` is (-60 in play, -9.81 and -20 tried). The grenade falls by its own number (30).
  What made the test room's ball stop where it does was found by measuring: its engine lets nothing spin faster
  than 47.12 radians a second, so a ball that lands fast skids before it rolls; it adds 0.1 of drag to
  everything; it does not bounce a landing slower than 1. All of that is data on the prefab.
- **Where the numbers are.** The thrower's: `Resources/Grenades.asset` (carried, most, throw speed 16, loft 0.35,
  the release point, wait 0.8, the arm's swing, the count's text and colours). The grenade's:
  `Prefabs/Combat/Grenade.prefab`: `Grenade` (fuse, reach, damage, push, lift, the bits, the flash, the sounds) and
  `BallFlight` (fall 30, bounce 0.35, grip 0.9, drag 0.6, spin drag 2.1, most spin 47.12). Lengths on the body are
  the test room's x 0.99; speed, fall and the blast's reach are number for number (D-0071's rule for flight).
  Rebuild: Shift Jam > Workshop > Build Grenade (run in a batch for this). The player gets its thrower from the
  WeaponHolder at start: no scene was changed. Sounds (boom x2, throw) are in the git-ignored `_Imports`.
- **Pad: hold the right stick in (crouch), press the left stick in (run).** Every button was taken. This pair's
  own jobs are both "hold", so the press that throws does nothing else, but you crouch while you do it. The
  other order throws nothing. His call.
- **The play log** gets "grenade thrown, 2 left", "grenade blast hit 2 things with health, and knocked one down"
  or "hit nothing", and counts grenades thrown. The key sheet (H) has the G line.
- **CHECKED** with a temporary probe (kept: `%TEMP%\shiftjam-stage\weapons\gren\probe-keep\GrenadeProbe.cs`),
  Workshop, a bare floor: 38 of 38; on the code before, 1 of 38 (only "no errors" passed). With the camera at the
  test room's rest pitch (12 down), toy: leaves 1.436 up, peaks at 1.500, goes off 10.67 away 1.51 s after the
  hand; kid, in body sizes: 1.435, 1.500, 10.60, 1.52. The test room's ball, run again today in Godot the same
  way: 1.45, 1.517, 10.73 (its STATUS says 1.49, 1.55, 10.6; the probes that measured those are gone from disk).
  Also passing: G by a made-up key press; the release at 0.18 s; the hand forward of its shoulder at the release;
  3, 2, 1, 0 and nothing at 0; nothing inside the 0.8 s wait; the read-out's line and its dimming; box, crate,
  full crate; 90 at the middle, 45 at half reach, 0 just past the edge; one hit for a three-part body (70, not
  150); a loose crate of weight 4 leaving at 5.83 and 0.6 up for 1 out, and 5.92 times faster at kid size; the
  hit marker; the pad pair on a made-up pad; no errors. Kept probes after: hold 81 of 81, shot 64 of 64, ammo
  210 of 212 (the two SMG lines, the open call of D-0075), first person 160 of 160, the four scenes 0 errors.
  Outside compile 0 errors.
- **Stills** (`%TEMP%\shiftjam-stage\weapons\gren\stills`, 5, from the free-hand side): the hand wound up beside
  the head; the arm thrown forward with the grenade just past the fingers; the grenade a small red dot in the air
  3 to 4 ahead; the flash on the floor 10.6 away with the bits still one pale lump; a tenth of a second on, the yellow bits
  spread up and out over the smoke, the flash still on the floor. The smoke stays a tight pale ball in both.
- **NOT CHECKED:** nothing played, nothing heard (every run muted). First person (the same code, not run). A
  throw while walking, running or jumping. A bounce off a wall, a step or a slope (only a flat floor was run). The
  blast on the game's own soldiers, bears and cars, and on the player. A real pad. The throw with a long gun in
  both hands (the free hand leaves the gun and comes back: not looked at). The kid's blast seen (its flash is made
  1225 times brighter to carry 35 times further: worked out, not looked at). The play log's lines (a batch run
  records nothing). The fingers: the hand stays open through the throw, as in the test room.
- **Known, small:** the smoke does not rise (the test room's does): every falling bit in the scene shares one
  pull, so rising smoke would lift the bright bits too. In the air the grenade cannot be knocked about (a dart or
  a car does not move it; it lies there as a fixed bump until it goes off).
TO PLAY: Workshop. Take a gun from a stand (the count shows only with a blaster out). Press G, three times, at
the practice bear and skittle. Stand close once: it hurts you. F9 gives the 3 back. Then F to grow and
throw one as the kid (the 157 reach is the thing to judge). In the Colour Corner walk into the supply crate with
fewer than 3. F12 where it looks or sounds wrong.

## 18 Nov 2026 08:5x — THE RELOAD BESIDE THE TEST ROOM'S, PICTURE BY PICTURE: NO DIFFERENCE FOUND IN A STILL (no code changed)
His "Testing Zone ... has grenades, a strong reload anim, proper IK animation for hands and wrists", then "1"
(port them) and "proceed". Grenades are the entry above (D-0077). The reload and the arm code were ported on 16 and
17 Nov (D-0066 to D-0075); his last play (17 Nov 12:24 to 13:00) was before D-0074 and D-0075 landed.
- **The sheet owed since D-0070 is made:** `docs/stills/compare_godot_unity_reload.jpg` (git-ignored folder): pistol,
  shotgun, and the test room's rifle beside the SMG, from the side and the front, at 20 %, 50 % and 80 % of a reload.
  Shift Jam's side was shot today with the kept ammo probe (`-ammoStills`); the test room's on 17 Nov.
- **What the stills show:** the same pose on both sides at each moment: the gun in front of the chest, barrel
  tipped up, the free hand under it at the magazine, the magazine gone in the middle frame. The numbers are the
  same too: tip 25 degrees, roll 35, magazine out 25 to 45 %, back 55 to 75 %, gone 44 to 56 %, drop 0.198 (0.2 x
  0.99), pistol 1.3 s, shotgun 2.2 s. The arm code has the test room's wrist limits (roll 80, bend 55), forearm
  share 0.6 and stretch 0.985.
- **What differs in the pictures, none of it the reload:** the body (the test room's girl, Shift Jam's boy, whose
  head sits chin-up in every still, at rest too: the model's idle); the probe's bare stage; the test room's stills
  show its HUD (RELOADING, Grenades 3), Shift Jam's are a camera render without the HUD.
- **So what he finds weaker is not in a still.** It is in motion, in sound, or it was the state before D-0074 and
  D-0075. His play of those two is the test (the play log records it; F12 where it looks wrong). Still known and
  open: the SMG's hand holds still while its magazine slides through it; the SMG rolls 45 degrees on aim.
- **NOT DONE:** the hold-in-motion sheet (walk and run with a long gun, both engines): still owed.

## 18 Nov 2026 08:3x — THE PLAY LOG: EVERY PLAY WRITES ITSELF DOWN (D-0076)
His "create a script that automatically logs my playtests", Shift Jam first. Built headless, no editor open.
- **What it does.** Press Play: a record starts. Stop: it closes. Nothing else to do. The row goes to
  `docs/PLAYLOG.md` (made by the first play; commit it with the work), the detail to `Playtests/` beside Assets
  (git-ignored). A row: when, how long (with idle, paused and away time), what the project was at (D-number,
  commit, uncommitted count), each scene and the time in it, notes, errors and warnings, frame time, counts.
- **What it records of the game:** shifts, checkpoints, resets, goals, switches, doors, the gun in hand, reloads,
  ammo taken, knock-downs, first person and build mode, race laps; counts of shots landed and dry clicks; the
  player's place as it moves (`Scripts/Debug/PlayLogEvents.cs`). Grenades and the rifle get their lines when they
  are ported.
- **His notes: F12.** A numbered note with the room, the size and the place, and a still beside the record. Or the
  console (`) and `note <words>`. Say the words afterwards by number.
- **CHECKED** with a temporary probe (kept: `%TEMP%\shiftjam-stage\playlog\probe-keep\PlayLogProbe.cs`), one play
  of 46 s in the Workshop then Colour Corner, stopped the way a play is stopped, read back from the files: 33 of
  34; run first without the logging switch, 29 lines failed and no file was written (a batch run records
  nothing, as meant). Passing: both scenes with
  their times, a shift, a knock-down, counts (shots landed 4), an error logged twice told once, a warning, note 1,
  F12 making note 2 through the console, 33 s without a key told as idle and its end, the place as the player
  walks, "D-0075, 648761f (main), 23 uncommitted", the end lines, the row's nine cells, a planted record that
  never closed getting its row, a play of 2 s leaving nothing. Outside compile 0 errors.
- **NOT CHECKED:** F12's still on disk (the 1 of 34: a hidden batch run draws no picture to save; in his editor it
  is the same call the console's `shot` has always used); the editor's pause and the window losing focus in a
  real editor (the code is there, a batch run has neither); a development build; a virtual player being skipped.
  Nothing played.
TO PLAY: any play at all. Afterwards open `docs/PLAYLOG.md`: one new row. Press F12 once in it and look for the
still in `Playtests/`.

## 17 Nov 2026 16:5x — THE THIRD-PERSON LEFTOVERS: THE RELOAD HAND IS ON THE MAGAZINE, THE DART'S STREAK, THE MOVES AT 0.99 (D-0075)
The second half of his "polishing needed for FPS and TPS" (first person is the entry below). Built headless.
- **The free hand holds the magazine in a reload, the SMG's too.** Measured first: with the magazine pulled out, its
  bottom hangs lower than the free arm reaches, on every gun (each arm at its full length). A hand sent to a point
  it cannot reach stops short on the way there, so it hung in the air beside the magazine: 5.9 cm off the pistol's,
  6.9 off the shotgun's, 9.3 off the SMG's long one (the "12 cm" of D-0071 was measured to the magazine's bottom).
  Now the hold slides up the magazine, back towards the gun, as far as it takes for the arm to reach, never higher
  than the magazine has come out (`ArmAim.MagazinePalm`; no new number). The palm is 1.5 cm from all three
  magazines: the hand is round the magazine, with its lower end showing below (7, 10 and 15.5 cm of it). The gun
  stays where the test room holds it. First person uses the same code (there the arm reached already).
  **What it costs the SMG:** its magazine's bottom is at the end of the arm even before it comes out, so the hand
  now waits there while the long magazine slides down through it: it goes 1 cm down with the magazine, where it
  went 4 cm down beside it. The pistol's and the shotgun's hands still go down with theirs (7.9 and 5.3 cm).
- **The dart has its bright streak** (the test room's: 1.6 long, 0.045 thick, pale blue, 0.75 solid, the same from
  the dart to its tail). It starts at nothing as the dart leaves the barrel and is gone when the dart lands. It is
  data on the ammo: `Prefabs/Combat/FoamDart.prefab` > Feedback > Streak, Streak Length 1.584, Streak Width 0.0446,
  Streak Colour, drawn by a Trail Renderer on the prefab's "Streak" child with the paint streak's material
  (`Data/PaintStreak.mat`, unchanged). A kind of ammo without a Streak draws none; paint keeps its own. The toy
  soldiers fire the same dart, so theirs have it too. `WorkshopPieces` builds the dart with it.
- **D-0064's move lengths are the test room's at 0.99** (they were at 0.9375, 5 % short; `Resources/PlayerMoves`):
  a roll carries 3.37 (was 3.19): Roll Distance 1.87 body heights (was 1.77). A punch's hit ball: reach 0.4125,
  height 0.6875, width 0.2475, shove 2.2 (were 0.39, 0.65, 0.234, 2.1). A kick's: 0.495, 0.44, 0.33, 4.95 (were
  0.47, 0.417, 0.3125, 4.7). The crouch walks at 1.67 (was 1.65): the crouch clip's own pace (1.046) at the legs'
  cap of 1.6, so the feet match the floor. The defaults in `PlayerMoveSettings` say the same.
  NOT changed: Crouch Height (0.833 of the standing capsule = 1.5; the test room's 1.6 m at 0.99 would be 0.88 =
  1.58). It decides what you can crouch under, so it is his call.
- **CHECKED:** a new probe (kept: `%TEMP%\shiftjam-stage\weapons\fpb\probe-keep\LeftoversBProbe.cs`), toy size,
  measured in the world: 10 of 10; on the code before, 1 of 9 (only "no errors" passed; the streak's own numbers
  can only be read once it exists; the reload hand's before-measure was taken in a second run, with only the arm
  code put back). At 43 % of a reload, the magazine 0.195 out and still drawn, the free palm is 0.015, 0.015 and 0.016
  from the magazine of the pistol, the shotgun and the SMG (0.059, 0.069 and 0.093 before), each arm at 0.98 of
  its length; a dart in flight trails a streak 1.60 long (the middle one of 183 frames of flight; 1.58 asked),
  0.0446 thick, 0.75 solid at both ends (none before); a roll carries 3.36 (3.18 before); a crouch walks at 1.670
  (1.650); a loose block hung where only the new reach touches it is knocked away by a punch (near face 1.156
  ahead, the hit ball ends at 1.188; it ended at 1.123) and by a kick (1.447; 1.485; 1.409), and was not before.
  After it: first-person probe 160 of 160, hold probe 81 of 81, shot probe 64 of 64, camera probe 64 of 64, four scenes 0 errors; AMMO PROBE 210 OF 212: its SMG line fails at toy and kid size (the cost above: the hand goes 0.011 down with the magazine, the line asks for more than 0.03); the line was left as it is.
- **SEEN (stills, mine):** the dart from the side with its streak (a thin pale line behind the orange dart); the
  three reloads from the front at 43 %: each free hand is round its magazine, the SMG's about half way up it.
  (`%TEMP%\shiftjam-stage\weapons\fpb\stills`, not in the repo.)
- **NOT CHECKED:** nothing played; the streak at kid size and from the game's own camera (seen from behind it is a
  short line); the streak with the shotgun's 8 darts; how the longer roll fits the course's gaps.
TO PLAY: Colour Corner (T until Darts) or Workshop: fire the pistol across the room and watch the dart from the
side; the shotgun's 8 streaks. Each gun, R: watch the free hand take the magazine. X (put away), then
Left Ctrl: the roll goes a little further; left mouse and right mouse at a practice target from the edge of reach;
hold C and walk.
FOR HIS EYE: the streak (length, how solid; it is the test room's); the hand on each magazine, and the SMG's long
magazine sliding through a hand that holds still (his call: the hand could take it higher from the start and be
pulled down with it, which needs one number a gun: how much of its magazine shows below it); the roll's new length where a course gap was sized for the old one; the kick's shove (4.95, was 4.7).
OWED: the hold IN MOTION beside the test room (walk and run with the shotgun, third person, 4 frames each): not
shot in this piece; the shots are listed in the weapons NOTES.

## 17 Nov 2026 16:2x — FIRST PERSON AS THE TEST ROOM'S: THE ARMS ARE ON THE GUN, RIGHT MOUSE BRINGS THE SIGHT TO THE EYE (D-0074)
His words after playing at 12:24 today: "the polishing needed for FPS and TPS for shift jam (still lacking some of the
finesse from Testing zone)". First person first (his "proceed"). Built headless, no editor open. The new stills
beside the test room's: `docs/stills/compare_godot_unity_first_person_arms.jpg` (Godot left of each pair).
- **The arms are on the gun.** With a blaster out in first person the player's own body is drawn again, the test
  room's way: the same body, its head shrunk to nothing, stood so the head is 0.198 under and 0.119 behind the eye.
  The gun hand is on the grip with closed fingers; the other hand is under the barrel of the SMG and the shotgun; in
  a reload it goes to the magazine. The hands come on over 0.2 s as the gun is drawn. The body casts no shadow in
  first person (it would be a headless one). With empty hands, a melee weapon or the gun put away, first person is
  as it was: no body.
- **Right mouse brings the gun's own sight to the eye** in 0.15 s: the middle of the sight sits in the middle of the
  view, 0.307 in front of the eye. Each gun's sight is found from its model the test room's way: the see-through
  part of the sight on its `Place_..._Sight` mount (a sight without glass: 0.0297 above the mount; no mount: along
  the barrel). The dot crosshair hides once the sight is 0.6 of the way up; the hit marker stays; the view narrows as
  before, and a gun's own Sight Field Of View still wins.
- **The SMG rolls over 45 degrees as it comes up.** The pack's SMG carries an offset sight: it stands at a slant on
  the gun's right side, made to be used with the gun rolled over. Held level, the tilted glass sat in the middle
  with the gun beside it; rolled, the sight stands upright (`DartSMG.prefab` > Sight Roll 45). Ours: the test room
  has no SMG.
- **Looking down, the body steps back** (by 0.34 looking straight down), so the chest stays behind the gun and out
  of the view: you see your arms, then your legs and feet. Looking up, the chest leans back by 0.6 of the look (the
  test room's). If the gun is further than the arm reaches (looking steeply up), the whole body slides towards it,
  so the hand never leaves the grip. Both are ours: the test room's view stops 55 down and 80 up, this one goes on
  to 89 each way.
- **The legs follow the first-person body:** they walk, step sideways and crouch under the eye. The body is stood by
  its head every frame, so a crouch or a step never moves the shoulders against the view.
- **The support hand's wrist is the test room's now, in third person too:** the forearm takes up 0.6 of the hand's
  roll, and the wrist stops at 80 degrees of roll and 55 of bend. It had not come over with D-0067: the sleeve
  pinched at the cuff, and first person shows that close up.
- **As they were:** where each gun sits at the hip (its View Offset), the kick, the reload's tip and roll, the hit
  marker. The hands ride the kick and the reload.
- **Where the numbers live.** Same for every gun: `Resources/WeaponHold` > First person: the sight to the eye (Sight
  Time, Sight Distance, Sight Rise, Dot Hides At); First person: the body under the eye (Eye Above Head, Eye
  Forward, Back Looking Down, Chest Follows View); under the support hand: Forearm Roll, Wrist Roll, Wrist Bend.
  Per gun, on its prefab's `BlasterWeapon`: Sight Point (zero = found from the model) and Sight Roll;
  `WorkshopPieces` writes both on a rebuild (WeaponSpec `Sight`, `SightRoll`).
- **What each new part owns:** `Combat/GunSight.cs` finds a sight on a model; `Combat/ViewBody.cs` draws the body
  for first person, hides the head, stands it under the eye and puts everything back; `ArmAim` (TurnChest,
  OutOfReach, OnGun) bends the arms to a gun the view has placed; `WeaponHolder` runs the sight from hip to eye and
  calls them; `PlayerAnimation` feeds the legs from the first-person body while the motor is parked.
- **CHECKED:** a new probe (kept: `%TEMP%\shiftjam-stage\weapons\fp\probe-keep\FpArmsProbe.cs`), pistol, SMG and
  shotgun at toy size, pistol and shotgun again at kid size, measured in the world and on screen: 160 of 160. On the
  code before: 48 of 155 (what passed there: the hip position, the kick, the reload's tip, the hit marker, the
  narrower view, and leaving first person). Measured, the same at both sizes: the wrist is 0.090 from the middle
  of the grip (0.60 before); the fingers close to 0.81 of the open hand; the support palm is 0.03 from its hold
  point at the hip and 0.027 (shotgun) and 0.051 (SMG) aimed; the head is 0.001 of its size and 0.119 behind the
  eye; with aim held the sight's glass (found by the probe itself from the model) is within 1 pixel of the middle
  of a 960 x 540 still, 0.307 in front of the eye, there 0.15 s after the press; the SMG is rolled 45.0 degrees;
  the dot is hidden with the sight up and shown at the hip; a shot flips the barrel 4.00, 3.40 and 8.80 degrees
  and the hand moves 0.0002 against the gun; looking 60 and 85 degrees down and up the wrist stays 0.090 from the
  grip, and the grip is 0.30 and 0.23 in front of the chest bone looking down; half way through a reload the free
  palm is 0.030 from the magazine's bottom; walking, the legs get the body's speed; crouched (eye 0.75) the body
  crouches and the hand stays on; back in third person all 8 parts of the body are drawn with their shadows, the
  head is its size and the body stands where it did. Third person after it: hold probe 81 of 81, camera probe 64
  of 64, ammo probe 212 of 212; four scenes: 0 errors in Greybox, Workshop, Raceway and Colour Corner (the Raceway's R still starts the race).
- **SEEN (stills, mine):** hip and aim for the three guns beside the test room's (the sheet above): the hand is on
  each grip, the sights sit in the middle as the test room's do, no head in view; looking 60 and 85 down (arms,
  then the yellow top, legs and shoes below), 60 up, the three reloads and a crouch. The first stills showed two
  things that were then fixed: the SMG's tilted sight (now rolled upright) and the shotgun's support wrist pinched
  like a sweet wrapper looking down (the wrist limits above).
- **NOT CHECKED:** nothing was played or seen in motion (the sight coming up, the roll of the SMG, the legs
  walking); the Female body; first person with a prop held by the hands while a gun is out; a shift while in first
  person with a gun; the look from inside the head of a roll or a punch (not in this piece).
TO PLAY: Workshop or Colour Corner, a gun in hand, V. Look at your hands. Hold right mouse with each gun; fire at
the hip and aimed; R; look straight down and straight up; walk and look down; C; 1 / 2 or the wheel to swap; X to
put the gun away (the arms go) and take it out; V back.
FOR HIS EYE: the arms (bare on the Male; the test room's player is the Female in a blue hoodie); the SMG rolling
over to its offset sight (Sight Roll 0 on the prefab holds it level, a Sight Point aims it over the top instead);
the body below when looking down; the shotgun's scope filling the middle; whether the body should also show with
empty hands.
NOT YET: the rifle, the sniper and bubbles (D-0072), grenades, the third-person leftovers (the entry above this
one when they land).

## 17 Nov 2026 10:4x — SHOT FEEL, WHAT A SHOT SHOWS AND SOUNDS LIKE (D-0071, second landing: hit marker, puff at the barrel, bits and squash where a dart lands, the dart's sounds)
On top of the numbers (the entry below), built headless while he was in AoE4. No picture was taken and no sound was
heard in this piece: all of it is for his eye and ear.
- **Hit marker.** Four short ticks round the crosshair flash white when one of your shots lands on something with
  health, and bigger, longer (0.4 s against 0.2) and orange when that hit finishes it. Third and first person, darts
  and paint. A wall or a loose prop gives none. Sizes, colours and times: `Resources/WeaponAmmo` > The hit marker.
- **A puff at the barrel** on every shot: 6 pale bits along the shot, gone in 0.2 s (`WeaponAmmo` > A shot leaving).
- **Where a dart lands:** 8 pale blue bits fly off the surface, and it makes a sound. Each kind of ammo carries its
  own (`Prefabs/Combat/FoamDart.prefab` > Feedback); paint keeps its own splat, bits and sounds, untouched.
- **What is hit squashes** flat and wide for a moment and springs back: the practice bear and skittle by 0.15, the
  toy soldier and the mischief soldier by 0.1 (`Damageable` > Squash; 0 = off, which the player and the cars are).
  Any hit does it, a punch too.
- **The dart's sounds:** three for the shot and three for the landing, the test room's (Case Portman's pack, his
  licence, under `_Imports`, never in git). A copy of the project without them is silent and runs the same.
  Pellets landing in the same frame make one sound, not eight on top of each other.
- **What each new part owns:** `FX/Squash.cs` the squash and its spring; `Projectile` > Feedback an ammo's sounds
  and bits; `GameEvents.ShotLanded` says a shot landed on something with health (and whether it finished it);
  `UI/WeaponHud.cs` shows the ticks. The bits fly in the paint's own bit system (`PaintSplats.Puff`); bits that do
  not fall (the puff) got a system of their own there, so a puff cannot stop a paint burst's bits falling.
- **CHECKED:** the shot probe, all of it, after both landings: 64 of 64 (numbers 48 of 48, feedback 16 of 16; the
  feedback part stood at 2 of 14 before this landing, and two checks came with the sound files). Measured: 6 bits at
  the barrel as a shot leaves, none 0.45 s later; 8 bits off a wall, none while the dart flew; a wall raises no
  event and no ticks; a hit on something with health raises the event once and the ticks flash white for 0.20 s;
  the hit that finishes it raises it as finished and they flash orange for 0.40 s; a practice skittle squashes to
  0.850 of its height and 1.150 of its width and is back to its own shape 0.7 s later; the four pieces carry 0.15
  over 0.3 s and 0.1 over 0.25 s; the dart carries 3 and 3 sounds and one plays at a landing; a dart with a clip
  that is gone and with none still fires, lands and throws its bits, with no error. Four-scene smoke run after both
  landings: 0 errors in Greybox, Workshop, Raceway and Colour Corner (the Raceway's R still starts the race).
  The bits and the placed sounds go through the scene's paint keeper, which only the Colour Corner holds; anywhere
  else the first shot makes it. So the feedback part was run once more in the Workshop: 17 of 17, the first shot
  made the keeper, no error (Greybox and the Raceway take the same path; not run there).
- **NOT CHECKED:** nothing was seen or heard (a hidden run draws nothing and is muted); first person was not
  driven; the ammo, camera and hold probes were not re-run after D-0071 (nothing they measure was changed).
- **OWED FOR HIS EYE AND EAR** (no stills in this piece, no Godot window while he plays): the ticks on screen
  (size, how long, the orange) beside the test room's; the puff and the bits beside the test room's; the squash in
  motion; every sound, and how loud next to the paint's. And still owed from D-0070: Shift Jam's side of the reload
  stills (the test room's 27 are shot: `AppData\Roaming\Godot\app_userdata\testing-zone-view\reload`).
TO PLAY: Workshop: shoot a practice bear with the pistol until it falls (white ticks, then orange; it squashes; bits;
sounds). Shoot a wall (bits and a sound, no ticks). Watch the barrel for the puff. Shotgun into a wall close up.
V for first person: the same. Colour Corner with paint: ticks on the mischief soldier.
FOR HIS EYE: the ticks' size and time; whether the puff reads at all at 6 small bits, and with the SMG; the squash
amounts; each sound and its loudness; the SMG as a gun (the entry below).
NOT YET (the next pieces): the rifle, the sniper and bubbles (D-0072); grenades; first-person arms and sights; the
dart's bright streak; the rooms.

## 17 Nov 2026 10:3x — SHOT FEEL, THE NUMBERS (D-0071: the guns fire, kick and weigh as the test room's; the mouse wheel swaps weapons)
The next piece of the weapons port, built headless while he was in AoE4. Every number was read from the test room's
code and weapon files; its game was not run.
- **The pistol and the shotgun fire as the test room's.** Dart Pistol: 5 shots a second (was 5.6), on the spot (its
  1 degree of stray is gone), damage 15 as before (15 here is the test room's 1), push 8 (was 3). Dart Shotgun: 1.2
  shots a second (was 1.4), 8 pellets (was 7) of damage 7.5 (was 9) and push 2.5 (was 4), within 2.5 degrees (was 6),
  at 0.9 of the dart's speed. A full blast takes 60 health (was 63).
- **The SMG stands half way between the test room's pistol and its rifle, number by number** (the test room has no
  SMG): 7 shots a second (was 12.5), damage 15 (was 7), push 7 (was 1.5), stray 0.3 degrees (was 3), darts at 1.1 of
  the dart's speed, kick 0.85, walk 0.96. It is a different gun now: a steady automatic with pistol darts, where it
  was a fast spray of weak ones. All of it is on `DartSMG.prefab`.
- **The foam dart flies as the test room's:** 34 a second (was 40), falling at 3 (was 2), gone after 4 s (was 2.5).
  The toy soldiers fire the same dart, so theirs slowed with it (0.14 lower at their longest range of 14).
- **The kick is one number a gun** (`BlasterWeapon` > Recoil, 1 = the pistol): the barrel flips up 4 degrees and the
  gun jumps back 0.03 for each 1, and it settles at 14 a second (`Resources/WeaponHold` > The kick of a shot).
  Pistol 1, SMG 0.85, shotgun 2.2. Every gun used to flip 10 degrees and jump 0.06. Third and first person; the
  first-person view punch (ours, the test room has none) is multiplied by the same number.
- **A bigger shooter shoves loose things harder by the square root of its size** (the test room's rule), no longer
  by its whole size: a kid's shot shoves a loose prop 5.9 times as hard as a toy's, where it was 35 times. The shove
  on a player or a soldier is as it was.
- **A heavy gun slows every step a little** (`Weapon` > Move Speed): shotgun 0.9, SMG 0.96, pistol 1; walking,
  running and crouched, third and first person. Put away, it slows nothing.
- **The mouse wheel swaps weapons** while one is out: down for the next, up for the one before. 1 / 2 as before.
  Not while a prop is held (the wheel moves or turns it), not with the key sheet open.
- **What stood on the old numbers, looked at first** (D-0071 has the list): the practice targets (120) still take 8
  pistol darts and 2 shotgun blasts; the toy soldier (60) 4 darts or one whole blast; the mischief soldier (45) 3
  darts or 6 of 8 pellets; the SMG needs as many darts as the pistol now (it needed twice as many and more). A
  pistol dart rocks a practice target about 5.5 degrees (was 2) and sends a loose prop off at 2 a second (was 0.75).
  Paint is counted by hits, not damage: unchanged, but the SMG now paints 7 times a second, not 12.
- **Where the numbers live:** per gun on its prefab (`BlasterWeapon`: Interval, Pellets, Spread, Damage, Knockback,
  Shot Speed, Recoil; `Weapon`: Move Speed) and in `WorkshopPieces`, so a rebuild gives the same; what a kick of 1
  is in `Resources/WeaponHold`; the dart's flight on `Prefabs/Combat/FoamDart.prefab`.
- **CHECKED:** the new shot probe, its numbers part: 48 of 48 (12 of 48 on the code before), at toy size, with
  the darts' count, speed and stray and the shove again at kid size. Measured: pistol 4.99 shots a second, SMG 6.97,
  shotgun 1.20; darts leave at 34.0, 37.4 and 30.6; they stray 0.02, 0.29 and 2.49 degrees; a pull takes 15, 15
  and 60 health; a loose thing of mass 1 leaves at 8, 7 and 20 along the shot from a toy and at 47, 41 and 117 from
  a kid (5.9 times; the code before gave 35 times); the barrel flips 4.00, 3.40 and 8.80 degrees, and measured on
  the gun in the hand 4.15, 3.54 and 9.08; the kick settles at 14.0 a second; the walk is 1.00, 0.96 and 0.90 of
  normal; the wheel swaps both ways and does nothing with the gun put away; no errors in the run. The hold probe
  was run once before the work, on the D-0070 code: 81 of 81 (the reload pose broke nothing in the hold).
- **The four-scene smoke run** came after the feedback landing (the entry above): 0 errors. **NOT RE-RUN:** the ammo
  and camera probes (nothing they measure changed) and the hold probe after this landing. First person was not driven by
  the probe: its kick reads the same two values the probe measured.
TO PLAY: Colour Corner or Workshop: fire each gun at a wall and watch the barrel; hold the SMG's trigger; walk with
the shotgun out, then put it away (X) and walk again; roll the mouse wheel with two guns; shoot a loose prop as a toy,
then as a kid.
FOR HIS EYE: the SMG's new character; the pistol's kick (4 degrees, it was 10) and the shotgun's (8.8); whether the
slower walk can be felt (10 % and 4 %); the wheel's direction; the slower dart with more drop.
NEXT: what a shot shows and sounds like landed right after (the entry above); then the rifle, the sniper and
bubbles; then grenades and first person.

## 17 Nov 2026 10:1x — THE CAR PORTAL IS HIS PORTAL DRAWING (D-0073): no warp, spin or ripple seen in motion
His "let's finish the portal", then "proceed, do it headless since im in aoe4". Built with Unity closed, in hidden
low-priority batch runs.
- **In the game:** `CarPortal_Red`, `_Blue` and `_Green` are now his drawn swirl standing up, with the dark purple
  middle. The two red portals in the Workshop follow the prefab (checked in the scene; the scene file is unchanged).
- **A warp:** the swirl flashes, and the drawing's small marks go outward as a ripple at both portals (three rings,
  about 3.8 s in all). Between warps the marks are off.
- **Same as before:** the opening (7 across, lowest point 0.4 under the floor), the trigger, pairing by colour,
  keeping speed, the sound, the flash light, the floor glow.
- **Gone:** the pack's hoop and its collider. Nothing solid stands there now.
- **To tune (his, in the editor):** `Data/PortalSwirl` > Spin speed (-40; 0 stops it, above 0 turns it the other way),
  Edge shade (1 = flat like the drawing), Brightness. `PortalRipple` on each prefab's `Model/Ripple`: the times, the
  sizes, and idle (seconds between ripples with no car; 0 = only after a warp). After changing the model:
  re-export (below), then Shift Jam > Workshop > Build Car Portals.
- **Files:** `Art/Portals/PortalRing.fbx`, `Shaders/PortalStroke.shader`, `Data/PortalSwirl.mat`, `Data/PortalMarks.mat`,
  `Scripts/Vehicles/PortalRipple.cs`, `Scripts/Vehicles/CarPortal.cs` (one field, one line),
  `Scripts/Debug/RacingPieces.cs` (the builder). Build Mode thumbnails of the three redrawn.
- **Re-export from Blender** (hidden, from the saved file; scrubs his Windows path from the FBX):
  `blender.exe -b portal_ring.blend -P _tools\drawing_to_tubes\export_portal_fbx.py -- <out.fbx>`, both under
  `Dev\Blender Projects`.
- **Open, his:** (1) a pair-colour cue: the three colours look alike now except for a faint floor glow and the flash;
  only a red pair is placed anywhere, so nothing is confusing yet. (2) The swirl's turn: direction and speed.
  (3) The lower third of the swirl is under the floor (the hoop's rim was too): his eye. (4) The ripple by itself
  now and then, or only after a warp (now: only after).
- **Checked:** edit-mode check 86 of 86, stills seen. Nothing in motion has been seen by anyone.

## 17 Nov 2026 08:4x — MAGAZINES, RELOADING, AMMO PICKUPS AND THE WEAPON HUD (D-0070: the test room's ammo rules; the next piece of the weapons port)
His "let's continue the work on shift jam (including testing zone)". Built headless by a builder agent while he was in
AoE4. The run was cut by the usage limit at 08:25 with this piece in the tree and its probe passing; the probe was
taken out, one smoke run made, and the docs and the commit done by hand after.
- **Each gun has a magazine and a reserve** (on its prefab: `BlasterWeapon` > Magazine). Dart Pistol: 12 in the gun,
  48 carried at the start, 96 at most, reload 1.3 s. Dart Shotgun: 6 / 24 / 48, 2.2 s. Both are the test room's.
  Dart SMG: 20 / 60 / 120, 1.5 s (the test room has no SMG: set between its pistol and its rifle). A shot spends one
  round whatever the pellets. Darts and paint share the one magazine (the test room's rule). The rounds stay with the
  gun: put away, dropped, picked up again.
- **R reloads** (pad: Y while there is nothing to use; all 16 pad buttons were taken). An empty gun clicks once,
  waits 0.25 s and reloads by itself if there is reserve; a held automatic that runs dry just reloads. No aiming and
  no firing during a reload. A swap, putting the gun away, a drop, a roll, a block, a hit or getting into a car
  stops it.
- **The reload is shown.** The gun comes to the chest tipped up 25 degrees and rolled 35, the magazine drops out and
  comes back, and the free hand (a long gun's support hand) goes to the magazine. Where: `Resources/WeaponHold` >
  A reload. First person: the floating gun tips the same way (no arms there yet).
- **Ammo pickups.** `AmmoBox` (one magazine to each gun carried, back after 15 s) stands one step past the SMG in the
  Workshop's row. `SupplyCrate` (fills every gun carried, never used up) stands in the Colour Corner where the test
  room's does. A pickup gives only to the guns being carried.
- **Weapon HUD, bottom left:** rounds / reserve ("12 / 48"), RELOADING, the gun's name and the ammo's name, red when a
  quarter or less is left, and a dot crosshair (the old small cross is gone; first person keeps its own dot). Hidden
  with no blaster out, in Build Mode, in menus, in the console and while driving.
- **Numbers:** per gun on its prefab (and in `WorkshopPieces`, so a rebuild gives the same); the shared ones in
  `Resources/WeaponAmmo` (the dry wait, reload when empty, the reload's timeline, the HUD's sizes and colours, the
  four sounds).
- **What each new script owns:** `Combat/Magazine.cs` a gun's rounds and reserve; `Combat/Reload.cs` a reload's
  timing; `Combat/MagazinePart.cs` finds the model's magazine and moves it; `Combat/AmmoBox.cs` the two pickups;
  `Data/WeaponAmmoSettings.cs` the shared numbers; `UI/WeaponHud.cs` the read-out and the dot; `Debug/AmmoPieces.cs`
  builds the two pickup pieces. Changed: `BlasterWeapon`, `WeaponHolder`, `ArmAim` (the reload pose), `GameEvents`
  (AmmoChanged, ReloadStarted, ReloadEnded, DryFired, AmmoTaken), `PlayerInput` (Reload), `KeyHelp`, `WorkshopPieces`,
  the Colour Corner's builder.
- **CHECKED:** ammo probe 212 of 212 at toy and kid for the three guns. The same probe on the code before: 22 of 188.
  Its first run on the new code: 196 of 212 (the kid's ammo pickups gave nothing, and the free hand stopped 9 to 12 cm
  short of a long gun's magazine). Between that run and the passing one (read back from the builder's own record):
  the kid's pickups were a GAME change (a pickup's reach now stands 12.1 tall; a kid's rounded body passed over the
  1.5-tall one; the check's wait on a pickup also went from 0.5 to 1.2 s), the free hand was a CHECK change only (the
  arm code was not touched: the fixed 6 cm rule became the test room's own measured numbers, which the pistol and the
  shotgun match within 1 cm; the SMG, which the test room does not have, passes a looser bound and its hand still
  ends 12 cm from the magazine: look at it in play). Four-scene smoke run after the landing: 0 errors in every scene
  (the Raceway's R still starts the race from a grid car).
- **NOT RE-RUN after this piece** (his "avoid extra redundant testing for now"): the hold probe (81) and the camera
  probe (64). `ArmAim` was changed for the reload pose, so the hold probe is the first to run next time.
- **OWED:** stills of the reload beside the test room's (no Godot window while he plays); the four sounds are pack
  clips picked by name, unheard.
TO PLAY: Colour Corner: fire the pistol dry (click, then it reloads); press R mid-magazine; 2 for the SMG and hold fire
through a reload; walk into the supply crate. Workshop: take the shotgun, empty it, use the ammo box past the SMG.
FOR HIS EYE: the reload pose and the hand on the magazine; the HUD's size and place; Y as reload on a pad; the SMG's
numbers; whether an empty gun should reload by itself (`WeaponAmmo` > Reload When Empty).
NOT YET (the next pieces, in order): shot feel (per-gun recoil, hit marker, muzzle puff, wheel swap, slower walk with
a heavy gun), then the rifle, the sniper and bubbles, then grenades and first person.

## 16 Nov 2026 22:0x — THE NITRO STAR IS HIS STAR, IN SEVEN COLOURS (D-0068)
His first Blender model after the orb, built by him from menu steps (`Dev\Blender Projects\star.blend`), brought in on
his "yes bring in one mesh and all of the materials". Landed beside his open editor, out of Play.
- **In the game:** `Prefabs/Pieces/Interactables/NitroStar.prefab` is his star in ORANGE over an orange floor glow.
  Every nitro star already placed (the Raceway's) follows the prefab. Same size, hover, spin, trigger and sound.
- **The seven colours:** `Data/Stars/` StarGold, StarOrange, StarPink, StarLime, StarCyan, StarViolet, StarBold.
- **To change the colour (his, in the editor):** open `NitroStar.prefab`, drag another `Data/Stars` material onto the
  star, then Shift Jam > Workshop > Build Nitro Star. The floor glow follows. Build Boost Pieces keeps the pick too.
- **Files:** `Art/Star/NitroStar.fbx` (the one mesh), `Scripts/Debug/RacingPieces.cs` (the builder), `Data/NitroGlow.mat`.
  Seven FBX files, one a colour, are in `Dev\Blender Projects\star_export` for his own use (not in the project).
- **Also:** `Art/Orb/ShiftOrb.fbx` had his Windows user path inside it (Blender writes the source path into every FBX);
  replaced in the file. 🔴 The earlier copy is still in commit `2e3013d`, and two older lines of this file carried the
  same path (now shortened): all unpushed. Taking them out of the history before a push is his call.
- **Checked:** see D-0068. Stills are in `%TEMP%\sj_star_csc` (`star2_threequarter.png`, `star3_seven_colours.png`).
- **HIS, open:** a look at the star on the Raceway; which colour stays; the glow strength of each material.

## 16 Nov 2026 22:5x — THE HAND IS ON THE GRIP AND THE GUNS ARE THE PACK'S SIZE (D-0069: measured from the test room)
His "the animations in the testing zone look better, especially the two hand gun holding". Close-ups of both, side by
side, showed why:
- **The hand held the wrong part of every gun.** The builder put each weapon's root (where the fist goes) at the
  MAGAZINE: 8 cm above the grip's middle on the pistol, 6 cm on the shotgun, 10 cm above and 15 cm ahead on the SMG.
  The pistol grip hung unheld below the hand. Now the root is the middle of the grip, as the test room finds it from
  the model (the part hanging below the trigger): pistol (0, -0.041, -0.026), SMG (0, -0.056, -0.027), shotgun
  (0, -0.031, -0.006) in the model's own space.
- **The guns had been resized as toys** (pistol 0.89 x, SMG 0.75 x, shotgun 1.18 x the pack). The long shotgun pushed
  the arms out; the small SMG cramped them. Now all three are the pack's own size, as in the test room.
- **The gun sat in the fist at the wrong angle** (I had put the barrel straight along the knuckles). Measured on the
  test room's hand: the barrel tips 25 degrees towards the palm and 8 towards the thumb, the top 33 degrees away from
  the palm, and the grip's middle is 4.8 cm into the palm from the bone line. Those numbers are now in
  `Resources/WeaponHold` (Fist Centre, Barrel In Hand, Top In Hand).
- A long gun's carry and shoulder positions are now measured to the same point as the test room's (its hand prop
  bone, Grip From Holder), so they sit where its do.
- The muzzle is at the end of what is fitted on it (the pistol's and the SMG's suppressors), not inside it.
- `WorkshopPieces` builds the three guns this way on a rebuild (PackSize, Grip, MuzzleReach); the prefabs were edited
  to match by hand, not rebuilt.
- **CHECKED:** hold probe 81 of 81; four scenes 0 errors; stills beside the test room's: the aimed and carried
  shotgun, the aimed pistol and the hands now read the same (`docs/stills/compare_godot_unity_*.jpg`, redone).
  Measurements by `claude-test-views/probes/compare/measure.gd` (reads only).
- **23:1x, his "fix em" (the two leftovers), `D-0069` follow-up:** the three pickups show the gun at the pack's size
  (their models were still 0.89 / 0.75 / 1.18; the check failed on that first, now 1.000 against 1.000 in the hand).
  First person: each gun's `View Offset` is the test room's hip position taken to the grip's middle (pistol
  (0.139, -0.228, 0.265), long guns (0.119, -0.218, 0.206)); laid beside the test room's first-person stills the guns
  sit in the same place (`docs/stills/compare_godot_unity_first_person.jpg`). `WorkshopPieces` writes both on a
  rebuild. Four scenes 0 errors. STILL DIFFERENT in first person: the test room shows the arms on the gun and brings
  the sight to the eye on right mouse; here the gun floats and right mouse only zooms.
FOR HIS EYE: the same walk-through as below, with the SMG and the shotgun; say if the motion (walking, running,
turning with a long gun) still reads worse than the test room's, and where.

## 16 Nov 2026 22:2x — COMPARED WITH THE TEST ROOM, PICTURE BY PICTURE (D-0068): the gun-out camera corrected, the fingers close on the grip
His play of the long guns: "needs serious work, compare with the testing zone in godot". I had ported from the test
room's code without looking at its pictures. Now the same poses are rendered in both and set side by side:
`docs/stills/compare_godot_unity_pistol.jpg`, `_shotgun.jpg`, `_rifle_vs_smg.jpg` (Godot left, Shift Jam right; the
game's own view, the side, the hands close up). Godot stills by `claude-test-views/probes/compare/shots.gd` from the
no-focus twin (reads only).
- **WHAT THE PICTURES SHOWED WRONG HERE, AND IS NOW FIXED:**
  - **The camera with a gun out was about 30 % tighter than the test room's.** D-0065 kept Shift Jam's 60 degree view
    and narrowed it to 0.73 on aim; the test room uses 75 with a gun out and 55 on aim. Now `CameraSettings` has
    `Armed Field Of View` 75 and `Aim Field Of View` 55 (either size); the wide view keeps its own.
  - **Every length taken from the test room was 5 % short.** D-0064 to D-0067 turned its metres into "units of the
    1.8 body" (x 0.9375, the capsules' ratio). The bodies are the same rig, fitted here at 0.99: the right factor is
    0.99. Corrected: gun-out camera 1.88 back, 0.79 to the side, 0.28 up, aim 1.29; the hold's body oval, shoulder
    pocket, carry position and support-hand numbers (`Resources/WeaponHold`). NOT corrected: D-0064's move lengths
    (roll, reach, crouch speed), which carry the same 5 %: his call.
  - **The hands were open.** `Combat/FingerCurl.cs` (the test room's HandGrip): the gun hand's three fingers bend 70
    degrees a bone, the trigger finger 35, the thumb folds 25; the support hand's four fingers 40 under a long gun.
    From the rest pose, so the grip is the same over every clip; 0.15 s to close. Numbers in `WeaponHold` > The fingers.
- **CHECKED:** hold probe 81 of 81 (the 10 finger checks failed first: hands 1.00 open, now 0.81 and 0.92); camera
  probe 64 of 64 on the new numbers; four scenes 0 errors; the game views now sit on the test room's (same place and
  size of the head and the gun on screen, aim and gun-out).
- **WHAT STILL DIFFERS FROM THE TEST ROOM (seen in the pictures or in its STATUS), not done:**
  1. **The guns themselves.** Here: Dart Pistol, Dart SMG, Dart Shotgun, resized as toys (the shotgun 1.18 x the
     pack's size, the SMG 0.75 x). There: pistol, rifle, shotgun, sniper at the pack's own size. The shotgun reads
     bigger here; there is no rifle or sniper here and no SMG there.
  2. **The HUD.** There: ammo count ("12 / 48"), the weapon's and the ammo's name, grenades, a dot crosshair, a hit
     marker. Here: a small cross only.
  3. **Ammo and reload** (magazines and reserves, R, the reload pose, ammo boxes): not here.
  4. **Shot feedback** (hit marker, burst of bits, squash, muzzle puff, the test room's sounds) and its recoil numbers
     (4 degrees and 0.03 x each gun's recoil; here 10 degrees and 0.06 for every gun).
  5. **Mouse wheel** swaps weapons there; here 1 / 2.
  6. **First person**: there the gun sits low in view and right mouse brings its sight to the eye; here the old
     floating view model.
  7. **Grenades** (G) and the slower walk with a heavy gun: not here.
  8. **Not comparable from stills:** how the hold moves while walking, running, crouching and turning. His eye.
TO PLAY: as the entries below; look for the wider view with a gun out, the closed hands, and say which of 1 to 8
matter most.

## 16 Nov 2026 21:5x — THE LONG GUNS ARE IN BOTH HANDS (D-0067: SMG and shotgun carried across the body, raised to the shoulder; the test room's rule)
His "now the two handed long guns". Built outside the project, landed with the editor closed, headless only.
- **Both hands stay on a long gun while it is out** (`Weapon > Two Handed`, on for the Dart SMG and the Dart Shotgun).
- **Carried** (not aiming): low in front of the chest, the barrel 30 degrees down and 40 to the left, the chest turned
  12 degrees so the left shoulder comes forward.
- **Aimed** (right mouse, or a shot): the stock comes into the right shoulder and the barrel onto the crosshair's
  spot, up and down too; the chest turns 35 degrees, the head stays facing the aim. A shot waits for the gun to be up
  (0.12 s) and it stays up a second after, as with the pistol.
- **The support hand** holds under and beside the barrel: at the model's own under-barrel marker when it has one
  (the pack's `Place_..._BarBottom`), else a spot ahead of the grip, never further forward than 0.28; it slides back
  along the barrel when the arm cannot reach (a gun pointed steeply down).
- **The stock's length is measured from each model**, so any long gun added later sits in the shoulder by itself.
- A roll, a block or a hit takes the hands off for its length (0.2 s on and off).
- **Numbers:** `Resources/WeaponHold.asset`, the four "A long gun" groups (hold time, elbows, chest turns, shoulder
  pocket, carry position and angles, the support hand). Per gun: `Two Handed`, `Support Point` on the weapon prefab.
- **CHECKED:** hold probe 68 of 68 at toy and kid: carried barrel 30 down / 40 left with the support palm 0.05 from the
  barrel's line; aimed level, up and down the barrel 0.0 degrees off the spot with the support hand still on; a pull
  from the carry leaves 0.11 s later; carried again 2 s after. The same probe before this: the 32 long-gun checks
  failed (support palm 0.48 to 0.70 from the gun). Four-scene smoke run 0 errors. Stills looked at:
  `docs/stills/hold_toy_DartShotgun_*.png`, `hold_toy_DartSMG_*.png`. Probe: `%TEMP%\shiftjam-stage\hold2\probe-keep`.
TO PLAY: Colour Corner, 2 for the SMG: walk with it, hold right mouse, look up and down, fire. Workshop: take the
shotgun (E) and do the same. Roll (Left Ctrl) with a long gun out.
FOR HIS EYE: the SMG is small in two hands (held close to the chest; say if it should go back to one hand); the carry's
height and angle; the hands are still open (no finger curl); how the carry reads while running and crouching.
NOT YET: finger curl, reloads and magazines, the test room's feel numbers (recoil per gun, move speed with a long gun)
and ammo counts; first person is unchanged.

## 16 Nov 2026 21:2x — THE GUN IS FIXED IN THE HAND AND THE ARM AIMS IT (D-0066, the test room's rule; first part of the weapon port)
His play of the cameras (20:5x): "im noticing the pistol rotates in my hand". Cause: a drawn blaster was put at the palm
but always turned to the camera's view, while the arm was one fixed raised pose and the body only faced the camera with
right mouse held. The far camera hid it; the over-the-shoulder view shows it. His "proceed with the recommended".
Built outside the project while he played, landed with his editor closed. Headless only.
- **The gun sits in the fist** (barrel along the knuckles, top towards the thumb, worked out from the hand's own bones)
  and never turns in it. At rest the arm is the animation's: the gun hangs at the side and swings with the walk.
- **Aim (right mouse)**: the arm comes up and points the barrel at the crosshair's spot, up and down too (60 up, 85
  down, 80 to either side of the body); the body faces the aim. `Combat/ArmAim.cs` bends the upper arm and forearm
  after the Animator each frame.
- **A click from rest**: the arm comes up first (0.12 s), then the shot leaves along the barrel; the arm stays up 1 s
  after the last shot and lowers in 0.25 s; the body faces the aim for that time too. Holding the trigger keeps it up.
- **Shots and the arm aim at the same spot** (`BlasterWeapon.AimPoint`): the crosshair's ray now starts level with the
  player, so a thing between the camera and the player is no longer picked (the test room's rule).
- **Melee** (knife, foam finger) and **first person** are as they were. The Arms layer no longer raises the arm for a blaster.
- **Numbers:** `Resources/WeaponHold.asset` (new, `Data/WeaponHoldSettings.cs`): raise / lower times, the wait after a
  shot, reach 0.9, elbow direction, the limits, the body oval the hand stays out of, Grip Euler (a turn of every gun in
  the fist). Per gun: `Hand Euler` and `Hand Offset` on the weapon prefab, as before.
- **CHECKED:** hold probe 68 of 68 (pistol, SMG, shotgun, toy and kid: gun turns 0.0 degrees in the hand over four
  camera looks, arm down at rest, barrel 0.0 degrees off the spot aiming level / up / down, a pull leaves 0.11 s
  later with the arm up, arm still up at 0.5 s, down at 2 s). The same probe on the code before: 20 of 68 (the gun
  turned 180 degrees in the hand, the arm never came down, the shot was instant). Camera probe still 64 of 64, the
  four-scene smoke run 0 errors. Stills looked at: `docs/stills/hold_toy_DartPistol_*.png`, `hold_toy_DartSMG_*`,
  `hold_toy_DartShotgun_*`. Probe kept at `%TEMP%\shiftjam-stage\hold\probe-keep`.
- **21:3x, his "still cant swap to the other guns":** 1 / 2 (swap) and Z (drop) used the rule made for clicks, which
  wants the mouse captured by the game window. A swap check in the Colour Corner showed the player carries both guns
  and the keys arrive, and the swap was refused only for that. They now follow the key rule, with X: game running,
  player in control, not in Build Mode, the console not open (`WeaponHolder.KeysAct`). A pad's d-pad swap had the same
  fault. Also `ShoulderCamera`: a click in the game view takes the mouse back whenever the cursor is really free, not
  only when the camera itself had freed it. Check after: 2 -> SMG, 1 -> pistol, 2 -> SMG with the mouse not captured.
  NOT KNOWN: why the mouse was not captured in his session (if clicks did not fire either, that is the same cause).
TO PLAY (Colour Corner): walk about with the pistol out and turn the camera: the gun stays in the hand. Hold right
mouse and look up and down. Click once from rest and watch the arm come up, fire, stay, lower. 2 for the SMG; hold the
trigger. Then the shotgun in the Workshop.
FOR HIS EYE: the 0.12 s before a first shot (Raise Time; 0 = instant); the hand is open round the grip (no finger
curl yet); the SMG and shotgun are held out in one hand like a pistol; how the gun hangs while running.
NOT IN THIS PASS (next parts of the weapon port): the second hand on the long guns and their carry across the body,
fingers closing on the grip, reloads and magazines, the test room's feel numbers and ammo counts.
🔴 FOUND, NOT MINE, LEFT ALONE: after his play the tree holds saved changes to `Data/ShiftWarp.mat` (direction and
picture), `Resources/FX/ShiftOrbVisual.prefab` (its light's intensity 1.4 -> 0) and others: these look like values the
game set during Play written back into the files (a Play session in the editor changes a shared material or a prefab
loaded from Resources for good). Another session is also landing a star model (`Art/Star`, `Data/Stars`, NitroStar,
`RacingPieces.cs`) in this tree. Neither is in the D-0066 commit.

## 16 Nov 2026 20:0x — THE CAMERAS ARE THE TEST ROOM'S (D-0065, Stage B of the player port) + THE ORB'S FAINT BOX FIXED HERE
His "let's pick up the work". Stage B was cut by the usage limit at 14:38 with the code in the tree and its check not
yet run; finished here. Headless only (his editor closed): play probes, stills looked at, nothing played by hand.
- **Three views on foot, eased into one another** (`Camera/ShoulderCamera.cs`, numbers in `Data/CameraSettings.cs`):
  empty hands = the wide view as before (6 back, 0.3 to the side); weapon drawn = over the shoulder (1.8 back, 0.75 to
  the side, 0.28 higher); aim held (right mouse) = 1.2 back and the view narrowed to 0.73 (60 to 43.8 degrees).
  Lengths are in body units (the 1.8 body); the kid's 0.7 distance and 70 degree view apply to all three. A crouch
  lowers the camera with the head.
- **Walls:** the way to the camera is swept with a ball as big as the near plane's reach: up from the body's middle,
  sideways to the shoulder, then back. The camera stops short of a wall and never starts inside one.
- **Own body:** pushed in by a wall behind, the camera ends up in the player's head; the body and the weapon fade out
  in 0.15 s (only their shadows stay) and come back when clear, with slack so it does not flicker (`Player/BodyFade.cs`,
  on the Player in all four scenes).
- **First person (V):** aim narrows the view there too (73.7 to 43.5).
- **X (holster) works without the mouse captured** (`WeaponHolder.OnHolster`): it is a key, not a click.
- **CHECKED:** camera probe 64 of 64 at toy and kid size (views, blends, back to a wall, corner, low ceiling, crate
  beside, wall on the shoulder side, body fade, first person); the same probe sabotaged fails 34 checks; the
  four-scene smoke run passes with 0 errors (the Raceway's race still starts). Probes kept outside the project:
  `%TEMP%\shiftjam-stage\player-stage\probe-keep`. Stills: `docs/stills/player_toy_view_*.png`,
  `player_toy_first_person_aim.png`, `player_toy_armed_*.png`, `player_kid_view_shoulder.png`.
- 🔴 **A DEFECT FOUND AND FIXED ON THE WAY:** with a wall on the right (the shoulder side) and open space behind, the
  camera fell into the player's head and the body vanished (0.00 behind, both sizes, armed or not). The sideways step
  left the sweep ball resting on the wall, so the step back began in contact and got nowhere. Each leg now stops a
  skin short of what it meets (`Sweep`, `SweepSkin`). Seen failing first (4 checks), then passing.
- **One check was wrong, not the camera:** "crate beside" drew its sight line from the player's waist, so looking over
  a crate lower than the shoulder counted as "behind a wall". The line is from the head now. Over the shoulder the
  camera DOES look over a waist-high crate beside you (the legs are hidden): his eye, see `player_toy_armed_crate_beside.png`.
- **THE ORB'S FAINT BOX:** the lab's `Shaders/ShiftOrbMote.shader` is here, on a new material of the orb's own,
  `Data/ShiftOrbMote.mat` (the halo's first material in `Resources/FX/ShiftOrbVisual.prefab`; `ShiftOrbBuilder` uses
  it). `OrbGlow.mat` is NOT changed, unlike in the lab: here the pad glow, the Pocket Core, the portal swirl and the
  shield bubble are copies of it, and Greybox and the Workshop use it directly. Imports clean.
TO PLAY (Workshop or the Colour Corner, where the Player starts with a dart pistol):
1. X to holster and draw: the camera eases between the wide view and over the shoulder.
2. Hold right mouse with the weapon out: closer and narrower. Let go.
3. Back into a wall and into a corner; stand under something low; stand with a wall or a crate on your right.
4. Back hard against a wall and look forward: the body fades and comes back.
5. V, then hold right mouse: first person narrows too.
TUNE: `CameraSettings` asset: Armed Distance / Shoulder Offset / Rise, Aim Distance, Aim Fov Scale, View Blend (8),
Wall Gap, Hide Body Within, Body Fade Seconds.
FOR HIS EYE: how tight the aim view is (the head fills the left edge at toy size: `player_toy_view_aim.png`); the
shoulder view's height; whether looking over a low crate is wanted.
STILL OPEN HERE, HIS: the orb's bolt colour (gold or the cyan-white it has), the room-in-the-orb pass, the 14 Nov
pack import that overwrote ProjectSettings and the package list (uncommitted), the new title art (uncommitted), the push.
NEXT PORT PIECE: weapon feel numbers and ammo types, then Castle Siege and Train Rescue.

## 16 Nov 2026 15:3x — THE ORB FOR INSTAGRAM, TWO NEW WAYS: filmed as it is, and drawn as pixel art (his "why does it look so processed?", then "1", "and then do 2")
Lab only (`Unity Projects/Shift Orb Lab`); nothing in this project changed. The 14:1x pixel version looked processed
because it is a shrunk render (striped glow, speckle, smeared edges, shimmer); it stays in `Export` as `shift_orb_*`.
All files below are in `Shift Orb Lab/Export`, in iCloud Drive `Shift Orb`, and (reel, 4:5 post, cover) in his Photos
library by way of `iCloudPhotos\Photos`. Each in gold bolts and in this project's cyan-white bolts.
- **THE REAL ORB** `orb_real_<gold|cyan>_reel_1080x1920.mp4`, `_post_1080x1350.mp4`, `_cover_1080x1920.png`:
  1080 x 1920, 30 fps, one 10 s loop (calm, someone near, strike at 5.4 s, bolts at 6.1 s, calm), H.264, silent AAC.
  Filmed out of Play by `ShiftJam.OrbReelCapture.Shoot` (new, `Scripts/Debug/OrbReelCapture.cs`): it steps the orb one
  video frame at a time with the rules of ShiftOrb, BoltBurst and Billboard and the numbers read off the prefab; two
  things are directed and say so in the code (the first flash after someone arrives; the bolt ring's roll, 113 deg,
  so the long bolts point up and down). Settings by env (ORB_REEL_DIR / SETS / SIZE / FPS / VIEW / STILLS); the
  stills go to %TEMP%, then `Export/make_reel.py <stills> <export> <work>` blends the loop shut (0.5 s of spare
  frames) and encodes. Launcher used: `%TEMP%\sj_orb_reel_run\run.ps1` (hidden, below normal; full run 48 s).
  Measured: the loop's join changes no more than any other frame.
- 🔴 **A FAINT BOX AROUND THE ORB, FOUND AND FIXED IN THE LAB, NOT YET HERE:** the halo's first material (`OrbGlow.mat`,
  his mote `Art/Portals/orb_mote.png`) used the stock additive shader; the drawing's ground is 1/255, not black, and
  the orb multiplies that layer on a flash or strike, so the whole square lit up 3 to 5 shades in the dark (a tilted
  box, since the halo spins). New `Shaders/ShiftOrbMote.shader` (takes that ground away, fades before the square's
  border; the drawing file is untouched) and `OrbGlow.mat` now uses it. COPY BOTH HERE with the next orb landing
  (this project's `OrbGlow.mat` is tracked and still on the stock shader).
  DONE 20:0x (top entry): the shader is here on the orb's own `ShiftOrbMote.mat`; `OrbGlow.mat` left as it is.
- **THE DRAWN ORB** `orb_drawn_<gold|cyan>_80.aseprite` (80 x 80, 16 colours, 48 frames, the same five tags), `_480.gif`,
  `_80.gif`, `_reel_1080x1920.mp4`, `_post_1080x1350.mp4`, `_square_1080.mp4`, `_cover_1080x1920.png`: drawn by
  `Export/draw_orb.py` (every shape is in that file: the ball's light and shadow, his two glints, the specks, three
  lightning forks, four hand-drawn bolt maps turned onto eight places). 25 different drawings over the 48 frames
  (the rest are holds), 1.4% lone pixels. CLAUDE-DRAWN from his orb design: any caption must not call it his pixel
  art. `make_aseprite.lua` now takes `--script-param name=a,b` and any frame size; `make_instagram.py` takes names.
- HIS, still open: which bolt colour; which version he posts; the earlier too-bright `shift_orb_square_1080.mp4` and
  the six `shift_orb_*` files in his Photos library are his to delete.

## 16 Nov 2026 14:3x — ORB TONED DOWN, here and in the GIF (his "the orb emission is slightly too bright and the yellow is stark", then "apply the fixes and polish")
Files only, compiled outside Unity (0 errors); no batch here. Both shaders are now the lab's (so the settable clock is in too).
- Outer glow (`ShiftOrbAura`): brightness default 0.75, falloff 5 (the falloff he had set in the lab; he had raised
  brightness to 1.25 there, which is what read too bright), a far colour (violet `_FarColor`, taking over 0.45 radii out),
  and a flash/strike now lifts it by 0.8, not 1.5 (`_FlashGain`). This project's aura material carries no saved numbers,
  so it follows those defaults.
- The strike (`ShiftOrb`): no longer blanks the ball (shader: 0.55 white, was 1.0); `flareStrength` 0.95 (was 1.6) and
  `flareTime` 0.4 in the script and in `Resources/FX/ShiftOrbVisual.prefab`; lightning flash brightness 2.0 (was 2.6).
- Ink: `ShiftOrbInk.mat` black -> deep purple (0.102, 0.043, 0.18).
- 🔴 BOLT COLOUR LEFT AS FOUND HERE: `ShiftOrbBolt.mat` is (1.3, 1.9, 2.1), a pale cyan-white, not my yellow: set here
  during his test (by him or by the other session, not by me). The lab's bolts are now gold (0.949, 0.784, 0.294).
  Which one the game keeps is his call.
- GIF, two versions in `Shift Orb Lab/Export` and his iCloud `Shift Orb` folder (the earlier bright files are replaced):
  `shift_orb_gold_*` (gold bolts) and `shift_orb_cyan_*` (this project's cyan-white bolts); each = .aseprite, 512 and
  128 GIF, square and vertical MP4. Pipeline kept beside them: `make_gif.py`, `make_aseprite*.lua`; capture =
  `OrbLabBuilder.ShootGif` (env ORB_GIF_DIR, ORB_GIF_BOLTS).
- 14:4x CHECK OF THE EXPORT (a later session, his "pick up any unfinished work"; every frame looked at and measured,
  nothing watched playing): both GIFs = 48 frames, 80 ms each, loop forever, the 128 GIF equal to the frames pixel for
  pixel; the four videos = H.264 1080 px, 30 fps, 12 s; the loop's join (frame 48 to 1) changes less than an ordinary
  calm frame does; no pixel of the strike is near white any more.
  ONE DEFECT, FIXED: in both .aseprite files the whole background sat on swatch 1, not swatch 0 (65% of the pixels one
  shade off, swatch 0 unused), because `ChangePixelFormat` keeps index 0 for "transparent". `make_aseprite.lua` now
  places each pixel by an exact lookup into palette.txt and builds both loops in one run; both files rebuilt, 0 pixels
  differ from the frames, all 32 swatches in use, tags and timing as before.
  🔴 `make_aseprite_cyan.lua` is the OLD script (superseded, still has the defect): delete it, do not run it.
- 15:1x INSTAGRAM FILES (his "hard to tell the difference, lets get them instagram presentable onto my phone"):
  `Export/make_instagram.py <export dir> <work dir>` rebuilds, per bolt colour, `_reel_1080x1920.mp4` (9:16),
  `_post_1080x1350.mp4` (4:5, new), `_square_1080.mp4`, `_cover_1080x1920.png` (the bolts at full spread, for the
  Reel's cover) and one `shift_orb_compare_bolts.png` (the two colours side by side: they differ ONLY in the six
  bolt frames, 38 to 43, half a second of the loop). Each art pixel = an exact 8 x 8 block on even offsets, 24 fps
  with every art frame held for two (even pacing; the old files were 30 fps, holds of 2 and 3), H.264 CRF 12, bt709
  tags, a silent AAC track, 12 s. Measured on decoded frames: largest colour error at a block centre 10 of 255.
  The old reel and square files are replaced.
  ON THE PHONE: all of it in iCloud Drive `Shift Orb` (Files app); the two reels, the two 4:5 posts and the two covers
  also copied into `iCloudPhotos\Photos` so they land in his Photos library (the folder took them; whether they
  uploaded cannot be seen from here). His library still holds the EARLIER bright `shift_orb_square_1080.mp4` (he
  saved it at 14:18): his to delete.

## 16 Nov 2026 14:3x — THE PLAYER IS THE TEST ROOM'S PLAYER: Playroom body, crouch, roll, block, punch, kick (D-0064, Stage A of the player port)
His "lets finish the player port now". Headless only: built by one batch (`Shift Jam > Player > Build Player Port`),
checked by temporary play probes (deleted), looked at in stills. Stage B (the cameras) is the next entry up when it lands.
- **Body:** the Playroom Male (beanie, yellow top) in every scene; the Female (hair bun, blue hoodie) under Pause or
  Title > Options > Body, shown from the next scene load. The test room's own player is the Female. The Funny
  Characters body is off the Player (its files are untouched).
- **New files:** `Player/PlayerBody`, `PlayerStance` (crouch), `PlayerMoves` (roll, punch, kick, block, reactions,
  death), `PlayerStrike` (the hit), `PlayerHurt` (block and roll protection, reactions, death then Respawn),
  `PlayerAnimation` (legs, strafes, one-shots, the look-around); `Data/PlayerBodySettings`, `PlayerMoveSettings`;
  `Debug/PlayerPortBuilder*.cs`; `Animation/PlayerMale.controller`, `PlayerFemale.controller`;
  `Resources/PlayerBody.asset` (measured, rewritten by the builder) and `Resources/PlayerMoves.asset` (his to tune).
- **Keys changed:** C is crouch now (put-down moved to X); X also holsters or draws; Q is block (drop the weapon moved
  to Z); V is first person (was F4); Left Ctrl rolls; right mouse aims or kicks. H shows them all.
TO PLAY (Workshop, then the course):
1. Walk and sprint. The legs run at 1.35x and 1.6x; the feet slide (matched would be 2.7x and 3.9x). Judge the look.
2. Hold C: crouch and crouch-walk. Walk under something low, let go: he stays down, Space does nothing, he stands when clear.
3. Left Ctrl: the roll, with and without a direction held. It carries about three body widths.
4. With empty hands (X holsters a weapon): left mouse punches, right mouse kicks. Hit a practice target, a soldier, a loose prop.
5. Hold Q: block. Let a soldier hit you while blocking (half damage) and while not (a flinch; a knife hit is the heavy one).
6. Die to a soldier: he falls, and two seconds later the usual respawn cut.
7. Stand still 8 seconds: he looks around.
8. E on a prop, carry it, X sets it down. Drive a car. Shift (F). V for first person and back.
9. New Game on the course: the wake-up in the toy box (he now gets up from lying face down).
TUNE: `Resources/PlayerMoves.asset` (crouch, roll distance and protection, block share, punch and kick reach, damage and
shove, reaction locks, respawn wait, the look-around wait); `Resources/PlayerBody.asset` > Max Playback (the legs' cap;
the rest of that asset is measured and rewritten by the builder).
FOR HIS EYE: the leg speed and slide; the crouch pose (arms out, the pack's clip); the block (a 3.5 s acted clip played
once and held, as in the test room); the carry: with a 0.6 box the hands end 0.27 short of its sides (the new arms are
shorter); the wake-up; whether the Male or the Female should be the default.
KNOWN: the moves are third person only; no strike sounds or hit marker yet; a kid's punch lands at a kid's chest
height, over small props.

## 16 Nov 2026 14:1x — ORB AS PIXEL ART: an Aseprite file, a GIF and two videos (his "an aseprite version of my orb, animated, a gif i can share", "on iphone", "maybe my instagram")
He picked "from the real orb": 54 frames rendered from the lab's orb out of Play (`OrbLabBuilder.ShootGif`, 512 px,
12 a second, bloom on; calm, stirred, strike, bolts, settle), shrunk to 128 x 128, one 32-colour palette for the whole
loop, no dither, the last six frames blended into the first so it loops. All in `Unity Projects/Shift Orb Lab/Export`:
`shift_orb_128.aseprite` (48 frames, indexed, tags calm / stirred / strike / bolts / settle; built by
`make_aseprite.lua` with aseprite.exe -b), `shift_orb_512.gif` (4x), `shift_orb_128.gif`,
`shift_orb_square_1080.mp4` and `shift_orb_reel_1080x1920.mp4` (H.264, 12 s = the loop three times, no sound).
The GIF and both videos are also in his iCloud Drive, folder `Shift Orb` (the Files app on his iPhone).
What it is, for any caption: the game's orb, rendered and pixelated by script. Not hand-pixelled, by him or anyone.
- LAB SHADERS ARE AHEAD AGAIN: `ShiftOrb.shader` and `ShiftOrbAura.shader` there read a settable clock
  (`_ShiftOrbClock`, unset = the game's time, so no change in play). Copy both here with the next landing.
- 🔴 The Aseprite MCP cannot start Aseprite (its path is the Windows one, `%USERPROFILE%\Apps\aseprite\build\bin\
  aseprite.exe`, "not an executable file" from WSL); the exe itself runs fine from WSL by its /mnt/c path.
- 🔴 `Sprite()` made in Lua has an all-black palette: `ChangePixelFormat{format="indexed"}` then turns every frame
  black. Set the palette first (`spr:setPalette`).

## 16 Nov 2026 13:3x — NEW WORKING TITLE ART IN (his "lets get the new working title in, feel free to polish up")
His colour title drawing (`iCloudPhotos/IMG_2950.PNG`, byte-identical to `iCloudDrive/Procreate/Shift_Title_V2.png`,
4096 x 2048 on white) replaces the white lettering at `Resources/Titles/title_shift_wide.png` (same .meta, same GUID;
2048 x 953; the old lettering is in git, `f9a283b`). Only that PNG changed: no script (he was testing in Play).
How it was cut (`docs/tools/title_cut.py`, stills `docs/stills/title_v2_cut_on_dark.png`, `title_v2_menu_mock.png`):
- The paper goes, the white-FILLED shapes stay: everything reachable from the border without crossing ink gets alpha =
  distance from white (so his pink, purple and cyan glows fade out cleanly); ink and every enclosed shape (the white
  arrows, the white letter tops) stay solid. Plain alpha-from-white would have made the arrows see-through.
- Nine stray specks on the paper removed (the largest 150 px in a 4096-wide drawing). Nothing of his lines was redrawn.
- Resized with premultiplied alpha, so the soft edges carry no dark fringe.
OPEN (wants a script change, so it waits until he is out of Play; TitleMenu.cs also has another session's edits):
(1) in today's layout (a 1300 x 440 box) the art shows at 946 x 440, about a quarter narrower than the old lettering
did, and "SHIFT" is harder to read at that size: a taller box (about 1500 x 600, buttons nudged down) would fix it;
(2) near-square windows still show the OLD white stacked lettering (`title_shift_stacked.png`): the new drawing has no
stacked form; (3) the itch page and the build's icon still use nothing of it.

## 16 Nov 2026 13:2x — THE YELLOW BOLTS NOW MARK THE END OF A SHIFT (his "yes proceed"; the 10:1x checkpoint below is finished)
Compiled outside Unity in both projects (0 errors); both editors were closed, so one hidden batch rebuilt the orb
prefabs here and one rebuilt the lab.
- `FX/BoltBurst.cs` (new): the bolts as one short burst on their ring (flick on, shoot out, flicker in 0.05 s steps,
  gone; the ring faces the camera while it plays). The orb no longer handles bolts itself.
- `FX/ShiftOrb.cs`: `Strike()` = the white flare and an inner flash only; `Bolts()` plays the burst. The single-bolt
  flicker near the orb is deleted (not just zeroed). Bolts start at 0.8 size, so they no longer begin inside the glass.
- `FX/ShiftOrbLink.cs`: core used -> `Strike()` at once, and when THAT shift finishes (`GameEvents.Shifted`) ->
  `Bolts()` around the orb. `ShiftOrbLink.LastUse` = the time a core last started a shift.
- `FX/ShiftEndBolts.cs` (new, added to the player by `Shifter.Awake`, like ShiftCharge): a shift no core started (the
  carried shift on F, the dev keys) gets the same burst around the player, 0.65 x the player's new scale, 0.45 s. The
  ring is copied once out of `Resources/FX/ShiftOrbVisual`.
- `ShiftOrbBuilder` gives the ring its BoltBurst; prefabs rebuilt (`strikeReach` 0.8/1.3, `flareTime` 0.55).
HIS PLAYTEST: at a core press E: white flare at once, and as the grow or shrink finishes the yellow bolts burst around
the orb, about half a second. Away from any core press F (carried shift): the bolts burst around the player as it
finishes, sized to the new size. Standing near an orb: no yellow at all, only the cyan crackle. Judge: the size of the
burst on the kid (it scales with the player: it may be too big or too small from the kid camera) and its timing.
UNCOMMITTED, with the rest of the orb work.

## 16 Nov 2026 10:2x — THE ORB'S BOLTS GLOW (his "the lightning blocks look a bit awkward", option 1), UNCOMMITTED
Done by the rivals/merge session in the orb's files (the orb session: keep this when you copy the lab's files across).
The eight strike bolts were flat yellow with a black outline (stickers round a glass ball). Now: `Data/ShiftOrbBolt.mat` is
see-through and adds light; new `Data/ShiftOrbBoltEdge.mat` replaces the black ink on the BOLTS only (the crystal's own
outline keeps ShiftOrbInk); `Resources/FX/ShiftOrbVisual.prefab`: the 8 bolts' second material switched (text edit);
`FX/ShiftOrb.cs`: `TintBolt` colours each bolt from the orb's glow (so the Pocket Core's are amber), each flicker has its
own brightness, and they fade out over the strike (`boltWhiteness` 0.55, `boltBrightness` 1.3, `boltEdge` 0.45 on the
visual); `ShiftOrbBuilder` makes the two glowing materials (`Glow`). Compiled outside Unity, 0 errors. His bolt shapes are
unchanged. NOT in the lab's copies. For his eye in Play: E at a core. Bloom is still 0 here, so the glow is modest.

## 16 Nov 2026 10:1x — CHECKPOINT (FINISHED 13:2x, entry above): usage limit cut the "bolts at the end of the shift" change mid-way
His "yes proceed" to: fire the yellow bolts from the END of the shift (around the orb for a core shift, around the
player for a carried shift on F). State when the limit hit:
- THIS PROJECT: nothing of this change landed. It still runs the 09:3x orb plus `nearBoltEvery: 0` in the visual prefab.
- THE LAB (`Unity Projects/Shift Orb Lab`), written but NOT COMPILED, NOT RUN: new `FX/BoltBurst.cs` (the bolts as one
  burst on the ring); `FX/ShiftOrb.cs` reworked (Strike = white flare only, new `Bolts()`, no single-bolt flicker,
  bolts start at 0.8 so they no longer begin inside the glass, new `flareTime`); `ShiftOrbBuilder` adds BoltBurst.
  The lab's Space key still only strikes: `OrbLabViewer` needs `Bolts()` about 0.6 s after `Strike()`.
STILL TO DO, in order: (1) compile the lab outside Unity and fix; lab viewer line above. (2) Copy BoltBurst.cs and
ShiftOrb.cs here (he must be out of Play: Fast Script Reload). (3) `ShiftOrbLink`: on Used -> Strike, remember it, and
on `GameEvents.Shifted` -> `orb.Bolts()`; keep a static time of the last core use. (4) New `FX/ShiftEndBolts.cs` on the
player (added in `Shifter.Awake` like ShiftCharge): on its Shifter's Shifted, if the shift did not start at a core,
play a BoltBurst cloned from the "Bolts" child of `Resources/FX/ShiftOrbVisual`, at the player's middle, sized
0.65 x Shifter.Scale. (5) This project's `ShiftOrbBuilder`: add BoltBurst to the ring, drop the `bolts` list wiring.
(6) Compile outside, then his play. The room-in-the-orb pass still waits on his pick (see-through, mirror, or both).

## 16 Nov 2026 10:0x — HIS FIRST LOOK AT THE ORB IN THE WORKSHOP: the yellow bolts clash; they stay for the shift only
His words: "the large yellow lightning bolts clash with the cyan lightning aesthetic, its okay, we can save the yellow
lightning bolts for something else, i do like them appearing at the end of the shrink and grow animations."
Done (no script touched: he was in the editor and Fast Script Reload patches .cs during Play): `nearBoltEvery: 0` in
`Resources/FX/ShiftOrbVisual.prefab`, so the single bolt no longer flickers out when the player stands near. The bolts
now show only on a shift at a core (0.55 s, over a 0.6 s shift, so they are what is left on screen as the warp clears).
(SETTLED 13:2x: the flicker is deleted from the script.) OWED when he is out of Play: the same 0 as the script default in `FX/ShiftOrb.cs` (the lab's copy has it), or a rebuild
by Shift Jam > Dev > Build Shift Orb brings the flicker back. OFFERED, not built: fire the bolts from the end of the
shift itself (GameEvents.Shifted), which would also give a carried shift (F) its bolts, around the player.

## 16 Nov 2026 10:0x — PREP ONLY: the room showing in the orb (his "begin preparing what we need to do the mirror reflection in the orb itself") — NOTHING BUILT IN THE ORB
Facts read from this project: PC renderer = Forward+ (`m_RenderingMode: 2`), probe blending + box projection + atlas on;
Opaque Texture ON at half size (`m_OpaqueDownsampling: 1`), OFF on the Mobile asset; NO reflection probe in Greybox,
Workshop or Raceway (a mirror would show the default sky); `realtimeReflectionProbes: 0` in QualitySettings; MSAA 4.
Two ways, to be tried side by side in the lab behind two sliders at 0 (plan sent, waiting on his word):
- SEE-THROUGH (the room behind the orb, upside down and shrunk): the orb's pass moves to queue Transparent-100 (keeps
  ZWrite) and reads `SampleSceneColor` (DeclareOpaqueTexture.hlsl) around its own screen centre, flipped. Needs nothing
  else here. Shows only what is on screen; soft (half-size copy); nothing on the Mobile asset.
- TRUE MIRROR (the room around the orb, on the glass): `GlossyEnvironmentReflection` with the URP keywords
  (`_REFLECTION_PROBE_BLENDING`, `_REFLECTION_PROBE_BOX_PROJECTION`, `_REFLECTION_PROBE_ATLAS`, `_CLUSTER_LIGHT_LOOP`),
  strongest at the glass edge. Needs a picture of the room: a live probe riding the nearest orb (128, one face a frame)
  and `realtimeReflectionProbes` turned on here, or baked probes per room (scene edits).
Done in the lab only: `OrbLabBuilder` now builds walls (inside faces only), a checkered floor, his title drawing as a
poster, two more blocks and a live probe at the orb, and turns live probes on in the lab's settings. Applied when he
clicks Shift Jam > Lab > Build Orb Lab (not clicked yet).

## 16 Nov 2026 09:4x — D-0063 PAINT: the test room's paint ball, splats and the Colour Corner are in Shift Jam
First piece of the testing-zone merge (his "lets bring it over to unity for now"). Ported from the Godot test room with
its numbers: the paint ball (a shell that breaks or skips by its speed into the surface), the splat (spread formula,
1.6x, the 1/sin stretch, spatter ring, drops with drag, runs with a bead, shell flakes, a paint mist, soaked-in splats
on soft things, budgets 560 / 300, 45 s life), grey toys that take their colour back hit by hit (Colourable), soldiers
that rub it off again, and the Colour Corner level (%, clock, the room brightening, best time). Splats are URP decals
stuck to what was hit, so they wrap the model. A new sandbox scene, ColourCorner.unity, built by script from the
Playroom pack as the Godot level has it (4 mats, 27 toys, 3 soldiers; walls and lights added).
Checked headless (hidden batch runs, no editor opened): the builder's 22 checks pass; a temporary play probe (deleted)
pulled the blaster's real trigger: 32 of 32 checks, 0 errors (the numbers are in D-0063); stills looked at
(`docs/stills/paint_*.png`): the splats sit the right way round and the right size, wrap the car's wing, run down a
wall, shell flakes lie over the paint, grey toys turn to colour, no pink. Greybox, Workshop and Raceway open and draw
with 0 errors through the changed renderer.
TO PLAY: (1) title menu > Colours (third button in the sandbox row; there is no console word for it yet);
(2) you start on the mats with the Dart Pistol and the SMG (1 / 2), paint loaded: shoot the grey toys and
mats: each hit brings some colour back, "Colour N%" climbs top centre, the room gets brighter; (3) T (pad: D-pad up)
swaps to darts and back: darts knock the three soldiers over, they get up after 6 s and rub colour off the nearest
coloured thing; (4) shoot a wall (runs trickle down), the floor at a flat angle (long streaks), a toy (paint wraps it);
(5) 100%: bursts, a best time, Enter starts over; F9 resets any time (all paint gone, everything grey).
Paint also works in the other scenes once a player there has an AmmoBelt (only the Colour Corner's player has one).
TUNE: everything is in `Resources/PaintSettings` (tooltips say what each number does). The ball's speed 32, drop 6, life
5 and hit radius are on `Prefabs/Combat/PaintBall`. Soldier health (45: three pistol darts) on
`Prefabs/Combat/MischiefSoldier`. Shift Jam > Paint > Build Paint rebuilds the scene and keeps the numbers.
FOR HIS EYE: how big and how glossy the splats are (`spreadScale` 1.6, `wetGloss`
0.85); glancing floor hits are long thin streaks (`flattest` 8); the paint looks dull while the corner is grey (the
screen is at saturation 0.7 and the lights at 0.7 until colour comes back: `saturation`, `light`); the room's light
(guessed); the "Colours" button and the two beside it are in smaller letters to fit three in the row; the readout at
the top; the ball's streak and the burst in motion; the soldiers slide (no walk clip); the sounds (unheard).
STOPPED HERE at his word (he wanted the editor): all of it is committed. Left for later: one more Build Paint run
after the probe was deleted (the scene was built by the same code, so nothing should change); the kept probe is in
`%TEMP%\shiftjam-stage\paint\probe-keep\PaintProbe.cs` (put it back in Scripts/Debug to run it again:
`-executeMethod ShiftJam.PaintProbe.Run`, add `-paintStills` for pictures).

## 16 Nov 2026 09:3x — THE ORB IS IN: every shift core wears it in Play (D-0062, his "this looks good, lets get this in")
He approved the look in the lab (lightning arcs for his squiggles, the outer glow, crackles escaping). Ported, compiled
outside Unity with the other session's files (0 errors), both prefabs built and six stills rendered by one hidden batch
(`docs/stills/orb_in_shift_jam_2026-11-16.png`, no bloom: as this project is today). He had changed no numbers in the lab
(all defaults on disk), so the look is exactly what he saw.
- NO SCENE WAS EDITED (the paint-port session is working in this tree). `ShiftSource.Start` calls `ShiftOrbLink.Dress`:
  a core with no orb gets `Resources/FX/ShiftOrbVisual` hung on it, sized to its body (the wooden sphere's mesh, else
  its collider), and its old mote, sparks, ember and lights stop drawing (`ShiftSource.RetireLooks` + renderers/lights
  off; colliders untouched). So the tutorial cores, cores A-D, the Workshop cores and the Pocket Core (amber, via
  `ShiftOrb.SetGlow`) all change with no rebuild. In the editor's scene view they still show the old mote.
- `FX/ShiftOrb.cs` = the lab's decoupled one (SetAwake / SetViewer / SetGlow / Strike). `FX/ShiftOrbLink.cs` (new) joins
  it to the rule: Usable -> awake, Used -> strike, the Shifter and its Scale -> who it stirs for.
- `Shaders/ShiftOrb.shader` (lightning arcs; `_LinesDrawn` 0 keeps his drawn lines as an option),
  `Shaders/ShiftOrbAura.shader` + `Data/ShiftOrbAura.mat` (second material on the halo quad), `ShiftOrbBuilder` now makes
  the visual (radius 1) and the Build Mode piece (`Pieces/Interactables/ShiftOrb`, radius 1.5, not in the catalogue yet).
- UNCOMMITTED (mine): Art/Orb, the two shaders, Data/ShiftOrb*.mat, FX/ShiftOrb.cs, FX/ShiftOrbLink.cs,
  Debug/ShiftOrbBuilder.cs, Resources/FX/ShiftOrbVisual.prefab, Pieces/Interactables/ShiftOrb.prefab, ShiftSource.cs
  (Used event, Start, RetireLooks), docs. Left for his word, beside the other session's paint work.
HIS PLAYTEST (Greybox, New Game): the toy-box core is a purple crystal with a cyan edge, not the flat mote; stand back
(calm, a crackle now and then), walk up (it stirs, a bolt flickers out), E (white flare, eight bolts, the shift); the bed
core the same; a dormant core (wardrobe, core C) is dark glass with an ember until lit; F2: the Pocket Core is amber.
Judge: size against the old mote (crystal = the wooden sphere's size, halo 5 radii), whether the bolts read at kid size,
anything left of the old mote or sparks. Tune `Data/ShiftOrbCrystal.mat`, `Data/ShiftOrbAura.mat`, and the ShiftOrb
numbers on `Resources/FX/ShiftOrbVisual` (the lab stays the place to try things: copy the .mat files across).
NOT DONE: `CourseBuilder.Core()` and DevToolsBuilder still build the old mote (harmless: it is retired at run time);
bloom is still 0 in this project; the room-through-the-ball second pass.

## 16 Nov 2026 09:2x — D-0061 rivals: a 4-car race on the Raceway (grid, 3-2-1-GO, place, results)
Finished and committed locally (the 08:2x checkpoint below called it half-built: no longer). Four cars stand on a grid
behind the finish line: BLUE, YELLOW, GREEN, PINK. Sit in any of them and the other three are rivals. They drive the
same car through the same physics (`ICarDriver`: the player's input and `RivalDriver` both fit it), along a path the
raceway builder bakes from the circuit table (`RacePath`: 664 points, each with the road's up, width and a suggested
speed). The race is the old RaceLoop race started from the grid; `RaceField` holds the field and the standings.
Checked headless with a temporary play probe (deleted): the real player seated in the pole car and never
moving, three rivals: 3 of 3 ran 3 laps (45.6 to 49.8 s a lap, eased 10% by the rubber band because the player
stands), 0 rescues, 0 wall touches, 0 car touches, the standing car never touched, the count held all four still, the
place right at 12 of 12 line crossings, results in crossing order, 0 errors (time scale 4 and 1.0). A rival driving the
player's car too: 4 of 4 ran 3 laps (42.0 to 45.2 s), 0 rescues, 0 wall touches, 0 car touches, places right at 16 of
16, 0 errors (time scale 1.0; the same at 4). Wrecks, falls and a car on its roof were put back on the road (the
player's 8.0 past the last gate, still in the seat). The race alone over the line, the Workshop and Greybox: unchanged,
0 errors. Every check was seen failing first (D-0061 lists how).
No editor was opened on this project (hidden batch runs only, one at a time, low priority).
TO PLAY (Raceway.unity): (1) climb the steps, get in any grid car (E): "RACE  PRESS R" shows top right; (2) press R
(pad LB): all four line up, 3-2-1-GO, nobody can move before GO; (3) race 3 laps: PLACE 2/4 sits left of the lap
panel; the rivals keep to lanes, go round each other and you, slow for the spiral and the dive's crest, use nitro on
the straights; (4) finish: a results card with all four (a car still out shows a dimmer time: what it is on course
for); the rivals drive on a little, then are put back on the grid; (5) wreck your car in a race: you stay in the seat
and 2.5 s later the car is whole, just past the last gate you took; drive off the road and stay off 3 s: the same;
(6) get out, F9 or Build Mode ends the race and sends the rivals home; (7) driving over the line with no race on still
starts a lap race alone, as before; (8) pick the pole car (BLUE) for an easier race: pole is the quickest rival.
TUNE in Resources/Rivals: "Rivals" (each slot's pace, corner pace, lane, nitro mark), `cornerSpeedFactor` (the whole
pack in bends), "Rubber band" (`rubberBand` off = every rival runs its own race), `lookAhead`, "Trouble" (when a car is
put back), "The start" (the count), `resultsSeconds`. The grid's cars and lanes: `RwGrid` in CourseBuilder.RaceField.cs
(then Shift Jam > Raceway > Build Raceway Room).
FOR HIS EYE AND EAR: how hard the rivals are; the HUD in motion (stills of it: docs/stills/race_*.png); the count's
sounds (the drift chime low for 3-2-1, high for GO: unheard); whether R / LB is the right start.
LEFT AS IT IS: ramming rules are unchanged (a rival that rear-ends a car at speed costs it up to 80 of 150); rivals
do not drift; the ToyRacers are not on the grid; the Workshop and Greybox have no grid and behave as before.
STILLS (docs/stills, not in git): race_grid.png (the grid), race_results.png (the card, PLACE and the lap panel),
race_count.png and race_pack.png (the count and GO!: taken BEFORE the count's panel was made smaller and moved up; it is
now 300 x 230 in the upper middle). The HUD in them is the real one, lent to a still camera behind the car.
FOUND, NOT FROM THIS WORK, LEFT: a car that rides up over a cone or a toy block can dip its nose into the road, and
the road then counts as a crash: 40 to 49 health in one hit (seen with a cone 0.22 s before the hit; the slot-4 car
did it on lap 1 after the loop in 3 of the probe's 8 four-car races). It would hit his car the same way. His call (D-0061, last point).
NEXT: his drive of the race; then the push (his).

## 16 Nov 2026 09:1x — THE ORB HAS ITS OWN LAB PROJECT (his call: this project is held by the rivals session)
His words: "shift jam is currently being used by another claude instance, lets try opening it up in goblin delivery
service or flight of the hummingbird or its own project". Made `Dev\Unity Projects\Shift Orb Lab` (Unity 6000.3.10f1):
this project's ProjectSettings and `Assets/Settings` copied (the ShiftWarp full-screen feature removed from PC_Renderer),
packages cut to URP + Input System + uGUI, and the orb's files copied WITH their .meta files at the same paths (shader,
fbx, cut-outs, three materials, OrbGlow.mat + orb_mote.png, Billboard.cs). One hidden batch built the prefab and
`Scenes/OrbLab.unity` (0 errors); the editor was then opened on it for him.
- Lab only: `Scripts/Lab/OrbLabViewer.cs` (drag = orbit, scroll = in/out and so "near", Space = strike, D = dormant,
  B = bloom, H = help), `Scripts/Debug/OrbLabBuilder.cs` (Shift Jam > Lab > Build Orb Lab), `Data/Lab_*.mat`, `Lab_Bloom.asset`.
- (PORTED 09:3x, entry above.) THE LAB'S `ShiftOrb.cs` WAS THE NEWER ONE: it no longer reads ShiftSource / Shifter; its owner calls `SetAwake`,
  `SetViewer(transform, size)` and `Strike()`. This project still has the first version (reads ShiftSource itself).
  When this project is free: copy the lab's ShiftOrb.cs here, add a small link beside the ShiftSource (Used -> Strike,
  Usable -> SetAwake, the Shifter -> SetViewer with its Scale), add it in ShiftOrbBuilder, rebuild the prefab. Copy back
  whatever he tunes: `ShiftOrbCrystal.mat` values and the ShiftOrb component numbers.
- 🔴 FOUND: this project's `Settings/DefaultVolumeProfile` has Bloom at intensity 0, so nothing in the jam blooms today.
  The lab has its own bloom volume (0.9, threshold 0.95) so he can judge both with B. Turning bloom on here is a
  whole-game look call: his.
- 09:3x, LAB ONLY SO FAR (port with the rest): (1) his words "i dont like my squiggles in it, those are essentially
  representing crackling lightning or charging electricity": `ShiftOrb.shader` now draws five jagged arcs from the
  core to the glass, each redrawn on its own beat (`_Crackle`), a few at rest (`_LinesRest` = charge at rest), all on a
  flash; his drawn lines stay as `_LinesDrawn` (0 = off). He saw it: "looks good". (2) his "a bit more outer emission
  glow and some of those crackles escaping it": new `Shaders/ShiftOrbAura.shader` + `Data/ShiftOrbAura.mat`, a second
  material on the halo quad (his mote stays first): outer glow + six escaping arcs, driven by the colour ShiftOrb
  already sends the halo (above 1 = flashing). ShiftOrbBuilder adds it on a rebuild.
- The lab is a viewer for this project, not a new game: no docs of its own, no git; this entry is its record.

## 16 Nov 2026 09:0x — SHIFT ORB FIRST PASS BUILT (D-0062): a crystal that stirs and strikes, not in any scene yet
His brief: "an ethereal warp portal", "Manimekhala's crystal orb or Palantir"; the room-through-the-ball idea is held
back ("ambitious, lets stick with the first pass first"). Built, compiled outside Unity (0 errors), prefab made and six
check stills rendered by one hidden batch (`docs/stills/orb_first_pass_2026-11-16.png`; the stills have no bloom):
- `Shaders/ShiftOrb.shader` (ShiftJam/ShiftOrb, opaque unlit, own depth passes): dark purple glass, bright thin edge, one
  drawn highlight, mist sampled at four depths along the view ray (real parallax), his dots as stars on two inner shells,
  his lines as inner lightning (faint at rest, bright on a flash), ember when dormant, white flare on the strike.
- `Scripts/FX/ShiftOrb.cs`: rest / near / strike / dormant from the ShiftSource above it (new `ShiftSource.Used` event);
  property blocks only (no material asset writes); bolts hidden at rest, one flickers out when the player is near, all
  eight burst on use; the bolt ring faces the camera; halo (his mote) and light follow the glow colour.
- `Scripts/Debug/ShiftOrbBuilder.cs`: Shift Jam > Dev > Build Shift Orb -> `Prefabs/Pieces/Interactables/ShiftOrb.prefab`
  (trigger + ShiftSource Toggle + ShiftOrb; crystal 3 units across), materials `Data/ShiftOrbCrystal|Bolt|Ink.mat`,
  cut-outs `Art/Orb/orb_lines.png`, `orb_dots.png` (from his title art, 172 px source: soft up close).
NOT DONE: no scene holds it, the Build Mode catalogue is not rebuilt, the course cores and the Pocket Core still use the
old mote (the builders are mid-edit by the rivals work: left alone). All of this is UNCOMMITTED, beside the rivals work.
HIS PLAYTEST: drag the ShiftOrb prefab into the Workshop (about 2 units above the floor), Play; stand back (calm, a flash
every few seconds), walk up as the toy (swirl quickens, flashes come fast, a single bolt flickers out), press E (white
flare, all bolts burst, the shift). Tune on the ShiftOrb component (colours, ranges, timings, Show Ink Outline) and on
`ShiftOrbCrystal.mat` (mist, edge, highlight, lightning brightness). Judge: purple vs cyan balance, flash brightness,
whether the bolts read at kid size.
🔴 Two Claude sessions shared this project today: my batch was refused twice while the rivals probe held the project.
Check for a running Unity before every batch.

## 16 Nov 2026 08:4x — SHIFT ORB MODEL exported (his Blender work) — MODEL ONLY, nothing in the game uses it yet
He modelled the orb from his title drawing (`iCloudDrive/Procreate/Shift_Title_V2.png`) in Blender 5.2, step by step:
`Dev\Blender Projects\orb.blend` (his hand-made state before my pass: `orb_handmade_backup.blend`, same folder). On his ask
I thickened the bolts' ink ring (0.023 -> 0.045), varied the six bolts from his one traced shape, added two smaller ones
top and bottom (`Bolt_07`, `Bolt_08`: his to keep or delete), and exported `Assets/_Game/Art/Orb/ShiftOrb.fbx` (untracked,
Unity was closed: no .meta yet). Contents, checked by re-import: `Orb` (UV sphere r 1, material `Orb_Body`, his purple
~#4400AE as a placeholder), `Orb Outline` (inside-out shell r 1.06, `Ink_Black`), `Bolt_01..08` (0.15 thick, closed,
`Bolt_Yellow` face + `Ink_Black` ring and sides, every pivot at the orb's centre, all in one flat plane). Y up, 1 unit = 1.
The Unity side followed at 09:0x (entry above). He means the orb to replace the shift cores "or some type of
interactable": cores assumed first, portals not confirmed.

## 16 Nov 2026 08:2x — CHECKPOINT: the 5-hour limit cut two agents mid-work (resets 11:30) — the rivals were finished after all: see D-0061, 09:2x, at the top
1. AI RIVALS (D-0061, his "proceed"): [09:2x: FINISHED, PROVEN IN PLAY AND COMMITTED; the entry at the top replaces this item.] As it stood at 08:2x: UNCOMMITTED and UNFINISHED in the tree. New: Race/RaceField, RaceGrid, RacePath, Racer,
   RivalDriver, RivalLane, RaceRescue, RaceStartKey, UI/RaceHud, Vehicles/ICarDriver, Data/RivalSettings, Resources/Rivals.asset,
   Debug/CourseBuilder.RaceField, Debug/RivalsProbe (TEMPORARY, delete before commit). Changed: ArcadeCar, CarSeat, PlayerInput,
   RaceGate, RaceLoop, DrivingHud, KeyHelp, CourseBuilder.Raceway, and Raceway.unity (one landing run). It compiles outside
   Unity (0 errors). NOT proven: no lap probe result exists. Resume the same agent after 11:30; do not start a new one.
2. PAINT PORT (first piece of the testing-zone merge, his "lets bring it over to unity for now"): only the 65 splat images
   are exported, to %TEMP%\shiftjam-stage\paint\stage\Assets\_Game\Art\PaintSplats; no Unity code written yet. Nothing of
   it is in the project. Resume the same agent after 11:30.
3. Safe to play meanwhile: Greybox and the Workshop (damage, wreck). The v6 build (Builds/Windows/v6) is from before the rivals work.

## 16 Nov 2026 06:5x — D-0060 the wreck in pieces (Fraggo cuts every car body; the wreck breaks it up)
Part 2 of the damage plan. Shift Jam > Workshop > Build Car Wrecks cut all 25 car bodies into 9 pieces each with
Fraggo (run headless; every body's pieces add up to 100.0% of its surface). On a wreck the body breaks up: 7 pieces
fly at the car's speed, 2 stay as the dark hulk, the 4 wheels pop off and bounce, the rest of the car is hidden; the
tow (5 s), a repair or F9 puts the car back whole and the pieces shrink away. Checked headless: a play probe wrecked
all 25 car pieces in turn (25 of 25 pass, no errors; probe deleted) and stills were looked at (docs/stills/wreck_*.png).
Unity left closed. 07:1x: the paint bake made safe against no-graphics runs (D-0060, last point); the 25 chip
colours are unchanged; the tractor's chips stay orange (20% of its body is orange-red, the rest reads as grey).
TO PLAY (Workshop or Raceway): (1) wreck a car at speed: the pieces should carry on the way the car was going;
(2) wreck one standing still (darts or ram it): pieces burst outward; (3) wait 5 s: the car is towed back whole;
(4) look at the cut faces (the car's paint, darker) and at the hulk left behind. Tune in Resources/CarDamageFx under
"Wreck in pieces": `pieceBurst` (how far they fly), `hulkPieces` (0 = the whole body flies), `insideShade`,
`wheelBounce`, `wreckShake`. `cutCells` changes the piece count (then run Build Car Wrecks again).
FOR HIS EYE: the bodies are hollow shells, so some cut faces are flat panels with ragged edges; the spread is 1 to
3 car lengths; the wreck's sounds are still D-0059's (unheard).
FOUND, NOT MINE, UNCOMMITTED: a pack import on 14 Nov 10:42 overwrote ProjectSettings: physics (default gravity -9.81
to -20, max angular speed 50 to 100, the layer collision matrix), TagManager (layers 6-8 named bikebody / wheels /
drivable, the rendering layer names gone) and InputManager (its axes gone). The game sets its own gravity (60) and
every object of ours is on layer 0, so nothing of ours has changed that I can find; `git checkout -- ProjectSettings`
puts them back if he wants (his call). The post-processing package adds a scripting define on every load.
07:5x: v6 rehearsal build made and smoke-checked clean (Versions, below). The wheel counts the probe turned up are right as they are: ToyRacer03 is a hovercraft (four unseen spring points, no wheels to pop), ToyRacer06 a three-wheeler, CyberCar09 a six-wheeler.
NEXT: AI rivals for a 4-car race with a countdown and a finish (his "proceed" 16 Nov, in work); his drive of D-0058, D-0059 and this; the push (his).

## 15 Nov 2026 13:4x — D-0059 damage effects (smoke, sparks, flecks, knock sounds, loose parts, wreck burst)
The pink squares were the Playroom smoke (missing material, built-in shaders). Polygon Arsenal's URP upgrade imported
headless; new CarDamageFx on every car (D-0059), set by Resources/CarDamageFx (menu Shift Jam > Workshop > Build Car
Damage FX re-makes it). Compiled, built headless, 0 pink materials, 25 car paints baked. Unity left closed.
TO PLAY: (1) crash head-on into a wall a few times: sparks, paint chips, a metal clash; light smoke under half health,
dark under 30%, spitting sparks under 15%; (2) a really hard hit (26+): a part (spoiler, bumper...) flies off; (3) wreck
it: burst, crash, parts off; after the tow every part is back; (4) cones and glances: a soft knock only. Tune in
Resources/CarDamageFx (thresholds, fleck counts, part chance, volume; sounds swappable there).
NEXT (Part 2, plan approved): Fraggo pre-cut bodies for the wreck (Fraggo is in, at Assets/Unluck Software, ignored by
git). HIS CALLS still open: AI rivals after this.
Left alone in his tree: Packages/manifest.json + lock (animation rigging, cinemachine, postprocessing, shadergraph,
from his 14 Nov imports), fonts/mats/ERP as before.

## 14 Nov 2026 09:3x — D-0058 from his raceway drive (walls glance, cones tap, drift cues, road 18.9 wide)
His drive of D-0055..D-0057: "pretty fun"; notes = jerk on walls/cones, drift prompts, lanes cramped. All three built
(D-0058), compiled and the raceway rebuilt headless (Unity closed: he went to NectarRush): 0 in the lane, 0 clips.
TO PLAY (Raceway.unity): (1) scrape a wall at a shallow angle, then hit one head-on (glance vs crash); (2) drive
through the cones (a tap, no lurch); (3) take a hairpin fast with the wheel turned: DRIFT pill + tick, then hold
Space: sparks, rising whirr, a chime at each level, RELEASE! at two; (4) the width (18.9) and the gates' lower
arches (0.8 cap, the finish arch too). Numbers to tune: ArcadeCarSettings "Walls", DrivingFeelSettings "Drift cues".
HIS CALLS: AI rival cars for a 4-car race (none exist; online 8-player is not realistic before 1 Dec); chevron signs
before bends (left out); items 4-7. Other changes in his tree left uncommitted (fonts, PadGlow/PocketCoreGlow mats,
an ERP folder, UnityConnectSettings): not mine.

## 10 Nov 2026 21:0x — CHECKPOINT, he is in Godot, Unity closed: D-0057 (arrows, tyre stacks, F9 resets loose props, KeyHelp)
Everything from D-0050 to D-0057 is committed locally; nothing since D-0054 has been driven (he drove D-0052 to
D-0054). Raceway as it stands: road 12.5 wide, loop, two banked hairpins, spiral, dive; flags, cone slalom, block
wall, tyre stacks, road arrows, nitro stars, a heart; generated engine hum; a camera that rides the road on held track.
WAITING ON HIM: a drive of the raceway (width, hum, wind, jump thump, stars' height, the green car on the loop);
which of items 4-7 next (countdown and finish ceremony, moving scenery, a crowd, jumps); what "floated upwards".
NOT DONE: the playroom expressway is still 8.4 wide with invisible guards and was tuned at top speed 24; a coin
counter; a push of the ~100 local commits (his).

## 10 Nov 2026 21:0x — D-0056 landed headless (he had closed the editor): wider road (x1.5), generated engine hum, pickups on the road
His notes on D-0055: stars too high; driving sound still needs work; can the tracks be widened. Road 12.5 wide (one
number, `RwWiden`), loop shift 20, gates no taller than 1.6 x; engine = a hum made by code (the pack's motor loops have
nothing under 1 kHz); pickups stand on the road. Refit Cars + LandRaceway ran in batch; checks pass; stills looked at.
No build. Editor left closed (not relaunched without his word).
HIS EAR: the engine hum, the wind, the jump thump. NEXT: his drive; items 4-7 if he wants them; F9 does not put the
smashed blocks back; KeyHelp entries for drift and air control. STILL OPEN: what floated upwards.

## 10 Nov 2026 21:0x — D-0055 landed: jump sound, engine hum, the green car's clearance, raceway dressing (items 1-3)
His notes: jump squeak annoying; driving sounds like ocean waves; the green dragster catches on the loop; of the seven
additions offered, "1-3 works for now" (fast iteration, permanent passes later). Landed with Play stopped (bridge):
jump = a soft thump; every car has an engine loop and the wind is thinned; 5 car bodies raised to 0.36 (menu Refit
Cars); raceway dressed with flags, cones, a block wall, tyre stacks, nitro stars and a heart; light loose props do not
damage the car. Raceway rebuilt, checks pass, stills looked at, saved. No build.
HIS EAR decides the three sounds (none heard by me). NEXT if he wants: items 4-7 (countdown and finish ceremony,
moving scenery, a crowd, jumps), arrow boards on the bends, a coin counter. STILL OPEN: what floated upwards.

## 10 Nov 2026 20:3x — "WAY BETTER" (the slanted loop + road camera, D-0053, played); gate 1 clipped the spiral: D-0054 landed
His third drive: the loop and the camera are "way better". His still: gate 1's arch came up through the spiral's first
turn. D-0054: the build's checks now cover the whole lane, the road's body and walls, and whole pillars (and were shown
to catch the fault before it was fixed); gate 1 moved to the straight after the loop. Raceway rebuilt from the menu
through the bridge and saved: 0 in the lane, 0 clips. No build.
STILL OPEN: what floated upwards; tuning of the feel numbers by his word.

## 10 Nov 2026 20:2x — HE MADE THE LOOP ("not bad"); "didnt feel very smooth" + "camera work for the loops": D-0053 landed
The D-0052 loop fix worked in his hands. D-0053: the loop is rebuilt as a slanted strip a car drives straight through
(the old one rubbed the car along a wall), finer facets, no landing effects from hops on held road, and a chase camera
that rides in the road's frame on the loop, the spiral and the banked hairpins. Editor recompiled (0 errors), raceway
rebuilt from the menu through the bridge and saved: 45 pieces, closes to 0.001, road check passes. No build.
ASKED: if it is still rough, where (loop, spiral, hairpins, straights, or the camera's shake in general).
STILL OPEN from before: what floated upwards.

## 10 Nov 2026 19:4x — HIS FIRST RACEWAY DRIVE: the loop could not be made; fixed (D-0052), landed with Play stopped
His notes: "not getting enough speed to do a full loop"; check the other traversal ("shrinking back to toy size and
grounding on the floor rather than floating upwards"). Loop: cars fall at 60 (the props' gravity), the loop was sized
for 9.81: on sticky track the car's weight now presses onto the road (ArcadeCar). Shift: the Raceway had one charge
and no cores, so no way back to toy size: its shift is now free. Editor recompiled, 0 errors. No build.
OPEN: what floated upwards (the toy, the kid or a car, and where). On-foot code is unchanged today.

## 10 Nov 2026 19:2x — THE DRIVING PASS (D-0051) landed in his open editor (Play stopped): speed, camera, sound, rumble, trails, the loop hold
His "stopped, didnt play yet, add in the latest additions and then i test". 14 script files copied in (5 changed, 8
new, the raceway builder), editor recompiled with 0 errors, raceway rebuilt from the menu through the bridge (his
ask) and saved: 45 pieces, checks pass, 32 pieces marked sticky. No build.
HIS PLAYTEST (editor, Raceway.unity): docs/PLAYTEST.md "The driving pass". All feel numbers are first guesses.
WATCH: top speed is now 32 everywhere (playroom loop, stunt run, Workshop): jumps go further, walls hurt more.

## 10 Nov 2026 18:3x — THE RACEWAY (D-0050): a separate room, one circuit with a loop, a spiral and a dive — LANDED, UNDRIVEN
His "lacks juice, feels a bit slow, the course is very predictable and basic", "verticality as much as possible", then
"feel free to build it in a separate room". New scene `Raceway.unity` (from the Workshop's scene; in the build list;
title menu button + `raceway` console command). New: `Debug/CourseBuilder.Raceway.cs`, `TrackBender.Sweep` /
`SweepWalls`, `Vehicles/StickyTrack.cs`. Built by a hidden batch (`LandRaceway`; scene saved, checked for a cut save:
clean; stills looked at). No build. The build's own checks pass (675 road rays, lanes clear, circuit closes to 0.002).
WHAT IS THERE: an orange circuit with yellow walls on pillars in the middle of an 8 x 8 tile room: start straight (book
steps up, three cars), finish arch, boost pad, vertical loop, banked hairpin, a two-turn spiral to a deck at 42, a
dive, the second hairpin. About 1340 units a lap.
HIS PLAYTEST (editor): open Raceway.unity, Play; docs/PLAYTEST.md "The raceway".
The driving pass and the car's hold on sticky track landed the same evening (D-0051, above).

## 10 Nov 2026 14:1x — MAT BEDS (D-0049) after his first drive: the car "got stuck" on the mats — LANDED, UNDRIVEN
HE DROVE the expressway for the first time (editor): took the gold car down the entry ramp and it
beached in the gap between two mats. No other note yet (bends, guards, ramp crest, steps: not reported either way).
Fix landed headless after he closed the editor (`LandMatBeds`; Greybox + Workshop saved, both checked for a cut save:
clean): 6 beds in the playroom, 1 in the Workshop, each a smooth sloped collider under a group of 4 mats; the log's
ray check passes (289 rays a bed, 0 off). No build. Editor reopened on Greybox for him.
HIS PLAYTEST: drive a car down a ramp and across a mat group (on at one side, over the seams, off the other); walk
the toy onto a mat without jumping. Judge the 20 degree edge at speed.

## 10 Nov 2026 11:2x — THE EXPRESSWAY (D-0048): a raised track loop round the playroom, four stops, three cars — LANDED, UNDRIVEN
His "create a racetrack loop ... as an expressway, have it raised above any clearance problems" + "reproduce curvy ones
where needed" + "proceed". New: `Debug/TrackBender.cs` (bends and opens the pack's straight), `Debug/CourseBuilder.Expressway.cs`
(CourseBuilder is now a partial class). Placed by a hidden batch (`LandExpressway`; Greybox saved, checked for a cut
save: clean; stills looked at). No build. No editor was open at either check. The build log's own checks pass: joints closed,
nothing fixed in the road, 885 of 885 road rays on the deck, every lane clear.
WHAT IS THERE: orange track at height 8 on wooden pillars, 779 units round (about 32 s a lap at the car's top speed).
Entry stop (west): book steps beside the mouse hole up to a second lane, blue car; that lane's two ends are ramps to the
floor. Desk stop (north-west): lay-by + book steps, gold car. Maze stop (east, after the north-east bend): no rail on the
outside of one piece, to step off. Wardrobe stop (south-east): lay-by + book steps, dark car. The two floor rides of
D-0047 in the playroom are removed; the bedroom's pink car stays.
HIS PLAYTEST (editor, Greybox): docs/PLAYTEST.md "The expressway". Judge: the bends at speed against the invisible
guards, the hop over the ramp's crest, the kid walking across the track, F near the track, the reveal camera.
38 piles of dressing moved aside, among them: the hoop's ball (33 units) and the basketball (34), a pile of three
books from the south wall (111), the train station (7), a castle tower copy (20), three wooden cylinders, the wooden
train, alphabet cubes, and about 20 sheets of paper, cards and pencils.
Mats on foot are unchanged (still a hop each). Made meshes live in Assets/_Imports/Generated/Expressway (git-ignored,
check them in with UVCS).

## 10 Nov 2026 09:3x — RIDES (D-0047): three Cyber cars at the long toy walks — LANDED; the playroom's mats block them
His "traversing the rooms as a toy can feel like a chore" + "use the cars from the cyber car asset kit". Builder code
(`CourseBuilder.PlaceRides`, table `Rides`), placed by a hidden batch (`LandRides`; Greybox saved, checked for a cut
save: clean; stills looked at). No build. Ride_Bedroom (pink CyberCar06) west of the book stack, nose at the toy door;
Ride_PlayroomEntry (blue CyberCar14) by the mouse hole, nose at the maze; Ride_DeskFoot (gold CyberCar05) at the foot of
the last ruler ramp, nose at the wardrobe hole. E = "Drive", E again gets out; park at a door and walk in.
HIS PLAYTEST (editor, Greybox): bedroom, shrink on the bed, hop down the books: the pink car is a few steps west; drive
to the toy door (the toy box stands on the straight line: steer round it), E, walk in. Playroom: the blue car is ahead
and right of the mouse hole.
**FOUND (measured by a temporary probe, deleted):** the 24 foam mats in the playroom are 0.73 high and the cars clear
only 0.38 to 0.45, so a mat edge stops a car (4 units ahead of the entry car on the straight line); the toy on foot
steps up 0.3, so every mat is a hop too. The bedroom leg is clear. **Open, his call:** kerb slopes on the mats (my
pick), a cleared lane, or the playroom on foot. Also open: 2 shift charges (`ShiftSettings.maxCharges`), not changed.
Review 10 Nov (two Sonnet readers, read-only): 89 commits unpushed; BACKLOG's "v1-v5 done" is stale (only v5 exists).

## 9 Nov 2026 15:4x — PUZZLE PIECES SHOW (D-0046): glints, problem hints, a camera turn to what a switch did — LANDED
His "its not obvious that we need to hit specific switches"; his "proceed with 1-3". Code `117f9d6` (editor + player
compile 0 errors), placed by a hidden batch (6 glints, 2 hints, 1 dark core; Greybox saved, no cut save). No build.
HIS PLAYTEST (editor, Greybox): from the bedroom's middle as the kid, the wall switch has a gold glint; walk to the toy
door: "Shut. A switch opens it." (no E); press the switch: the camera turns to the toy door as it swings, then back;
the glint fades. The flashlight in the box glints until it is on. Playroom: the safe and the ruler glint; as the toy at
the wardrobe hole: "The safe is in the way. Too heavy for a toy."; once the kid moves the safe, quiet. Wardrobe: core C
reads "Dark. It needs light."; pushing the torch's switch turns the camera to core C waking. Tune on each piece's
Highlight (minSize/maxSize/colour/bob) if a glint is too big for the toy-size beats (box, wardrobe). Reword the lines.

## 9 Nov 2026 14:4x — THE CARRIED SHIFT (D-0045): F / RB shifts anywhere for one charge — LANDED (no build)
His "go with b". Code compiled outside (editor + player, 0 errors), the wardrobe's NoShift zone + the refused sound
landed by a hidden batch (Greybox saved, checked for a cut save: clean). No Windows build (his rule): test in the editor.
HIS PLAYTEST (editor, Greybox, Play, New Game): the battery at the bottom is dark; grow at the box core: it lights and a
hint shows once. In the bedroom press F: you shrink, the battery empties; F again: "No charge"; use the bed core: full.
Jump and press F in the air: "Feet on the ground first". In the skirting lane as the toy, F: "No room to grow" (charge
kept). In the playroom, open floor: F grows; next to a wall or on the race track: no room. In the wardrobe: "Can't
shift in here", core C still works. Fall off something high: the reset refills. Workshop: starts full. Tune on the
ShiftSettings asset: maxCharges (try 2, or 99 for shift-anytime), freeShiftWait. Judge: do the bed core, maze core and
ruler ramp still earn their place now they are optional? Reword the four messages and the hint (ShiftCharge.cs top).

## 9 Nov 2026 14:2x — ASYNC: README + itch page draft, release-build trim (no build made)
`0bb3b7a`: README.md (facts, controls from the input actions, credits, the AI-tool disclosure) + docs/ITCH_PAGE.md;
his pitch, name, title and tags are marked with a pen sign. Game Off's page has no AI rule (public repo + push by
1 Dec 13:37 PST). Flag: Data/Spark.mat still uses Art/Mockups/spark_mockup.png (a scripted placeholder; BACKLOG 6).
Trim: AI Inference package removed (with its app-ui dependency; nothing used it; 0 compile errors on reopen), plain
builds drop Burst's DoNotShip folder. Both show at the next build. The 69 MB Build Mode catalogue stays until he
decides whether the Workshop ships. v5 is still the latest build and has everything gameplay-side.

## 9 Nov 2026 11:3x — WORKING RULE: NO WINDOWS BUILD PER ITERATION
His word: "i want to stop building a windows build each time we iterate". From now on changes are tested in the
editor (open Greybox or Workshop, press Play); a Windows build is made only when he asks or for a milestone (a stranger's
test, the submission). v1-v4 deleted 9 Nov (rebuildable from their commits); v5 below is the last per-change build; its play steps work the same in the editor.

## 9 Nov 2026 11:1x — v5 DEV BUILD: PAUSE MENU + OPTIONS (D-0044), MENUS NOT YET SEEN
His "proceed" on the pause/options plan; Unity MCP busy with the hummingbird, so files + compile outside + hidden batch
only. Code `165227a` (compiled outside, 0 errors), then v5: `Builds/Windows/v5/ShiftJam.exe` (development build, 0.8 min,
smoke check clean: both scenes 0 errors). Nothing rendered headless, so the menus' layout is unseen.
HIS PLAYTEST (v5): in the course or the Workshop press Esc (or Start): PAUSED with Resume / Options / Back to Title /
Quit; sounds stop; Esc, Start or B resumes and the mouse locks again. Options: sensitivity - / + (0.25x-3x), Invert Y,
Volume - / + (tenths), Fullscreen; Esc / B goes back; quit and relaunch: the settings stay. Title: Options sits beside
Quit on the last row. Esc still leaves Build Mode / first person and closes H first (no pause on that press). Back to
Title from the Workshop lands on the course title.
Still not committed: his ERP plugin and the editor's earlier touches to two glow materials, three font assets and
UnityConnectSettings (his call).

## 8 Nov 2026 14:1x — v4 DEV BUILD (F2 Pocket Core back) + NINE SHIFT CORES IN THE WORKSHOP (D-0043)
His v3 note: "shifting is tougher than ever with such few warp shift locations"; his "begin with both" (he in AoE:
hidden low-priority batch runs only). v1-v3 were plain builds, so the dev keys (F2 Pocket Core, F8 size, F1 console)
were off outside the editor, and the Workshop had no core at all. Now: v4 is a development build (title "v4 dev",
`Builds/Windows/v4/ShiftJam.exe`, 1.8 min, smoke check clean: both scenes 0 errors) and the Workshop has nine cyan
Toggle cores spread over its floor (positions in D-0043; stills in %TEMP%\sj_d0043_stills). Course cores unchanged.
HIS PLAYTEST (v4): F2 calls the Pocket Core anywhere (course and Workshop), F8 size, F1 console; in the Workshop walk
to any cyan core and E: grow / shrink (one is a few steps from the start, one per corner and side). Say where in the
course shifting felt worst: those spots get a core next (or a Pocket Core charge, his call).
Not committed: his Editor Rich Presence plugin (Assets/ERP, .erp) and the editor's touches to two glow materials, three
font assets and UnityConnectSettings (from an earlier editor session, his to keep or drop).

## 8 Nov 2026 08:3x — v3: CARRIED IN THE ARMS (D-0042): props at the chest with both hands on them, tools at their grips, reach in and lower down
His "proceed with all" on the plan (carry in the arms). Proven headless with a temporary probe and stills (deleted): the
flashlight in a closed fist at its handle, the ruler flat across the waist on both palms, a pillow hugged at the chest
with both hands at its sides. v3: `Builds/Windows/v3/ShiftJam.exe`, smoke check clean.
HIS PLAYTEST (v3): as the kid grab a pillow, the bear, a box (E): it comes into your arms; walk; the footprint ahead shows
where E lowers it; wheel moves that spot; click throws. Pick up the flashlight (fist on the handle) and the ruler (both
hands, flat). Shrink while holding: it drops ahead (D-0041). Tune on the Player: ThirdPersonGrab carryHeight 0.8,
carryGap 0.1, handsBack 0.3, setDownGap 0.35, reachTime/lowerTime 0.25; on the body's CarryPose (added at run time):
turnWeight, elbowOut, elbowDown, elbowWeight, palmThickness; the pose in Animation/CarryPose.anim (rerunning Build Carry
Pose rewrites it). Known: props wider than the shoulders read as hugged; hands stay open on a big prop.

## 8 Nov 2026 06:2x — v2: SHRINKING WITH SOMETHING IN HAND FIXED (D-0041) + A FALSE CHECKPOINT RESET ON EVERY SHRINK FIXED
His v1 report: stuck after shrinking while holding the flashlight (and other items); grab and hold poses need work
(PLAN coming separately, nothing built); "sounds are good". Proven with a headless probe before and after (deleted):
the toy no longer keeps a kid-size tool (it is set down 19 units ahead as the shrink starts), nothing set down can box
the player in (KeepApart), and the shrink no longer warps the player to the checkpoint (it did every time the shrink lost
the ground for a frame). v2: `Builds/Windows/v2/ShiftJam.exe`, smoke check clean.
HIS PLAYTEST (v2): as the kid pick up the flashlight (wardrobe) or the ruler (playroom), shrink at a core: the tool drops
ahead of you and you stay where you were; walk around it; grab a pillow close to your chest as the kid, set it down
(E) and walk out of it; shrink and grow a few times on the floor and on furniture: no jump back to a checkpoint.

## 8 Nov 2026 05:5x — v1 WINDOWS BUILD (smoke check clean) + COURSE SOUNDS LANDED (D-0040) + portal thumbnails
His 7 Nov "begin the shift jam pass" finished with Unity closed (hidden low-priority batch runs only). Commits `1676887`
(code), `63a10d6` (sounds landed), this one (build + docs). SOUNDS: CourseSounds.asset with 11 first picks from the
Playroom pack (list in D-0040), a Course Audio object in Greybox and the Workshop; music left empty for him. BUILD v1:
`Builds/Windows/v1/ShiftJam.exe` (402 MB, first build 5.7 min, 0 errors), the title shows "v1" bottom right. SMOKE:
the built game opened both scenes for 6 s each with 0 errors (only notes: 12 props too detailed for a full convex
collider, a simplified hull is used). Portal thumbnails drawn (catalogue 543 entries, 543 pictures).
HIS PLAYTEST: run `Builds\Windows\v1\ShiftJam.exe` (the real build, not the editor): title (v1 in the corner), New
Game, the course end to end with sound: a shift (shimmer), a core waking, the switch click, a door, a checkpoint chime,
a fall reset (thump), the goal (win jingle), jump squeak, hard-landing tock, the room tone. Say which sounds to swap
(Shift Jam > Audio > the CourseSounds asset in Data/, or tell me). Then the Workshop from the title. Music: his.
NOT YET ON GITHUB: 74 commits since 2 Nov (`git push` is his: `! git.exe -C "%USERPROFILE%\Dev\Unity Projects\Shift Jam Project" push`).

## 6 Nov 2026 23:3x — BUILT + LANDED headless (D-0039): pillow side bounce, car portals, run cadence B
His "start building" on the three open picks (my recommendations). Unity closed: code compiled outside (0 errors),
committed `7dfde1c`, then a batch editor ran `CourseBuilder.LandPortalsAndPillows`: built CarPortal_Red/Blue/Green
(Traversal), catalogue 543 entries (the three portals have no thumbnail yet: run Shift Jam > Workshop > Build Catalog
once in the editor), side bounce on every pillow pad (Greybox: both couch pillows + the wardrobe trampoline pillow;
Workshop pillow; PillowPad piece), red pair placed in the Workshop at (-220,-190) facing +X and (220,220) facing -Z,
both scenes saved. Stills checked (%TEMP%\sj_d0039_stills): hoops stand with the rim sunk, red swirl inside, pillow
unchanged. New batch-safe `BuildCatalogBuilder.BuildNoWait` (previews never finish in a quitting batch).
HIS PLAYTEST: as the toy, RUN into the Workshop pillow's side (you should pop onto its top, then the top pad throws you
high); standing beside it does nothing; jumping on any pad still bounces on landing. Drive any car through a red hoop:
out of the other corner's hoop at the same speed, camera behind you; try it from the back side too. Feel the new run
(sprint 8, slower Boost legs). Open calls: where portals go in the course; hoop tint per colour (now pack purple, colour
is in the swirl and floor glow); toy on foot through car portals (off).

## 6 Nov 2026 12:5x — LANDED `cdcfe34` (D-0037 + D-0038): boosts, HUD, race, impact-only crashes, bump stop, ramp lead-ins, hearts, shields, mending
I opened Shift Jam for him (he closed NectarRush). The first launch stalled inside the startup code reload at zero CPU for
10+ min (a bridge GetState had arrived as the reload began; log kept at scratchpad Editor-hung.log): killed it, relaunched,
and stayed off the bridge until the main window showed: open in 23 s. Ran in order: UI > Make HUD Fonts; Build Combat &
Vehicle Pieces (15 Cyber cars with flames/smoke, ToyRacer01..10, CarCannon); Build Boost Pieces (9); Build Race Pieces
(11); Build Traversal Pieces (lead-ins in ClimbRamp/LandingRamp/KickerSmall); Build Catalog; with Greybox beside Workshop:
Wire Car Boost Parts (both wooden cars) + Add Ramp Lead-ins (Workshop Kicker; Greybox Climb, Kicker, Landing); both saved.
Placed in the Workshop (23 pieces, floor map checked, no clashes): race loop (finish (0,30) heading +X; gates 1-3 at
(130,90), (0,150), (-130,90); TV (0,-15); podium (50,5)), boost lane along x 190 from z -185 (life ring, two arrows, star,
arch, jump pad, star, tramp, ring, heart; fan pad (215,-110)), heart + star + life ring on the racing lines, the cannon at
(-200,-170) facing north, ToyRacer04 (wind-up key) and ToyRacer01 behind the start line. Stills: Temp\shiftjam-stage\stills4.
Known: the BoostArch and BoostRing openings (about 4 wide) fit the Cyber cars and racers, not the wooden car (4.2 wide).
HIS PLAYTEST (Workshop): ToyRacer04 through the finish arch starts 3 laps (HUD top right, the TV); Shift = nitro; stopped,
W then hold Space, let go = wind-up launch; the boost lane; stars, hearts, the life ring (8 s bubble); up the ClimbRamp
(no damage, smooth), into a wall (damage), health bar + bonnet smoke under 30%; the cannon (roll slowly into its mouth);
H for the new keys. Sounds were picked by name: his ear.

## 6 Nov 2026 12:1x — D-0038 BUILT + STAGED with D-0037; WAITING for him back in Shift Jam to land (he is playtesting NectarRush; Shift Jam's editor is closed) — CHECKPOINT
His "proceed": crash = impact speed into the surface; bump stop; ramp lead-ins; repair hearts, life-ring shields,
mending after 4 s, bonnet smoke, HUD health + shield. All staged in `shiftjam-stage/race/*` (+ integ: Damageable.Blocked,
KeyHelp, CourseBuilder), 29 files compile 0/0. The review was paused at his word (tokens). LAND ORDER (out of Play, Shift
Jam open): copy all (NitroPickup.cs is gone, CarPickup/CarShield new), compile; UI > Make HUD Fonts; Workshop > Build
Combat & Vehicle Pieces; Build Boost Pieces (9 incl. RepairHeart, ShieldRing); Build Race Pieces; Build Traversal Pieces
(ramp lead-ins in ClimbRamp/LandingRamp/KickerSmall, PillowPad glow); Build Catalog; open Greybox beside Workshop: Wire Car
Boost Parts + Add Ramp Lead-ins; place the race loop, boost lane, hearts, rings, cannon, ToyRacer04 in the Workshop (check
clashes); save both; stills; commit.

## 6 Nov 2026 11:3x — BOOSTS / HUD / RACE: 5 builders DONE, integrated, compiles (0/0), UNDER REVIEW — CHECKPOINT
Workflow wf_2309ad83-1f5 done (38 min, 2.1M tokens): staged in `shiftjam-stage/race/{contract,cars,pieces,carsandcannon,
hud,race_loop}` + my `integ/` (KeyHelp: nitro, wind-up, RACE lines; CourseBuilder: wooden ToyCars get boost parts).
Integration edits: Driving.Quitting + CarSeat/ToyCar skip the reparent while the car is switched off; ToyCar.Gravity read by
CarJumpPad/CarCannon (no copied 25); boost pads silent (the car's own whoosh plays once); wind sound Safe_Dial_v1 on all cars
(his ear); menu "Build Racing Pieces" renamed "Build Boost Pieces"; WorkshopPieces "Wire Car Boost Parts (open scenes)".
LAND ORDER (out of Play): copy all, compile; UI > Make HUD Fonts; Workshop > Build Combat & Vehicle Pieces; Build Boost
Pieces; Build Race Pieces; Build Catalog; Wire Car Boost Parts with Greybox + Workshop open; place the race loop + boost
lane + cannon + ToyRacer04 in the Workshop (builders' placement notes); save; stills; commit.

## 6 Nov 2026 11:0x — PAD GLOW LANDED (he stopped Play); boosts / HUD / race still building
Copied in, compiled in the editor, Refit Pad Glows run with Greybox open beside Workshop: Greybox 3 + Workshop 1 + the
PillowPad piece now use PadGlow.mat (warm soft disc on the crown, 0.65 of the narrower side, no shadows), both scenes
saved. Stills (Temp\shiftjam-stage\stills3): from above a soft warm spot on the pillow, from the side a faint line on
its top edge; nothing floats. Console notes: CarSeat.OnDisable -> GetOut -> SetParent is refused when the car is being
switched off (seen at Play exit while seated in CyberCar07; harmless there, guard it with the cars integration); Fast
Script Reload's auto-refresh dialog throws on every reload (button text over Unity 6.3's 64 characters): noise, his call.

## 6 Nov 2026 10:5x — STAGED: pillow pad glow fix (LANDED 11:0x, above) + boosts / HUD / race (his "proceed with all of those") — CHECKPOINT
**Pad glow (his "floating square above it glowing"):** `CourseBuilder.PillowPad` made the pad mark with DoorGlow.mat (the
door strips' opaque, HDR, untextured material) on a quad 0.9 of the pillow wide, 0.3 over its crown: a hard glowing
square in the air. Staged fix (compiles, 0 errors): `shiftjam-stage/padglow/Debug/CourseBuilder.cs` (Windows Temp):
`FitPadGlow` = PadGlow.mat (a copy of OrbGlow.mat: the cores' soft round mote, additive) tinted warm, flat on the crown
(+0.05), 0.65 of the narrower side, no shadows; menu **Shift Jam > Refit Pad Glows** re-fits every PadGlow in the open
scenes + the PillowPad piece. To land after he stops Play: copy in, compile, open Greybox (3: both couch pillows + the
shelf Trampoline) and Workshop (1), run the menu, save both, still of a pillow, commit.
**Boosts, HUD, race (DESIGN §3/§4):** contracts in `shiftjam-stage/race/contract` (IBoostable, Driving, RaceState,
Garage.MenuOpen); workflow `boosts-hud-race` (run wf_2309ad83-1f5) has five builders staging into
`shiftjam-stage/race/{cars,pieces,carsandcannon,hud,race_loop}`: nitro on Shift + bursts + wind-up launch + FX on both
cars; boost arrow/arch/ring, jump pad, bounce tramp, fan pad, nitro star; Battle Stadium racers 1-10 + the cannon; the
driving HUD (Teko/Fredoka OFL fonts, Kenney Shift key); race gates, finish, TV, podium. Nothing in Assets yet. If the
run dies: read its journal.jsonl, keep what compiled, resume with the same script.

## 6 Nov 2026 10:1x — LANDED `e8a046f` (he stopped Play): the 44-file set, builders re-run
Copied, compiled in the editor (0 errors), Build Combat & Vehicle Pieces (24), Dev > Build Pocket Core, Dev > Create
Vehicle Camera Settings, Build Catalog (509, Interactables 4), ThirdPersonGrab on the Player in Workshop + Greybox, both
scenes saved. Stills: the soldier stands (rifleman, muzzle), the Pocket Core glows amber. Left uncommitted on purpose:
ShiftWarp.mat and TMP's LiberationSans fallback atlas (both rewritten by Play).
HIS PLAYTEST (Workshop): H (key list); F2 (Pocket Core) and E on it; as the kid aim at the couch pillow + E (grab), wheel,
hold R, E to set down on the footprint, click to throw; drive a Cyber car (camera frames the car, swings behind at speed,
blends back on getting out; wooden car hides the toy); in the garage right-drag / A D / wheel orbit; F3 while seated
(the car is not selectable, status line says so); console open + Build keys (nothing happens); the soldier walks back to
where you move it; F5 / falling in first person respawns; knife held by the handle; shotgun on the soldier.

## 6 Nov 2026 09:1x — STAGED, NOT LANDED: sweep fixes + Pocket Core + key list + grab + vehicle camera — CHECKPOINT (landed 10:1x, see above)
Everything below sits in `%TEMP%\shiftjam-stage\landing\` at its Assets/_Game/Scripts path (35 .cs: 30 changed, 5 new),
compiled outside Unity together (0 errors). Nothing is in Assets yet. 44 .cs now (34 changed, 10 new) with the grab and the vehicle camera.
- SWEEP of the Workshop systems (4 agents, 30 findings, 29 confirmed): fixed by three fixers on separate files +
  my review of every diff. Course-wide: the kill-height net now fires (Respawn guard). Build Mode: the car you sit in is
  off-limits and undo/load/Start empty/Play-as eject you first (was a softlock), the console stops Build Mode's keys and
  clicks, moved pieces take their new spot as home (IBuildMoved: soldier, cars, wooden car, pillow pad), the wooden car
  moves/turns/scales in Build Mode, the pillow scales, F3 mid-shift no longer freezes the tear, re-baking keeps earlier
  bakes. First person: warps stick (PlayerMotor.Warped), hit kick + red flash + knockback, pads/fans/checkpoints/hazards
  work (PlayerTouch), no grabbing the kid's carried things or the wooden car's ball, SMG waits after a throw, held prop
  drops on a shift. Combat: knife held by the handle, soldier = standing rifleman Army_Soldier_06 with a muzzle, every
  pellet/dart counts (no i-frames on targets, soldier, cars), toppled targets lose their collider, soldier aims at the
  kid's legs. Console: F1 readout hidden in Build, fly only on foot.
- NEW: Pocket Core (D-0032 to write: F2 / console `core` calls a warm-glow Toggle core a step ahead; Build Mode piece);
  KeyHelp (H or pad View: every key by situation, player actions read from the project-wide input actions).
- LANDING STEPS (when he is back, out of Play): copy landing/ into Assets/_Game/Scripts → Refresh → Shift Jam > Workshop >
  Build Combat & Vehicle Pieces (knife, soldier, i-frames) → Shift Jam > Dev > Build Pocket Core → Shift Jam > Workshop >
  Build Catalog → check the Workshop soldier stands at its NE spot → save → commit.
- GRAB (D-0033) staged: SpringHold shared with first person, ThirdPersonGrab (E aim-grab, wheel, R turn, E/C set down on
  a footprint, click throw), GrabSettle, Carryable.KeepInHand, Interactor/InteractPrompt/WeaponHolder wired; the key list
  shows it. Landing extra: add ThirdPersonGrab to the Player in both scenes so its values are tunable (it is auto-added
  at run time either way). HIS PLAYTEST then: kid grabs a couch pillow, sets it under the sofa arm, shifts (F2 Pocket
  Core), drops onto it as the toy.
- VEHICLE CAMERA (D-0036) staged: vehicle mode in ShoulderCamera, garage orbit (right drag / A D / wheel), IChaseTarget on
  both car types, wooden car hides its driver. Landing extra: Shift Jam > Dev > Create Vehicle Camera Settings (makes
  Resources/VehicleCamera.asset; built-in defaults work without it). His 09:0x live garage look: works (Car 01, Wheel 03,
  part rows right); the stale "E  Drive" prompt under the menu is the sweep's Interactor fix (staged).

## 6 Nov 2026 06:1x — GARAGE + RAMPS LANDED (D-0029/30/31), reviewed before landing, COMMITTED
Last night's checkpoint list is done. Commits: `22e4dd3` (checkpoint), `bf7b714` (placed ramps refit), `6c32ccd`
(garage + fixes). A six-agent review of the staged garage (three readers, three skeptics) confirmed 17 defects before
anything reached his editor, all fixed in the landing (D-0030): F3 while docked froze input + camera; E could not get
out; pack wheel sets would have mounted sideways; Car 03 had no wheels (pack's bare shell); the "arch" was a flat strip
fitted into a 500 km plane; Build Mode would have lifted sunk ramp toes back up (D-0031); plus smaller ones. Stills
checked: garage gate + above, a car on pack wheels (Temp/shiftjam-stage/stills1, not kept).
- RAMPS: all seven placed ramps flush at the toe, tops unchanged (Workshop Kicker 4.0, ClimbRamp/LandingRamp 12.2;
  stunt run climb 12.2, deck kicker 3.0, landing 12.172); RestSink keeps it in Build Mode.
- WORKSHOP: Garage at (120, 0, -200), exit (+Z) facing the three Cyber cars; all 15 Cyber cars + Garage in the Build Mode
  catalogue (508 entries, Vehicles 16). The stray "SHIFT / press any key" card: fixed at its cause (GameFlow).
- HIS PLAYTEST (Workshop): (1) walk the toy up the Kicker and the climb/landing ramps (no step at the toe); (2) drive a
  Cyber car slowly into the GARAGE gate: menu opens, car repaired; try Body < > (stays seated), Wheels, a few parts;
  Enter drives out; dock again and press E to get out; (3) F3 while docked, then F3 back: car + controls normal;
  (4) wreck a car (hard crashes) and wait: it is towed into the bay; (5) F3, place a ClimbRamp from the catalogue:
  green ghost, no step at the toe; (6) no start card on entering the Workshop. Main room: drive the stunt run, the
  landing ramp's toe should no longer bump.
- STILL OPEN (his calls): pillows too tall for the toy to get onto: measured 10.8 tall vs a 2.0 jump, so a ledge grab
  cannot reach (corrected 6 Nov); options in DESIGN "Proposals, 6 Nov" (A bouncy sides = my pick, B pack trampoline
  step, C kid-set steps); car location portals (plan in the same section)
  (his direction, D-0029, not built); run cadence A/B; the 4 Nov design-pass picks; idle-jump ending; run legs inward;
  Feel on the shift; Toy Land removal; `Assets/ERP` + `.erp` (his Editor Rich Presence) untracked.

## 5 Nov 2026 21:0x — RAMP LIP + GARAGE (D-0029), staged/written, waiting for him to stop Play — CHECKPOINT
- His playtest notes (Workshop, live): stray "SHIFT / press any key" card on screen (the HUD's StartCard came over with the
  HUD; hidden live, to switch off in Workshop.unity); can't get onto ramps (0.6 lip at the toe, fix in CourseBuilder.Wedge,
  landed); wrecked his car → GARAGE (staged in %TEMP%/shiftjam-stage/garage: Garage.cs, CarLook.cs, ArcadeCar.cs,
  CarSeat.cs, WorkshopPieces.cs; compiles outside); car + shift warp → his call: location portals for cars (not built);
  pillows too tall to climb → options given (ledge grab recommended; pack has 6 Trampolines), awaiting his pick.
- AFTER HE STOPS PLAY: land staged files → Refresh → Build Combat & Vehicle Pieces (15 cars + Garage) → Make traversal
  pieces → fix placed Ramp_02 instances in Workshop + Greybox course → StartCard off → place a Garage in the Workshop →
  Build Catalog → save scenes → stills → commit.

## 5 Nov 2026 19:2x — WORK ORDER DONE (his "proceed with all", he AFK): Workshop systems landed (D-0028)
Landed + wired + committed `d6a3859`, `722b2bc`, `de46794`: Build Mode (F3), first person (F4), weapons, practice
targets, toy soldier, Cyber cars, traversal pieces (menu Shift Jam > Workshop > Build Traversal Pieces), F9 reset; the
Workshop has a starter set of each; catalogue built (495 entries; Art/Thumbs + Resources/BuildCatalog.asset are
git-ignored renders of the packs: rebuild via Build Catalog). Fixes on the way: ShoulderCamera.OnEnable re-locks the
cursor; Build Mode waits a frame when entered straight from first person. Console: the "less than 64 characters" red
error = Fast Script Reload's welcome popup (harmless); FSR's hot-patch rewriter breaks `&& x.TryGetComponent(out T v)`
(BoxBurst rewritten). HIS PLAYTEST, in order: (1) course: drive the stunt run (start z -216 in R4), bounce a couch
pillow as toy, walk the keyboard; (2) title menu → Workshop: F3 build (place, move, undo, save a layout), Play as toy,
F4 first person (pick up + throw a box), take a dart pistol at the stands (west wall) and shoot the practice targets,
the soldier (NE), drive a Cyber car (south); (3) feet sinking → F12 on the spot. Doubts to watch: knife/foam finger may
sit backwards in the hand (fix handEuler/viewEuler on Prefabs/Weapons), soldier facing, car springs untuned, HL2 speeds
at toy size untuned (settings assets in Data/). Toy Land stays until he checks the ports.

## 5 Nov 2026 19:0x — PROGRESS on the work order (he AFK) — CHECKPOINT
DONE + COMMITTED: keyboard walk-off fix `d7ee9b8`; pillow pads in the scene `bc5dfda`; CAR (D-0026) `477a37e`: body on a
fixed offset, turns slow/stopped, air steer, toy gravity 25, chase camera (`ShoulderCamera.SetChase`), and the STUNT RUN
in R4 (corridor x 505..535: start z -216 → 20° climb → 2x2 box deck 12.2 → 17° kicker → 20-unit gap → landing ramp to
z -82; nothing removed, 11 small props moved aside; stills docs/stills/car_course_*.png); WORKSHOP scene (D-0027)
`b9c18f4`: title-menu button + console `workshop`/`course`; footing HUD line `25321af` (sunk / toe gaps, written into
every F12 note) for the sinking-feet report — HIS STEP: when feet sink, press F12 there.
RUNNING (staged outside Assets, landed by me after review): agent A = Build Mode; agent B = first person + weapons +
targets/soldier + arcade cars.

## 5 Nov 2026 18:5x — WORK ORDER (his "proceed with all", he AFK, checks in by remote) — CHECKPOINT
Fixed + committed `d7ee9b8`: the keyboard walking off the desk = KeyboardKeys' click AudioSource sat on the keyboard
itself and each press moved it to the pressed key (measured live: 34.5 up, ~35 across; back in place after Stop).
Grounding report (feet sink on cardboard + foam mats): surfaces measured = colliders match the visible tops (mats flat
0.73, box lids within 0.3); kid's feet clear (toes 1.6 above floor). Toy-size measure still to do.
ORDER, each committed separately: (1) car fix (body follow, slow turning, chase cam, hop gravity, parking) + a CAR
COURSE in R4 with verticality and air time; pillow pads applied to the scene; (2) Workshop scene (own scene, title
menu button) ; (3) Build Mode (Two Point Museum / Planet Zoo: RTS camera, catalogue, ghost placement, move/rotate/
scale/duplicate/delete, undo, shape pieces, save/load layouts, test-as toy/kid/FP) — subagent A, staged outside
Assets; (4) First person (Half-Life 2 body + physics pickup/throw) + Toy Land ports (sword, blaster, projectiles,
damage, targets, defender, arcade car/seat) — subagent B, staged; (5) integrate + palette pieces; (6) Toy Land
removal = HIS call after checking. Shared contract: `Core/GameMode.cs` (Play/Build/FirstPerson; F3 build, F4 FP).

## 5 Nov 2026 18:2x — PILLOW PADS + KEYBOARD POP (D-0025), files landed, COMMITTED
After his recorded playtest (OBS, `Videos/Shift Jam/2026-11-05 13-37-06.mp4`, 21 min): couch pillows are now carryable
(kid) toy launch pads; keyboard keys hold while feet are on them (the pop on every key). HIS STEPS: let Unity compile,
Shift Jam > Make Pillows Pads, save the scene, Play: bounce on a couch pillow as the toy, carry one as the kid and put it
down, bounce again; walk the keyboard (notes, no hop). If the keyboard still pops: MotionProbe while he walks it.

## 5 Nov 2026 13:1x — PINK PUFFS in the toy box fixed (his screenshot), files landed while he plays
Root cause: the pack's `FX_Dust.prefab` points at a material the pack does not ship (guid 3feca5f0… found nowhere), so
each wall-landing puff from BoxBurst drew in error magenta. Fix in OUR code, pack untouched: `Resources/FX/BoxDust.mat`
(URP particle shader as Spark.mat, pack FX_Smoke.png, alpha blend, tan) put on every puff renderer by BoxBurst; optional
`dustMaterial` slot overrides it. Compiled outside (0 errors). The new slot arrives on Stop (Fast Script Reload).
Any other FX_Dust use elsewhere would show the same pink: only BoxBurst spawns it today.

## 5 Nov 2026 13:0x — HIS TITLE LETTERING IN the title menu (files only; Unity was open on NectarRush), COMMITTED
His two Procreate drawings (iCloudDrive `shift_v2_instagram.jpg` wide, `Shift_Title.png` stacked; originals untouched)
converted for a dark menu: paper outside the letters made transparent, letter insides kept WHITE (ink-only would vanish
on the dimmed screen), pen specks dropped, cropped; the stacked arrow's open tip sealed for the fill. Landed as sprites in
`Assets/_Game/Resources/Titles/` (no mips, no NPOT scaling). `TitleMenu` loads them itself (it is spawned by code, so an
Inspector slot could never be filled): wide above the buttons on landscape screens; stacked on the left with the buttons
shifted right when the window is under 1.2:1. Compiled outside (0 errors). The HUD StartCard still says "SHIFT" in text
(hidden whenever the menu runs). Not yet seen in the editor: check size/placement on first open.

## 5 Nov 2026 09:2x — docs caught up: D-0023 (playroom reveal) and D-0024 (toy box hinges) BUILT and COMMITTED (`4796de8` 00:53, `5bfc44d` 01:24)
The entry below lists the corridor reveal as open: it is built (D-0023, `Room/RoomReveal.cs`, once per save slot; the
console's `reveal` replays it). D-0024: the toy box's boards are unscaled hinges, a plain shipping label replaces the
green sticky note, BoxBurst measures from the walls' middle. Nothing played since the 00:36 rebuild. OPEN for him: walk
the rebuilt course (reveal, box burst, car, keyboard floor, save point); run cadence A/B (since 4 Nov); the 4 Nov
design-pass picks (Outgrown frame, R3 grow core, train, six puzzle pieces, dawn ending: none adopted in DECISIONS);
idle-jump ending; run legs angled inward; Feel on the
shift (BACKLOG 5). Untracked: `Assets/ERP` + `.erp` (Editor Rich Presence, his install).

## 5 Nov 2026 — live playtest session: tools, menu, saves, car, keyboard, box, clean dressing (D-0021, D-0022), COMMITTED
His live walk with the bridge on. Fixed live then in the builder: desk ramps (were 50°, now 30° and flush), the balloon
swarm (pack emitters), clipping rulers. Built: debug HUD + console, title menu with three save slots, a save point at the
playroom entry, the keyboard floor, a drivable wooden car, a sofa updraft fan, a real cardboard toy box with a proper
collapse, one balloon burst at the end. Strict prop scan + fixes: 1 intended overlap left. Toy box rebuilt and course
rebuilt + saved by bridge. OPEN: his cinematic reveal for the first corridor (R3 → playroom),
idle-jump ending, run legs angled inward, his title lettering into TitleMenu.titleArt.

## 4 Nov 2026 13:3x — INTERACTABLE PROPS landed (D-0020): shove, E, carry; his re-run of the builder pending
His first walk of the dressed R4: "looking good so far". Landed on his "stopped playing": `Room/Pushable.cs`,
`Room/Reactor.cs`, the motor's shove hook, `MovementSettings.pushSpeed` (3) + `propGravity` (60, also the box burst),
builder tagging (Light clutter, Heavy toys, spinning globe/pinwheel/fan, bobbing rabbit/bear, pettable cat, three
switchable lights, carryable bear/pillow/boxes, a kid-only wall switch for the fan). Compiled outside (0 errors).
HIS STEPS: Shift Jam > Build Course (Rooms 3-6), save, Play: shove a pencil then a box as the toy, E on globe/cat/lamp,
pull the fan switch as the kid, bowl the ball into the skittles. Uncommitted until his run.

## 4 Nov 2026 13:1x — R4 DRESSED in our own composition from the pack's props (D-0019), headless, COMMITTED
His "begin dressing the larger room with the selected beats" (he draws the title card; Unity closed all day). First
answer (D-0018, 11:5x) moved the Playroom pack's whole showroom scene in and seated the beats on it; his "i dont want
to copy demo room and call it mine" reverted it within the hour. Now: our 6×5 room and COURSE.md layout, dressed by
`CourseBuilder` zone by zone: desk clutter (lamp, mouse, mug, markers, calculator), shelf + books + rabbit by the hoop,
skateboard/ball/dumbbell, cars + ramp + road loop + station at the track, a camp around the maze (truck, helicopter,
flag, ladder, wire, loose sandbags, soldiers on stands), two more towers + skittles + ball at the castle, pillows +
bear + chessboard with pieces on the sofa, a cat, shelf + book stack by the wardrobe, wooden toys + blocks + puzzle
pieces in the SW corner, six 2×2 mat clusters, posters/paintings/clock/sockets on all four walls, a ceiling fan, book
stacks, open boxes in corners, and ~230 seeded clutter props that skip the reserved beat volumes (maze, the way down,
the safe, the entry). Shell: the north-wall cube bay is now the pack's Wall_03 window piece (130 wide) with Window_01
in its opening, sill 41 (one kid jump), wood sill. Lights: RoomLight 4.5 + two warm fills. Descent from the desk:
two closed Cardboard_Box_05 stacked (24) then a Box_06 (12): the look-book showed every taller box has open flaps.
🔑 Drawing_xx prefabs are loose paper, not wall art (they floated on the walls): posters/paintings on walls only.
New tool: `CourseBuilder.Stills` (menu Shift Jam / Render R4 Stills; batch `BuildAndRender`, needs a GPU) →
`docs/stills/r4_*.png` + a look-book shot, git-ignored; six passes today at ~1 min each. PLAYTEST.md 15–21 updated.
Open for his walk: density/taste, the stool's 14 drop, lighting, the ruler (optional now). Title card mockup + run
cadence A/B still waiting on him.

## 4 Nov 2026 10:1x — design pass written while he draws the title card (PROPOSED, nothing built)
`docs/DESIGN.md` "Design pass, 4 Nov": (1) story frame = moving day, working title **Outgrown**, page hook, card
lines; (2) escalation audit: R3 has no shift (fix: one "Too tight" grow core) and nothing in the house moves (fix:
the pack's train on a Spline across R4, hazard + ride at toy size, a step at kid size); (3) six lost puzzle pieces as
size-gated collectibles with a count on the end card; (4) the dawn ending (camera through the glass, light warms).
Title card: `Art/Mockups/title_card_mockup.png` + `title_card_canvas_guide.png` (growing SHIFT lettering, toy and
kid figures at the ends); his PNG lands as `Art/UI/title_shift.png` → StartCard title becomes an Image.
Run animation: all three locomotion clips loop cleanly (seams 0.00); the flail is cadence: Run Boost ×2.5 on a
0.5 s clip = 5 cycles/s. Proposed A (Walk ×2 / Run ×1.6 / Boost ×1.4, keep speeds) or B (sprint 8 + Boost ×1.6,
my pick). Awaiting his letter. Unity closed all morning.

## 4 Nov 2026 00:3x — his first walk of the course: two notes fixed live, a booster pad built (his idea)
Walk notes so far: (1) "the shift core in the corridor won't prompt" = the checkpoint MARKER used the same orb sprite as
a core. Fixed: markers are small amber dots (`CheckpointGlow.mat`, scale 1.4, amber light), cores stay cyan. (2) "no
mantle or double jump, can't climb the book ladder" = risers 1.6 against a 1.6 jump apex. Fixed: jumpHeight 1.6 → 2.0
(MovementSettings, live) and book risers 1.3 in the builder. (3) His idea "a booster pad": `PlayerMotor.Launch(height)`
(no jump cut, no coyote re-jump) + `Room/LaunchPad.cs` (trigger, size-gated, cooldown, squash on the visual, onLaunch).
Builder: the wardrobe's second flight is now a Pillow_01 trampoline on shelf 1's open front (shelf 2 is back-half only
so the launch clears its lip; height = the gap + 10; a glow disc marks the pad). Course rebuilt from inside the editor
(out of Play) and saved: 1 pad, 32 stair books. Committed. Still to see: the pad feel (height, squash), the lane's
pins, the ruler ramp.

## 3 Nov 2026 21:0x — backlog week 1, mine: fade, start/end cards, checkpoint markers, pin hazards (headless)
Editor was closed again after his short launch (log ends 20:58, no crash marker). Landed + compiled: `UI/ScreenFade.cs`
(black cut, unscaled time), `UI/GameFlow.cs` (start card gone on first press, End() from the last Goal → fade + end
card, R restarts the scene), Respawn.Put() (every reset goes through the cut), Checkpoint.litWhenClaimed, Hazard (pins).
Builder: HUD gets Fade + StartCard ("SHIFT / press any key") + EndCard ("You made it to the window. / R to play
again") + GameFlow; every checkpoint gets a Marker glow + light that lights on claim; the R6 Goal's onReached →
GameFlow.End. Two headless runs (33 s, 37 s, 0 errors): 8 markers, 3 hazards, cards and fade in the scene. Committed.
**Still mine this week:** visible feedback on a portal (a flash), audio hooks. **His:** the walk (docs/PLAYTEST.md).

## 3 Nov 2026 20:1x — ROOMS 3–6 BUILT headless (his "proceed", he in AoE4, editor closed), saved
Editor was closed (log: graceful shutdown 19:51), so the course went in as `Scripts/Debug/CourseBuilder.cs` (editor-only)
run by Unity batch mode (-nographics, 35 s, 0 errors, no missing prefabs): `Room/Course/{R3_SkirtingRun, R4_Playroom,
R5_Wardrobe, R6_Window}` in Greybox.unity. Landed + compiled: Checkpoint, Portal, Respawn fall rule (fatalFallHeight 14),
PushSwitch, Flashlight toyUsesE, Carried, Carryable.plank + Carrier.LayAlongGround. **Layout:** R3 lane x −20..281 at
z −150 (south of the bedroom; pits at 38–72 pencil bridge, 100–103.5 hop, 230–234.5 sprint; book stairs over a 12-box at
142; three pins; 4 checkpoints; exit portal → R4). R4 centre (480, 0, −140), walls x 285..675 / z −302.5..22.5: desk+table
NW (core B shrink on it, table checkpoint, ruler plank + Box28 + chair + Box12 as the way down), sandbag maze NE (core A
grow), race track centre, castle S, sofa E, hoop W by the entry, wardrobe SE with the Safe (carryable) in front of the toy
hole (portal → R5), planet lamp, mats/blocks/drawings. R6 = north-wall window bay (cube wall with a 47×64 hole), sill,
core D (toggle), Goal (toy) → GoalText; garden outside: grass ground + 24 Toy_Tree ×35, a sun light. R5 interior at
(480, 0, −700): 195×120×170 wood box, shelves 40/80, two book-stair flights (each riser 1.6), checkpoints per shelf,
torch lying on shelf 2 (head → core C 0° off axis; PushSwitch cap on its bump → Flashlight.Toggle), core C dormant +
LightSensor, TopPortal (kid) → WardrobeFront in R4, opening the two wardrobe doors (Door on the prefab's door children).
Bedroom toy-door Goal replaced by a Portal → R3 start. **Not verified by eye** (no GPU while he games): his open + walk is
the test. **Likely rough edges:** pin orientation, torch roll, sandbag ring gaps, book-stair overlap look, R6 wall seams.
**Re-run after any tweak to the builder:** menu Shift Jam / Build Course (replaces Room/Course), or the batch line in
the session notes. D-0016, D-0017.

## 3 Nov 2026 15:5x — COURSE DESIGNED (his "help me design a course and layout", he AFK): docs/COURSE.md + map
Rooms 3–6 proposed with beats, top-down maps, exact pack props and the numbers (toy/kid jump, reach, step; table
36 / chair 22 / boxes 12-18-28 measured): R3 skirting run (toy lane: pencil bridge, gaps 3.5 and 4.5, book stairs,
pins, checkpoints), R4 playroom (kid carries the Safe off the exit hole and lays Ruler_Big as a table→chair ramp, then
shrinks on the table; three cores), R5 wardrobe climb (dark, PushSwitch + LightSensor from D-0013 earn their place),
R6 window payoff. Proposed rules: toy falls > 12 u respawn at a checkpoint (Checkpoint.cs), rooms as additive scenes.
Build order in the doc. Nothing built. **Also this session:** Jump run middle ×0.3 at offset 0.33 (his "legs pedal"),
committed. **Open for him:** fall rule yes/no; toy-only lanes vs both-size rooms for R3/R5; Run Boost ×2.5 vs ×3.2.

## 3 Nov 2026 15:1x — THE GLIDE FOUND: the pack's Run Boost clip did not loop (fixed on the clip; git-ignored path)
Live MotionProbe (editor-only, `Scripts/Debug/MotionProbe.cs`, attached by RunCommand in Play, summary in Editor.log):
at sprint the body moved 10 u/s and the planted foot ALSO moved 10 u/s = legs frozen; Speed 1, Run Boost weight 1.
Cause: `_Imports/.../Run Boost.anim` had Loop Time OFF (Walk/Run/Idle/Jump loops on), so the blend tree played its
0.5 s once and held the last frame. Set loopTime + loopBlend true on the clip (pack file, not in git: REDO after any
re-import of Funny Characters). Walk-speed skate measured 3.5 u/s against the predicted 2.2 (Walk ×3). Clip speeds from
13:1x stand. **Bridge lesson:** Unity_ReadConsole never returned runtime Debug.Log lines; read
`%LOCALAPPDATA%/Unity/Editor/Editor.log` from WSL instead. His earlier "run is slow" + "moonslide" + "same after relaunch"
were all this one flag.

## 3 Nov 2026 13:1x — his play notes fixed live: grip along the forearm, clip speeds vs foot slide, kid camera 0.7
"Holding it like a microphone": Carrier now aims the carried thing along the forearm (elbow → hand) instead of the
hand's thumb axis. "Run looks like a moonslide": measured on a rig copy (planted-foot speed) Walk 1.1 / Run 1.6 /
Run Boost 3.7 u/s against body 5.5 / 7.75 / 10 → blend tree clip speeds Walk ×3, Run ×2.5, Run Boost ×2.5 (sprint feet
9.2 u/s; walk still slides ~40%, the clip is a stroll; alternative = lower walk/sprint toward 4/8). gen_controller_v8.py
carries the timescales. "Camera on top of the arms": kidDistanceMultiplier 0.5 → 0.7 (2.9 m back). Committed.

## 3 Nov 2026 12:5x — bedroom 4×4 + kid camera + hold pose (his "proceed"; he in AoE4), saved
**Room:** shell rebuilt by RunCommand: 16 Floor_01, 16 Ceiling_01 (y 130), 16 Wall_01 (inner faces ±130; the first pass
used Wall_02 and gave eight doorway holes, replaced), 4 Wall_05 pillars at ±132.5. Bed/table/lamp/StepBox/books/
ShiftCore2 +32.5 x; Shelf/Switch -32.5 x; Window +32.5 z; doors, DoorGlow, DoorLight, Goal -32.5 z; RoomLight range 440.
Four-angle capture checked (solid walls, bed east, shelf west, window north, doors south). Toy walk books → toy door
now ≈ 150 units (15 s sprint). **Camera:** `CameraSettings.kidDistanceMultiplier` 0.5, `kidFieldOfView` 70, blended by
log-scale in ShoulderCamera. **Hold:** `Animation/HoldPose.anim` + `RightArmMask.mask` + `Arms` layer (weight 0,
Override) on PlayerAnimator (added via the API: the controller generator does NOT know this layer, regenerate = re-add);
Carrier fades the layer, holds from the RightHand bone with Carryable grip offsets (palm (0, 0.08, 0), slide (0,0,-1.5),
turn 0): fit is by eye in Play (his), the thumb side of the fist = the flashlight's head. D-0015.
**His checks:** kid size: camera about 2 m behind, 70° view, not in the walls; toy: the floor crossing; pick up the
flashlight as the kid: arm out, fingers closed on the barrel, head forward (nudge Grip values on the Flashlight_01
Carryable if the barrel sits off the palm). **Note:** Fast Script Reload logs one error when a .cs lands mid-Play
(it cannot add fields); harmless.

## 3 Nov 2026 12:2x — PARKED: flashlight puzzle + marble (his call: "messy"); back to the plain glowing orb
Scene reverted to the simple read: both cores awake from the start (glow + sparks, no marble, no ember), ShiftCore back
on the box floor at (10, 3.5, -28), unlimited uses; flashlight a lit prop at (-9, 3.3, -17) yaw 60 with the beam out
of its wide head (+Z: the vertex profile shows the bell there, my earlier "-Z lens" note was wrong), ambient back to
1. Scripts stay in the tree, unused for now: Flashlight (E still toggles it; a kid can still pick it up and carry it),
Carryable/Carrier, LightSensor (disabled on ShiftCore2), ShiftSource dormant/uses/marble fields (all off).
`PushSwitch.cs` + the toy-E gate were staged and compiled but never landed (scratchpad stage9). D-0013 stands as a
design we can return to; D-0014 records the park. **Open from his play:** the room feels cramped (proposal: 4×4 tiles +
kid camera ×0.5 / FOV 70, awaiting his word).

## 3 Nov 2026 12:0x — his orb mote in, glossy marble inside the halo, flashlight re-aimed (his play notes), saved
His orb drawing → `Art/Portals/orb_mote.png` on OrbGlow.mat (tint white). His note "a bit flat, needs depth and gloss":
the hidden Wooden_Sphere is back as a glossy marble (scale 0.8) inside the halo: `ShiftCoreMarbleDark.mat` while
dormant, `ShiftCoreMarble.mat` (emissive cyan, smoothness 0.96) once awake, swapped by ShiftSource (new `marble`,
`marbleAwake`, `marbleDark` fields in ApplyLooks). Flashlight moved to (-5, 3.3, -16) yaw 290 so the lens points across
the box centre; its core tail at (-10.7, 3.3, -13.9), clear of the walls. Committed. **Open from his play:** none new.

## 3 Nov 2026 11:4x — flashlight puzzle built (his "fully functional light"; out of Play), saved
**Landed + compiled (outside csc, then his editor, 0 errors):** `Interaction/Carryable.cs`, `Interaction/Carrier.cs`,
`Room/Flashlight.cs`, `Room/LightSensor.cs`; edits: `PlayerInput` (UseHeld = Attack, Drop = Crouch), `Interactor`
(skips the carried thing and empty-prompt targets), `InteractPrompt` (held hint "LMB Light / C Put down"),
`ShiftSource` (startDormant, dormantPrompt "Dark", uses, spentPrompt, awakeOnly/dormantOnly lists, onAwaken/onSleep/
onSpent). **Wired (RunCommand, saved):** ShiftCore moved into Flashlight_01's tail (local z 6), its sphere hidden,
GrowOnly, dormant, 1 use; FlashlightBeam → `Beam` spot at the lens (50°, range 90, int 5, soft, off); Flashlight +
Carryable (hold rotation 0/180/0) on Flashlight_01; both cores: Ember quad (OrbGlow ×5) + EmberLight while dormant,
Glow + Sparks while awake; ShiftCore2 dormant + LightSensor; Player: `Hold` child (0.3, 0.95, 0.5) + Carrier;
InteractPrompt.carrier; ambient intensity 1 → 0.3. D-0013. **Note:** the core sphere's collider in the tail touches
the box's left wall by ~0.5 (reachable from the room side).
**His checks:** (1) box is dark, a cyan ember at the flashlight's tail; E on the body "Switch on" → beam + the core
glows; E on the tail "Shift: grow" → burst, core goes dark (spent); (2) kid: E on the flashlight "Pick up", it sits in
the right hand and points where you look; LMB toggles it; (3) aim at the bed core ("Dark") for half a second → it
wakes (glow + sparks); (4) C puts it down facing your way; jump on the bed, E → shrink; (5) toy: E on the flashlight
body still toggles it. **Still proposed:** bedroom 4×4 + kid camera; dark-room navigation later (his idea).

## 3 Nov 2026 11:1x — his portal drawings in, warp shows colour, speeds raised (his "proceed"; he out of Play)
**His four drawings** converted by script into `Art/Portals/`: `warp_mask_swirl.png` (ring-only drawing → white on
black, 1024, sRGB off), `warp_art_grow.png` (purple void) + `warp_art_shrink.png` (dark disc + swirl) as 2048 RGBA
overlays (alpha from white), `orb_glow.png` (ring + bolt, as drawn). Mockups kept beside them. **Shader v2:**
`_Art/_ArtStrength 0.85/_ArtScale 1.4/_Spin 60`, mask spins with the art; `ShiftWarp.cs` growArts/shrinkArts lists.
Warp lists and ShiftWarp.mat point at the new files; OrbGlow.mat uses orb_glow. **Speed:** MovementSettings walk
5.5 / sprint 10 / acceleration 60; controller v7 = blend tree Idle 0, Walk 0.5 ×1.15, Run 0.75, Run Boost 1
(gen_controller_v7.py; v6 backed up). Editor compiled clean, shader HasError false. D-0012.
**His checks:** sprint feel (Shift held); the run pose at full sprint = Run Boost; a shift shows the swirl tear
in colour with a brief void at mid-shift (Art Strength on ShiftWarp.mat: 1 = solid void, 0 = off); the orb glow
is his ring. **Still proposed, his word:** bedroom 4×4 tiles + kid camera distance ×0.5 / FOV 70; flashlight
puzzle (cores drink light). `Assets/ERP` still untracked (his call).

## 3 Nov 2026 10:4x — Room 2 built through the bridge (his "proceed on room 2"; he drawing), saved
**Landed + compiled (outside csc 0 errors, then his editor):** `Scripts/FX/Billboard.cs`, `Scripts/Camera/ShadowReach.cs`,
`Scripts/Room/Locked.cs`, `ShiftWarp.cs` (growMasks/shrinkMasks lists), `ShiftSource.cs` (wrongSizePrompt).
**Placed by RunCommand (renderer bounds, saved):** bed (east wall, z 0), bedside table + night lamp (south end),
StepBox + three books on the bed's west side at z 12, ShiftCore2 on the mattress (47, 22, -39) ShrinkOnly;
shelf (west wall, z -40) + Switch_01 above it (y 56, Kid only, opens the toy door); Window_01 (north, y 55);
nine Ceiling_01 at y 130; Planet_Lamp_01 + RoomLight point (y 78, range 340, int 3.5, soft shadows);
RealDoorway + RealDoor (south, x -55, Locked); ToyDoorway + ToyDoor at 0.035 (south, x -15, Door openAngle
-100 into the room, 0.8 s), DoorGlow quad (URP Unlit HDR warm) behind it, DoorLight (off, on at Door.onOpened
via a persistent listener), Goal trigger in the frame (Toy, label = GoalText). Both cores got a Glow quad
(OrbGlow.mat = Particles/Unlit additive + orb_glow_mockup, Billboard) and a Sparks particle system (Spark.mat
+ spark_mockup). Player: ShadowReach; ShiftWarp mask lists = warp_mask_mockup. Box core = GrowOnly,
"Too big to hold". Verified by a 4-angle scene capture (layout right) and raycast probes (mattress ~20, box 19.2).
**His six checks in Play:** (1) wake, hop, E in the box → burst; (2) kid: "Too big to hold" on the box core,
"Locked" on the real door; (3) switch "Press" → toy door swings open, light comes on; (4) jump onto the bed,
E on the second core → shrink, ShiftWarp with the mask; (5) hop box → books → floor → walk into the toy door
→ GoalText; (6) shadows still drawn at kid size (ShadowReach). **Open:** mattress edge overhangs the box by
~2 u (a toy walking off lands on the bed rail, then the floor; a hop clears it); window/doorway fronts are a
guess (modules face +z; rotate 180 if the frame trim is on the wrong side); glow sprites are mockups until his
drawings replace the three PNGs; Feel layer still his. `Assets/ERP` + `.erp` (Editor Rich Presence, MIT,
his install) left uncommitted: say if it should be tracked or ignored.

## 3 Nov 2026 07:0x — Rift Apart warp built and wired (his "proceed"; he AFK)
**Landed + compiled (outside csc, then his editor: ShiftWarp in Library dll, shader HasError=false):**
`Shaders/ShiftWarp.shader`, `Scripts/Shift/ShiftWarp.cs`, `ShoulderCamera.FovOffset`, `Shifter.Progress`.
**Wired by RunCommand (saved):** `_Game/Data/ShiftWarp.mat`; Full Screen Pass Renderer Feature "ShiftWarp" on
`Assets/Settings/PC_Renderer.asset` (the live renderer; injection After Rendering Post Processing, fetch colour,
inactive until a shift; Mobile_Renderer has none); ShiftWarp on the Player with material + feature;
ShiftSettings.duration 0.6. Material defaults: push 0.12, ring 0.22, fringe 1, flash 0.8 cyan-white, mask off.
**His drawing hook:** a square greyscale PNG (1024², black background, the tear in white, centred) → import
(sRGB off, Alpha none) → ShiftWarp.mat Rift Mask + Mask Strength 1. The drawing is sampled in a square the
size of the ring, so it expands with it. **Still his:** the Feel layer (Timescale, Camera Shake, URP Lens
Distortion / Chromatic Aberration / Vignette on a Global Volume, fired from ShiftSource.On Used). D-0010.

## 3 Nov 2026 00:2x — bedroom shell placed by code, build settings, commit (he AFK)
**Done (RunCommand, saved):** `Room/Bedroom`: nine Floor_01 tiles (centres -65/0/65), walls 130+65 per side centred
at ±100 (inner faces at ±97.5 = the floor edge), four Wall_05 corner pillars; every piece slid by its renderer
bounds, so the edges meet exactly (bedroom bounds ±102.5, height 130). No window, no ceiling yet (Wall_02/03/04
may carry different cut-outs: his eye picks which goes where). Build Settings = Greybox only. Committed.
**Next:** his Play of the box; window + ceiling + bedroom beats (room 2 design); the Rift Apart warp.

## 3 Nov 2026 00:1x — toy box dressed through the bridge (his ask, he AFK with remote control), saved
**Done in his open editor (out of Play, RunCommand):** Flashlight_01 (-9, 3.3, 3) rot Y 330 bell toward the back-right,
FlashlightBeam point light (-5.5, 3.5, -3) range 40 int 2 warm soft shadows; Constructor_01 (0,1,0) and _02 (4,1,-4)
resting on the floor; ShiftCore = Wooden_Sphere_01 at (10, 3.5, -8) (Ø5, rests on the floor) with new emissive
`_Game/Data/ShiftCore.mat` (URP Lit, cyan ×3) + ShiftSource Toggle; BoxBurst on ToyBox (5 panels + Lid wired);
Player: WakeUp + Respawn added, Shifter devToggleKey None, startSize Toy, world (0, 1.5, -12) rot Y 180;
Directional Light 0.2; HUD canvas (ScaleWithScreenSize 1920×1080) with PromptText (bottom) + GoalText (centre),
InteractPrompt wired, EventSystem (Input System module). `MovementSettings.jumpHeight` 1.2 → 1.6: the Constructor
brick is 1.28 high. Scene + assets saved. Console: only Fast Script Reload's own welcome-dialog exception
(button text > 64 chars, fires on every domain reload, not ours). **Open:** books are 2.0 thick vs a 1.6 jump, so
"one book = one toy jump" (D-0008) needs jumpHeight ≈ 2.2 or the books half-sunk; his feel call. Bedroom floor
tiles still not placed (nothing outside the box to land on after the burst: Respawn catches it at y -20).
**Next:** his Play of the box (get-up, hop, E, burst), then the nine Floor_01 tiles + walls, then the Rift Apart warp.

## 2 Nov 2026 23:3x — D-0009 toy box awakening: four scripts + Wake state landed (he in the editor, out of Play)
**Landed, compiled outside (0 errors), not yet seen in his editor:** `Scripts/Room/BoxBurst.cs`, `Scripts/Room/Goal.cs`,
`Scripts/Player/Respawn.cs`, `Scripts/Player/WakeUp.cs`; `PlayerAnimator.controller` v6 = v5 + a `Wake` state
(Death_1_(idle) at speed -1.5, no transitions, reached by WakeUp.Begin). The pack's Death_1_(idle).anim got
Bake Into Pose Y + XZ (backup in the scratchpad). **His editor side next:** ToyBox empty + six cube panels
(BoxBurst on the empty: Panels = the five + Lid slot), flashlight + point light, two bricks, the shift core
with ShiftSource; Player gets WakeUp + Respawn. Then Play: get up, walk, hop, E, the box bursts.
**Design:** DESIGN.md now has Room 1 (box) and Room 2 (bedroom, beats pending). D-0008 scale 1:35 recorded.

## 2 Nov 2026 23:0x — committed `0cc03df`; room measured; STEP 3 walkthrough given (he builds in the editor)
**Measured (headless Blender on the FBXs + the pack's Demonstration scene):** Playroom is built at 1 unit ≈ 2 cm:
floor tile 65×65, wall modules 65 / 130 long × 130 high × 5 thick (Wall_05 = 5×5 corner pillar), ceiling y 130,
Bed_01 62×109×40 high, Shelf_01 62 wide × 47.5 high, Book 12×17×2 thick, Ball_01 Ø16.5, Castle_Wall 17×9 high,
Cardboard_Box 21×19×24, Door_01 42×100 (pivot mid-height), Doorway 49×104. The pack's own Character_01 has a
1.99 u controller; Funny Characters Basic_Character is 1.85 u tall = his Player at scale 1 IS the pack's toy
(≈4 cm real, a minifig). **Proposed D-0008 (his call, pending):** toy = 1, kid = 35 (a 1.3 m child), not 1:8 with the
room scaled down: at 1:35 one book = one toy jump, the bed (40 u) = one kid jump and 33 toy jumps, the shelf top
(47.5) = kid chest, the castle walls (9 u) = 5 toy heights of landscape and a kid's step-over (stepOffset 0.3×35).
At 1:8 every toy-landscape prop becomes a pebble. Goal.cs staged in the scratchpad (compiled), lands on his "out".
Rift Apart shift look planned (Feel URP feedbacks + a fullscreen ripple shader of mine), after the room.

## 2 Nov 2026 21:5x — his play: "looks decent", idle jump "still awkward, a pose thing" (Unity OPEN on Shift Jam, in Play: nothing landed)
**Read from the clips (humanoid muscle curves):** the Jump idle start clip squats to its deepest at 0.46–0.54 s (my
offset 0.3 entered it exactly there, so the figure squats in mid-air), launches at ~0.71–0.79 s, and ends in a
tight tuck (chest −0.71, legs tucked, arms up) which "Jump idle middle" then HOLDS as a static pose; the idle end
clip spends its first 0.3 s still falling (ground contact ≈0.44 s), so at offset 0 the figure "falls" while standing
on the floor. The run-jump clips have none of this: immediate launch, a gentle cycling air pose. **Prepared in the
session scratchpad, NOT landed:** `PlayerAnimator.v3.controller` = his branches kept, offsets moved to the launch
and contact frames (idle start 0.5, idle end 0.3, run end 0.65, end speeds 1.5); `PlayerAnimator.v4.controller`
(recommended) = every jump and fall uses the run-jump clips, idle clips left in the file unused. His pick: v4 LANDED 22:3x
("proceed"; previous controller backed up in the scratchpad). Fingers: the rig HAS finger bones (Thumb/Index/Middle/Ring/Pinky ×2 joints, both
hands) and the clips animate them; no fist pose in the pack (Fighting_stance fingers only slightly curled).

## 2 Nov 2026 21:15 — animator retimed, motor steadied (files only, Unity closed, he in AoE4)
**His report:** "the animations looked off, it was stuttering, jittery"; wants buttery Mario-64-like third person.
**Landed (compiled outside with Unity's csc, 0 errors, NOT yet opened in Unity):** `PlayerAnimator.controller`
regenerated (D-0006: clip speeds 1, jump vs fall split on VerticalVelocity, start clips offset + fast, moving
landings blend to Locomotion, end clips cut by input, direct transitions, Solo off, his layout kept; backup in
the session scratchpad `backup/`); `PlayerMotor` sends a steadied Grounded (`groundedGrace`) and cuts a jump
short on early release (`jumpCutMultiplier`); `PlayerInput.JumpHeld`; two new MovementSettings fields (the
asset takes the script defaults 0.1 / 0.5 until he saves it).
**Not done / his to check in Play:** foot slide at walk/sprint = tune walkSpeed/sprintSpeed on the asset to
the clips (unknown authored speed); the start-clip offsets (0.3 idle, 0.2 run) are a guess at where the
launch frame sits, nudge in the controller if the character still crouches after take-off. Still uncommitted
since 11:5x (scripts, docs, his scene, data assets, controller).
**Next:** he opens Unity (import, ~20 s compile), plays walk / sprint / jump standing / jump running / walk off
the floor edge / tap vs hold jump, reports; then commit; then STEP 3 room + shift beat.

## 2 Nov 2026 16:00 — his STEP 1 + animator, examined (Unity closed)
**Built by him (uncommitted):** Greybox.unity has Player (Basic_Character instance, CharacterController 1.8/0.3,
PlayerInput + PlayerMotor + Shifter + Interactor wired to the three settings assets), Main Camera with
ShoulderCamera wired, a 20 m TestFloor; `_Game/Data` holds MovementSettings, CameraSettings, ShiftSettings at
defaults; `_Game/Animation/PlayerAnimator.controller` = Locomotion blend tree (Idle/Walk/Run) + Jump idle and
Jump run start/middle/end on Grounded. Scripts compiled in his editor at 11:49, 0 errors; the only exceptions in
the log are Unity's own animator-transition inspector, not ours.
**Found:** blend tree thresholds are 0 / 0.1 / 6 but the motor sends Speed 0..1 (walk 0.5, run 1): Run never
plays. No ShiftSource or prompt canvas yet, so the shift could not be triggered: Shifter now has an
editor-only T key toggle (devToggleKey). Build settings list SampleScene, not Greybox. `New Terrain.asset`
still at the Assets root.
**16:1x, controller fixed in the .controller file (Unity closed, he in AoE4):** thresholds 0/0.5/1 (max 1); the
Locomotion transition that pointed at NO state now goes to Jump run start (Grounded false, Speed > 0.1) and a new
one goes to Jump idle start (Grounded false, Speed < 0.1); Jump run middle -> end lands at once (exit time off);
run start -> middle at 0.6; idle end / run end return to Locomotion at 0.6 / 0.3. Backup of his version in the
session scratchpad. **Next:** he opens Unity, plays walk/sprint/jump/T, reports feel; then STEP 3.

## 2 Nov 2026 11:5x — scripts landed, nothing wired yet
**Built (files, compiled clean outside the editor, 0 errors, not yet run in Unity):**
`Assets/_Game/Scripts/` — Data/MovementSettings, CameraSettings, ShiftSettings; Player/PlayerInput,
PlayerMotor; Camera/ShoulderCamera; Interaction/IInteractable, Interactor; Shift/Shifter, ShiftSource,
Switch, Door; UI/InteractPrompt; Core/GameEvents. Docs: DESIGN, ARCHITECTURE, DECISIONS, this file.
**Designed, not built:** the three settings assets, the Player prefab, the animator controller, the
tutorial room in Greybox.unity, Feel hooks on ShiftSource/Switch/Door, a Core scene, portals.
**Repo:** `fcc8c84` reorganisation committed; scripts + docs uncommitted. Remote = his push.
**Next:** STEP 1 (settings assets + Player prefab + camera + prompt, playable walk/jump) → STEP 2 animator
→ STEP 3 room greybox + shift beat → feel pass → commit → v1.

## Versions
- v32 — 22 Dec 2026: built and checked headless with ship.ps1 -NoUpload, NOT on itch; a zip for a friend (`Builds/Windows/SHIFTBOX_v32_Windows.zip`). Everything since v31, up to D-0558.
- v19 — 26 Nov 2026: ON ITCH 09:21 as build #2509219 (his "push, and make this build our live build on itch"; a 71 MB patch
  on v18). Built 5.0 min and checked (5 scenes, 0 errors). Everything since v18 (D-0181 to D-0247); tonight's: the backyard
  ending (D-0239), the breakable gate (D-0240), the start hub's new order (D-0241: the bedroom lock until the monsters are
  knocked out, the gun snatch), the pixel HUD (D-0243), the beam stopping at walls (D-0244), the dart gun near the bed's
  edge with its glint (D-0245), the star lamp under the bed (D-0247), the goal line "Figure out what happened". NOT in it: the monster juice and sounds (D-0246, landed after). Built with 4 packages added
  outside this work and not in git (PSD Importer, glTFast, Post Processing v2 with its define, Vector Graphics).
- v18 — 24 Nov 2026: ON ITCH 02:36 as build #2486172 (his "ship"; an 18 MB patch on v17). Built and checked 02:29 (5 scenes, 0 errors). Everything since v17, D-0136 to D-0180: the one-hand arm reach, the flashlight with its light targets and dark zones, grabbing heavy things and the turntable, the sights, the armory bench, the jump's pose, the roll out of a landing, the ropes, the hit scan shot seen as a flying dart (the Stadium), the three aim fixes, first person at third person's speeds, the camera's give and the rest of the first feel batch, the first shift's freeze, corners that turn with the stick, the soldier's flinch. `Builds/Windows/ShiftJam_v18` (local).
- v17 — 21 Nov 2026: on itch 23:13 as build #2464944 (ship.ps1): D-0132 to D-0135 (the flashlight held at its handle, the smaller hotbar, the hitch catcher, doors take the group, the jam page).
- v16 — 21 Nov 2026: on itch 20:55 as build #2464190: D-0131 (co-op step 2: the host runs soldiers, props and pickups).
- v15 — 21 Nov 2026: on itch 20:45 as build #2464033: D-0129 and D-0130 (other players' reloads, swings and throwing arm).
- v14 — 21 Nov 2026: on itch as build #2463095 (shipped with ship.ps1): D-0128, other players' guns: a gun drawn before a friend joined now shows on their screen; another player's gun is held by their own hold code on this PC (grip in the fist, both hands on the SMG and shotgun, the arm up when they aim or shoot, the knife and foam finger right). Built headless 0.6 min, 0 errors; smoke 5/5, 0 errors.
- v13 — 21 Nov 2026: the first run of the ship command (D-0127), on itch as build #2462686. The same game as v12; built to prove the pipeline end to end: built headless 0.9 min, 0 errors; LLMUnity libraries left out of the build (491 MB); smoke 5/5, 0 errors; pushed 669.55 MiB / 261 files (the same set as v12's share copy; StreamingAssets keeps UnityServicesProjectConfiguration.json, which Relay sign-in needs); live after processing. `Builds/Windows/ShiftJam_v13`.
- v12 — 21 Nov 2026: on itch (build #2462441, a patch on v11): D-0126 (a friend joining the house from its own title gets the online rules: no extra single-player copy, the playroom spawn; the host's HUDs survive the scene load: crosshair, ammo, health, hotbar, charge; the shift's bend copies keep their materials' switches: no glow). Built headless 0.6 min, 0 errors; smoke 5/5, 0 errors.
- v11 — 21 Nov 2026: on itch (butler, channel windows, userversion 11): + D-0124 (the camera follows behind on foot) + D-0125 (co-op sandbox step 1: Parties > Host House Party, the house online with doors open, cores awake, free shift, spawns at the playroom Entry; "E" prompts online; the Stadium gets the course HUD). Built headless, 0.8 min, 0 errors; share copy smoke 5/5, 0 errors. His brother is installing through the itch app (v10 first, v11 as an update).
- v10 — 21 Nov 2026: THE FRIEND BUILD (replaces v9): + D-0122 (title: Online = join an open world or host one; Parties = the list, Host New, Join With Code; a drop rejoins the same party, else another open world or a new one; parties tagged with the game version: other versions hidden or refused) + batch builds restore LLMUnity's moved libraries (the 3.4 GB LLMUnityBuild leftover is back in place). Built headless, 0.7 min, 0 errors; share copy `Builds/Windows/ShiftJam_v10` smoke 5/5, 0 errors; `ShiftJam_v10.zip` 224 MB. The 8-agent review workflow was refused by the permission system (his CLAUDE.md: workflows only when he names one). Next: the private itch.io page (his "let's make the private itch page").
- v9 — 21 Nov 2026: THE FRIEND BUILD (replaces v8): v8 + D-0120 (soldiers by the bases, sight 12 / reaction 1.2 s / damage 6; every gun stand on the floor, SMGs and the grenade bomb on the flank platforms) + D-0121 (Join falls back to the last party code; "Leave Party" in the pause menu online). Built headless (`PartyBuilder.RebuildAndBuildBatch` via ubatch: Unity was closed), 0.8 min, 0 errors; share copy `Builds/Windows/ShiftJam_v9` smoke 5/5, 0 errors; `ShiftJam_v9.zip` 224 MB.
- v8 — 21 Nov 2026: THE FRIEND BUILD: v7 + Run In Background on (v7 froze whenever its window lost focus: a host alt-tabbing to Discord would have frozen the party, and two copies on one PC could not run). 0.5 min, 0 errors; share copy `Builds/Windows/ShiftJam_v8` (670 MB, no LlamaLib) smoke 5/5 scenes, 0 errors; zipped to `ShiftJam_v8.zip`.
- v7 — 21 Nov 2026: the first FRIEND build (online party: Host/Join by code, the Stadium + pickups + Raceway + online cars, visible shots/grenades/guns, name tags, kill feed + Tab, F12 bug notes, health + shield, the look, Graphics option). Release build of `572135a`, 1.8 min, 0 errors; smoke check 5/5 scenes, 0 errors. Share copy `Builds/Windows/ShiftJam_v7` (670 MB: LLMUnity's LlamaLib left out, smoke 5/5 again) zipped to `ShiftJam_v7.zip`. Two pack fixes it needed (both packs git-ignored, so a fresh import needs them again): ithappy Creative_Characters_FREE got an editor-only asmdef in Scripts/Editor (its runtime asmdef swallowed the editor scripts); Animation Workbench's four DLLs set Editor-only (its importer had no platforms, so Runtime.dll pulled UnityEditor into the build).
- v6 — 16 Nov 2026: a REHEARSAL release build (plain, no dev keys) of head `59c26f2` (D-0060): built headless in 4.1 min, 399 MB, 0 errors; smoke check of Greybox, Workshop and Raceway: 0 errors. Made to learn whether the game still builds and boots after the 14 Nov pack import overwrote ProjectSettings: it does. `Builds/Windows/v6` (local).
- v5 — 9 Nov 2026: D-0044 (pause menu + Options on pause and title; development build); smoke check clean. `Builds/Windows/v5` (local).
- v4 — 8 Nov 2026: D-0043 (DEVELOPMENT build: dev keys F1/F2/F8 on, title "v4 dev"; nine shift cores in the Workshop); smoke check clean. `Builds/Windows/v4` (local).
- v3 — 8 Nov 2026: D-0042 (carried in the arms, grips, reach and lower, the fist fixed); smoke check clean. `Builds/Windows/v3` (local).
- v2 — 8 Nov 2026: D-0041 (shrinking with a tool in hand, KeepApart, no false checkpoint reset on a shrink); smoke check clean. `Builds/Windows/v2` (local).
- v1 — 8 Nov 2026: first Windows build (Greybox course + Workshop), course sounds, version on the title; smoke check clean. `Builds/Windows/v1` (local, git-ignored).
