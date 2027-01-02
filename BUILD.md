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

Run `node Source/LimbArt.cjs` with the same resvg dependency to regenerate the artwork in `Nightwatch/1.7/Textures/Nightwatch/Parts`. The renderer uses the eyes, neck and wound details. The older limb and sleeve sprites are unused. The game supplies the pawn's own head, hair, torso and worn apparel graphics at runtime.

## Developer-only game probes

Use `-nw-update` for the failed clinic search and retry, saved equipment, a husky carrying the last colonist at local dawn, partial shutter orders and all three bosses at the cap. Use `-nw-ops -nw-display` to inspect saved evacuation outcomes, breach locations and Watch at 1366 × 768.

Use `-nw-signal` for Final Transmission. It generates a military base, activates the radio through a colonist job, reloads three times and checks the wave, cache, diversion, blocked approaches, destruction and departure. Add `-nw-live` for a timed undefended approach. Add `-nw-party` to that live test for five colonists, `-nw-night` for darkness or `-nw-display` without headless mode to capture the radio. Run `node Source/RadioArt.cjs` to regenerate the transmitter sprite with resvg.

Use `-nw-calendar -nw-low` for the accelerated 40-limit campaign. Use `-nw-weeks -nw-full` for 25,000 ticks per horde on nights 7, 14 and 21. Add `-nw-noisy` for a map-wide signal every 600 ticks. The hearing probe compares the previous heap with the release sound field, including every cell cost. The scale probe logs the slowest tick, collection counts, allocations, jobs, removals, hearing, hunting and map time.

Use `-nw-xenotypes -nw-display` without `-Headless` in an isolated Biotech profile. The test generates a colonist for each loaded XenotypeDef plus a mixed-gene pawn. It saves once with the infected corpses and again after they rise. It compares the graphics on both reloads and checks clothing and gene layers against the matrices and materials used by the renderer. See XenoLiving and XenoRisen0 through XenoRisen3 in Screenshots.

Use `-nw-looks -nw-display` without `-Headless` in the isolated test profile. Compare Alive, Risen0 through Risen3, LiveLoss and Injuries in Screenshots. The probe uses a temporary close zoom, tests the actual vest and helmet through two reloads, then checks corpse stripping, sunlight and shelter. The test build and profile setup are described below.

Use `-nw-looks -nw-old` with a pre-update disposable save named `Before.rws` in the profile's Saves folder. The fixture needs a partly spawned wave, a headless returned pawn and one more infected human corpse waiting to rise. The probe upgrades the save, reanimates the waiting corpse and verifies two reloads.

Use `-nw-crowd -nw-display` without `-Headless` for paused graphical measurements at 300, 500, 1,000 and 1,500 zombies. The probe records 120 frames at camera sizes 24 and 12 and saves screenshots. Use `-nw-load` separately for a running simulation with late-wave outfits.

Use `-nw-survival` for the transition from ordinary waves to night 7 and recovery. It blocks the Broodmother’s route, reloads a partial pack, checks Hive Mind through another reload and verifies dawn rewards for a downed survivor and an empty settlement. Add `-nw-shots -nw-hive` to `-nw-scale` to stress repeated sound broadcasts.

Use `-nw-hearing` for an isolated workshop with a shutter and multiple wall materials. The test compares sound paths, checks the ranged weapon callback, verifies memory and pursuit, then saves a blocked horde. It reopens the edges after load and tests the dawn tracker. Add `-nw-shots` to `-nw-scale` to emit a gunshot every 15 ticks during the night sample.

Use `-nw-scale` for short stress tests in a single map with a sealed shelter. The probe places each crowd together, times 240 siege ticks and 240 ticks after dawn, then clears the test attackers. Repeat runs to see variation across maps. For actual edge arrivals, use `-nw-mass` for 500 and `-nw-mass -nw-full` for 1,500. These use the threat budget of 35 colonists at 300,000 wealth on night 175 and a forced Conductor. They run the normal queue, reload and lower the limit to 10.

Run `-nw-apocalypse` for the new ability, save and boss checks. Use `node Source/Artwork.cjs --mutants` to regenerate just the 60 new sprites. Use `node Source/Roster.cjs` for the illustrated guide in Dist. Both use the same local resvg dependency as the other artwork.

Use `-nw-rewards` in the disposable quicktest profile described below to check the reward catalog, night boundaries, sunlight, deferred offers, reloads and pod deliveries. Add `-nw-display` without `-Headless` to capture the reward window and Watch tab. For `-nw-rewards -nw-old`, put a copy of a pre-reward Operations probe save in the test profile as `OldHorde.rws`. It must be on night 7 with live zombies and arrivals pending.

The siren is included in the mod. Run `node Source/Siren.cjs` from the project root to regenerate the two-second WAV file.

Run `node Source/DecoyArt.cjs` with the same resvg dependency to regenerate the two decoy sprites and rattle sound.

Use these switches separately in the disposable quicktest profile. Compile with `NW_TEST` first.

* `-nw-calendar` steps through 21 dusk and dawn transitions with 600 simulation ticks per night. Add `-nw-low` for a limit of 40 or `-nw-noisy` for a map-wide sound each night. The default limit in this probe is 500.
* `-nw-combat` fires a rifle and a mini-turret, tests precise and directional Hive Mind reports and checks the urgent surgery warning. The test loads magazines when Combat Extended is present.
* `-nw-settlements` generates a second player settlement in a different time zone, checks that sound stays on one map and verifies a single dawn reward per settlement.
* `-nw-decoys` tests inventory stocking, canceled and completed throws, receiver power, cooldowns, saved timers, noise, horde movement at the limit and storyteller changes. Add `-nw-display` without `-Headless` to capture the preview after reload.
* `-nw-scale -nw-shots -nw-hive` measures 240 ticks per sample with repeated rifle sounds at the Broodmother's position.

Use `-nw-ops` for the construction reset, evacuation, blocked wave, difficulty, breach and report tests. Add `-nw-display` without `-Headless` to capture the Watch panel with a human and animal infection after a mid-horde reload.

Use `-nw-load` for a simulation benchmark. It spawns 300 attackers, reanimates 60 infected cows and exposes another 30 cows. It warms up for 180 ticks and reports wall time, tick rate, RimWorld's moving mean tick time and live infections over at least 900 more ticks. Combat slowdown affects wall time.

Use `-nw-weeks` for accelerated horde nights 7, 14 and 21 in one colony. Each attack runs for 3,600 ticks followed by 1,600 ticks of midday sun and a recovery check. Add `-nw-full` for a prepared perimeter and 25,000 ticks per attack. Both variants skip intervening nights and carry survivors and damage forward.

For graphical checks, use `-nw-fort -nw-display` without `-Headless`. It pauses after reload and captures the console and overlay in the disposable profile's Screenshots folder. Run the same checks with Harmony and Combat Extended loaded before Nightwatch for compatibility testing.

Use `-nw-fort` with the disposable quicktest setup below. The test runs actual colonist jobs and uses a charged battery to measure the draw of a linked entrance. It simulates outages, saves to FortressTest, then reloads and checks group and shutter state. Add `-nw-reverse` for the other research order or `-nw-siege` for 100 undead after reload. A separate `-nw-fort -nw-old` run expects an older disposable Nightwatch test save named OldGate.rws with a steel security door. It checks legacy defaults and refits that door.

Run `-nw-fort -nw-queued` separately to save a blocked shutter with a confirmed order and unpowered spikes with a deferred reset. After reload the test clears the doorway, restores motor power and checks that both orders finish.

Use `-nw-injuries` to test resisted and successful bites, including lethal hits, and reload injured animal zombies. The animal probe also compares each active species' body parts with its zombie anatomy. The XML patch in `Source/Remains.cs` creates body variants from the loaded game definitions.

Use `-nw-traits` to check animal damage, armor, venom, infection and explosive deaths after a save and reload. Enabling Biotech adds a toxalope test. The species adjustments are in `Source/AnimalTraits.cs` and `Source/Rules.cs`.

Use `-nw-animals` to test the loaded official animal races, six infected corpses, every zombie kind and an unknown species ID. You can enable official expansions in the disposable profile for this probe. For inactive expansions it spawns the zombie kinds directly.

Use `-nw-mutants` for the mutation, infection, serum, delayed blast and reload checks. A separate `-nw-herd` run uses an enclosed pen to test autonomous bites, advances fever and reanimation timers, then introduces fresh livestock after the original hunter is removed. Both use the test build and isolated profile described below.

The probes are guarded by `NW_TEST`. Run `dotnet build Source -c Release -p:DefineConstants=NW_TEST` to write `.work/probe-build/Nightwatch.dll`. The installed assembly stays unchanged. Copy the mod into a disposable installation and replace only that copy's `1.7/Assemblies/Nightwatch.dll` with the probe DLL. If both copies share one Mods folder, give the disposable copy a distinct package ID in About.xml and enable only that copy alongside Core in the test profile.

Use the game's `-savedatafolder` argument to isolate the profile under `.work`. The harness requires both `-quicktest` and `-nw-verify` and a save path containing `.work`. It creates test pawns, changes time, writes disposable saves and shuts down the game. Never point it at a real colony.

Use `-Headless -NoCrashDialog` with those flags. Add `-nw-cycle` to step through the schedule and disease deadlines, or `-nw-day` to test sunlight penalties, UV damage and corpse exposure. Use `-nw-raid` to save and reload a horde with three approaches, check an injured headless colonist with a bionic arm, compare damage at two wealth levels and force the blocked-corner fallback. A separate run with `-nw-sites -nw-travel -nw-reload` exercises ruins, the serum quest, burial, caravans and serialization. Look for NWTEST lines in Player.log. The probe can shorten deadlines and skips whole parts of the day to isolate specific behaviors. Rebuild with **Build.ps1** before playing or distributing.
