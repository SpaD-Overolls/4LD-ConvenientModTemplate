# Convenient Mod Template for Frickbear's 3
**Convenient Mod Template** (CMT) is a modding framework designed for making Frickbear's 3 mods. It uses [UMP](https://github.com/nhaar/UMP/tree/main) and a few custom scripts to apply all of your changes onto a clean data.win file, automating the import process, as well as making porting across versions much simpler.

Originally designed for use with [DataLib](https://gamebanana.com/wips/106061), it seemed to be useful enough on its own.

It supports exporting to G3M mod format, which allows for the mod to be applied by the G3M mod loader on launch, ensuring maximum mod compatibility.

# How to use

CMT uses [UMP](https://github.com/nhaar/UMP/tree/main) for code, so you should read [UMP guide](https://github.com/nhaar/UMP/blob/main/guide/guide.md#the-files) first.

CMT's UMP uses ``code/`` as its code folder.

# Additions to UMP:
- script prefixes:
  - unprefixed code is assumed to be new objects and is automatically prefixed with "o".
  - prefix "o" automatically resolves into object scripts (e.g. ``oFreddy_Create_0.gml`` -> ``gml_Object_oFreddy_Create_0.gml``).
  - prefix "a" automatically resolves into object scripts and parents the object to ``oAnimatronicParent`` (e.g. ``aFreddy_Create_0.gml`` -> ``gml_Object_oFreddy_Create_0.gml`` + assigned as animatronic).
  - prefix "vent" automatically resolves into object scripts and parents the object to ``oVentParent``.
  - prefix "mg" automatically resolves into object scripts and parents the object to ``oMinigameParent``.
- [DataLib-only] automatic DL data injection.
- [DataLib-only] automatic DL mod key prefixing (e.g. ``aFreddy`` -> ``oMODKEYFreddy``).

# Sprite Import
CMT automatically imports sprites from the ``/assets/Sprites/`` folder, if one is preset.

By default CMT's Sprite folder is laid out in accordance to the game's texture groups, however CMT's import script does not support creation of new texture group files at the moment (and likely wont for a long time, as this a very niche feature).

CMT's sprite import automatically adjust the sprites for use as textures if they have ``MazeTex``, ``MazeDecor`` or ``TitleTex`` in their filenames, preventing visual bugs.

Additionally, all unprefixed filenames get automatically prefixed based on where they are (i.e. "ConceptArt" becomes ``CA_*``, "Renders" become ``FB_*``, etc.).

[DataLib-only] all unprefixed filenames get automatically prefixed with mod key (e.g. ``Foxy`` -> ``sMODKEY_Foxy``)

## Sprite Origins and origins.json

To configure sprite origins, you can write a dictionary in ``origins.json`` with sprite names (either filenames without extensions or final in-game asset names work) as keys and either one of the keywords or a two element [x, y] array as the value.

```
{
  "sMyAnimatronicSprite": "topmiddle",
  "MyAnimatronicSprite": [0, 12]
}
```

Supported keywords: ``topleft``, ``topcenter``, ``topmiddle``, ``topright``, ``middleleft``, ``centerleft``, ``center``, ``middle``, ``middleright``, ``centerright``, ``bottomleft``, ``bottomcenter``, ``bottommiddle``, ``bottomright``. Unsupported keywords resolve into ``topleft``.

CMT checks for instances of ``origins.json`` within ``/assets/Sprites/`` and any of its subfolders (multiple are allowed; they're combined into one dictionary).

CMT automatically adjusts any sprites named ``Tile_`` to have their origin in the topleft and ``Jumpscare_`` to have their origin centered, unless configured otherwise within ``origins.json``.

# Audio Import
CMT automatically imports sprites from the ``/assets/Audio/`` folder, if one is preset.

By default CMT's Sprite folder is laid out in accordance to the game's audio groups, and has the ability to automatically edit the audiogroup files when you build for release.

Additionally, all unprefixed filenames get automatically prefixed based on where they are (i.e. "SoundEffects" become ``sfx*``, all voicelines become ``voc_*``) + all filenames in the ``Voicelines_Deathcoin`` folder get appended with ``_Deathcoin`` if the filename doesn't already include it.

[DataLib-only] all unprefixed filenames get automatically prefixed with mod key (e.g. ``Foxy`` -> ``voc_MODKEY_Foxy``)

## Subtitle Injection
**CMT has the ability to automatically inject subtitles for imported audio files**, given subtitle files are provided:
- Subtitle files have to be structured the same way SubtitleFetcher expects them (e.g. ``[ ["*LAUGHTER*", 0] ]``)
- Subtitle files have to have the same name as their corresponding audio file.
- Subtitle files have to be ``.txt``.

# DataLib integration
As DataLib is still unreleased, DataLib integration will remain undocumented for now.

# How to build
1) Open ``data.win`` in Undertale Mod Tool.
2) Go to Scripts -> Run other script...
3) Run ``build.csx``.

``install.csx`` modifies external audio groups, so you should use that version carefully!

# G3M support (CMT-G3M)

``compile_mod.csx`` generates a version of your mod designed for use in G3M (CMT-G3M mods). CMT uses ``mod_config.json`` in its folder if one is present; otherwise it generates one automatically. (Similarly, it expects the icon to be in the folder as well, using the config name if it provides one, or ``icon.png``)

The resulting G3M version is applied to the game in a way very similar to running ``install.csx``, which means the players are able to easily stack multiple CMT-G3M mods with much more flexibility than other formats (such as data.win fusion, or even .g3mpatch application) while also making the mod itself version-agnostic (CMT-G3M mods can be installed on any version as long as their changes can be successfully applied)

**IMPORTANT**: CMT-G3M mods have to be configured as **separate steps** within G3M, as having them within the same step as other mods completely negates all benefits the format has over other mod formats.
