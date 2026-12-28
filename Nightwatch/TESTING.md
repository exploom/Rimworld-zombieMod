# Nightwatch test record

Tested on Windows with RimWorld 1.7.5041 rev1065. Development probes used disposable quicktest colonies with isolated configuration and save folders. Most ran headless. The Combat Extended retest also used the graphical game. No player colony was loaded. The release DLL is compiled separately with the probes excluded.

## Automated checks

The .NET 10 checks cover the 19 defense buildings, both research projects, trap and sensor targeting, closure rules, 100 simulated weeks of wave scheduling, all 115 official species mappings, 460 distinct directional animal sprites, the legacy rules, texture paths and release assembly contents. See Checks/Program.cs in the source archive. The count includes repeated boundary cases.

## Watch panel and emergency controls

- A construction job reset a spent snare. Disabling automatic resets or spawning a nearby zombie prevented the job. The unpowered console issued zero evacuation orders. With power restored, four orders were accepted. The test checked the order count and siren cooldown. The graphical profile was muted.
- After the first eight arrivals, the test blocked every entry cell within eight tiles of the wave. The queue stayed intact for 300 ticks and another eight arrived at a different edge on the next check.
- Increasing speed and melee damage raised the live zombie stats. The zero-infection setting blocked a simulated damaging bite. All four settings, the rally point and horde totals survived a save and reload.
- A zombie destroyed a colony wall. The dawn report counted one breach, one destroyed defense, one colonist death and three living colonists. Of 16 arrivals, one died and 15 remained. Watch showed an infected bull with six hours remaining and a human with 48 hours remaining and a six-hour surgery window.
- The graphical fortress tests with Core and with Combat Extended both triggered the group siren, retained its setting across reload and displayed the console and sensor overlay.

## Fortress tests with Core

| Exercise | Observation |
| --- | --- |
| Existing defenses | All 19 security buildings spawned. A night seven test reloaded with 36 undead. An older disposable colony loaded with the default trap filter. Its pre-expansion steel door kept its material and 675 HP after a refit. |
| Research and work | Both research orders enabled motors only after the second project. A colonist delivered steel for a brace and components for two motors. A braced door denied passage and allowed passage after release. |
| Power | A charged battery and conduit supplied one console, sensor, UV light and two motors. The grid measured 275 W at rest and 625 W on alarm. |
| Lockdown | Tested all three modes, an occupied shutter, alarm reset and a manual hold. The probe simulated a console outage and a full blackout by switching power states. Two group records, membership, the brace, motor upgrades, targeting and the open override survived reload. |
| Target filters | Tested the snare on a zombie, turned husky, hostile human, neutral visitor and player pawn. A raider raised the alarm independently of the trap rule. |
| Short siege | After reload, 100 undead spawned near the entrance. The simulation ran 600 ticks. The group reported contact and the held shutter stayed open. This checks behavior under load and does not measure graphical frame rate. |

### Defense regression tests

- Confirmed a blocked shutter and an unpowered shutter. Both kept an unfinished closure warning. Loss of sensor contact preserved the explicit order. Restoring the motor closed the clear shutter and removed the warning.
- Moved raised spikes between groups. Alarm-raised spikes lowered in the quiet group, manually raised spikes stayed up and returning to the active group raised the lowered spikes again.
- Ended lockdown with the sensor offline. The light and spikes reset and total draw returned to 275 W with the sensor's configured load included. With the spike motor off, spikes stayed raised until power returned. A separate save retained a blocked closure and pending spike reset through reload. Both completed after clearing the obstruction and restoring power.
- A graphical run with Combat Extended displayed the console and map overlay at 1366 × 768. One active sensor showed a cyan boundary, three powered links had green outlines and one unpowered spike tile had red stripes. Disabling the sensor in the logic test removed its coverage. The probe opens windows programmatically. It does not click through every control.

The animal and optional mod records below include earlier builds.

### Population and horde tests

The stress test began with 300 wave zombies plus 60 cows raised from infected corpses above the incoming limit. Another 30 healthy cows were nearby. After 180 warm-up ticks, two runs using the shared pawn lists completed 900 simulation ticks in 11.05 and 12.98 seconds (81.4 and 69.3 ticks per second). All 360 risen remained and 36 and 35 living pawns were infected respectively. Earlier runs on different maps measured 72.4 and 82.7 ticks per second. Map variation, game speed limits and combat slowdown make these headless measurements unsuitable for estimating a speedup or graphical frame rate.

With three defenders and 100% threat, a shortened three-horde run admitted 34, 38 and 42 attackers on nights 7, 14 and 21. Survivors carried forward. Nights 8, 15 and 22 added no attackers and cleared assault orders. The test skipped intervening days and normal waves.

The longer test runs each attack for 25,000 ticks on the same map with 48 reinforced walls, 56 raised retractable spikes and 64 barbed wire tiles. A test without shelter supplies lost all three colonists by night 21. The cause of those deaths was not recorded.

A regression test removed a zombie's jaw while it was attacking a wall. The attack stopped. The test then watched the zombie beside a colonist for 120 ticks and checked that it never entered either of RimWorld's automatic melee wait jobs, including the one-tick transition after a job ends.

In a second run the shelter had a roof, three beds and 15 survival meals. The test did not replace defenses or heal colonists between attacks.

| Night | Incoming | Perimeter at dawn | Colonists downed |
| --- | ---: | --- | ---: |
| 7 | 34 | 1 damaged | 0 of 3 |
| 14 | 38 | 2 damaged | 0 of 3 |
| 21 | 42 | 1 destroyed, 3 damaged | 3 of 3 |

By the third dawn all three colonists had bites, blood loss and gray fever. No new attackers arrived on nights 8, 15 or 22. This is one automated defense layout without player intervention. Wave sizes and damage settings were left unchanged.

Two further runs with the same supplies produced different outcomes. In one run the map had no colonists left at the first dawn. In the other, all three were standing after night 21 and one defense was damaged. Every recovery night added zero attackers.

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

**Combat Extended 17.8.0.0 retest** with Harmony, Core and Nightwatch passed the fortress checks, including colonist jobs, trap targeting, defense group behavior, power draw and reload. The graphical mutant run spawned all five types, checked fatal bites and serum, reloaded a turned husky and a burster, and registered the delayed blast. In a separate graphical test a hunter infected three cows in 861 ticks. After advancing the fever and reanimation timers, the turned cows infected three more by tick 1,137. The hunter was removed before the second round.

Graphical runs did not reproduce the headless GPU readback and cropping errors. Combat Extended logged penetration fallback warnings for scripted damage without a weapon verb, including generated ancient pod contents. Armor penetration, shooting, cover and every defense interaction remain unverified.

The grouped raid build ran with Combat Extended and reloaded all 36 zombies on night 7. The same headless texture errors described below remained. These optional mod tests predate the new mutant and animal kinds. The furniture and combined tests below predate the grouped raid changes.

- Vanilla Furniture Expanded – Security and Architect were each loaded separately with their dependencies. Each run reached 1,000 simulation ticks, 25 risen and zero pending deaths. Both furniture mods also ran together with Winston Waves loaded and Mara selected. Save and reload retained the 25 risen.
- Combat Extended ran separately and together with both furniture mods. Both simulations finished. The injected bite produced fever and serum cleared it. **Combat Extended compatibility remains provisional.** Its GPU readback and texture cropping failed in headless mode for base game textures and the Nightwatch zombie. The artificial bite also produced a null-verb penetration warning. Verify armor, shooting, cover and trap interactions in a graphical game before relying on the patch.
- The local Workshop library reported duplicate package ID babylettuce.growingzone during discovery, including with only Core and Nightwatch enabled. The copies were left untouched. The headless renderer also logged stub and shutdown allocation warnings.

## Limits

These were accelerated scenarios and code checks. They do not establish long-campaign balance or frame rate at high population. A real established player save, normal interface and drawing, every power failure and trap interaction, live trader frequencies, full caravan departure and return, deep-drill incidence, all quest and expansion combinations, and a long Winston Waves session still need playtesting. Keep a backup and test on a copy before adopting the mod in a valued campaign.
