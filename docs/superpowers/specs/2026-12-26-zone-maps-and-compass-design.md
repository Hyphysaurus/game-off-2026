# Zone maps and compass (design, 26 Dec 2026)

Status: approved 26 Dec 2026 (three nearest stars, strip always on). Star places gathered, 171 of 175; the rest is not built. Paused for the neighbours (D-0606).

## Why
Stars are the main focus of the game (175 today). The player needs to see, place by place, what is there, what is
left and which way to go. His words: "one for each zone, each one has to be uncovered, maybe we do a compass too,
zelda style", then "both a heading strip and an item".

## Goals
- One map per zone, each uncovered by the player.
- A compass item per zone that shows the stars still to be found.
- A heading strip on screen.
- A new zone (Adventure Land, Amusement Park) plugs in as data, with no new map code.

## Not in this piece
- The ending, star thresholds and dragon rewards.
- Building Adventure Land or the Amusement Park.
- Maps for Raceway and Colour Corner: they keep what they have, and their stars stay on the Sticker Chart.

## Approaches
| Approach | Trade-off | |
|---|---|---|
| Map and compass found in each zone | Two things to find per zone, a clear reward; needs placing | Picked (my recommendation; his to overrule) |
| Map draws itself as you walk | No items to place; less to find, and the compass has no home | Not picked |
| One map and one compass for the whole game | Cheapest; against "one for each zone" | Ruled out |

The compass as heading strip and item: his pick.

## Zones (my proposal)
| Zone | Takes in today's chart zones |
|---|---|
| Upstairs | bedroom, hallway, playroom, wardrobe, window, games-room, study |
| Downstairs | downstairs, garage, tool-room |
| Attic and Basement | attic, basement |
| Lawn | part of garden |
| Lake and Island | part of garden |
| Woods and Far Meadow | part of garden |
| Street | cul-de-sac |

The `garden` chart zone (59 stars) is split in three. Stars are saved as `star:<id>`, so moving a star to another
zone keeps what a save already holds.

## What the player sees
| Holding | Zone's page on the map |
|---|---|
| Nothing | A closed cardboard box with the zone's name and star count |
| Map | The layout: rooms, floors, water, ground, paths, warp flags. Visited parts coloured, the rest pale |
| Compass | A mark for each star not yet held, with an up or down sign when it is on another level |

- The view is the existing 3D dollhouse model (D-0394): spin, tilt, zoom. It gets one page per zone and a label
  with the zone's stars, such as `3 / 8`.
- The flat drawn atlas is no longer used in the house.
- A compass found before its zone's map still marks stars, on a blank page.

## Heading strip
Across the top of the screen: N, E, S, W sliding with the camera. Always on in play, hidden in menus and cutscenes.
Warp flags already raised show as small marks. With a zone's compass, the three nearest unheld stars in that zone
show as marks with up or down. The round minimap stays as it is.

## Where the items are
- Map: a chest in plain sight near the zone's entrance, reachable at the size the player arrives in.
- Compass: a chest deeper in, behind one of the zone's existing climbs or games.
- 14 chests in all. Picking one up shows a card and saves per slot.
- Saves that already hold today's house map get the Upstairs map.

## Travel flags
Study, Attic, Basement, Tool Room and Garage get flags, plus one each at the lake and in the woods.

## How it is built (builder's part)
- A zone is data: id, title, the chart zones it takes, its map boxes, its two chests.
- Map boxes are today's `MapRoom`, checked against the house as it stands and extended over the garden. Water is
  drawn as water.
- **Every star needs a place for the compass.** 165 of the 175 stars do not name an object in `ObjectiveSet`: other
  code awards them. A tool gathers each star's position from what awards it into one asset, and a check fails when
  any star has none. This is the largest unknown in the work.
- All words (zone names, card text) are placeholders for him to rewrite.

## Order of work
1. Zones as data and the star-places tool with its check.
2. Map pages, garden boxes, water.
3. Chests, cards, saving.
4. Compass marks and the heading strip.
5. Travel flags.

Each step is checked without a window and ends in a local commit.
