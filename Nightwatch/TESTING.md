# Nightwatch test record

Tested on Windows with RimWorld 1.7.5041 rev1065. Development probes used disposable quicktest colonies with isolated configuration and save folders. Most ran headless. The Combat Extended retest also used the graphical game. No player colony was loaded. The release DLL is compiled separately with the probes excluded.

## Automated checks

The .NET 10 checks cover 20 defense buildings, both research projects, weapon ranges, decoy power, crafting and stocking, treatment deadlines, trap and sensor targeting, closure rules, 100 simulated weeks of wave scheduling, all 115 official species mappings, 460 distinct directional animal sprites, legacy rules, texture paths and release assembly contents. See Checks/Program.cs in the source archive. The count includes repeated boundary cases.

## Final Transmission update

**Survival and orders.** A husky carried the only living colonist through a save before dawn. The test stepped across 06:00 with the patient still held. One reward and one original helmet remained after reloading. The patient counted when set down on a bed. Kidnapping, cryptosleep and an away caravan each gave zero survivors. The test forced the equipment transfer fallback and a blocked drop, then released the item by ID. A forced failed clinic search left the next request eligible. A valid offer started the cooldown. Mixed motor power produced one hold out of two. Restoring power after reload left the skipped shutter alone. Watch restored evacuation outcomes and the recorded breach after a reload. The two-settlement, legacy mid-horde, Core and graphical Combat Extended combat tests passed.

**Hordes.** In the accelerated 40-limit run, 40 present plus one boss became 41 on night 7. Nights 14 and 21 each admitted zero at 41. All three boss types passed the cap test. Separate probes exercised a blocked route, a partial pack, reload and disabled mutants. The automated rules include the 499, 500 and over-limit cases.

Two three-colonist colonies used the same perimeter, 100% threat, 500 limit and 3% mutant chance. Each simulated 25,000 ticks per horde, skipping intervening nights. The noisy colony broadcast every 600 ticks. Both earned three rewards with zero breaches, destroyed defenses or colonist deaths. Starting wealth differed (18,218 versus 19,334), both below the 20,000 scaling threshold. Terrain and wildlife varied, so noise alone cannot explain the different results.

| Night | Arrivals each | Remaining, quiet / noisy | Defenses damaged, quiet / noisy | Survival meals left, quiet / noisy |
| ---: | ---: | ---: | ---: | ---: |
| 7 | 34 | 37 / 7 | 0 / 13 | 68 / 70 |
| 14 | 39 | 101 / 11 | 0 / 21 | 65 / 67 |
| 21 | 45 | 160 / 18 | 0 / 13 | 61 / 64 |

**Final Transmission.** A colonist activated the transmitter at a generated base. Three reloads covered the warning, a partly admitted wave and the revealed cache. The home horde queue stayed intact. A kill did not refill a slot. The probe also checked a stronger diversion, redirected and fully blocked edges, radio destruction, departure and transfer of a rifle to a returning pawn. That last step moves the pawn between maps directly. A full journey on the world map remains untested.

Early tests showed daylight groups stalling behind buildings. The radio now occupies a courtyard. The group favors clear approaches and can walk around cover after pinpointing a pulse. In cleared 120 × 120 sites with no one defending the radio, daylight damage began at 40.8 and 108.8 seconds with one colonist on site and 51.3 seconds with five. Night contact took 24.7 seconds. A late group left 399 of 420 HP at completion. The encounter keeps the 120-second deadline, 15-second warning and eight arrivals. Contact can vary with the map, distractions and sunlight.

### Sound and performance

The release sound field groups tiles by travel cost. The test build also runs the earlier priority queue against the same cells. Costs matched at radii 5, 16, 28 and 40. In three paired trials of 80 fields, the 28-tile calculation took 30.58–31.90 ms with the previous queue and 3.48–5.31 ms with buckets. At 40 tiles it took 71.66–74.78 ms and 7.46–8.25 ms respectively. This measures sound propagation alone.

Three runs per build used 240 ticks of gunfire with Hive Mind at each crowd size. Each used the same shelter layout and spawn seed on a fresh quicktest map. The table shows the middle of three medians, middle of three 99th percentiles, worst observed tick in milliseconds and number of ticks above 100 ms across the 720 ticks. Each pair gives the earlier and updated values in order.

| Crowd | Median | 99th percentile | Worst | Above 100 ms |
| ---: | ---: | ---: | ---: | ---: |
| 300 | 4.76 / 2.01 | 18.55 / 13.37 | 64.7 / 82.1 | 0 / 0 |
| 500 | 4.63 / 4.13 | 11.18 / 11.68 | 193.3 / 179.4 | 1 / 3 |
| 1,000 | 3.46 / 2.97 | 14.70 / 14.09 | 200.7 / 212.3 | 3 / 3 |
| 1,500 | 7.84 / 4.96 | 16.25 / 18.40 | 455.4 / 458.3 | 3 / 3 |

**Large crowds can still pause.** At 1,500, the updated runs peaked at 419.4–458.3 ms on tick 22 or 24. Those ticks issued 29–36 movement or attack jobs with no deaths or collections. Hunt decisions accounted for at most 0.41 ms. No broadcast, relay or Watch tick explained the delay. Engine path execution and combat costs remain unresolved. No dawn sample exceeded 100 ms. Quicktest variation limits comparisons of total simulation time.

Paused rendering at 1,500 took 13.07 and 18.91 ms per frame at camera sizes 24 and 12. The graphical radio fight averaged 6.04 ms per frame including ten simulated ticks with eight attackers. These workloads differ substantially.

## Historical horde movement, hearing and decoys

The following table predates the night 7 boss exception. The old 40 + 0 result on night 7 is superseded by 40 + 1 above.

**Campaign schedule.** Two accelerated runs visited all 21 consecutive dusk and dawn transitions, including preparation and recovery nights. Each simulated 600 ticks after dusk and then advanced the clock to dawn. One colony stayed quiet with a limit of 40. The other had a limit of 500 and a map-wide sound every night. Each earned 17 rewards. No colonists died and no breaches occurred on the sampled horde nights. These short runs check scheduling, forecasts and persistence. Longer fights are needed to judge balance.

| Horde night | Quiet base, present + entered | Noisy base, present + entered | Cumulative rewards per base |
| --- | ---: | ---: | ---: |
| 7 | 40 + 0 | 44 + 34 | 5 |
| 14 | 40 + 0 | 138 + 39 | 11 |
| 21 | 40 + 0 | 242 + 45 | 17 |

**Targeted checks.** A full map issued walking orders to idle survivors. A returning zombie retained its guidance across a night 7 reload. The movement test chose 98 inward steps in 100 trials, then dropped guidance at the outskirts. Returning to Mara after dark did not reopen the previous horde for a late reward. A separate run restored all 1,500 zombies after a batched arrival, lowered the limit and retained all of them at dawn.

**Two settlements.** A map-wide sound left the other settlement quiet. The settlements were two hours apart. Each issued exactly one reward at local 06:00, at 04:00 and 06:00 on the original settlement's clock.

**Core and Combat Extended.** A live assault rifle attracted a listener 19 tiles away and left one at 31 tiles unaware. A mini-turret then reached the farther listener. The probe explicitly loaded ammunition where applicable and completed weapon warmups. A distant Broodmother shared a rough bearing, then relayed a precise local noise when the cooldown expired. The one-hour surgery alert fired once across repeated updates. A subsequent systemic infection switched priority to the survival deadline.

**Distractions.** The graphical tests exercised native inventory stocking, canceled and completed throws, retained weapons, landing and expiry, manual winding without power, offline command rejection, electronic draw on all three settings, cooldowns, save and reload during a countdown, saved inventory and a saved directional search. Previewing remained silent. Smoke was ignored and a bomb explosion reached a distant listener. Watch and the preview were checked at 1366 × 768.

### Stress measurements

The headless fixture placed the entire crowd near a sealed perimeter and generated a rifle sound at the Broodmother every 15 ticks for 240 ticks. Times are milliseconds. Peaks in the instrumented sections can occur on different ticks. The sound time includes the relay.

| Zombies | Mean | Median | 99th percentile | Worst tick | Peak sound | Peak relay | Peak hunt decisions |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 500 | 2.40 | 1.95 | 8.42 | 42.8 | 0.88 | 0.04 | 0.76 |
| 1,500 | 4.18 | 2.73 | 6.70 | 324.1 | 3.12 | 0.14 | 0.87 |

Staggering search decisions limits simultaneous requests. **A pause remains at very high counts.** The measured sections do not explain the entire spike. Other runs peaked near 385 ms at 1,500. Ordinary batched arrival of 1,500 averaged 1.56 ms and peaked at 31.5 ms. Frame rendering, asynchronous pathfinding and mass deaths were not isolated in these timings.

Weapons from other mods use name-based classification. The tests do not certify every ammo type, mod combination, caravan transition or long-running campaign. Older measurements and historical behavior follow below.

## Persistent zombies and survival at dawn

These results are from headless Core and Nightwatch runs on RimWorld 1.7.5041. Older sections below describe earlier builds, including the retired sunlight damage and kill requirements.

- **Survival.** The combined test advanced through nights 6, 7 and 8. A lone downed colonist qualified at dawn. Reloading before and after dawn kept a single horde reward. An empty base and a recovery night with zombies earned nothing. Separate reward runs covered an early clear, zero kills, a legacy mid-horde save, saved offers, a blocked delivery and a successful retry.
- **Direction.** On a clear lane near an off-center base, a quiet horde member chose an inward step in 94 of 100 seeded movement decisions. It stopped receiving guidance at the outskirts without acquiring a target. This checks movement choices, not the percentage of a wave that will reach a base on rough terrain.
- **Pack and Hive Mind.** A blocked Broodmother route let other groups enter. After 300 ticks the pack rerouted. Reloading with just the leader through preserved the four remaining hounds. Tests covered a distant listener, footsteps, a sighting, a silent escape, cooldown persistence, daylight, a recovery night and the end of broadcasts after death.
- **Sunlight.** Movement and melee damage in sunlight measured 50% of shaded values for an ordinary zombie and 87.5% for a Sunscar. UV killed an exposed Sunscar and a roofed zombie. Three zombies survived outdoors and left a nearby door intact. The exposed zombie corpse disappeared. A roofed zombie corpse and a human corpse remained.
- **Repeated hordes.** A sealed base faced 25,000 ticks each on nights 7, 14 and 21, skipping intervening ordinary waves. The three defenders survived. The closest undead came within nine tiles of the center. The recovery counts were 34, 74 and 117. The perimeter took no damage in this run.

### Hive Mind stress test

The test placed each crowd around a prepared shelter. A simulated shot sounded at the Broodmother’s starting position every 15 ticks during a 240-tick night sample. The second sample covered 240 ticks after dawn. The slowest night tick shows that many zombies reacting at once can cause a visible pause.

| Zombies | Night mean | Slowest night tick | Dawn mean |
| ---: | ---: | ---: | ---: |
| 500 | 4.43 ms | 136.7 ms | 4.91 ms |
| 1,500 | 4.07 ms | 294.2 ms | 5.17 ms |

These are short simulations. Map and timing variation can outweigh the difference between crowd sizes. This update did not retest graphical performance, multiple simultaneous settlements, optional mod combinations or a complete campaign.

## Sound, stealth and multiple approaches

These checks used Core and Nightwatch. The sections below this update describe earlier versions. Headless times measure simulation work. They do not establish a graphical frame rate.

- **Hearing and pursuit.** At seven tiles the measured sound cost was 7 across open ground, 7 through an open shutter, 11.5 through a wooden wall, 15 through a closed shutter, 16.5 through granite and 26 through two layers of granite. A distant zombie stayed quiet. The nearer zombie ignored a quiet throw behind the double wall, responded to the weapon callback, retained repeated shots longer, chose a breach and then preferred a visible person.
- **Memory and arrival queues.** A saved investigation kept its target cell and expiry. The probe blocked every edge at dusk, saved with 34 pending, then reopened the edges. Three approaches resumed after reload. A separate test blocked just one route and verified that the others continued arriving. A pre-reward save loaded with the older population limit and earned the expected reward when the remaining queue expired at dawn.
- **Watch.** The probe checked daylight availability, cycling, fog, removed targets and the reward deadline. The 1366 × 768 graphical test opened Watch and Defense readiness. A patient with arm and systemic infections required serum on both rows. A spent snare and an unpowered console appeared separately. A stalled shutter without power counted only once and cleared after repair. The probes exercise the underlying actions directly and do not click every button.
- **Rewards.** A missing offer could not lock the other choices. A blocked landing still held a valid choice for retry. Deferred offers, animal and colonist delivery and multiple item stacks passed.

### Timing with the new behavior

The normal queue admitted eight zombies per 30 ticks across the settlement when cells were available. A 500-zombie arrival averaged 1.45 ms per tick with a 34.3 ms peak. A separate 1,500-zombie arrival averaged 1.78 ms with a 42.0 ms peak. Both tests reloaded with the full count, reduced the cap to ten without deleting anyone and advanced to daylight.

In a separate stress test, the probe placed each group immediately around a defended settlement and measured 240 night ticks and 240 dawn ticks. The gunfire run simulated a gunshot sound every 15 ticks. Each row is one sample. Maps and surviving counts can vary between runs.

| Zombies | Night scenario | Mean ms/tick | Slowest night tick (ms) | Dawn mean ms/tick |
| ---: | --- | ---: | ---: | ---: |
| 500 | Previous build | 3.36 | 135.3 | 4.27 |
| 500 | Updated build | 3.98 | 168.3 | 2.36 |
| 500 | Updated with gunfire | 5.55 | 141.2 | 2.74 |
| 1,500 | Previous build | 4.31 | 395.0 | 5.37 |
| 1,500 | Updated build | 4.49 | 341.5 | 2.58 |
| 1,500 | Updated with gunfire | 4.77 | 387.0 | 2.24 |

Dawn took less time on average in these runs. Average night ticks cost more, and simultaneous arrivals can still cause a noticeable pause. The normal queue spreads arrival work over many ticks.

These runs did not cover a full campaign, every combination of optional mods, simultaneous settlements, sustained mass deaths or a whole colony working at once. The hearing test simulated the horseshoe sound and verified the job driver registration. It did not follow a colonist through an entire game of horseshoes.

## Hordes and mutations

Tested on a Ryzen 7 9800X3D and Radeon RX 9070 XT with Core and Nightwatch. Older sections below describe earlier builds. Optional mod results below predate the 20-mutant release.

### What the game tests covered

- **Live arrivals.** A test assigned the night 175 threat budget of 35 colonists at 300,000 wealth and forced a Conductor. The normal edge queue delivered 500 and 1,500 attackers in separate runs. Both saves reloaded with the full count. Lowering the cap to 10 removed none. Both ran another 240 ticks after advancing to daylight.
- **Adaptive scaling.** The rule checks compare the same colony at different wealth and population levels. At 100% threat, night 91 and 300,000 wealth, the formula gives 502 arrivals for ten colonists or 341 for four before the cap. The 500 default applies to new settings. An older mid-horde save missing its limit loaded at 100 and paid the correct reward after dawn.
- **Repeated waves.** A prepared, sealed shelter faced 34, 39 and 45 arrivals on nights 7, 14 and 21. Each attack ran for 25,000 ticks. Intervening ordinary nights were skipped. All three defenders survived. No fresh wave arrived on recovery nights. A separate test blocked an entrance and verified the queued group changed course.
- **Mutants.** The game spawned the 17 non-boss types. Tests exercised movement penalties, spine retaliation, roof speed, damage to walls, vaulting, feeding, acid, turret EMP, the Ram charge, Conductor haste, Smoker death and the Husk's false death. A Hooktongue attack completed after reload. A Husk stayed in the live count. A queued Broodmother used one slot plus four for hounds and a second reload kept a single boss. Rule checks cover Sunscar exposure, UV, the 80/20 split, the zero setting and the exact boundary of the 30% boss roll.
- **Regression checks.** Tested fatal bites, animal infection and serum, the delayed Burster explosion, the Screamer alert, blocked reward delivery, saved offers, construction jobs and evacuation. These runs used disposable colonies. Natural campaign balance, all possible mod combinations and combat frame rates on other systems remain unverified.

### Performance

The short siege test places all attackers at once around a sealed base. Each sample covers 240 simulation ticks followed by 240 after the time advances to dawn. Each run reuses its map across sizes. The second run uses a new map. The paused graphics test measures 120 frames per camera size at 1366 × 768.

| Zombies | Siege ms/tick, two runs | Dawn ms/tick, two runs | Paused ms/frame, wide and close |
| ---: | ---: | ---: | ---: |
| 300 | 5.71 / 2.05 | 2.11 / 1.51 | 5.76 / 5.98 |
| 500 | 4.52 / 3.85 | 2.71 / 2.62 | 5.71 / 5.72 |
| 1,000 | 5.55 / 4.16 | 2.54 / 1.98 | 5.64 / 5.71 |
| 1,500 | 4.98 / 4.62 | 2.45 / 1.82 | 6.21 / 5.70 |

At 1,500 attackers the two baseline siege means were 5.14 and 5.83 ms/tick. Sharing nearby breach targets gave 4.37 and 4.85 before the new mutant mix. Map variation and startup costs limit this comparison. With the new mix the slowest individual ticks in the table were 325 and 484 ms at 1,500. Expect occasional stutters. Normal arrivals enter in batches. Paused drawing measurements do not predict live combat frame rates.

## Recognizable zombies

The clothing and xenotype update ran in the graphical game with Core, Biotech, Harmony, Vanilla Expanded Framework and 12 Vanilla Races Expanded packs. These covered Saurid, Phytokin, Hussar, Genie, Sanguophage, Android, Waster, Highmate, Fungoid, Lycanthrope, Pigskin and Insector.

- The test created all 25 loaded xenotypes and a separate pawn with pig ears, mini horns and a furry tail. It saved and reloaded as infected corpses, then again as zombies. It checked the texture paths, clothing IDs, colors and transforms, then compared clothing and gene materials and positions with the renderer in all four directions. The screenshots show the same pawns in the same positions.
- The Core test checked pre-death garment colors, stripping before reanimation, helmet visibility, armor damage and post-death recovery. The test suppresses sunlight while taking the comparison pictures, then restores it for the corpse test.
- These tests force infection and death to exercise the graphics. They do not establish that every custom race can die of fever naturally. Mods drawing outside the pawn render tree may need their own integration.

The graphical test compared five living pawns with the same five after rising. It captured all four directions and further injuries before and after a second reload. The close views use a test-only camera setting. The mod leaves the normal zoom range alone.

- After each reload, the test checked every added layer in all four directions against the original pawn graphics and the six allowed eye, neck and wound details. It found no separate limb or sleeve sprites.
- The test matched head, hair, beard, hair color, build and worn items. It included a missing arm, a missing eye, a bionic arm, a missing leg, a jacket, a parka and a body stripped before reanimation. The final run also checked hand and foot loss and confirmed that a simple helmet hides hair in all four directions.
- A flak vest retained its item ID and condition, mitigated a torso hit through Core armor calculations and lost durability. The test removed a head and sent the damage notification. The original helmet landed on the map once. The zombie kept its vest. Stripping the corpse recovered that vest once.
- Direct sunlight destroyed gear on an exposed corpse. The sheltered corpse retained its clothing. The separate daytime scenario also checked that an ordinary human corpse survived.
- A disposable pre-update colony had one headless zombie, another infected corpse, a partly spawned wave and 26 pending arrivals. Existing zombies gained no loot. Their generated faces and recorded injuries stayed the same through two reloads. The waiting corpse rose with its original head type.
- The rules tests check all 100 armor rolls around each tier boundary and the release checks cover 25 original art layers. The grouped raid, mutant, animal injury and night reward tests also ran during this change.

At 1366 × 768, the paused crowd test drew 100 and 300 zombies at camera sizes 12 and 11. With the normal pawn silhouette, 120 frames per case measured 175.1–176.6 FPS with 100 zombies and 175.0–175.1 FPS with 300. The runs appear limited by frame pacing. They do not establish combat frame rates or a speedup.

The running simulation test used 300 attackers, 60 reanimated cows and 30 exposed cows. A pre-update run completed 900 ticks in 6.58 seconds with a reported 1.59 ms mean tick time. Two runs with night 21 clothing and armor completed 900 ticks in 8.83 and 9.48 seconds with means of 1.66 and 1.88 ms respectively. Different maps and combat slowdowns affect elapsed time. These measurements leave a possible simulation cost even though paused frame rates were similar.

The clothing checks used Core apparel. A graphical run with Combat Extended passed the grouped raid and reload scenario with 34 attackers. Individual third-party outfits, custom races and modded armor calculations still need separate validation. One grouped raid test logged a missing parent relation for a generated pawn on reload. Its zombie health and wave assertions passed and the warning did not recur on the next run. The local duplicate Growing Zone warning and a Vulkan overlay configuration warning also appeared during startup.

## Night rewards

- The automated checks cover all 100 rarity rolls for each night type, the minimum horde guarantee and the case where an early offer is already Good or better.
- The game probe checked all 30 reward packs and generated 500 sets of distinct choices. It tested a daytime kill after an empty night, sunlight after a qualifying night, the gap between batches, a final kill one tick before dusk, and a survivor carried into a recovery night.
- Three deferred sets and the landing spot survived a save and reload. A second kill after loading earned no duplicate. The probe claimed rewards in reverse order and verified a new colonist, a tame retriever and multiple stacks of steel. A roof forced an alternate landing. With all landing sites hidden the selected reward stayed locked until the retry.
- A disposable save from before this feature loaded partway through night 7. Clearing the existing zombies paid nothing while more were due. The reward appeared when the blocked queue expired at dawn.
- The graphical tests ran with Core and separately with Combat Extended. They exercised the reward window and Watch panel at 1366 × 768. The screenshot uses four sample offers. The probe calls the claim logic directly and does not simulate every mouse click. The headless Combat Extended texture errors did not repeat in the graphical run.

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
