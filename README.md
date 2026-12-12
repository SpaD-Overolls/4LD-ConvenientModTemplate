# Convenient Mod Template for Frickbear's 3
**Convenient Mod Template** (CMT) is a modding framework designed for making Frickbear's 3 mods. It uses [UMP](https://github.com/nhaar/UMP/tree/main) and a few custom scripts to apply all of your changes onto a clean data.win file, automating the import process, as well as making porting across versions much simpler.

Originally designed for use with [DataLib](https://gamebanana.com/wips/106061), it seemed to be useful enough on its own.

At the moment, it's intended for use with Undertale Mod Tool, however in the future it will be ported to G3M, making it possible to release the mods in their script form.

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
3) Run ``build_for_*.csx`` and save.

``build_for_release.csx`` modifies external audio groups, so you should use that version carefully!
