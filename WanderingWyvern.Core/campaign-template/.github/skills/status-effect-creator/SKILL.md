---
name: status-effect-creator
description: Create or edit a custom Status Effect / Condition folder for this D&D campaign repo, following the folder structure, metadata rules, evergreen-content rule, and image conventions. Use when asked to add, invent, or edit a custom status effect, condition, curse, disease, or magical affliction.
---

# Status Effect creator

Ask for anything not already given: the status effect's name, its category (Condition, Curse, Disease, Magical, Poison, Environmental, Mental, or Blessing/Buff), a short seed for its flavor/visuals and mechanical effects, and how it is triggered or cured/removed.

If editing an existing status effect, read `StatusEffects/<kebab-case-name>/<kebab-case-name>.md` (or flat `StatusEffects/<kebab-case-name>.md`) first and preserve established canon and mechanics unless explicitly asked to change them.

## Structure

Create a folder `StatusEffects/<kebab-case-name>/` containing:
- A description file (e.g. `<kebab-case-name>.md`) explaining flavor, mechanical rules, triggers, and cure/removal conditions.
- Optionally an image/icon file (e.g. `<kebab-case-name>.png` and/or `<kebab-case-name>.icon.png`), if generated.
- Optionally a `logboek.md` — a DM-facing log if the status effect evolves across sessions (skip it for simple static conditions).

**CRITICAL METADATA RULE:** The top of the description file `<kebab-case-name>.md` MUST include the following fields directly below the main heading:
`**Type Status:** [Condition / Curse / Disease / Magical / Poison / Environmental / Mental / Blessing]`
`**Ernst:** [Licht / Matig / Ernstig / Dodelijk / Positief]`
`**Duur:** [duration, e.g. 1 minuut, Tot een Long Rest, Tot genezen]`
`**Redding:** [saving throw & DC, e.g. CON Save DC 14, Geen]`
`**Herstel:** [how to remove/cure it, e.g. Lesser Restoration, succesvolle save]`
`**Stapelbaar:** [Ja / Nee]`
`**Samenvatting:** [one-line mechanical summary shown as tooltip in the Combat Tracker]`

## Recommended sections

- `## Beschrijving & Smaak` — In-world visual, sensory, and narrative description of what happens to an afflicted creature.
- `## Mechanische Effecten` — Clear, unambiguous 5e rules (action economy, attack rolls, ability checks, saving throws, movement, damage over time, or stage progression if stackable).
- `## Oplopen & Herstel` — Triggers, initial saving throw, repeat saving throws (start vs. end of turn), and what ends or cures the effect.
- `## DM-notities` — Edge cases, interactions with standard 5e conditions or immunities, and table tips.

## Hard rule: keep the status effect file strictly evergreen

`<kebab-case-name>.md` covers only settled rules, flavor, and mechanics. **Never** add session-specific plans (e.g. 'the players will contract this in session 4's crypt') — that belongs in the relevant session's `outline.md`/`script.md`. Reference the status effect from there via a link or inline `` `StatusEffects/x/x.md` `` code-path instead of duplicating its rules.

## Images

- Optional full illustration, named after the status effect, inside the folder (e.g. `StatusEffects/drakenkoorts/drakenkoorts.png`) — roughly 16:9 or 3:4, print-ready. Rendered in the entity modal.
- Optional square icon, same base name plus `.icon` (e.g. `drakenkoorts.icon.png`) — used for the compact card grid in the Campaign Viewer. Not required; falls back to the full image, then a placeholder.

## Always

- Kebab-case folder/file names.
- One status effect per folder.
- Cross-reference related entries with relative Markdown links (or inline `` `StatusEffects/x/x.md` `` code-path references — both render as clickable popups in the Campaign Viewer).
- Write the actual content in whichever language this campaign's `copilot-instructions.md` specifies.
- Check `Lore/` and existing `StatusEffects/` before inventing names/mechanics that might conflict with established canon or duplicate existing conditions.
