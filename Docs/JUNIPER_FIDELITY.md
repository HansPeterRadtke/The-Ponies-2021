# Juniper: Sims 1 reference and implementation notes

This pass targets the original Windows **The Sims (2000)**. Sims 2 and the console editions are not the baseline. It extends the existing Iris control layout and preserves established object GUIDs, household identities and property geometry. The game remains a Unity implementation with reconstructed art and project-specific timing; it is not the original EA executable or a complete reimplementation of every original system.

## Reference set

- Original Windows [manual](https://archive.org/download/sims-manual/Sims_Manual.pdf) and [reference card](https://archive.org/download/sims-manual/Sims_Reference.pdf): family creation, six skills, eight needs, modes, controls and build/buy conventions.
- Mark Cohen, **Prima's Official Strategy Guide**, [PC guide scan](https://www.bestoldgames.net/download/games/sims/sims-win-guide.pdf): personality chapters, skills, Buy catalog, prices and advertised ratings. The base catalog was distinguished from later/download entries. The source copy is the 2001 guide covering the original PC game; this is not the PS2 guide.
- [Sims Archives: The Sims](https://www.simsarchives.com/games/the-sims/?lang=en) and individual original-object pages: source sprites and original English/German catalog headings. Its full index includes downloads and non-catalog entries, so its 321 rows are not presented as the base game's purchasable-object count.
- *Friendship Is Magic*, German season-one episode-one retained frames: six character palettes, silhouettes and identifying features. These are frame measurements, not a claim to studio production-model files.
- *Suited for Success*, season one episode fourteen, [complete transcript](https://transcripts.foreverdreaming.org/viewtopic.php?t=51814): Rarity's dressmaking; the red/blue sewing machine was also compared with the episode frame reproduced in [Equestria Daily](https://www.equestriadaily.com/2018/09/editorial-art-of-designer.html).
- *Sweet and Elite*, season two episode nine, [complete transcript](https://transcripts.foreverdreaming.org/viewtopic.php?t=63915): Pinkie Pie's party cannon and party decorations. Blue barrel, pink floral wheels and confetti were crosschecked with [official licensed illustration](https://secretlair.wizards.com/us/es/product/866433/ponies-the-galloping-2-extra-life-2023); that illustration is explicitly a later licensed depiction, not an episode screenshot.
- *Read It and Weep*, season two episode sixteen, [complete transcript](https://www.springfieldspringfield.co.uk/view_episode_scripts.php?episode=s02e16&tv-show=my-little-pony-friendship-is-magic): the first Daring Do book, recreational reading and Rainbow Dash. Its green cover, white banner and adventurer illustration were compared with an [actual episode frame](https://mlprw.thegerf.net/wp-content/uploads/mlp_riaw01-e1433546713915.png).
- *The Ticket Master*, season one episode three, [actual boutique frame](https://cdn.twibooru.org/img/2021/5/11/2454423/medium.png): the white four-legged pony mannequin, blue support, blue/purple outfit and pink/yellow floral platform.

Research images, guides, transcripts and comparison sheets are private project evidence, not packaged game assets. A failed or access-restricted source was not treated as inspected. Reading transcripts is not described as having watched full videos. The original conversation's captured human dialogue was fully reviewed; a separate recovery process retains the large technical trace audit and its limitations.

## Families and characters

The six original presets already existed as separate reconstructed appearances in Iris. Juniper exposes them in independent, persistent one-to-eight-resident families. A ready-made Mane Six family has stable identities, while **Use Mane Six** creates fresh editable copies. Names and biographies are separate from appearance. The creator does not write property saves until a move-in purchase is confirmed. It remains available when the neighborhood is full.

New residents allocate up to twenty-five points across Neat, Outgoing, Active, Playful and Nice, with zero to ten in each. Unspent points are valid. Behavioral direction follows the original personality description: relevant need demand, recreation preferences, social response and Body/Charisma/Creativity learning. Numeric multipliers remain project tuning. Existing temperament-only saves retain their old behavior. A schema version marker prevents Unity's inline null serialization from accidentally converting old residents into all-zero new personalities.

## Skills and activities

| Original skill | Implemented primary source |
| --- | --- |
| Cooking | Study Cooking at a bookcase |
| Mechanical | Study Mechanical at a bookcase |
| Charisma | Practice Speech at a mirror |
| Body | Work Out on an exercise machine |
| Logic | Play/Join at a chess set with opposite chairs |
| Creativity | Paint at an easel or Play the piano |

More expensive bookcases do not increase learning speed. Recreational reading, dancing, general conversation, gardening, shopping and ordinary cooking do not award unrelated skill XP. Old XP and serialized coursework are preserved; the default Skills panel no longer exposes the invented school/exam/commission tabs. Existing optional legacy schedules remain readable.

Chess maintains thirty-two pieces and legal move state, including castling, en passant, four promotion choices, mate and draw conditions. The board position, side to move and repetition history persist. Two players use opposite reachable seats. Logic/Fun and paired Social are supplied while playing; cancellation releases reservations without resetting the board. The visual board animates moves rather than presenting a puzzle or logic quiz.

Television and computer use seat reservations. TV supports joining, channels and off. Coffee and espresso affect Energy and Bladder. Basketball supplies Fun without Body XP. The piano produces locally synthesized notes, responds to Creativity and follows the Effects volume. New lamps emit actual local light, including the bottle lamp when placed on a surface. A countertop sink supports hands and dish washing, using its supporting counter for access and preserving carried dishes when the sink is occupied.

## Original catalog expansion

Thirty objects are added at stable IDs 42–71. The two existing chess/easel entries now use their original names and prices. Seven separate pony entries occupy IDs 100–106. Together with the previous forty-one entries, the visible catalog contains seventy-eight objects. Hidden cooking/spill IDs are unchanged.

| Object | Price | Category |
| --- | ---: | --- |
| Chimeway & Daughters Piano | §3500 | Misc |
| "Exerto" Benchpress Exercise Machine | §700 | Misc |
| Monochrome TV | §85 | Electronics |
| Moneywell Computer | §999 | Electronics |
| Mr. Regular-Joe Coffee | §85 | Appliances |
| Trottco 27" Color Television B94U | §500 | Electronics |
| Gagmia Simore Espresso Machine | §450 | Appliances |
| SuperDoop Basketball Hoop | §650 | Misc |
| "See Me, Feel Me" Pinball Machine | §1800 | Electronics |
| Cheap Pine Bookcase | §250 | Misc |
| Narcisco Floor Mirror | §150 | Misc |
| Werkbunnst All-Purpose Chair | §80 | Seating |
| NuMica Folding Card Table | §95 | Surfaces |
| Contempto Couch | §200 | Seating |
| NuMica Kitchen Counter | §150 | Surfaces |
| Llamark Refrigerator | §600 | Appliances |
| Dialectric Free Standing Range | §400 | Appliances |
| Hydronomic Kitchen Sink | §250 | Plumbing |
| Hygeia-O-Matic Toilet | §300 | Plumbing |
| Spartan Special | §300 | Seating |
| Justa Bathtub | §800 | Plumbing |
| Halogen Heaven Lamp by Contempto | §50 | Lighting |
| Bottle Lamp | §25 | Lighting |
| African Violet | §30 | Decoration |
| Spider Plant | §35 | Decoration |
| Rubber Tree Plant | §120 | Decoration |
| Watercolor by J.M.E. | §75 | Decoration |
| Pinegulcher Dresser | §250 | Misc |
| Poseidon's Adventure Aquarium | §200 | Misc |
| Trash Can | §30 | Misc |

The visual comparison corrected the red tubular steel chair, cyan speckled table/counter, striped green couch, separate computer tower and joystick, floor-standing televisions, copper lever espresso machine, turquoise refrigerator, countertop sink, wooden toilet lid, brown bedspread, red bottle lamp, tall six-sided aquarium, three floral pictures and open rectangular trash can. Original sprites remain references; these are source-built meshes. The purchase prices and displayed ratings follow the original catalog. Not every original appliance-quality, depreciation or failure constant is reproduced by the current simulation.

## Pony objects

| Object | Episode association | Playable behavior |
| --- | --- | --- |
| Pinkie Pie's Party Cannon | Sweet and Elite | Confetti and nearby social/fun celebration |
| Rarity's Sewing Machine | Suited for Success; The Cutie Mark Chronicles | Sewing practice, Creativity and animated handwheel |
| Twilight's Library Lectern | Friendship Is Magic, part one | Recreational reading; Cooking/Mechanical study |
| Carousel Boutique Dress Form | The Ticket Master | Outfit/appearance access at the pony mannequin |
| Sweet Apple Acres Apple Barrel | Friendship Is Magic, part one | Eight portions, hunger relief, explicit paid refill |
| Daring Do and the Quest for the Sapphire Stone | Read It and Weep | Recreational reading, no unrelated skill gain |
| Fluttershy's Bird Choir | Friendship Is Magic, part one | Bird listening and seed feeding |

These catalog prices and functional adaptations are additions for this fork, not claimed original Sims entries or canonical episode economics. Sewing is practice, not a completed garment-crafting system. The barrel's finite stock and refill price are visible and persisted. Existing pony-specific markets, routines and garden activities remain available without being rebranded as Sims 1 mechanics.

## Localization and validation

English and German share stable IDs and save formats. The selector persists and updates open UI. User-entered family names, pony names and biographies remain literal. Verified original German object headings are recorded in the localization documentation; new pony-specific text is a translation. The private short original-character voice pack is still the existing German recording pack; the language selector does not claim a full bilingual voice cast.

Automated fixtures cover family persistence/purchase races, legal chess reference positions and saved state, original skill mapping, chair reservations, critical-needs cancellation, countertop cleanup, personality round trips and language changes. The private standalone probe captures the actual Windows player and writes checks/screenshots only under its own isolated directory. The final execution results are recorded in the release evidence after testing, rather than asserted here in advance.

## Remaining boundaries

The fork still has one floor and seven actual neighborhood addresses. Stairs/elevation, the complete original career/service/event roster, every original catalog object, aging/child-generation systems and all original interaction animations are not fully implemented. Character creation currently uses the implemented adult female pony forms, including the Mane Six, with existing species/color/accessory combinations. The interface and added systems aim at the original PC game, but these remaining boundaries prevent calling the whole game identical to Sims 1.
