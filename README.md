# Nightwatch — The Seventh Night

Nightwatch is a standalone zombie survival mod for **RimWorld 1.7**. Choose **Mara Nightwatch** as your storyteller and you have two nights to fortify your colony. On the seventh night, the horde arrives from up to three directions. Stay out of sight and keep the noise down.

![Mara Nightwatch on the air at dusk](Nightwatch/About/Preview.png)

New campaigns default to a **500-zombie limit per settlement**. Adjust it from 10 to 1,500 in Nightwatch settings. Waves grow with your colony and ease off after losses. With mutants enabled and no boss alive here, Night 7 sends one boss even at the limit. Escorts and later bosses need space. Later hordes have a 30% boss chance.

[View all 20 mutants](Dist/Nightwatch-Mutants.png) · [Read the field guide](Nightwatch/README.md#mutant-field-guide) · [See 1,500 zombies in game](Dist/Nightwatch-1500.png)

## Install and start playing

The base game is enough. The [Nightwatch folder](Nightwatch/) includes the compiled mod.

1. Copy the **Nightwatch** folder into RimWorld’s **Mods** directory. Check that `Mods/Nightwatch/About/About.xml` exists.
2. Open **Mods** in RimWorld and enable **Nightwatch — The Seventh Night** after **Core** and any [supported optional mods](Nightwatch/README.md#optional-mods). Apply the changes and restart when prompted.
3. Select **Mara Nightwatch** when starting a colony. To try an existing colony, load a **copy of your save** and switch to Mara in the gameplay options.

Switching away from Mara pauses future waves. Existing zombies and infections stay active. To remove the mod, return to a save from before you enabled it.

## Survive by sound and sight

Every seventh night, idle zombies already on the map slowly walk toward your settlement, even at the population limit. Open **Watch** before dusk to see estimated arrivals and the total threat.

Pistols, rifles, shotguns and turrets have different ranges. Heavy weapons and loud explosions carry across the map. Distant zombies hear a direction. Nearby listeners can pinpoint the source, and the Broodmother can share what she hears. [See hearing ranges and stealth tips](Nightwatch/README.md#stay-quiet-after-dusk).

Use **Watch → Sound preview** to plan a diversion. Wind a noise decoy, upgrade it with a receiver for three remote power modes, or set individual carry targets for throwable decoys. [Learn how to divert the horde](Nightwatch/README.md#divert-the-horde).

[Watch forecast and treatment list](Dist/Nightwatch-Forecast.png) · [Maximum power sound preview](Dist/Nightwatch-Sound.png)

**Survive until 06:00** with at least one living colonist at home to earn a reward on a scheduled wave night with zombies present. Downed colonists count, including patients being carried to safety. Direct sun halves movement speed and melee damage for most zombies. Only zombie corpses burn away in the sun.

**[Final Transmission](Nightwatch/README.md#final-transmission)** is an optional defense at newly generated military bases. Start the radio, watch the announced map edge and protect it for two minutes. Collect the military cache and bring it home.

At dawn, use **Watch → Find next** to locate stragglers in explored areas. Check **Gray fever** for urgent treatment deadlines and **Defense readiness** for spent snares, unfinished closures and power failures.

## Recognize former colonists

The dead keep their faces, hair, clothing and injuries. Armor still works. Strip the body before it rises or recover the gear after the fight, before direct sunlight destroys the remains. [See how reanimation and wave armor work](Nightwatch/README.md#recognizing-the-dead).

[Living colonists](Dist/Nightwatch-Alive.png) · [The same people after rising](Dist/Nightwatch-Risen.png) · [Further injuries during combat](Dist/Nightwatch-Injuries.png) · [300 zombies](Dist/Nightwatch-Horde.png)

Compare [living Biotech and modded pawns](Dist/Nightwatch-Xenotypes-Alive.png) with [the same group after reanimation](Dist/Nightwatch-Xenotypes-Risen.png). Their clothes keep their original dyes. Visible gene features come from the pawn's own graphics.

## Survive the first week

| When | What to do |
| --- | --- |
| Nights 1–2 | Build a palisade, a barricaded door and wooden snares under **Architect → Security**. No new waves arrive yet. |
| Nights 3–6 | At 20:00 local time, click the dusk alert to find the wave’s entry point. Stay quiet and out of sight. Ordinary waves wander until they find a lead. |
| Night 7 | Listen for Mara’s warning. The horde approaches the outskirts before wandering. A Broodmother can share sightings and sounds with every zombie on the map, day or night. |
| Night 8 | No new wave arrives the night after a horde. Repair defenses and reset snares while keeping watch for stragglers. |

**Watch for gray fever.** Infected colonists and animals can rise after death. Send a caravan to search abandoned hospitals for dawn serum, or watch for the *Last call for dawn serum* quest.

Adjust wave limits, mutant frequency and trap targeting under **Options → Mod settings → Nightwatch**. Changes made during play apply to the current campaign.

## Guides and development

- [Player guide](Nightwatch/README.md) covers bite treatment, scavenging, mutants and automated defenses.
- [Test record](Nightwatch/TESTING.md) lists tested scenarios and known limitations. Combat Extended support is provisional.
- [Build guide](BUILD.md) explains how to rebuild the DLL, run checks and package the mod with PowerShell and the .NET 10 SDK.
