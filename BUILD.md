# Build Nightwatch

Install the .NET 10 SDK and use your own RimWorld 1.7 game directory. Keep the game closed during a build if the working folder is linked to your installation. The project references the game's assemblies in place.

Run from the extracted project root in PowerShell.

```powershell
./Build.ps1
# Or choose a different Steam library
./Build.ps1 -RimWorldDir 'D:\SteamLibrary\steamapps\common\RimWorld'
```

The script rebuilds the release DLL, runs the checks and writes the mod and source archives to **Dist**. The installable directory is **Nightwatch**. See [player instructions](Nightwatch/README.md) and [test results](Nightwatch/TESTING.md).

The checked-in PNG files are ready to use. To regenerate the original vector sprites and browser cover, install Node.js and `@resvg/resvg-js@2.6.2` locally and run `node Source/Artwork.cjs` and `node Source/Cover.cjs` from this directory. Use `node Source/Artwork.cjs --fortress` for only the fortress sprites. The cover uses `Source/MaraCover.png`, Impact and Consolas.

The storyteller selector uses `MaraLarge.png` for the 580 × 620 panel and `MaraTiny.png` for the 114 × 122 face crop. Keep the transparent left margin on the large portrait so the text and controls stay clear.

`Source/Artwork.cjs` also runs `Source/MutantArt.cjs` to draw the mutants, legacy animal figures and generic Stray. Run `node Source/Bestiary.cjs` to regenerate Animals.xml, the 460 species sprites and both animal preview sheets. Add `--preview` to refresh just the sheets. Edit the species list in Bestiary.cjs and the drawing routines in AnimalArt.cjs. The release checks compare the mappings with animal definitions in the installed game data.

## Developer-only game probes

Use `-nw-fort` with the disposable quicktest setup below. The test runs actual colonist jobs and uses a charged battery to measure the draw of a linked entrance. It simulates outages, saves to FortressTest, then reloads and checks group and shutter state. Add `-nw-reverse` for the other research order or `-nw-siege` for 100 undead after reload. A separate `-nw-fort -nw-old` run expects an older disposable Nightwatch test save named OldGate.rws with a steel security door. It checks legacy defaults and refits that door.

Use `-nw-injuries` to test resisted and successful bites, including lethal hits, and reload injured animal zombies. The animal probe also compares each active species' body parts with its zombie anatomy. The XML patch in `Source/Remains.cs` creates body variants from the loaded game definitions.

Use `-nw-traits` to check animal damage, armor, venom, infection and explosive deaths after a save and reload. Enabling Biotech adds a toxalope test. The species adjustments are in `Source/AnimalTraits.cs` and `Source/Rules.cs`.

Use `-nw-animals` to test the loaded official animal races, six infected corpses, every zombie kind and an unknown species ID. You can enable official expansions in the disposable profile for this probe. For inactive expansions it spawns the zombie kinds directly.

Use `-nw-mutants` for the mutation, infection, serum, delayed blast and reload checks. A separate `-nw-herd` run uses an enclosed pen to test autonomous bites, advances fever and reanimation timers, then introduces fresh livestock after the original hunter is removed. Both use the test build and isolated profile described below.

`Source/Probe.cs` is guarded by `NW_TEST`. A developer build with `dotnet build Source -c Release -p:DefineConstants=NW_TEST` replaces the working DLL. Use a disposable game profile under a directory named `.work` with only Core and Nightwatch enabled. The harness requires both `-quicktest` and `-nw-verify` and a save path containing `.work`. Use the game's `-savedatafolder` argument to isolate the profile. It creates test pawns, changes time, can save to NightwatchProbe and shuts down the game. Never point it at a real colony.

Use `-Headless -NoCrashDialog` with those flags. Add `-nw-cycle` to step through the schedule and disease deadlines, or `-nw-day` to test shelter and corpse exposure. Use `-nw-raid` to save and reload a grouped wave, check an injured headless colonist with a bionic arm, compare damage at two wealth levels and force the blocked-corner fallback. A separate run with `-nw-sites -nw-travel -nw-reload` exercises ruins, the serum quest, burial, caravans and serialization. Look for NWTEST lines in Player.log. The probe can shorten deadlines and skips whole parts of the day to isolate specific behaviors. Rebuild with **Build.ps1** before playing or distributing.
