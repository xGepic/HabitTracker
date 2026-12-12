---
version: 1
slug: "design-index-html"
primary_target: "design/index.html"
related_targets: []
---

# Habitan app shell: design prototype

Scope: the whole app UI (Today, Habit detail, Heat maps, Scorecard, Archive, Settings, Habit editor) as a static HTML/CSS prototype. Its stylesheet becomes the Blazor Hybrid stylesheet. Visitor mode: Operate. It runs on an Android phone and in a Windows window, with equal weight.

Audience and job: one person logging Check-ins in about a second and reviewing momentum. Per PRODUCT.md guardrails, the first glance shows current Progress and momentum with equal weight. It must not be busy and must not look like a template.

Constraints:
- Cobalt is the default accent. Three accents are selectable: Cobalt, Jade (#1F7A64) and Amber (#9A5714).
- Break Habits use a dark oxblood-red glaze, not orange.
- One theme only, no dark mode.
- Fonts are self-hosted, because the app works offline.

## Direction contract

THESIS: Every Period is a glazed tile. Check-ins pour glaze into it until it is Met, and history is a tiled wall. This refuses the category's white rounded cards with green checkmarks and progress rings.

OWN-WORLD: The ground is pale grout grey (#E6EAE8) with a faint 26px grout grid. Rows are bisque panels (#F7F9F8). Ink is deep slate (#1E2A2F). Habit glazes come from a fixed kiln set. The cobalt accent (#2747A8) appears only on Met rims, the active tab, the week strip, the primary action and the overall heat maps (amended after review). Text links are ink. Build tiles fill from the bottom with a glossy highlight. Break tiles are outlined in oxblood (#8E2B2B) and take one notch per occurrence. Exactly two depth layers exist: wall and tile.

STORY: You see today's date and how the week went. Each Habit's tile shows Progress, with its Streak beside it. Tap a tile to pour one Step, long-press to enter an amount. Open a Habit to see its wall. Heat maps show the whole wall for daily, weekly and monthly Habits.

FIRST VIEWPORT: Phone layout:
- Top left: the Habitan wordmark in cobalt, a large day name, and "date · N of M on track".
- Top right: arrows to step to the previous or next day.
- Below: a 7-tile week strip, each tile filled by that day's share of daily Habits Met, with today outlined.
- Then Groups as small caps labels, each holding rows: tile on the left, name and Progress in the middle, Habit Stack cue in italics, Streak numeral and unit on the right.
- A bottom tab bar: Today, Heat maps, Scorecard, Settings.

On desktop, the list sits in a left column and the Habit detail in a right pane. The primary action is the tile itself.

FORM: Glaze & Grout (glazed ceramic tile walls), position 6 of 7 on my ordered list. seed:53c439bf5b81d8e0. Signature move: pouring glaze. A tap raises the glaze level in the tile with a short settle, and reaching the Goal fires the cobalt rim.

FINISH: unreviewed and undocumented is unfinished; this build ends with the finish review, the verdict, DESIGN.md, and every shipping raster carrying its provenance

