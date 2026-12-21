# Arniel's Seat

**Restore Arniel's drink marker to the position chosen for the combined College interior.** This AI-generated Synthesis patcher forwards one compatibility placement authored by Czasior and Janquel. It can help if another override returned the marker to AI Overhaul's original spot, or if you want this one placement without enabling all the optional patch's changes. [JK's College of Winterhold combo patches](https://www.nexusmods.com/skyrimspecialedition/mods/67820)

## Requirements

Enable AI Overhaul SSE and the full set of masters required by the author's optional JK's College of Winterhold, Immersive College of Winterhold and AI Overhaul compatibility ESP. Deploy `JKs CoW - ICOW - AI Overhaul Patch.esp` from combo patches version 2.10.2, file 680926, in your Data directory. It can be disabled as a plugin and still serve as a read-only source. Its expected SHA-256 is `26abfe3a16d1aa9e18f948a487c37c7e717fdb61b799b30b1652882773e3bc65`. Its authored location and coordinates are read from that file. This repository supplies no copy of the ESP or its coordinate data. [Official combo patch files](https://www.nexusmods.com/skyrimspecialedition/mods/67820?tab=files) · [AI Overhaul SSE](https://www.nexusmods.com/skyrimspecialedition/mods/21654)

### Reference files

- [JK’s College of Winterhold 1.1](https://www.nexusmods.com/skyrimspecialedition/mods/65676?tab=files&file_id=391698)
- [Immersive College of Winterhold 6.2](https://www.nexusmods.com/skyrimspecialedition/mods/17004?tab=files&file_id=173454)
- [AI Overhaul AE 1.8.7](https://www.nexusmods.com/skyrimspecialedition/mods/21654?tab=files&file_id=631256)
- [College compatibility patches 2.10.2](https://www.nexusmods.com/skyrimspecialedition/mods/67820?tab=files&file_id=680926)

## Use

1. In xEdit check persistent reference `21705B:AI Overhaul.esp` under CELL `01380F:Skyrim.esm`. If the official compatibility placement already wins, this patcher makes no change.
2. Add the repository by Git URL in a Skyrim SE Synthesis group. Choose `ArnielsSeat/ArnielsSeat.csproj` or open `ArnielsSeat.sln` locally. Its historical registry classification is **Exclude**. Put it after other operations that affect this marker.
3. Run on a staging profile. Check the marker's position, rotation and location reference `01EB74:Skyrim.esm` in xEdit. The marker keeps its existing base, owner, flags and other fields. Verify that the winning cell header and unrelated children still come from the expected mods.
4. At the College, observe Arniel's routine around the affected furniture. Marker coordinates alone cannot establish that his AI chooses this idle or that a particular furniture layout has sufficient clearance.

The patcher stops for a deleted or moved marker, a conflicting placement, wrong base or ownership, incorrect parent or location, different author plugin, or a missing master. The official optional plugin has broader scope. If you want its other changes, follow the authors' installation instructions.

## Build and verification

Build `ArnielsSeat.sln` with the .NET 9 SDK. The source pins Synthesis 0.35.5 and Mutagen Skyrim 0.53.1. Release compilation and help passed. An isolated Synthesis state opened the actual AI Overhaul and official optional ESP read-only. With the optional ESP disabled, it forwarded only the marker into an empty group, preserved a later winning cell header, passed a second run, and rejected a different marker placement. NPC behavior in game still needs testing.

## Contributors

- [ShadowPandah](https://github.com/ShadowPandah) chose the compatibility goals and maintains this project.
- [OpenAI Codex](https://github.com/codex) contributed the AI-generated implementation, documentation and checks.

The linked mods and upstream tools belong to their respective authors.
