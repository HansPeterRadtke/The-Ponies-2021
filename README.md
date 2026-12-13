# The Ponies - 2021 version
This repository contains the source code for the 2021 version of the pony life simulator game The Ponies, one of the latest versions before the project rewrite.

Since not everything could be released, this game repository is unfortunately incomplete.
The following things are missing:

- **UI assets:** The creator of the UI assets did not grant permission to release them as open source, so they're replaced with placeholders.
- **Sounds:** The game had no sounds yet and used sounds from The Sims as placeholders, which can not be released. New sounds can be added to the Sound Controller component.
- **Music:** The game has a great OST, but it should be saved for the original release. It can be found on the project's YouTube channel however. New songs can be added to the compiled game in the subfolders of *ThePonies_Data/Content/Music*.
- **Content:** Furniture, floors, etc. are also reserved for the original release. New content can be created using [PoneCrafter](https://github.com/ThePonies/PoneCrafter) and loaded by adding it to the Mods folder.

# Building
Use **Unity 6.7 LTS (6000.7.0f1)** with Windows x86-64 build support. Keep the built-in render pipeline and the project's existing input settings.

Open `Assets/_Scenes/LoadScreen.unity` and press Play. Select **Starter household (0)** to enter the test lot with two household members. Other empty lots have no household. If a save already exists, the menu shows the saved property name instead.

For a Windows development build, choose **Build > Build Windows64**. For a standalone release build, run this from the project root in PowerShell with the editor closed.

```powershell
$editor = 'C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe'
& $editor -batchmode -quit -projectPath "$PWD" -buildTarget Win64 -buildWindows64Player "$PWD\Build\Windows64\The Ponies\The Ponies.exe" -logFile - | Out-Host
```

The player creates its content, mods and save directories on first launch. Discord integration is optional and disabled by default.

## Playing the public build

The starter lot begins empty. Place walls in Build mode to see them. The public release lacks the full and lowered wall models, so this fork uses the built-in Unity cube from revision `756bee5`. It adapts the cube to both heights and keeps separate material slots for each side and the edges. The household members still use the upstream cube placeholders.

The HUD restores active mode highlighting from `e2c06f6`. New text captions identify the placeholder controls, wall view and household members. To use your own button art, turn off **Label Placeholder Controls** on the GameCanvas HUD Controller. If the terrain material has no main texture, the game generates a shared green surface when loading the lot. Assigning a texture to the material takes precedence.

To use the wall tool, select **Build**, **Walls**, then **Wall $20**. Drag across the ground to place a wall. Hold left Shift while dragging to enclose a room or left Ctrl to remove walls. The wall view button cycles through **Cut**, **Full** and **Low**. Other catalog categories may be empty without content packs.

## Play Mode tests

In a clean checkout, open **Window > General > Test Runner** and run `ThePonies.Tests.StartupTests` in Play Mode. The tests skip if lot zero already has a save.

- `LoadFirstLotAndWalk` loads the startup scene, clicks the first lot, checks the household, queues a move and verifies that the clock and character advance.
- `WallBlocksFollowVisibilityAndDirection` places walls in both directions, checks their dimensions and material slots in both views, and removes them.
- `PublicControlsOpenTheWallTool` verifies the ground texture, clicks through the wall controls, cycles visibility and switches household members.

# License
Upon agreement of all the former programmers who could be contacted, the project's codebase is provided under the GNU General Public License v3.0.

Please keep in mind that the following parts are **NOT** part of the codebase, and therefore may have different licenses:
- Non-code changes in commits done before this license was added
- Plugins (GLTF, Discord, etc.)
- Fonts