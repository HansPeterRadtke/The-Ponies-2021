# English and German

The language choice appears in the neighborhood and in Options > Play options. English is the default. The `PoniesLanguage` preference stores `en` or `de`; the language changes immediately and survives a restart. No operating-system language inference is performed.

## Display boundary

`Briar.Loc` translates presentation only. Action identifiers and their stored English names, object GUIDs, save IDs, player-entered pony/family/property names, addresses, and biographies remain unchanged. `Loc.Culture` controls display formatting without assigning `CurrentCulture` or changing save serialization.

New runtime labels use `LocalizedText`, a `UnityEngine.UI.Text` subclass that retains the English source. Existing prefab references use an explicitly attached `LocalizedBinding`. There is no global text scan. Hidden panels refresh when re-enabled.

Use `Loc.Apply(label, english)` for a source caption, `Loc.ApplyFormat(label, englishFormat, args)` for a formatted caption, and `Loc.Literal(label, value)` for user text. Format arguments are literal unless explicitly wrapped in `Loc.Term`. For example:

```csharp
Loc.ApplyFormat(label, "{0}   /   {1}", pony.ponyName, Loc.Term("Cooking"));
```

A pony named `Cooking` stays `Cooking`; the skill becomes `Kochen`. A fresh `.text = english` assignment on `LocalizedText` exits literal mode. Passing an already translated value into a source-bound label loses the original key, so prefer the APIs above. If a complex description is assembled deliberately in the current language, render it with `Loc.Literal` and rebuild it on `Loc.Changed`.

Explicit legacy presentation templates localize existing queue/status strings. Their name positions remain literal. Unknown external/mod labels fall back to their exact English source; missing source keys containing letters can be inspected with `Loc.MissingTranslations` and reset with `Loc.ClearMissingTranslations`.

The word `Study` has two contexts. Its action label is `Lernen`; `Loc.Term("Study", "room")` selects the room category `Arbeitszimmer`.

## Catalog provenance and wording

The catalog name table in `Loc.German.Objects.cs` uses German retail object names from the corresponding SimsArchives language records, retrieved 2026-12-15. Object IDs are 11, 13, 22, 33, 65, 93, 96, 103, 110, 128, 171, 186, 195, 197, 213, 220, 248, 249, 254, 258, 265, 266, 275, 291, 313, 352, 353, 362, 391, 397, 416 and 417. The record URL is `https://www.simsarchives.com/objects/{id}/?lang=de`.

Examples are **Steinweg & Töchter-Klavier**, **Schalk Matt-Schachspiel**, **Faltstaffelei "Dimanche"**, **Weniggeld-Computer**, **Eisbär-Kühlschrank** and **Halogen-Stehlampe Contempto**. Original catalog descriptions are not reproduced; the shorter gameplay descriptions are newly authored and translated. The added pony-prop names and descriptions are authored translations, not a claim that every term or the Daring Do book title matches a verified German episode transcript. Character and place names are preserved.

The six skill labels are **Kochen, Mechanik, Charisma, Körper, Logik, Kreativität**. Their original learning activities were checked against the first game's manual/catalog research and GameStar's contemporary March 2000 review: https://www.gamestar.de/artikel/die-sims-der-alltag-wird-zum-sucht-spiel,1330097,seite2.html . The remaining interface/help translations are authored German, not a claim that every phrase was extracted verbatim from the original German game.

## Verification

`Assets/Tests/LocalizationTests.cs` verifies active and hidden label switching, existing prefab bindings, repeated English/German reversal, names matching localization keys, multiline biographies and braces, persistent preference reload, unchanged serialization culture, original skill/catalog labels, dynamic action/status templates, the actual Options buttons driving live need labels, and five-trait creation controls with a 25-point cap, unspent points, zero values and cancel restoration.

For visual review, open the family bin and character editor in both languages, then open a household and switch Options > Play options between English and Deutsch. Inspect need help, relationship details with custom names, the six-skill panel, buy/build tooltips and object descriptions, a queued action, kitchen/market/routine panels, and save/confirmation dialogs. Text fitting remains within the existing interface geometry; long translated labels may use a smaller font within the configured range.
