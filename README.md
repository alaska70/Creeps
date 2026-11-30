# Creeps for Windows x64

Run Creeps.exe on Windows 10 or 11. The game includes its own UI renderer, native game engine, and sound samples. It works offline. The host loads the game screen, styles and artwork directly from the executable. On first launch it unpacks audio samples and native libraries under the current user's Local AppData/Creeps folder. Later launches verify and reuse those files. Music and effects preferences are stored in settings.ini.

After victory or defeat, Review Final Map lets you inspect your completed maze; Review Heat Map displays actual on-board creep deaths per subsquare. The grid is white on black, with only cells containing kills colored from blue toward red according to their relative kill counts. The board's most lethal cells are red. Both reviews can return to the results screen without changing the completed game. Counts reset on a new game; escapes and Spawner splits are not deaths.

## Build

On Linux x64, install the bflat 8.0.2 compiler (including its libc++/libc++abi dependencies), Zig 0.15.2, and Python 3. Set BFLAT and ZIG to their executable paths, then run:

    python3 build.py

The output is build/Creeps.exe. The included asset folder is ready to build. No .NET, web browser, network, compiler, or development kit is required on the player's machine.

For an interface-only rebuild, set CREEPS_PREBUILT_ENGINE to the path of a previously compiled engine.dll from the identical simulation source. The ordinary build compiles the engine from source.

## Implementation

The simulation source reference is Creeps web commit 247e93f52d97b2d517dc8e846c8c73c8cc410965. World.cs and GameMode.cs retain its simulation. Snapshot objects use explicit field names for native compilation. Wire.cs exposes the game's layout, tick and action calls to the native host. The interface in app/game.htm uses the reference game's drawing paths, input handling and menus with adaptations for the bundled Sciter desktop renderer, including the New Game layout and stationary-pointer hotkey preview updates. The music, defeat voice and combat effects were recorded from the web version's synthesis functions as 44.1 kHz mono PCM. The Windows host mixes them through waveOut. The oak texture was rasterized by the reference renderer. Third-party notices are included in licenses/ThirdParty.txt.
