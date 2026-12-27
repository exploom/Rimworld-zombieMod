# Nightwatch fortress expansion test record

Tested on Windows with RimWorld 1.7.5041 rev1065. Development probes used disposable headless quicktest colonies and isolated configuration and save folders. No player colony was loaded. The release DLL is compiled separately with the probe excluded.

## Automated checks

The .NET 10 checks cover the 19 defense buildings, both research projects, trap and sensor targeting, closure rules, 100 simulated weeks of wave scheduling, all 115 official species mappings, 460 distinct directional animal sprites, the legacy rules, texture paths and release assembly contents. See Checks/Program.cs in the source archive. The count includes repeated boundary cases.

## Fortress tests with Core

| Exercise | Observation |
| --- | --- |
| Existing defenses | All 19 security buildings spawned. A night seven test reloaded with 36 undead. An older disposable colony loaded with the default trap filter. Its pre-expansion steel door kept its material and 675 HP after a refit. |
| Research and work | Both research orders enabled motors only after the second project. A colonist delivered steel for a brace and components for two motors. A braced door denied passage and allowed passage after release. |
| Power | A charged battery and conduit supplied one console, sensor, UV light and two motors. The grid measured 275 W at rest and 625 W on alarm. |
| Lockdown | Tested all three modes, an occupied shutter, alarm reset and a manual hold. The probe simulated a console outage and a full blackout by switching power states. Two group records, membership, the brace, motor upgrades, targeting and the open override survived reload. |
| Target filters | Tested the snare on a zombie, turned husky, hostile human, neutral visitor and player pawn. A raider raised the alarm independently of the trap rule. |
| Short siege | After reload, 100 undead spawned near the entrance. The simulation ran 600 ticks. The group reported contact and the held shutter stayed open. This checks behavior under load and does not measure graphical frame rate. |

The probe exercises game logic and builds the command lists. It does not click through the console, render the sprites in a graphical game or establish long-term balance. The animal and optional mod records below include earlier builds.

## Core and Nightwatch only

| Exercise | Observation |
| --- | --- |
| Mutants | All five kinds spawned. The brute and runner had the expected combat modifiers. A screamer alerted nearby dead. A burster's timer survived reload and the blast reduced a test wall from 195 to 83 HP. |
| Animal injury inheritance | Before and after reload a thrumbo retained a missing rear left leg, a horn removed after death, a bionic front right leg and a treated rear right fracture. A headless husky had no available bite. A chicken had the correct leg missing. A cow missing all four legs and its heart rose downed. |
| Bite resistance | Seeded post-damage callbacks checked both outcomes on living thrumbos and after lethal bites. Resisted bites left no fever or reanimation timer. A later successful bite infected the living thrumbo. An established infection queued only one timer. |
| Animal traits after reload | A high-penetration 10-damage torso shot dealt 10 damage to a zombie cow and 2 to a zombie thrumbo. Sharp armor was 0% and 45% respectively. Tortoise shell armor was present. A cobra had a toxic bite and a megaspider had an ordinary bite. Scripted cobra bite damage gave a cow both toxic buildup and fever. |
| Explosive animals | An adult zombie boomalope created a 4.9-cell flame explosion. A calf raised from an infected corpse and a zombie boomrat each produced a 1.9-cell explosion. The cow created none. The test checked the explosion objects, not subsequent fire spread. |
| Animal infection | The hunter selected a husky and then a cow. Scripted bites infected both. Advancing the husky's fever to six hours killed it. Serum cleared the cow's fever. After reload the turned husky infected a chicken with a scripted bite. Shortened reanimation timers produced a hostile bird with a melee attack. |
| Herd outbreak | One hunter infected three cows autonomously. After the test removed the hunter and advanced the fever and reanimation timers, the turned cows infected three fresh cows on their own. |
| Animal figures | All 61 Core animals selected their own zombie kinds and matched the living species' ordered body parts. Infected megascarab, spelopede, megaspider, raccoon, tortoise and monkey corpses rose with the correct figures. All 115 zombie kinds and the generic beast spawned with melee attacks. A synthetic unknown species ID selected the generic beast. |
| Fatal bites | A lethal zombie bite gave a healthy colonist and an already infected colonist one reanimation timer each, both within one to three hours. Both timers survived a reload. Advancing them produced exactly two risen. A healthy colonist killed by blunt damage received no timer. |
| First activation after dark | The partial night stayed at zero. Stepping the local clock across dusk gave two quiet nights, rising wave sizes on 3–6, a horde on 7 and zero new arrivals on 8. Switching away at 6 paused the counter. |
| Live wave | Three defenders produced a 34-zombie seventh-night queue. Eight attackers arrived together near one corner. The save retained their speeds, limb losses, entry cell and 26 queued attackers. All 34 took melee attack jobs. Fogging all four corners forced a single alternate map edge. |
| Wealth | A six-damage shot to the torso dealt 9 damage at starting wealth and 6 at 300,000 wealth. |
| Reanimation | Removing the head after death produced a mobile headless zombie. A bionic left arm, fractured right arm and bad back survived save and reload. Its offered attacks included a body slam and no bite. |
| Corpse exposure | After 1,100 daytime ticks the exposed zombie corpse was gone. The roofed zombie corpse and exposed human corpse remained. |
| Shelter and noise | On a controlled daytime map one zombie reached an open roof and became dormant. A second attacked the door, reducing it from 104 to 60 HP. A third waited by a sealed room and took sun damage. A local noise alerted the nearby sleeper only. |
| Bite and surgery | Injecting damaging zombie bite damage produced arm fever and made the arm eligible for surgery. A dose cleared the fever. Removing the arm early cleared local fever. Removal at six hours left systemic fever. |
| Progression | Advancing the health component to one tick before 48 hours left the patient alive. The next tick killed them and registered one reanimation. Advancing the deadline with a forced test cap of 40 yielded 41 zombies. |
| Burial and travel | Shortened timers released an ordinary grave occupant, held one in a granite sarcophagus and generated a temporary caravan ambush with one risen attacker. |
| Reload | The reload restored night 7, 37 zombies and one sealed body. Opening the tomb produced 38 zombies and zero pending bodies. |
| Scavenging | Generated all seven location types and the emergency clinic. The run produced 1, 4, 6, 8, 9, 14 and 23 zombies respectively, plus 7 at the clinic. The confirmed clinic contained one dose. Loading its map completed the corresponding quest. Tests may force an extra offer to exercise the quest code. |
| Hostile factions | All four combinations of the two switches kept or removed the expected test scyther and megascarab when the new-map filter ran. Four random quest rolls produced ordinary leads. |

## Expansion animals

The headless run with Ideology and Biotech active matched all 71 loaded animal races and their ordered body parts. A separate reload test verified a turned adult toxalope released a 1.9-cell toxic gas explosion. Odyssey was inactive. Its 44 entries were checked against the installed XML and the corresponding zombie kinds spawned directly in the Core run. Live Odyssey conversions, real third-party animal mods and final in-game rendering remain unverified.

## Optional mod smoke tests

The grouped raid build ran with Combat Extended and reloaded all 36 zombies on night 7. The same headless texture errors described below remained. These optional mod tests predate the new mutant and animal kinds. The furniture and combined tests below predate the grouped raid changes.

- Vanilla Furniture Expanded – Security and Architect were each loaded separately with their dependencies. Each run reached 1,000 simulation ticks, 25 risen and zero pending deaths. Both furniture mods also ran together with Winston Waves loaded and Mara selected. Save and reload retained the 25 risen.
- Combat Extended ran separately and together with both furniture mods. Both simulations finished. The injected bite produced fever and serum cleared it. **Combat Extended compatibility remains provisional.** Its GPU readback and texture cropping failed in headless mode for base game textures and the Nightwatch zombie. The artificial bite also produced a null-verb penetration warning. Verify armor, shooting, cover and trap interactions in a graphical game before relying on the patch.
- The local Workshop library reported duplicate package ID babylettuce.growingzone during discovery, including with only Core and Nightwatch enabled. The copies were left untouched. The headless renderer also logged stub and shutdown allocation warnings.

## Limits

These were accelerated scenarios and code checks. They do not establish long-campaign balance or frame rate at high population. A real established player save, normal interface and drawing, every power failure and trap interaction, live trader frequencies, full caravan departure and return, deep-drill incidence, all quest and expansion combinations, and a long Winston Waves session still need playtesting. Keep a backup and test on a copy before adopting the mod in a valued campaign.
