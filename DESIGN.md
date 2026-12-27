---
name: Habitan
description: A habit tracker where every Period is a glazed tile and history is a tiled wall.
colors:
  grout: "#E6EAE8"
  grout-line: "#D5DBD8"
  bisque: "#F7F9F8"
  bisque-sunk: "#DDE3E0"
  edge: "#C9D0CD"
  white: "#FFFFFF"
  ink: "#1E2A2F"
  ink-2: "#4E5C62"
  ink-3: "#566469"
  accent-cobalt: "#2747A8"
  accent-cobalt-soft: "#DCE3F4"
  accent-jade: "#1F7A64"
  accent-jade-soft: "#D6EAE3"
  accent-amber: "#9A5714"
  accent-amber-soft: "#F1E3D2"
  accent-ink: "#FFFFFF"
  glaze-slate: "#3D6E9E"
  glaze-jade: "#3F8A73"
  glaze-moss: "#6B8A3A"
  glaze-ochre: "#A8792A"
  glaze-teal: "#2E7C8C"
  glaze-plum: "#6E4A7E"
  glaze-graphite: "#4A5559"
  glaze-indigo: "#4F55A8"
  glaze-rose: "#B24C7C"
  glaze-red: "#C4473A"
  glaze-sky: "#8FBDE8"
  glaze-periwinkle: "#A9AEEF"
  glaze-lavender: "#C9A6E4"
  glaze-pink: "#F2A3C4"
  glaze-coral: "#F4A08F"
  glaze-yellow: "#F0D264"
  glaze-lime: "#BFD873"
  glaze-mint: "#8FD9B4"
  glaze-aqua: "#86D3D8"
  glaze-sand: "#D4C3A5"
  oxblood: "#8E2B2B"
typography:
  display:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "32px"
    fontWeight: 700
    lineHeight: 1.05
    letterSpacing: "-0.015em"
  headline:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "22px"
    fontWeight: 700
    letterSpacing: "-0.01em"
  title:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "17px"
    fontWeight: 600
  body:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "16px"
    fontWeight: 400
    lineHeight: 1.4
    fontFeature: "\"tnum\""
  meta:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "14px"
    fontWeight: 400
  label:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "13px"
    fontWeight: 700
    letterSpacing: "0.08em"
  numeral:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "40px"
    fontWeight: 800
    letterSpacing: "-0.02em"
rounded:
  cell: "3px"
  tile: "8px"
  control: "10px"
  panel: "12px"
  sheet: "18px"
  pill: "999px"
spacing:
  hair: "3px"
  row-gap: "8px"
  inset: "14px"
  gutter: "20px"
  gutter-wide: "32px"
  grout-grid: "26px"
components:
  button-primary:
    backgroundColor: "{colors.accent-cobalt}"
    textColor: "{colors.accent-ink}"
    typography: "{typography.body}"
    rounded: "{rounded.panel}"
    padding: "13px 20px"
  button-ghost:
    backgroundColor: "{colors.bisque}"
    textColor: "{colors.ink}"
    rounded: "{rounded.control}"
    padding: "10px 14px"
  button-ghost-hover:
    backgroundColor: "{colors.white}"
  icon-button:
    backgroundColor: "{colors.bisque}"
    textColor: "{colors.ink}"
    rounded: "{rounded.panel}"
    size: "44px"
  icon-button-accent:
    backgroundColor: "{colors.accent-cobalt}"
    textColor: "{colors.accent-ink}"
    rounded: "{rounded.panel}"
    size: "44px"
  input:
    backgroundColor: "{colors.white}"
    textColor: "{colors.ink}"
    rounded: "{rounded.control}"
    padding: "11px 13px"
  habit-row:
    backgroundColor: "{colors.bisque}"
    textColor: "{colors.ink}"
    rounded: "{rounded.panel}"
    padding: "10px 14px 10px 10px"
  tile-build:
    backgroundColor: "{colors.bisque-sunk}"
    rounded: "{rounded.tile}"
    size: "56px"
  tile-break:
    backgroundColor: "{colors.bisque}"
    textColor: "{colors.oxblood}"
    rounded: "{rounded.tile}"
    size: "56px"
  week-day:
    backgroundColor: "{colors.bisque}"
    textColor: "{colors.ink-2}"
    rounded: "{rounded.tile}"
    height: "52px"
  tab-active:
    backgroundColor: "{colors.accent-cobalt-soft}"
    textColor: "{colors.accent-cobalt}"
    rounded: "{rounded.control}"
    padding: "10px 12px"
  heat-cell:
    backgroundColor: "{colors.bisque-sunk}"
    rounded: "{rounded.cell}"
---

# Design System: Habitan

## Overview

**Creative North Star: "Glaze & Grout"**

Habitan is a wall of glazed ceramic tiles. Every Period is one tile; Check-ins pour glaze into it from the bottom until it is Met, and history is the wall those tiles make. The ground is pale grout with a faint 26px grout grid; Habits sit on bisque panels; ink is deep slate. Colour arrives only as glaze: a fixed kiln set for Habits, one accent glaze for the app's own voice, and oxblood for everything a Break Habit touches. Glaze is never wholly absent, though: the wall takes a little of the accent, and an empty tile already carries a thin wash of its Habit's glaze, so the app has colour before anything is logged.

Density is calm and single-handed: one row per Habit, the tile as the row's primary action on the left, the Streak numeral on the right. Nothing decorates; the gloss highlight and the pour are the only ornament, and both carry meaning (material and Progress). The system is deliberately the opposite of the category default of white rounded cards, green checkmarks and progress rings.

There is one theme. It is light, and there is no dark mode. The stylesheet is shared as-is by the .NET MAUI Blazor Hybrid app, so every rule here is also a rule for the native shell's WebView.

**Key Characteristics:**
- One light theme; accent switches by `data-accent` on `<html>` (cobalt default, jade, amber).
- Progress is a fill level, poured from the bottom with an eased settle.
- Break Habits are oxblood outlines with notches, never filled.
- Two depth layers at rest: the grout wall and the tile or panel set into it.
- One family, Figtree, self-hosted for offline use, with tabular numerals everywhere.

## Colors

A cool, desaturated ceramic neutral set carrying a small number of saturated glazes.

### Primary
- **Cobalt Glaze** (accent-cobalt): the default accent. Fills Met rims, the active tab, the week strip, the primary action, the accent icon button, the wordmark, focus rings and the overall heat maps. Its soft companion (accent-cobalt-soft) backs the active tab, the past-day banner and input focus halos.
- **Jade Glaze** and **Amber Glaze** (accent-jade, accent-amber, each with a soft companion): the two alternative accents, applied with `:root[data-accent="jade"|"amber"]`. They replace `--acc` and `--acc-soft` only. Confirmed by the user.

### Secondary
- **The Kiln Set** (twenty glazes, five to a row in the editor: ten deep ones, slate, indigo, plum, rose, red, ochre, moss, jade, teal and graphite, then a pastel of each, sky, periwinkle, lavender, pink, coral, yellow, lime, mint, aqua and sand): the per-Habit glazes a Build Habit picks in the editor. The German UI calls a glaze "Farbe". Ink on a glaze follows its lightness: near-white on a deep glaze, dark on a pastel. On the light wall a pastel used as ink (the Streak numeral, the icon on an unfilled tile) is darkened until it reads. A Habit's glaze fills its tile, its Habit heat map and its dots. The CSS also carries `--g-oxblood` in the set, but the editor's Build picker leaves it out.

### Tertiary
- **Oxblood** (oxblood, `--brk`): reserved for Break Habits (tile outline, notches, Limit-exceeded cells, Break dots) and for destructive text actions.

### Neutral
- **Grout** (grout): the app ground, with **Grout Line** (grout-line) drawn over it as the 26px grid and used for panel dividers and the rail border. Both are tinted by the accent: the grout is the base value mixed with 45% accent-soft, the line with 9% accent, so choosing Jade or Amber recolours the whole wall. The hex values above are the untinted bases.
- **Bisque** (bisque): rows, lists, map panels, the rail, the side pane and sheets.
- **Sunk Bisque** (bisque-sunk): the empty tile, the empty heat-map cell and the base the heat ramp mixes into.
- **Edge** (edge): control borders, future-day outlines, "no Period" cells and the resting link underline.
- **White** (white): input and option-card fields, plus the hover state of bisque buttons.
- **Slate Ink** (ink), **Ink 2** (ink-2), **Ink 3** (ink-3): primary text, secondary text and meta, tertiary text (Habit Stack cues, hints, placeholders).

### Named Rules
**The Accent Is the App's Voice Rule.** The accent marks only the app's own state: Met rims, the active tab, the week strip, the primary action, the wordmark, focus, the pull-to-sync banner, the overall heat maps and the Mood graph. It never colours a Habit, and text links are ink.

**The Thin Wash Rule.** A Build Habit's glaze shows at rest as a thin wash, `--wash` (18%, 30% in dark) mixed into bisque-sunk: on the empty tile, the Ring's unpoured track and unlit dots. A Met Build row carries half of it over bisque. The tile icon and the row's Streak numeral take the glaze mixed with ink (65% and 72%), which keeps them at 3:1 or better. Heat-map cells are exempt, because their empty step belongs to the Five-Step Ramp. Break Habits take no wash, and a Break Streak stays ink.

**The Oxblood Is Break Rule.** Break Habits always use the oxblood outline with one notch per occurrence and are never filled. Build Habits use the kiln set, and the Build picker never offers oxblood.

**The Five-Step Ramp Rule.** Heat maps use five fixed steps: empty (bisque-sunk), then 25%, 50% and 75% of the glaze mixed into bisque-sunk, then the full glaze. The glaze is the Habit's own for a Habit's wall and the accent for the overall maps. Two states sit outside the ramp: "no Period" (transparent with an edge outline) and "Limit exceeded" (transparent with a 2px oxblood outline).

## Typography

**Display Font:** Figtree (with system-ui, sans-serif)
**Body Font:** Figtree
**Label/Mono Font:** Figtree, tabular numerals

**Character:** A single friendly geometric sans in a variable 300–900 axis, self-hosted (latin, latin-ext, both styles) so the app works offline. Hierarchy comes from weight and size, not from a second family.

### Hierarchy
- **Display** (700, 32px, 1.05): the screen title (day name on Today, "Heat maps", "Settings").
- **Headline** (700, 22px): sheet and editor titles; map panel titles step down to 18px.
- **Title** (600, 17px): Habit names in rows, truncated with an ellipsis.
- **Body** (400, 16px, 1.4): default text and inputs. Lede text runs 15px with a 60ch limit.
- **Meta** (400, 14px): Progress lines, sub-heads, list secondary text, in ink-2.
- **Label** (700, 13px, 0.08em, uppercase): Group names and section labels inside Habit detail, in ink-2.
- **Numeral** (800, 40px, -0.02em): the momentum figure in Habit detail. The row Streak numeral is 22px/700 with a 12px unit beneath, in the Habit's glaze for Build Habits (see the Thin Wash Rule).
- **Wordmark:** "Habitan" at 800 weight in the accent, 20px in the rail, 17px in the phone app bar.

### Named Rules
**The Tabular Rule.** `font-variant-numeric: tabular-nums` is set on the body, so Progress, Streaks and amounts never jitter as they change.

**The Cue Is Italic Rule.** The Habit Stack cue is the only italic text: 13px, ink-3, beneath the Progress line.

## Layout

Three tiers, switched at two breakpoints.

- **Phone (below 860px):** one column, at most 620px wide and centred, with 20px gutters. A 72px bottom tab bar holds Today, Heat maps, Scorecard and Settings. The wordmark sits in a small app bar above the header. Habit detail and the editor open as a full-screen side sheet.
- **Rail plus list (860px and up):** a 232px sticky left rail (wordmark, tabs, footer) and the content column with 32px side padding. The amount sheet becomes a centred 420px dialog. The toast sits 28px from the bottom.
- **Rail, list and detail (1180px and up, Today only):** the columns become 232px, 420–560px and the rest, with a sticky bisque detail pane on the right (28px by 36px padding). On every other screen the pane is hidden and the main area spans the rest of the window up to 1240px. Heat map cards span that full main area.

Rhythm: screen headers take 28px of top padding; rows stack 8px apart; Groups are 18px apart; the week strip is a 7-column grid with a 5px gap; heat-map cells sit 3px apart. Every touch target is at least 44px (icon buttons 44px, tiles 56px, list rows 56px min).

## Elevation & Depth

The system is set tile, not floating card. At rest there are two layers: the grout wall, and the tile or panel set into it with a hairline lift. Gloss and inset shading make tiles read as glazed ceramic. Only transient overlays (sheet, scrim, toast, pull-to-sync banner, the Still-to-do panel) rise above that.

### Shadow Vocabulary
- **Set lift** (`box-shadow: 0 1px 2px rgba(30,42,47,.12)`): rows, map panels, lists, icon buttons and week days.
- **Glaze bevel** (`box-shadow: inset 0 2px 0 rgba(255,255,255,.6), inset 0 -2px 0 rgba(30,42,47,.08)`): the empty build tile.
- **Met rim** (`box-shadow: 0 0 0 2px var(--bisque), 0 0 0 4px var(--acc)`): a Met tile, offset from the glaze by a bisque gap.
- **Selected ring** (`box-shadow: 0 0 0 2px var(--acc)`): the row whose detail is open.
- **Sheet** (`box-shadow: 0 -8px 30px rgba(30,42,47,.18)`): the amount sheet only, over a scrim of `rgba(30,42,47,.32)`.

### Named Rules
**The Dark Wall Rule.** Dark mode (Settings → Appearance) keeps the same tokens on a dark wall: grout and bisque go dark, ink goes light, and the accents are lifted so accent text stays readable, with dark ink on accent fills. Habit glazes stay as they are. The dark grout, grout line and bisque take 30%, 45% and 16% of accent-soft, so the wall is a deep tint of the accent and not neutral black, and `--wash` rises to 30% because a thin glaze barely shows on dark bisque. The overrides live in app.css under `[data-theme="dark"]`.

**The Two Layers Rule.** Nothing rests above the tile layer. Overlay shadows exist only while a sheet, toast or the Still-to-do panel is open.

**The Gloss Highlight Rule.** Build tiles and week days carry a short white highlight bar in the top-left corner (50% white on tiles, 45% on days). Break tiles have none, because they are outlines and not glaze.

## Shapes

Gently squared ceramic. Tiles and week days are 8px squares; panels, rows and icon buttons are 12px; controls and tabs are 10px; heat-map cells are 3px (5px for month bars); quick-amount chips are full pills; the sheet is 18px at the top on phone and 16px all round as a dialog. The Ring style is the one circle: a glazed dish drawn with a conic gradient and a bisque centre. Glaze surfaces have a slightly curved meniscus at their top edge as they pour.

## Components

### Buttons
Solid and tactile, never outlined in the accent.
- **Shape:** 12px primary, 10px ghost.
- **Primary:** accent fill, white text, 700 weight, 13px by 20px padding, full width. Hover brightens it by 8%.
- **Ghost:** bisque with a 1.5px edge border, 600 weight at 14px. Hover turns the background white.
- **Icon button:** a 44px bisque square with set lift; the accent variant is the "New habit" action. Disabled is 40% opacity.
- **Text link:** ink, 600 weight, with an edge underline 3px below that darkens to ink on hover. Destructive links switch to oxblood.
- **Focus:** a 2px accent outline, 2px offset, on everything.

### Chips
- **Quick amounts:** grout pills (8px by 14px, 600 at 14px) that sink to bisque-sunk on hover.
- **Segmented control:** a grout track with a 3px inset; the checked option lifts to bisque with ink text.
- **Rating (Scorecard):** a three-way grout track; the checked segment is bisque, with positive in glaze-jade and negative in oxblood.

### Cards / Containers
- **Corner Style:** 12px.
- **Background:** bisque.
- **Shadow Strategy:** set lift (see Elevation). Inside the side pane, lists swap the lift for a grout-line inset outline.
- **Border:** none; list items divide with a 1px grout-line rule.
- **Internal Padding:** 12–14px for list items, 16px by 18px for map panels.

### Inputs / Fields
- **Style:** white fill, 1.5px edge border, 10px radius, 11px by 13px padding, 16px text. Labels are 600 at 14px; hints are 13px in ink-3.
- **Focus:** the border turns accent with a 3px accent-soft halo.
- **Amount input:** 28px at 700 weight, with the unit beside it in ink-2.

### Navigation
- **Phone:** a bisque bottom bar of five tabs (Info opens from Settings) with an icon over an 11px label, each column as wide as its label so the longest ("Einstellungen") fits at 360px, and each tab at least 44px wide. Inactive is ink-2 at 500; the active tab is accent at 700.
- **Rail:** the same tabs, laid out as 15px rows with a 12px icon gap and 10px radius. Hover shows grout; active shows accent-soft behind accent text. At its foot, once signed in, a Sync now row in the same style: the rail's stand-in for the phone's pull-to-sync.

### Habit Tile (signature)
The primary action of every row: tap to pour one Step, long-press to enter an amount.
- **Build:** a 56px tile in the thin wash of its glaze. The Habit's glaze rises from the bottom to the Progress level (`--p`) over 0.55s on the pour easing, with a meniscus and the gloss highlight. The icon is the glaze darkened with ink and turns white where the glaze covers it. When the tile becomes Met, the accent Met rim fires with a 0.6s white gloss sweep.
- **Break:** a bisque tile with a 2px oxblood inset outline, an oxblood icon and one 5px by 12px oxblood notch per occurrence. Going over the Limit tints it to 16% oxblood. It is never filled with glaze. Within the Limit it takes the same accent Met rim.
- **Variants:** Ring (the glazed dish), Dots (18px chips), Check (an empty tile that fills and takes a check mark; only for a Habit one tap finishes: a Goal of 1, no timer). Break dots are oxblood outlines that fill oxblood per occurrence.

### Week Strip
Seven 52px days, each filled from the bottom with the accent by that day's share of daily Habits Met. The label is ink over bisque and white over the glaze. Today has a 2px ink outline; the selected past day has an accent outline; future days are transparent with an edge outline.

### Heat Map Wall
A column-flow grid of 3px-radius cells on the five-step ramp. The current Period has a 2px ink outline. A legend runs from "0%" through the five steps to "100%", or to "Goal" on a Habit's own wall. Maps sit in bisque panels.
- **One grid for every Period:** every wall is 12 week-columns, each at most 28px wide (369px in all) and narrower only when the card is. Daily cells are square, in 7 rows with one column per week. Weekly cells are one row of the same squares. Monthly cells are 28px-high bars that each span four columns, with the month's short name under each.
- **Span:** every wall shows the last 12 weeks, the monthly one the last 3 months, and the span line names the range ("Last 12 weeks").

**The Shared Grid Rule.** Daily, weekly and monthly walls share one width and one column grid, so a week is the same column on every wall and a month sits over its four weeks. No wall grows with the card.

### Motion
The single easing curve is the pour, `cubic-bezier(.16,1,.3,1)`. Glaze pours in 0.5–0.55s, the sheet slides in 0.32s, and the toast rises in 0.3s. Under `prefers-reduced-motion: reduce`, all transitions and animations are removed.

## Do's and Don'ts

### Do:
- **Do** show Progress as a glaze level poured from the bottom, never as a ring of stroke or a checkmark.
- **Do** keep the accent to Met rims, the active tab, the week strip, the primary action, the wordmark, focus, the pull-to-sync banner, the overall heat maps and the Mood graph.
- **Do** draw every Break Habit as an oxblood outline with one notch per occurrence.
- **Do** use the five-step ramp for every heat map: the Habit's glaze for its own wall, the accent for the overall maps.
- **Do** set panels into the grout with the set lift (`0 1px 2px rgba(30,42,47,.12)`) and nothing heavier at rest.
- **Do** switch accents only through `data-accent` on `<html>`, overriding `--acc` and `--acc-soft`.
- **Do** keep Figtree self-hosted and tabular numerals on.

### Don't:
- **Don't** fill a Break Habit with glaze, and don't offer oxblood as a Build glaze.
- **Don't** add a dark theme or a second colour scheme.
- **Don't** colour text links with the accent; links are ink.
- **Don't** add ramp steps, gradients or continuous colour scales to heat maps.
- **Don't** float cards on large blurred shadows; only the sheet and toast leave the tile layer.
- **Don't** show the detail pane beside the list anywhere but Today at 1180px and up.
