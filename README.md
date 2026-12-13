# The Ponies - 2021 version
This repository contains the source code for the 2021 version of the pony life simulator game The Ponies, one of the latest versions before the project rewrite.

This fork adds Briar Cottage, an original starter home and household, with procedural 3D models, animation, interface art, music and four locally generated landscape illustrations. The built-in catalog works without a content download. See [Playing Briar Cottage](#playing-briar-cottage).

## Original public release

The upstream project describes the following omissions from the public release.

- **UI assets:** The creator of the UI assets did not grant permission to release them as open source, so they're replaced with placeholders.
- **Sounds:** The game had no sounds yet and used sounds from The Sims as placeholders, which can not be released. New sounds can be added to the Sound Controller component.
- **Music:** The game has a great OST, but it should be saved for the original release. It can be found on the project's YouTube channel however. New songs can be added to the compiled game in the subfolders of *ThePonies_Data/Content/Music*.
- **Content:** Furniture, floors, etc. are also reserved for the original release. New content can be created using [PoneCrafter](https://github.com/ThePonies/PoneCrafter) and loaded by adding it to the Mods folder.

# Building
Use **Unity 6.7 LTS (6000.7.0f1)** with Windows x86-64 build support. Keep the built-in render pipeline and the project's existing input settings.

Open `Assets/_Scenes/LoadScreen.unity` and press Play. Select **Play Briar Cottage** to enter lot zero with Sorrel and Clover. Other empty lots have no household. If a save already exists, the menu shows the saved property name instead.

For a Windows development build, choose **Build > Build Windows64**. For a standalone release build, run this from the project root in PowerShell with the editor closed.

```powershell
$editor = 'C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe'
& $editor -batchmode -quit -projectPath "$PWD" -buildTarget Win64 -buildWindows64Player "$PWD\Build\Windows64\The Ponies\The Ponies.exe" -logFile - | Out-Host
```

The player creates its content, mods and save directories on first launch. Discord integration is optional and disabled by default.

## Playing Briar Cottage

A new lot zero opens in Live mode with a kitchen, dining table, sitting area and garden. The four other lots are empty building plots. Existing saves take priority, so a saved lot keeps its layout. The starter generator runs only when creating lot zero.

- Select a pony by name. Click the ground to walk or click an object to choose an action. Try preparing pancakes at the mint icebox, sitting at the table, or turning on the radio and dancing. Click the action at the top to cancel it.
- In **Buy**, pick a category and a thumbnail. Rotate with Q or E. Hold left Shift to place more than one. Select an existing item to move it or use Delete to sell it. Beds are under Seating. Baths and toilets are under Plumbing.
- In **Build**, select **Walls**, then **Wall $20**. Drag across the ground to place a wall. Hold left Shift while dragging to enclose a room or left Ctrl to remove walls. The wall view cycles through **Cut**, **Full** and **Low**. Use **Full** to place a door or window with one clear tile on each side of the wall.
- In Live mode, use **Tab** to switch ponies, **Home** to center the view and **P** to pause or resume at the previous speed. The help panel follows the selected pony and offers tips when needs run low.
- Right-drag to pan and use the scroll wheel to zoom. The pointer switches from the system arrow to small action badges over the lot.
- Under **Build**, select a thumbnail in **Terrain** or **Water**, then drag on clear ground. Hold Ctrl and drag to restore grass. Water blocks walking and furniture placement. **Move** returns to the furniture tool when there are no stair presets.
- Under **Build > Roof**, drag a rectangle from 2 by 2 to 32 by 32 tiles. Choose slate, clay or the lantern pavilion. Ctrl-click within a roof to remove it. Press **R** or use the upper right button to look inside. **Build > Paint** includes four framed landscapes.
- Save with **F5** or the **Save** button. On subsequent saves the previous version is kept as a sibling file with a `.bak` suffix. The Windows player stores homes under `SaveData/Property` beside the executable.
- Press M to toggle sound. The game synthesizes music for Buy, Build and the radio when those music collections are empty.

The 26 catalog objects, six floor finishes and ten wall finishes are defined under `Assets/Scripts/Briar`. Additional cooking and spill models use the IDs expected by the existing behavior scripts. The built-in shader is `Assets/Resources/BriarTint.shader`. Keep the preset IDs stable for save compatibility. Furniture and music loaded from external content retain priority.

The wall base uses the built-in Unity cube from revision `756bee5` with separate material slots for each side and the edges. The terrain fallback supplies grass when the assigned material has no texture. To use custom control art, turn off **Label Placeholder Controls** on the GameCanvas HUD Controller. The game supports one floor. Stairs and elevation changes are still unavailable.

The pictures in `Assets/Resources/OrchardArt` were generated locally with SD-Turbo, four steps and zero guidance. Orchard and Lilies use seeds 80124 and 56178 at 512 by 512. Glade and Vale use seeds 15333 and 9142 at 704 by 512. Vale also appears in the main menu.

## Play Mode tests

In a clean checkout, open **Window > General > Test Runner** and run `ThePonies.Tests.StartupTests` in Play Mode. The tests skip if lot zero already has a save.

- `LoadFirstLotAndWalk` loads the startup scene, clicks the first lot, checks the household, queues a move and verifies that the clock and character advance.
- `WallBlocksFollowVisibilityAndDirection` places walls in both directions, checks their dimensions and material slots in both views, and removes them.
- `PublicControlsOpenTheWallTool` verifies the ground texture, clicks through the wall controls, cycles visibility and switches household members.
- `CottageContentAndLayoutSurviveSerialization` checks the models, occupied tiles, catalog, rotation, wall opening and JSON save data.
- `DiningChairAndKitchenAreReachable` seats a pony at the table and follows the trip to the icebox and stove until the pancakes are ready.
- `PointerUsesSystemArrowAndTransparentActionIcons` checks the default cursor and the alpha channel and hotspot of each custom cursor.
- `LandscapeToolsPreserveRoutesFundsAndSaveData` checks catalog controls, land and water editing, blocked paths, purchase costs, roof removal and save serialization.
- `LiveGuideChangesSelectionAndPreservesSpeed` verifies switching and centering, the active pony label and the previous speed after pause.

# License
Upon agreement of all the former programmers who could be contacted, the project's codebase is provided under the GNU General Public License v3.0.

Please keep in mind that the following parts are **NOT** part of the codebase, and therefore may have different licenses:
- Non-code changes in commits done before this license was added
- Plugins (GLTF, Discord, etc.)
- Fonts