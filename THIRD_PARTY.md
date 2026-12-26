# Third-party assets not in this repository

This game uses paid asset packs by [ithappy](https://ithappystudios.com): Playroom, Battle Stadium,
Cartoon Weapons, Funny Characters and Modular Cyber Racing Cars. Their licence allows the assets
inside a shipped game but not redistribution of the files, so `Assets/_Imports/` is git-ignored.
To open the project, buy the packs and import them to `Assets/_Imports/ithappy/<Pack_Name>/`.

Also git-ignored for the same reason (Asset Store EULA / the author's own licence):

| Folder | Asset | Why it stays out |
| --- | --- | --- |
| `Assets/_Imports/COZYReSound/` | COZY ReSound (Distant Lands; music by Sam Bowman) | Asset Store EULA |
| `Assets/_Game/Audio/Hookshot/` | The grappling hook's 28 sounds, cut from Sound FX Starter Pack Vol. 1 and the GameBurp 2000 Game SFX Collection | royalty-free inside a game, not to be handed on as sound files |
| `Assets/_Tools/Feel/` | Feel (More Mountains) | "You can't redistribute the uncompiled code" |
| `Assets/_Tools/Shapes/` | Shapes (Freya Holmer) | "You may not distribute the code in open-source projects" |
| `Assets/_Tools/FastScriptReload/` | Fast Script Reload (ImmersiveVRTools) | editor-only tool; not needed to open the project |
| `Assets/_Imports/Lake/Turtle/` | Quirky Series: Turtle v1.4 (Omabuarts Studio) | a pack's file. No licence text in its folder: look up the one it came with before the game is sold |
| `Assets/_Imports/Lake/Shark/` | Shark from the Cute Fish Pack (Quaternius) | CC0, only kept with the other imports |
| `Assets/_Imports/Mixamo/` | Animation clips (Adobe Mixamo) | free inside a game, not to be handed on as files |
| `Packages/dev.ameye.linework-lite/` | Linework Lite / Free Outline (Alexander Ameye) | Asset Store EULA |

Unity Version Control (the `.plastic` workspace) carries the full tree including these folders.

Everything else in the repository is either original to this project or Unity's own template
content (TextMesh Pro essentials under the Unity Companion License).

## Generated from the packs (git-ignored)
- `Assets/_Game/Art/Thumbs/` and `Assets/_Game/Resources/BuildCatalog.asset`: Build Mode catalogue thumbnails rendered from the ithappy packs. Rebuild with Shift Jam > Workshop > Build Catalog after importing the packs.
- `Assets/_Imports/Generated/`: pieces of the packs put together as single meshes (the treehouse, the street's houses and yards, things in the kitchen). Rebuild with Shift Jam > House > Treehouse / Street / High Road > Build It Again.
