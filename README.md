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

Open `Assets/_Scenes/LoadScreen.unity` and press Play. The game opens directly to the **Neighborhood**. Point at a house to see its address, saved household, portraits and funds, and to reveal its interior. Click Briar Cottage to enter lot zero with Sorrel and Clover. The **Select or Create Family** control opens the family bin. **Create Family** remains available even when every address is occupied. Families are created independently of lots; select a saved family, choose **Move In**, then choose an available address. The four empty building plots remain directly accessible on the map.

For a Windows development build, choose **Build > Build Windows64**. For a standalone release build, run this from the project root in PowerShell with the editor closed.

```powershell
$editor = 'C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe'
& $editor -batchmode -quit -projectPath "$PWD" -buildTarget Win64 -buildWindows64Player "$PWD\Build\Windows64\The Ponies\The Ponies.exe" -logFile - | Out-Host
```

The player creates its content, mods and save directories on first launch. Discord integration is optional and disabled by default.

## Playing Briar Cottage

A new Briar Cottage opens in Live mode with a kitchen, dining table, sitting area, garden, two beds and a separate bathroom. A saved property keeps its own layout. You can buy the new furnishings for an existing household.

**Create Family** opens a family overview followed by a focused resident editor. A family may contain one to eight ponies. Choose Twilight Sparkle, Applejack, Rainbow Dash, Rarity, Fluttershy or Pinkie Pie individually, or choose **Use Mane Six** for a fresh editable six-member family. The six appearances have their own manes, tails, eyes, marks and species; custom residents retain the palette, species and accessory controls. Set names and biographies separately. **Done** saves the family to the bin; it does not immediately buy a house. **Cancel** discards unfinished drafts.

The ready-made **Mane Six** family is also available directly in the bin. It is hidden after its stable resident identities are placed. A newly created family has its own identities. Select a bin family, click **Move In**, choose a vacant property and confirm the displayed price. The price is deducted exactly once. Existing vacant buildings retain their geometry, furnishings and metadata. Move-in rechecks occupancy and price, preserves the latest vacant property, and rejects a conflicting change during the save. Insufficient funds are refused. Saved families live in `SaveData/Families`; moving retains a recoverable family record while resident identities prevent duplicate placement.

**Willow House** retains its easel, mirror and courtyard fountain. **Maple Lodge** has chess with two opposite chairs. Existing saved houses keep their layouts and residents. Lot zero, four building plots and addresses 101 and 102 remain separate saves. Press **Ctrl+S** to save later in-lot changes.

Select **English** or **Deutsch** in the neighborhood or under **Options > Play**. The language changes immediately and persists between launches. The creator, catalog, needs, menus, queues and notices use the same setting. Original German catalog names are used where the original entry was verified; new pony-specific text is translated separately. Custom family names, pony names and biographies remain exactly as entered. See [localization](Docs/LOCALIZATION.md).

- Select a pony's portrait. Click the ground, an object or another pony to see your choices. Click the active pony's portrait in the centre of the menu to dismiss it without giving an order. Right-click and Esc also dismiss the menu. Try preparing pancakes at the icebox, sitting at the table, or turning on the radio and dancing. Click the action at the top to cancel it.
- In **Buy**, pick a category and a thumbnail. Rotate the held object with **<** or **>** (the comma and period keys). Hold left Shift to place more than one. Select an existing item to move it or use Delete to sell it. Beds are under Seating. Baths and toilets are under Plumbing.
- In **Build**, select **Walls**, then **Wall $20**. Drag across the ground to place a wall. Hold left Shift while dragging to enclose a room or left Ctrl to remove walls. The wall view cycles through **Cut**, **Full** and **Low**. Use **Full** to place a door or window with one clear tile on each side of the wall.
- In Live mode, use **Space** or **N** to switch ponies, **Enter** to center the view and **P** to pause or resume at the previous speed. My day follows the selected pony and shows the current activity, progress and tips when needs run low.
- Hold the right mouse button and drag to move the ground with the pointer. The wheel zooms around the pointer. The + and - buttons and keys use three zoom stops around the centre of the view, with the unavailable endpoint grayed out. At the edge of a lot the camera stops moving. The pointer switches from the system arrow to small action badges over the lot.
- Press **<** or **>** (comma or period) to rotate the view a quarter turn when no object is held. The arrow keys pan the camera.
- Use **Options > Quit lot** to return to the main menu. Choose **Save and return**, **Leave without saving** or **Cancel**. Use **Edit and leave** to change the property name and description before saving. The neighborhood's exit control asks for confirmation before closing the program.
- Drag a window edge to resize the game, or double-click its title bar to maximize or restore it. The controls adapt to both the height and width of the window.
- Under **Build**, select a thumbnail in **Terrain** or **Water**, then drag on clear ground. Hold Ctrl and drag to restore grass. Water blocks walking and furniture placement. The **Hand** tool returns to selecting and moving existing objects.
- Under **Build > Roof**, drag a rectangle from 2 by 2 to 32 by 32 tiles. Choose slate, clay or the lantern pavilion. Ctrl-click within a roof to remove it. Use the roof icon in the lower-left controls to look inside. **Home** and **End** step through the wall and roof views. **Build > Paint** includes four framed landscapes.
- Save with **Ctrl+S** or the **Save** button. On subsequent saves the previous version is kept as a sibling file with a `.bak` suffix. The Windows player stores homes under `SaveData/Property` beside the executable.
- Press M to toggle sound. The game synthesizes music for Buy, Build and the radio when those music collections are empty.

The 78 visible catalog objects, six floor finishes and ten wall finishes are defined under `Assets/Scripts/Briar`. Additional cooking and spill models use the IDs expected by the existing behavior scripts. The built-in shader is `Assets/Resources/BriarTint.shader`. Keep the preset IDs stable for save compatibility. Furniture and music loaded from external content retain priority.

The wall base uses the built-in Unity cube from revision `756bee5` with separate material slots for each side and the edges. The terrain fallback supplies grass when the assigned material has no texture. To use custom control art, turn off **Label Placeholder Controls** on the GameCanvas HUD Controller. The game supports one floor. Stairs and elevation changes are still unavailable.

The pictures in `Assets/Resources/OrchardArt` were generated locally with SD-Turbo, four steps and zero guidance. Orchard and Lilies use seeds 80124 and 56178 at 512 by 512. Glade and Vale use seeds 15333 and 9142 at 704 by 512.

### Life in the cottage

- Click the other pony in Live mode to start a conversation. Try a joke, a compliment or a disagreement. A falling out opens the option to apologize. Once both ponies count each other as friends, they can confide in one another. Each remembers their own side of the friendship. A busy pony can finish a task before talking.
- Ponies with low social needs can seek each other out. They can also read for fun or pick an apple when hungry. Furnishings, lighting and mess affect how pleasant the room feels. Hygiene now counts toward mood.
- Click a ripe apple tree and choose between eating an apple and selling the crop. Each tree produces one harvest a day at 6 AM. The first basket earns $30. Every three sales increase that pony's grower level, up to level five. This is a small source of household income. Market shifts and school commissions are described below.
- Choose the clock preview in the **House** panel to preview sunset, night and noon, then return to the clock. The preview leaves the simulation clock alone. Try placing a floor lamp beside the bed or lanterns along a path to see their reach.
- Existing saves can be opened directly. A pony without a recorded friendship or harvest history starts at neutral familiarity and grower level one. Press **Ctrl+S** to save changes.

The three button/key zoom stops preserve the lot's initial framing as the middle view and use factor-two spacing within the existing camera limits. That spacing is a rendering choice; the original manual specifies three levels and disabled endpoints, not Unity camera sizes. Pointer-centered wheel zoom keeps its existing smooth increments and limits.

### Original retail control layout

The control strip uses the original retail **The Sims (2000)** arrangement: a dark navy base, raised curved mode buttons at the lower left, the camera diamond, clock and speeds, household portraits, the five character panels and two columns of four thin needs bars. The fixed proportions scale uniformly with the window; extra widescreen space continues the plain blue background. The left shell stays present in Live, Buy, Build, Camera and Options. The former upper toolbar and broad text-button dashboard have been removed.

**F1** selects Live or collapses its character panel. **F2** selects Buy and toggles Function/Room sorting when already buying. **F3** selects Build, **F4** Camera and **F5** Options. **Z/X** change catalog pages; **+/-** zoom; **Home/End** raise/lower the wall view. **Space/N** select the next resident, **Enter** centers the selected resident, **P/~** pause and **1/2/3** choose speed. Save with **Ctrl+S**. **A** toggles anti-aliasing and **S** shadows. Options has independent **FX**, **Music** and **Vox** levels; master mute remains **M**. The second-floor control remains disabled because this fork supports one floor.

The five character panels are Mood, Personality, Relationships, Job and House. Clicking a need opens the original-style horizontal information strip above the controls, with relevant furnishing pictures, without issuing an order. Existing pony-specific activities remain available through their appropriate panels: **House > My day > Care** holds explicit help actions, Personality opens clothes and voice previews, Job opens learning, and House opens the kitchen, market and light/weather previews. The panels display the household's actual data.

In **F4 Camera**, choose a picture size and quality, position the frame over the world, and click to save a JPEG in **Pictures / Briar Cottage**. The frame stays clear of the controls, including the raised mode buttons. The filmstrip control is disabled because this fork does not yet include a photo album.

The layout and key assignments were checked against the original Windows manual (control panel and Live mode sections, Buy catalog page 78, Build catalog page 84) and the [retail reference card](https://archive.org/download/sims-manual/Sims_Reference.pdf). The [manual scan](https://manuals.plus/m/38f933b1d670db0ce5e14bd35ee1179420918823ee873fcb4e3808d82dcbbe34.pdf) and a [retail gameplay screenshot](https://4.bp.blogspot.com/-1yUTKkCrtvQ/WSDHdHknkfI/AAAAAAAAkKY/NyM74so_yRQBMa2VclVJ9CXil3-Mmbx6ACLcB/s1600/TheSims.jpg) are visual references. The implementation combines source-drawn retail geometry with the original Pony project's controls and does not bundle screenshots or game files from The Sims. The December 15 pass crosschecks the full base-game manual against the player-captured [base-game neighborhood and tutorial](https://thesimscompendium.blogspot.com/2014/02/the-sims-features-and-limitations-part-1.html). Prerelease screenshots with all mode buttons inside the rail are excluded as shipped-layout references. The filled information icons, portrait frames and button states under `Assets/Resources/ClassicHud` come from the same historical Pony revision used for the neighborhood controls. The flat teal historical shell is not used: the curved navy shell, inset clock/funds wells, camera diamond and muted lavender family panel are drawn in source to follow retail screenshots.

Doors remain visible at full height when the surrounding walls are lowered or cut away, as in the retail reference. Their complete visible geometry remains selectable, and the plain wall slab does not fill the passage. Windows keep their lower geometry and selection bounds when their wall is lowered. Raising a wall or picking up an opening restores the appropriate complete model. The built-in Orchard doorway is an open portal; it is not the original game's wooden door asset or an animated solid leaf.

### Neighborhood and queued actions

The circular family/bulldoze/exit controls, create/delete/move-in icon group and rounded family rows use the original project PNGs from commit `9cf29af631861edb2105079762225702c4139440`, under `Assets/Graphics/UI_Old/Neighborhood`. The text-free inset frame comes from `ec84a73b9d0cd6c6db49ec88f6f568adc5e1b7d4`, `Assets/Graphics/UI_New/CAP/Select_Household/Box_Households.png`. Their PNG bytes and import settings are restored in `Assets/Resources/NeighborhoodClassic`. These are original Pony adaptations of the retail controls. The screen arrangement follows the original Sims manual's neighborhood and family-selection pages; the scene uses this project's current houses and residents.

The opening screen follows the retail neighborhood arrangement: one fixed isometric map, the road loop, circular controls along the top and a six-row family selection screen. All seven existing property IDs and saves remain in place. The map now uses the base screenshot's isometric elevation, the river course through both road bridges, a divided entrance avenue, denser mixed woodland and natural grass for undeveloped land. Neighborhood grass and river rendering are isolated in `BriarNeighborhood.shader`. The original game has ten fixed lots; this project still has its seven actual addresses, so the complete neighborhood is not a byte-identical reproduction. The miniature houses use their saved floor, wall, roof and furnishing geometry; hovering removes the preview roof without changing the property. Preview geometry is centered within its address and its click target follows its projected bounds, including houses built far across a lot. Private preview meshes are released when leaving the neighborhood, and large floor plans use wide mesh indices. Browsing, selecting and canceling household creation do not write a save. Unplaced custom families can be deleted with a recovery backup. Evicting placed households, bulldozing occupied properties and web export remain unavailable.

The queued actions use compact square target pictures at the top left. The active action has a yellow outline, hovering reveals its description, and clicking still cancels that specific order. Furniture interactions use the actual catalog preview; social interactions use the other resident's portrait. Existing longer saved queues remain visible on additional rows.

### Voices and the garden

Choose **Personality > Voice** for a greeting from the selected pony. Switch with **Space** or **N** to preview another resident. The greeting also works while paused. An active conversation or bed sleep blocks the preview; choose Voice again after it finishes. **M** toggles the game's master sound. To hear a full exchange, use normal speed and choose **Tell a joke** on the other pony. Faster speeds use shorter reactions without speeding up playback.

Custom residents and market keepers retain their made-up-language banks. Sorrel, Clover and Lyric provide three resident voices; Pip, Marigold and Chime each have a separate market voice. Every voice has 48 synthesized takes across sixteen expressions, with three readings of each. Greetings, jokes, apologies, quiet exchanges, gathering, tasting, study and trade have their own phrases. For custom appearance zero, resident voices follow the pony kind: Pegasus, Earth pony and Unicorn respectively. The mouth follows the sound level of the current syllable, and speech bubbles highlight the active speaker. Pausing holds dialogue and resumes at the same position; fast game speeds use short reactions without changing vocal pitch. Hooves sound different on flooring and grass. Listen for paper, rustling leaves, bath splashes and a crackling fire. The House panel’s clock preview changes daytime birds to crickets at night.

The speech banks live in `Assets/Resources/BriarSpeech`. Their Unity import setting must remain **Decompress On Load** so the player can separate the takes and measure each one. Playback is offline; the game ships only compressed recordings, with no synthesis model or runtime inference. Each mono bank has 48 slots of 2 seconds at 24 kHz. The loader trims trailing silence and caches the speech envelopes. `Tools/make_briar_voices.py LOCAL_MODEL_ROOT` regenerates the banks from the pinned Kokoro ONNX model and original phoneme scripts; see [voice build and provenance](Tools/BRIAR_VOICES.md) for exact dependencies, model revision and validation. These are synthesized character-inspired voices, not recordings or voice clones of the show's actors. Environmental effects use procedural synthesis in `Soundscape.cs`.

Original-character appearance IDs one through six select separate private German recording banks under `Content/OriginalVoices/de` beside the player data. The local installation currently provides fourteen short source-recorded reactions: three Twilight, two Applejack, three Rainbow Dash, two Rarity, two Fluttershy and two Pinkie Pie. The manifest binds each excerpt to its character and action expression and verifies its SHA-256 before decoding mono PCM. Missing expressions stay silent; they never substitute a different character or the generic voice. The explicit Voice preview chooses an available neutral reaction. These are brief original recordings, not an unrestricted voice clone or a complete dialogue system. Source times, hashes and scene/transcript review are retained in the private pack; audio and private provenance are excluded from Git. See [local character voice installation](Tools/original_character_voices.md).

The meadow and stream shader uses world positions to carry grass variations and ripples across tile boundaries. Butterflies follow placed flower borders during the day. The trees, leaves, manes, tails and new interior details use shared meshes and keep existing furniture and save identifiers.

### Original skills and everyday objects

Press **K**, or open learning from the Job panel, to see the six original skills with ten points each. Training now uses the original object sources:

| Skill | Activity and object |
| --- | --- |
| Cooking | Study Cooking at a bookcase |
| Mechanical | Study Mechanical at a bookcase |
| Charisma | Practice Speech at a mirror |
| Body | Work Out on an exercise machine |
| Logic | Play or Join at the chess set |
| Creativity | Paint at an easel or Play the piano |

Recreational reading, dancing, conversations, gardening, shopping and ordinary cooking no longer award unrelated skill points. Bookcase prices do not change their learning rate. Continuous training yields to a queued order or critical needs. Existing earned XP and legacy records remain intact. The skill names and source mapping follow the original PC manual and Prima guide. Existing XP curves and animation timings are project tuning; they are not asserted to be extracted EA constants.

Chess is an actual persistent thirty-two-piece game. Place two reachable chairs on opposite sides and choose **Play** or **Join**. The board performs legal moves, captures, castling, en passant and promotion, and recognizes checkmate, stalemate and draws. Logic and Fun improve; a second player also supplies Social. The position, side to move and repetition history survive saves. Cancelling leaves the board in place and releases the chair.

Thirty original catalog objects have been added, including the piano, exercise bench, two televisions, computer, coffee and espresso machines, basketball hoop, pinball, bookcase, mirror, seating, kitchen appliances, bathroom fixtures, bed, lighting, plants, pictures, dresser, aquarium and trash can. Original names, prices, displayed ratings, placement and visual forms were compared with the PC guide and original sprite previews. They are source-created models. The sink fits a counter, the computer fits a table, and television and computer activities use nearby free chairs. Coffee affects Energy and Bladder. Basketball provides Fun without Body XP. TVs support joining, channels and turning off. Dirty dishes can be washed in a free sink, with reservation and cancellation checks.

Seven optional *Friendship Is Magic* objects add Pinkie Pie's party cannon, Rarity's sewing machine, Twilight's library lectern, a Carousel Boutique dress form, a Sweet Apple Acres apple barrel, the first Daring Do book and Fluttershy's bird choir. Their forms and episode associations are documented in [reference and fidelity notes](Docs/JUNIPER_FIDELITY.md). These are pony adaptations, not original Sims catalog entries. Cannon confetti, sewing, reading, wardrobe use, finite apple portions and refills, and bird care have functional actions.

The former school, exams, graduation and commission controls are removed from the default skills panel. Their serialized records and legacy action IDs remain readable for compatibility. Older optional schedules and existing saves are not silently erased.

### Living at Orchard Lane

In Live mode, click one of the eight needs to read its information. To queue care, choose **House > My day > Care** and the appropriate **Help** action. The pony looks for a reachable object or a free housemate. Hunger first considers available food and ripe fruit. If those are unavailable a trip to the icebox costs $10. Missing furniture prompts a suggestion. The camera controls stay on the left. Click the selected portrait to centre it, or right-click its portrait to follow the selected pony. Manual camera movement stops following.

**J** opens My day. Each pony earns one star per daily wish for a friendly conversation, a completed study or practice session, and tending a crop or harvesting fruit. Click an unfinished wish to queue an activity. Collect the reward before midnight. The first day pays $70 and consecutive days add $5 up to $90. Friday and weekend play use the same rules.

**Style** changes coat and mane colours and accessories. Older saves retain their optional temperament and its existing behavior. New family creation uses the original Neat, Outgoing, Active, Playful and Nice allocation: zero to ten points each and at most twenty-five in total. Unspent points are allowed. Personality affects relevant needs, activity preferences, social responses and skill learning; the direction follows the original guide while numerical rates remain documented project tuning. Profiles are copied per resident and saved independently. Existing households keep their preset, UUID and earned progress.

In Briar Cottage, the Natural preset pairs a honey coat with a straw mane for Sorrel and a pearl coat with an iris mane for Clover. The palette uses video samples from the German version of *Friendship Is Magic*, season one, episode one. These are measurements from decoded frames, so they may differ from studio paint values. Accent colours and hairstyles are specific to these residents. The ponies use flat fills in clear daylight, with coloured outlines and a darker band under each form. The house, trees and furniture keep their own lighting.

The **Character** row in Style offers Custom and the two original characters compatible with the resident's existing kind. The six explicit presets have separate manes, tails, iris colors and cutie marks based on retained *Friendship Is Magic* season-one episode-one frames: Twilight at 161 seconds, Applejack at 536, Rainbow Dash at 621, Rarity at 743, Fluttershy at 840 and Pinkie Pie at 1240. Applejack includes her hat and freckles; original presets omit the custom residents' invented scarf and clasp. The selected resident uses a green faceted plumbob. These models are procedural reconstructions from frames, not original production meshes.

`LifeRecord.biography` is optional free text with a 1,024-character limit; older records without it load as empty. The creator keeps each draft separate and cancellation writes no save.

`LifeRecord.appearance` is optional: zero is the unchanged custom/legacy identity; one through six are the original characters in the order above. In an existing household’s Style panel, selecting an appearance preserves the existing name, UUID, race, actions and relationships. In the new-family editor, an original-character preset initializes that character’s name and matching species; those names can then be edited. A new household preset chooses the matching race explicitly. Custom paint stays independent, and returning to Custom preserves the visible colors.

**Style > Mix colors** opens the palette. Choose an enabled colour channel, then select one of 21 measured colours. Original characters expose only the channels present on their actual model; custom residents retain Coat, Mane, Stripe and Scarf. The preview shows its sRGB hex value. The room lights and time of day affect the shade you see on the pony. **Reset color** restores the selected part. **Reset all colors** restores the whole preset. Choosing any preset also clears custom colours, while changing accessories keeps them. Click **Done** to return to Style and press **Ctrl+S** to save.

Choose **Buy > Garden** from the opening view or **Build > Garden**. Place a Kitchen box with a free space next to it. Sow berries, tomatoes or squash, water the soil and watch for flowers and fruit. Crops take 65, 90 or 125 game minutes after watering. A ripe crop can be eaten or sold once. With full free will, **Auto tend** lets a pony sow berries in empty boxes and water dry ones during the day. Harvesting remains a player choice. Rest beside a Song fountain, apple tree or hearth to improve comfort and fun.

Rain waters exposed planters. Rooms, flooring and roof footprints shelter them. **F6** cycles the rain preview, sunny preview and live forecast. A preview has no effect on crops or household time. **F8** hides the controls for photo mode. **F9** saves a PNG in Pictures / Briar Cottage. Press **Esc** or **F8** to return. Use **P** separately to freeze the action.

Carried dishes and mixing boards belong to the carrier. When an older save has two ponies assigned to the same plate, the second order ends on its next tick and the carrier can finish. No save edit is necessary. A pony with several urgent needs prioritises the bathroom, food and rest before leisure. Autonomous orders skip occupied objects and briefly defer failed approaches. Player orders and the free will settings retain priority.

### Lantern Market and the kitchen

In Live mode, choose **House > Market** to frame the three stalls along the south path. Click a visible shopkeeper or counter to open its actions. You can also click them directly from the lot without opening the market panel first. Changing stalls keeps the view in place. Choose **Chat with** and the vendor's name, then let time run until the pony arrives. Press **P** to resume a paused game. Each order sends the selected pony to an open tile at the counter. Leave the space in front of the shop clear. Click the panel's **X** button or press **Esc** to return the camera to its previous view. **Walk home** also queues a walk back to the cottage floor.

| Shopkeeper | Trade | Skill | Ingredient | Lunch | Extra benefit |
| --- | --- | --- | --- | --- | --- |
| Pip | Baker | Cooking | Berries | Berry tart | Fun |
| Marigold | Florist | Creativity | Squash | Squash soup | Comfort |
| Chime | Clockmaker | Mechanical | Tomatoes | Tomato pie | Energy |

Chat with each shopkeeper to improve your relationship. Friendship at 25 reduces ingredient prices. Close friendship at 55 adds $20 to lunch orders. A 20-minute workshop counts as practice for school. Each resident can complete one 50-minute market shift per day across all three shops, in addition to school commissions. Start a shift from 07:00 until just before 20:00. Each trade has separate promotions. Two shifts, skill level 2 and a bond of 15 qualify for partner. Five shifts, level 5 and a bond of 45 qualify for master. Each promotion adds $70 to future pay. A passing grade in the related subject adds $30.

**Auto shift** is optional. Choose one shop per resident. Full free will allows an idle pony with healthy needs to start work from 09:00 to 18:00. A player order can interrupt an automatic shift. Unfinished shifts do not pay or use the daily allowance. Shopping and delivering food always require a player order.

Press **U** to check the selected pony's basket. Buy an ingredient at its stall or pack a ripe crop from a kitchen box. A range turns one ingredient into two portions. A meal can be eaten, shared with an available housemate using both portions, or delivered for the daily lunch order. Each shopkeeper accepts one portion per resident per day. The hunger button uses packed meals when the pony has free hooves. A canceled order leaves its ingredients or servings available.

Existing saves start with empty baskets and no automatic job. The shops are outside the buildable plot and use the same clock as the household. Camera and weather previews do not affect opening hours or delivery limits.

### Daily routines

Press **T** or choose **My day > Routine** for the selected pony. Choose a favourite bed, decide when to sleep and wake, or take a 30-minute nap. Choosing a bed already preferred by the other resident transfers that preference. Schedules are optional. With full free will, residents try to follow the schedule, wake for urgent needs and brush their teeth during the first three hours of the morning. A player order can interrupt autonomous sleep. Give each bed space beside the pillow and keep the front of the shower clear.

The wardrobe opens Style when your pony reaches it. The basin offers brushing and washing. Watch the fish for fun, feed each tank once a day, or let a resident take care of feeding. Look under **Buy > Decoration** for the wardrobe and aquarium, **Plumbing** for the shower and basin, **Lighting** for the moon lamp and **Seating** for the Willow bed.

### Public design references

Briar Cottage builds on the public 2021 code. The team described the [later rewrite](https://theponies.org/3d-modeling-positions-open-june-2024-progress-update/) separately. These additions use original characters, models and tuning. The [gameplay overview](https://theponies.org/category/development/) informed household controls and needs. The team's notes on [changing light](https://theponies.org/a-teaser/), [relationships and skills](https://theponies.org/2025/10/) and [autonomous choices](https://theponies.org/a-small-update-for-spring-2026/) guided this pass. The conversation choices, orchard rewards and lighting previews are specific to this fork.

## Play Mode tests

The Juniper regression groups include `FamilyCreationTests`, `OriginalChessTests`, `OriginalSkillGameplayTests`, `ClassicActivitiesTests`, `LocalizationTests` and the countertop-cleanup/personality fixtures. They exercise independent one/eight-member family persistence, the Mane Six template, full-map creation, cancelled and raced purchases, legal chess reference positions, restored board state, occupied chairs, original skill mapping, coffee/recreation effects, live EN/DE switching, literal custom text and settings restoration. Private screenshot harnesses and machine-specific recordings remain outside the repository.

In a clean checkout, open **Window > General > Test Runner** and run the `ThePonies.Tests` assembly in Play Mode with graphics enabled. `WallOpeningTests` renders the actual low opening geometry, so do not pass `-nographics` for that fixture. The tests skip if lot zero already has a save.

- `LoadFirstLotAndWalk` loads the startup scene, clicks the first lot, checks the household, queues a move and verifies that the clock and character advance.
- The `WallOpeningTests` regressions cover all four doorway orientations, full-height door visibility and selection in Low/Cut/Full views, the clear central gap, the actual pickup/cancel path and low window panels.
- `WallBlocksFollowVisibilityAndDirection` places walls in both directions, checks their dimensions and material slots in both views, and removes them.
- `PublicControlsOpenTheWallTool` verifies the ground texture, clicks through the wall controls, cycles visibility and switches household members.
- `CottageContentAndLayoutSurviveSerialization` checks the models, occupied tiles, catalog, rotation, wall opening and JSON save data.
- `DiningChairAndKitchenAreReachable` seats a pony at the table and follows the trip to the icebox and stove until the pancakes are ready.
- `PointerUsesSystemArrowAndTransparentActionIcons` checks the default cursor and the alpha channel and hotspot of each custom cursor.
- `LandscapeToolsPreserveRoutesFundsAndSaveData` checks catalog controls, land and water editing, blocked paths, purchase costs, roof removal and save serialization.
- `OriginalShortcutsSelectResidentsAndPreserveClockSpeed` verifies Space/N selection, Enter centering, pause/resume, original wall keys and F5 opening Options without writing a save.
- `ConversationsAreMutualCancelableAndSaved` checks partner selection, cancellation, opinions, unlocks and serialized exchanges.
- `OrchardPaysOnceAndRegrowsAtSix` checks cancellation, payment, harvest records, the daily reset and eating an apple.
- `LightPreviewLeavesHouseholdTimeAlone` cycles the light control, checks local lights and confirms the clock stays paused.
- `NeedsGuideFreeWillAndMood` checks hygiene, radio use and room comfort.
- `SixSpeechBanksDecodeAndPreviewWithoutSpendingTime` checks all six banks, invalid bank IDs, different greeting takes, sample levels, playback pitch within 0.99 to 1.01 and paused time.
- `MarketKeepersUseThreeDistinctNaturalVoices` checks each keeper's actual trade dialogue and separate bank.
- `DialoguePausesAndResumesWithoutChangingVocalPitch` checks held playback, resume, fast clock, immediate cancellation while paused and a greeting without a game tick.
- `ConversationVoicesFollowTurnsAndCancel` checks turn taking and cancellation in a live conversation.
- `ClassicShellKeepsLegacyControlsHiddenInEveryMode` checks that the obsolete menu remains hidden and noninteractive while the classic shell and selected mode stay accessible.
- The empty-lot regression verifies that the same classic shell exposes Build and Options without a household, while Live remains disabled.
- `ClassicSoundOptionsSeparateEffectsMusicAndVoices` checks actual UI, music, environment and speech sources against the three independent channels without persisting test values.
- `OriginalSoundSlidersKeepFillAndHandleWithinTheirTracks` checks the real slider geometry at minimum, midpoint and maximum without saving preferences.
- `ClassicClockTracksTheActualTwelveHourOption` exercises the real Options checkbox and visible clock at afternoon, midnight and noon, then restores the original setting, preference and household time.
- `GardenAndSoundRespondToNight` checks ground and water materials, butterfly activity, crickets and fireplace levels.
- `EveryCourseHasAReachableStationAndDeskControls` checks the six original skill sources and sixty visible skill pips without exposing legacy school/work controls.
- `StudyAndPracticeSurviveQueueSaveAndCancellation` checks original continuous training, saved queue progress, cancellation and legacy record loading.
- `WeekdayLessonsRespectNeedsPlayerOrdersAndDailyLimit` checks the schedule and free-will limits.
- `CoachingRequiresAnExperiencedTeacherAndImprovesTheStudent` checks the level gap and both ponies' gains.
- `GraduationAndPromotionsRequireRealCreditsAndMutualFriends` checks grades, the level cap, payments, daily limits and rank requirements.
- `StudioToolsGiveFasterPracticeAndLowNeedsStopIt` exercises all six dedicated stations and resource release.
- `ClassicCharacterPanelsKeepNeedsInformationalAndActionsExplicit` verifies informational need clicks, wardrobe, learning, camera mode and explicit care commands.
- `NewLooksAndWishesAreIndividualAndPersisted` checks personality bonuses, appearance, streaks and save independence.
- `PlantWaterHarvestAndSellOnlyOnce` covers growth stages, cancellation, save restoration and consumption.
- `OnlyRealRainWatersExposedPlanters` checks rain timing, shelter and previews.
- `NewGardenCatalogAndRestImproveComfort` checks garden access and a fountain visit.
- `SavedCleanupRaceReleasesOnePonyAndDisposesThePlateOnce` recreates two cleanup orders for a single carried dish.
- `BreakfastCannotTakeTheLastCoinsTwice` checks the icebox against an insufficient household balance.

- The Lantern Market tests cover picking vendors from all four sides, obstructions, conversation rewards, a stationary camera while selecting stalls, blocking a counter, canceling a shift, promotions, shared money, older saves and reloading an outstanding lunch order.
- The kitchen tests cover packing produce, resuming a recipe, hunger relief and sharing a meal with another pony.

- The home tests cover room and door access, household creation, separate schedules, sleep across midnight, naps, player overrides, washroom exits and daily feeding.
- Save tests switch between German, French and English number formats and exercise a previously corrupted meal. Decimal values in save data always use a point.

- Camera and menu tests cover screen alignment across rotations and zooms, short and 4K windows, portrait cancellation, screen edges, duplicate clicks, original angle-bracket rotation, canceling a return and leaving for the main menu without writing a save.

# License
Upon agreement of all the former programmers who could be contacted, the project's codebase is provided under the GNU General Public License v3.0.

Please keep in mind that the following parts are **NOT** part of the codebase, and therefore may have different licenses:
- Non-code changes in commits done before this license was added
- Plugins (GLTF, Discord, etc.)
- Fonts
