# First loop follow-up — 29 November 2026

## Current state

User authorized fixes and a full first-loop pass, then reported an active SICS asset refactor/import for Gaia. Gameplay script changes are separate from their planned work. No editor controls, scene saves, spawner changes or imported-art edits were performed during this follow-up. The in-engine pass is pending completion of the user's import.

Implemented:

- Repaired the invalid interaction-outline material GUID. Unity's current Editor.log confirms successful import with the corrected identifier.
- The pickup guide accepts the life-size interactor's already visibility-checked target, avoiding a contradictory second ray toward the mesh centre. Other discovery rays now ignore collision-only car guards, as the interaction system does.
- LightGlow supports a temporary minimum emission for loose paper-plane pickups. PickupCue applies and clears that minimum, so the pulse's renderer property block cannot turn the plane dark between glints. Pulse highlights remain intact; other glow users retain their previous zero floor.
- The monster's approach radius is 55 instead of 90, excluding the starting-box position. Once the existing quiet-play delay is complete, the camera must have clear sight to both the gun and bed entrance before the reveal takes control. Visibility checks are throttled to five per second while eligible.
- Ordinary interaction text hides during opening, monster and star cinematics.
- The opt-in opening regression script now checks idle behavior at the box, sets up an approach with the normal shoulder camera, checks cinematic prompt suppression and inspects the plane's emission floor. No test request has been queued.

Unity rebuilt Assembly-CSharp successfully after the gameplay edits. Static diff checks passed. Rendered outline appearance, flashlight-label recovery, plane contrast, and reachable reveal sightlines still require Play Mode verification. The implementation is not a completed playtest result.

## Full-loop pass to run after import

Use the current ObjectiveSet as route authority; the older PLAYTEST.md predates the monster gate, the hallway Flat Zone, integrated Raceway and backyard changes. Back up all save slots before New Game and verify restoration afterward.

| Segment | Walkthrough coverage | Record |
| --- | --- | --- |
| Toy box | Physically turn/use the flashlight, wake the core, first growth; also idle without advancing | Discoverability, camera clearance, instruction spacing |
| Bedroom | Approach bed; watch reveal; collect flashlight, shrink, take dart gun, defeat required monsters, activate shelf switch, leave through little door | Reach/aim, visible reveal, combat gate, checkpoint and return behavior |
| Hallway | Pencil crossing, book steps, existing Flat Zone and letters, dark core/light, sprint-gap glide, tall-end checkpoint | Entry/exit camera, mandatory versus optional route, fall recovery, saved completion |
| Playroom | Enter from hallway; grow in fort, move safe, shrink on desk, descend and enter wardrobe | Integrated Raceway obstruction, route clarity, carrying and safe placement |
| Raceway branch | Enter car, start race, drive gates/loop, recover from a bad landing, exit and return to route | Optional activity discoverability and safe rejoining; distinguish this from merely inspecting track geometry |
| Wardrobe | Climb shelves, wake top core with light, grow out | Lighting, jump spacing, fall checkpoint, carried tool persistence |
| Window | Reach sill, open window, collect plane if missing, glide outside | Opening clearance, landing guidance, recovery after failed glide |
| Backyard | Landing, maze, pond crossing, lost-toy branch, final core and back-fence exit | Ground alignment, traversable route, finish trigger, garden arrival and checkpoint bounds |
| Downstairs connection | Check hallway descent/living-room-to-yard seam and return option | Connection to the same lawn; distinguish optional branch from the main objective route |

Do not report a teleport, direct completion event or forced ownership as a successful traversal. If automation needs one to inspect downstream content, record the blocked step and the setup explicitly. Check the first-loop ending with the normal goal trigger, then report the route's actual gaps.

## Proposed new Flat Zone — design only

Best initial candidate: a planter-bed or fence-base side route after the backyard landing lawn, rejoining before the pond/back-fence approach. Keep the main path legible from the landing and allow a bypass while testing the new section. This follows the existing hallway introduction with a new outdoor setting, rather than placing another lesson in the already crowded bedroom.

Suggested sequence: a clearly marked entry beside a watering can; a short 2D run over roots, flowerpots and a hose; one small vertical rise; a visible exit returning to the garden path. Give it a distinct saved zone ID and one optional star. Target roughly 45–75 seconds as a design intention, not a measured completion time. Reuse established controls and introduce at most one new obstacle behavior. Leave the landing itself as a quiet orientation space.

Alternative: a wardrobe shelf route if the garden terrain is still changing. That would fit visually, but risks adding another mandatory camera mode during an already constrained climb; the garden branch is the stronger first prototype.

## Backyard expansion — design only

Expand the yard through recognizable places and connected routes, then add background density:

1. A clear landing lawn with the house/window behind the player and the back gate visible as the destination.
2. A flowerbed/planter district containing the proposed Flat Zone and the existing lost-toy reward.
3. A pond district with a short safe route, a toy-scale balance route, and a higher optional glide line.
4. A rear shed or potting bench as a vertical landmark, with a route back toward the main gate rather than an isolated dead end.

Keep the existing back-fence finish reachable while these branches are added. Let large-size play rearrange a small number of deliberate props, then make their resulting toy routes readable; do not rely on arbitrary scattered objects for required jumps.

For the SICS/Gaia work, reserve unpopulated corridors around the main route, checkpoints, core approaches, launch/landing areas, cinematic sightlines and Flat Zone camera space. Use scenery scattering around those deliberate gameplay spaces. Confirm sizes and collisions with the actual toy and life-size character before filling the yard densely. This is a placement principle, not a claim that any particular spawner configuration is already set up.

Existing issue to resolve first: STATUS records the lawn/living-room seam at y=-160, while the older generated outdoor maze/checkpoint remained above it. The current garden arrival box is still centred at y=79.5 with height 160 in ObjectiveSet, which does not encompass a player on a y=-160 lawn. Verify current scene geometry after the refactor, then align route objects, checkpoint positions and arrival bounds together. Expanding around mismatched ground heights would hide the underlying route problem.

No new Flat Zone, yard district, terrain, scatter mask or scene layout has been built in this pass.
