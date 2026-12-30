# Nightwatch — The Seventh Night

Nightwatch is a standalone zombie survival mod for **RimWorld 1.7**. Choose **Mara Nightwatch** as your storyteller and you have two nights to fortify your colony. On the seventh night, the horde arrives from up to three directions. Stay out of sight and keep the noise down.

![Mara Nightwatch on the air at dusk](Nightwatch/About/Preview.png)

New campaigns default to a **500-zombie limit per settlement**. Adjust it from 10 to 1,500 in Nightwatch settings. Waves grow with your colony and ease off after losses. Each seventh-night horde has a 30% chance of a boss when mutants are enabled.

[View all 20 mutants](Dist/Nightwatch-Mutants.png) · [Read the field guide](Nightwatch/README.md#mutant-field-guide) · [See 1,500 zombies in game](Dist/Nightwatch-1500.png)

## Install and start playing

The base game is enough. The [Nightwatch folder](Nightwatch/) includes the compiled mod.

1. Copy the **Nightwatch** folder into RimWorld’s **Mods** directory. Check that `Mods/Nightwatch/About/About.xml` exists.
2. Open **Mods** in RimWorld and enable **Nightwatch — The Seventh Night** after **Core** and any [supported optional mods](Nightwatch/README.md#optional-mods). Apply the changes and restart when prompted.
3. Select **Mara Nightwatch** when starting a colony. To try an existing colony, load a **copy of your save** and switch to Mara in the gameplay options.

Switching away from Mara pauses future waves. Existing zombies and infections stay active. To remove the mod, return to a save from before you enabled it.

## Survive by sound and sight

A horseshoe landing draws nearby zombies. Rifle fire carries farther. Sound travels through open doors and around corners, and thick walls muffle it. Zombies investigate the last sound or sighting, break through obstacles and lose interest as the area quiets down. [See hearing ranges and stealth tips](Nightwatch/README.md#stay-quiet-after-dusk).

At dawn, use **Watch → Find next** to locate stragglers in explored areas. Use **Defense readiness** to check spent snares, unfinished closures and power failures.

## Recognize former colonists

The dead keep their faces, hair, clothing and injuries. Armor still works. Strip the body before it rises or recover the gear after the fight, before direct sunlight destroys the remains. [See how reanimation and wave armor work](Nightwatch/README.md#recognizing-the-dead).

[Living colonists](Dist/Nightwatch-Alive.png) · [The same people after rising](Dist/Nightwatch-Risen.png) · [Further injuries during combat](Dist/Nightwatch-Injuries.png) · [300 zombies](Dist/Nightwatch-Horde.png)

Compare [living Biotech and modded pawns](Dist/Nightwatch-Xenotypes-Alive.png) with [the same group after reanimation](Dist/Nightwatch-Xenotypes-Risen.png). Their clothes keep their original dyes. Visible gene features come from the pawn's own graphics.

## Survive the first week

| When | What to do |
| --- | --- |
| Nights 1–2 | Build a palisade, a barricaded door and wooden snares under **Architect → Security**. No new waves arrive yet. |
| Nights 3–6 | At 20:00 local time, click the dusk alert to find the wave’s entry point. At 06:00, sunlight starts burning exposed zombies. Check under roofs for survivors. |
| Night 7 | Expect a horde every seventh night. Watch for survivors already inside your perimeter. |
| Night 8 | No new wave arrives the night after a horde. Repair defenses and reset snares while keeping watch for stragglers. |

**Watch for gray fever.** Infected colonists and animals can rise after death. Send a caravan to search abandoned hospitals for dawn serum, or watch for the *Last call for dawn serum* quest.

Adjust wave limits, mutant frequency and trap targeting under **Options → Mod settings → Nightwatch**. Changes made during play apply to the current campaign.

## Guides and development

- [Player guide](Nightwatch/README.md) covers bite treatment, scavenging, mutants and automated defenses.
- [Test record](Nightwatch/TESTING.md) lists tested scenarios and known limitations. Combat Extended support is provisional.
- [Build guide](BUILD.md) explains how to rebuild the DLL, run checks and package the mod with PowerShell and the .NET 10 SDK.
