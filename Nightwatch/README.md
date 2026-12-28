# Nightwatch — The Seventh Night

A standalone zombie survival overhaul for RimWorld 1.7. Mara Nightwatch gives you two nights to prepare. After that, treat every roof as a potential hiding place.

## Start a campaign

1. Put one copy of the **Nightwatch** folder under your RimWorld **Mods** directory. Check that `Mods/Nightwatch/About/About.xml` exists. Skip this step if the folder is already installed or linked.
2. In **Mods**, enable **Nightwatch — The Seventh Night** after Core and any supported optional mods. Apply the change and restart when prompted. The base game is sufficient.
3. Pick **Mara Nightwatch** when starting a game. For an established colony, make a separate save first. Load that copy and change the storyteller to Mara in the gameplay options. Keep your original save unchanged.
4. Open **Options → Mod settings → Nightwatch** to set incoming zombie limits, mutant frequency and hostile mechanoid and insect encounters. The main menu sets defaults. Changing the options during play updates that campaign. Save to retain the changes.

Switching storytellers pauses future waves and returns control of ordinary incidents to the other storyteller. Zombies, defenses, accepted quests and fever timers remain active. Returning to Mara continues at the next dusk. To remove Nightwatch safely, go back to a save from before you enabled it.

## A day on the air

Each home settlement runs on local time. The first full night starts at the next 20:00, even in an old colony. The first two nights have no new waves. Existing enemies and queued incidents can still arrive.

| Night | What to expect |
| --- | --- |
| 3–6 | Larger groups arrive each night. The dusk alert marks their entry point. |
| 7, 14, 21 and every seventh night | A horde arrives and surviving zombies join the attack. |
| 8, 15, 22 and the night after each horde | No new arrivals. Survivors wander and can still see or hear you. |
| Other nights | Escalating attacks resume. |

Each wave picks **one corner**. If the corners are blocked, the dead use another reachable edge. Click the dusk alert to find them. Up to eight enter together every 30 ticks, within eight cells of the same point. If nobody can enter for 300 ticks, the remaining group tries another approach. Click the redirection warning to see where they moved. Survivors already inside your perimeter can still join in.

### Check the Watch tab

Open **Watch** or click the horde countdown on the right. Each settlement has its own forecast. The estimate uses current wealth, defenders, threat scale and room under the population limit. Those numbers can change before dusk.

During a horde, Watch shows how many zombies have arrived, how many are still coming and how many have died. When zombies destroy a player wall or door, click the breach warning to jump there. At dawn, read the letter or reopen Watch to review the last horde. Deaths and damage include all causes during the attack. Damaged defenses count once each, with destroyed defenses listed separately.

The gray fever list includes people and animals visible on this map. Select a name to locate the patient. The shortest untreated time appears first. Check each infected limb for its own amputation deadline.

Wave sizes depend on defenders, week, threat scale and local storyteller wealth at dusk. For three colonists at 100% threat, the first week looks like this before the population limit.

| Settlement wealth | Night 3 | Night 7 | Approximate toughness compared with a healthy adult human |
| --- | ---: | ---: | ---: |
| 20,000 or less | 8 | 34 | 50% |
| 160,000 | 12 | 51 | 62.5% |
| 300,000 or more | 16 | 68 | 75% |

Wealth changes how much damage new attackers can take. Existing attackers keep their rolls. Individual pace ranges from 70% to 130% of normal zombie speed. About 35% of newly generated zombies are missing an arm or leg. Limb loss shows in Health and a missing leg further slows movement.

The default limit is **100 per settlement**, adjustable from 10 to 300. All spawned zombies count, including sleepers. Excess arrivals are skipped. Deaths from infection can push the population over the limit. Lowering it never deletes existing zombies.

Under **Options → Mod settings → Nightwatch**, adjust zombie melee damage (25–250%), movement speed (25–200%), bite infection chance (0–100% of normal risk) and direct sunlight damage (0–250%). All four default to 100%. Halving infection risk makes a 50% species risk 25%. Existing fever, UV lights and corpse decay keep their normal behavior. Adjustments made in a running game apply to that save.

At 06:00 the hunt ends. Direct sunlight burns the dead. They look for open shelter nearby, then try doors. Walls are safe from shelter seekers, but attacking hordes can breach defenses at night. Even a small awning can hide a sleeper. Movement, construction, repairs, mining and gunfire can wake it. An ordinary lamp offers no protection.

**Zombie corpses burn away in direct daylight** without spreading fire. Roofs and containers protect them. Infected people and animals can still rise in sunlight.

Mara keeps trade, visitors, disease, wildlife, weather and rare hostile human raids. Her random mechanoid and insect encounters start off. Filters cover her random quest offers, deep drilling and new home map threats. They preserve existing enemies, accepted quests, scripted objectives and other storytellers. A separate mod or scripted event may still create enemies.

## Rare mutants

Each new zombie in a wave or ruin has a **3% chance** to be a mutant. The five kinds are equally likely, so each accounts for about 0.6% of arrivals. Set the chance from 0% to 10% in Nightwatch settings. Zero stops new mutant rolls. Existing mutants and infections remain active.

| Mutant | What to watch for |
| --- | --- |
| Brute | Broad shoulders and gray plating. Moves 20% slower, takes half damage from attacks and deals 80% more melee damage. |
| Burster | Swollen green sacs. Its corpse sparks for about two seconds at normal speed before exploding. Keep at least three cells away. |
| Beast hunter | Pointed hood and mint eyes. Prioritizes healthy animals and moves on after a successful bite. |
| Runner | Red jacket. Moves 85% faster and takes 50% more damage from attacks. |
| Screamer | Flared purple collar. Spots people within 14 cells and alerts the dead within 32 cells of the person it sees, at most once per in-game hour. |

## Wildlife outbreaks

**One beast hunter can start a map-wide outbreak.** It can infect any number of animals. Turned animals target people and other animals, passing fever on with damaging bites. They count toward the incoming wave limit, but that limit never stops an infected body from rising.

Untreated animal gray fever kills in **six hours**. Tending buys time and dawn serum cures a living patient. If the animal dies, destroy the remains within an hour to beat the earliest possible return. Separate sick animals from healthy livestock and keep hunters away from the pen. Direct sunlight and UV defenses harm turned animals.

**Infection chance per damaging bite** depends on the living species. A bite stopped by armor cannot infect. Each new damaging bite gets another chance, including a fatal bite. Once fever takes hold, resistance cannot prevent the body from rising.

| Animals | Chance |
| --- | ---: |
| Alpha thrumbo (Odyssey) | 10% |
| Thrumbo | 15% |
| Other species with base health scale of 3 or more, including elephants and rhinos | 50% |
| Species with base health scale from 2.5 to under 3, including megaspiders | 75% |
| Remaining animals, including cows and huskies | 100% |

**Injuries carry over when the body rises.** Missing parts, wounds, scars, compatible implants and treated fractures stay on the matching limb. Removing a horn or a leg from the corpse before it rises also counts. An animal with no usable legs can rise downed. A missing jaw can leave it unable to bite. The Health tab and combat reflect these changes. The four-direction sprites stay the same.

Like returned colonists, turned animals can survive missing vital organs. The transfer limits or skips damage that would immediately kill the new body. It leaves out active illnesses and drug effects. Animals already turned before this update have no original corpse record to recover old injuries from.

All **61 Core animals** have their own four-direction zombie figures, including megascarabs, spelopedes and megaspiders. Another 54 figures cover animals from Ideology, Biotech and Odyssey. No expansion is required. Insectoids can now catch animal gray fever and rise if they leave a corpse.

Turned animals keep their short names. Their species influences how much damage they can take, how fast they move and how well they resist sharp and blunt attacks. Individual speed still varies. Check the **reanimated** condition on the Health tab for special dangers.

- **Boomalopes** explode in flames again when killed as zombies. The blast radius is 4.9 cells for adults, 2.9 for juveniles and 1.9 for calves. **Boomrats** explode in a 1.9-cell radius. Keep your distance even when sunlight is about to finish them off.
- **Thrumbos** keep much of their thick hide and can absorb several times the damage of a turned cow. **Tortoises** keep shell armor but move slowly.
- **Cobras** can inflict toxic buildup and gray fever with the same bite. **Toxalopes** release toxic gas on death when Biotech is active.

The **generic undead beast** is reserved for unfamiliar animals added by mods. New conversions use the original species' basic stats with limits on extreme values. Injuries transfer where the generic body has matching parts. Custom abilities and unmatched body parts do not carry over. Older saves keep their existing figures. Species-specific zombies gain the new traits when loaded. Older shared figures lack an exact species record and keep their previous base stats.

## Treat a human bite

- Check **Health** for gray fever. The clock shows time left at the untreated rate. Tending buys time, with better treatment slowing progression further. It does not cure the fever.
- For an infected arm or leg, finish amputation **within six hours** using **Health → Operations**. Removing a limb later cannot stop systemic disease. Check for other infected limbs after surgery.
- Administer **dawn serum** to a living patient to clear every fever. Untreated fever kills after **48 hours**. Torso and head infections need serum from the beginning.
- A zombie bite that kills instantly still infects the body. Infected bodies rise **one to three hours after death**, even if the cause of death was unrelated to the fever. Destroy or cremate the remains in time. An ordinary grave will not hold them. Keep a stone sarcophagus closed or be ready to fight when it opens. A corpse carried by a caravan can trigger a temporary combat map at a valid travel tile.
- The risen inherit missing parts, wounds, scars, compatible implants and stable chronic conditions such as a bad back from the body as it is when it rises. They skip the random limb roll. Extracting the skull leaves a headless zombie that can slam into you but cannot bite. Fatal damage may be reduced so the body can rise. Active diseases and temporary conditions such as blood loss do not transfer.

## Scavenge

Look for radio leads in the morning. Send a caravan to the marked site before the six-day lead expires. Search rooms, gather the actual items and take them home. Temporary sites have their own occupants and do not receive home waves.

| Site | Finds | Danger |
| --- | --- | --- |
| Abandoned house | Food, clothing, tools | Low |
| Supermarket | Packaged meals and supplies | Medium |
| Factory | Components, metals, machinery | Medium |
| Police station | Firearms and armor | High |
| Hospital | Medicine and a chance of serum | High |
| Military base | Advanced guns and armor | Very high |
| Ruined city | Mixed salvage and possible survivors | Extreme |

Exotic goods traders may carry a dose worth 1,350 silver before trade adjustments. An infected colonist may prompt **Last call for dawn serum** if a nearby round trip looks feasible. The clinic has one guaranteed dose. The quest resolves on arrival, but the dose still has to reach the patient. The estimate cannot account for your actual caravan's rest, load or delays.

## Build under Architect → Security

| Research | Defenses |
| --- | --- |
| Available immediately | Timber palisade, wooden spikes, barricaded door, tin can alarm, fire trap, wooden snare |
| Stonecutting and Smithing | Reinforced wall, barbed wire, steel security door and reusable brace, lookout tower, field trench |
| Autodoors and Microelectronics | Blast door, electric fence, automatic ram trap, motion sensor, UV floodlight |
| Mechanical defenses after Smithing (600 points) | Retractable spikes and emergency shutters |
| Automated security after Microelectronics (1,200 points) | Security console and sensor-controlled UV lights |
| Both Nightwatch projects, in either order | Add motors to existing spikes and shutters for remote commands and lockdowns |

Keep an awake colonist within four cells of a lookout tower. Its sight range is 28 cells. A powered motion sensor detects through walls within 15 cells. A UV floodlight burns zombies within nine cells in line of sight. Cutting power stops electrical effects and slows the blast door. A fire trap is single-use and can ignite your own base.

## Defend an entrance

Select a defense and choose a colonist for the job, or select the colonist and right-click the defense. The worker needs a reachable spot next to the device. Keep a safe route to the controls.

- A **wooden snare** costs 20 wood and catches one target for five seconds at normal speed. Construction workers reset spent snares for free inside the home area. They skip forbidden, burning or marked-for-deconstruction snares and wait while standing zombies are within 12 cells. You can disable automatic resets in Nightwatch settings or order a reset manually.
- **Fit brace** on a steel security door uses a reachable stack of 15 steel. A braced door takes 40% less damage and blocks passage. Remove and refit the brace without spending more steel. The first refit on an older save replaces the original door in place.
- **Retractable spikes** cost 40 steel per tile. Raised spikes slow everyone and stab eligible targets. Lower them to clear a road.
- An **emergency shutter** costs 80 steel. It starts open. A closed shutter stays sealed until ordered open. A pawn, item or corpse in the doorway prevents closure.

Choose **Options → Mod settings → Nightwatch → Trap targeting**. The default **Zombies only** includes undead animals. **All hostiles** adds enemies such as human raiders. **Realistic traps** can injure your own colonists, visitors and livestock. This setting affects only wooden snares and retractable spikes. Main menu settings become defaults for new colonies. Settings changed during play belong to the current save.

### Automate North Gate

1. Build a security console, motion sensor and UV floodlight. Supply power to all three. The console works without an operator.
2. Select the console, open **Defense groups**, choose **+ Group**, type a name and press **Rename**. Link a sensor and light. You can also use **Assign group** on the device. Each device belongs to one group on its map.
3. After both projects, select a shutter or retractable spike tile and choose **Install motor**. A colonist brings one component. Connect the motor to power and link the device to North Gate.
4. Choose what the group detects. **Zombies only** is the default. **All hostiles** lets raiders trigger an alarm. Friendly traffic never triggers an alarm. Detection is independent of trap damage. A raider can trigger spikes and cross them unharmed if traps target only zombies.
5. Choose the response. **Confirm closure** turns on linked UV lights and raises spikes, then waits for your approval to close shutters. **Automatic** also closes shutters as soon as the doorway clears. **Manual** only warns you. Other groups keep their own settings.

**Hold open** protects a retreat route until you cancel it. It overrides a closure order even after a reload or blackout. Spikes remain separate, so check friendly fire before retreating. Once sensors see no threat, automatic lights and spikes return to their prior settings. Shutters stay closed. **Lock down group** keeps defenses active until you choose **End lockdown**.

**Shutter still open** means a closure order hasn't finished. Check the console for the number of open and unpowered shutters. Clear the doorway, restore motor power or send a colonist to crank the shutter closed. Confirmed orders apply to the open shutters you approved and survive a reload or loss of sensor contact. To cancel a queued closure, use **Hold open** locally or with a powered motor, switch the group to Manual or unlink that shutter.

Moving spikes to a different group preserves your last manual order. A temporary alarm in the old group won't turn into a permanent order to keep them raised. **End lockdown** restores manual settings even if sensors are offline. Unpowered motors wait for power to return. A live threat can still trigger an automatic response.

If the console loses power, remote commands stop. Independently powered groups keep working. If the perimeter loses power, electrical effects stop and mechanical defenses keep their positions. Order a colonist to crank them locally.

### Sound the siren and evacuate

At a powered console, choose **Sound siren** to play a warning. Enable **Siren on contact** in a defense group for an audible warning when it detects a threat. Automatic warnings share a five-second cooldown at normal speed.

Choose **Set rally point** and pick a visible, clear cell. Check the route before confirming **Evacuate**. This sounds the siren and replaces current orders for available, awake, undrafted colonists. They seek separate reachable spots within four cells of the rally point and wait there for ten seconds at normal speed. The game reports how many received orders. Check anyone left behind, especially patients, sleeping pawns and rescuers carrying someone. A sensor alarm never orders an evacuation.

### Check coverage and power

Open **Defense groups → Map overlay** at a powered console. Pick a group in the small window and pan around the map. Cyan outlines show the 15-cell range of each powered sensor. Green outlines mark powered devices and red stripes mark devices without power. **Find outage** visits each unpowered link in turn. **Console** returns to that group's controls. The overlay runs live and closes if you leave the map or lose the last powered console.

### Power and materials

| Equipment | Steel | Components | Standby | Active |
| --- | ---: | ---: | ---: | ---: |
| Shared console | 100 | 4 | 120 W | 120 W |
| One sensor, UV light, shutter, spike tile and two motors | 210 | 6 | 155 W | 505 W |
| First entrance including console | 310 | 10 | 275 W | 625 W |

Each motor draws 30 W. Linked lights draw 10 W on standby. Unlinked lights keep their original behavior. Allow extra resources for walls, power generation and wiring.

## Optional mods

Combat Extended gets a humanoid body profile and a bite with separate penetration values. Vanilla Furniture Expanded – Security and Architect get distinct Nightwatch labels for overlapping construction choices. The patches activate only with their matching mods. Those mods retain their own dependencies. See [the test record](TESTING.md) for coverage and limitations.
