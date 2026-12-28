---
version: 1
slug: "website-index-html"
primary_target: "website/index.html"
related_targets: []
---

# Habitan website: landing page

Scope: the public landing page for Habitan, one page, German and English with a language switch. Visitor mode: Persuade. Desktop and phone, equal weight.

Audience and job: people who want a habit tracker and may know *Atomic Habits*. They must understand what Habitan is, feel that it looks far better than the usual tracker, and download it. Action: two direct downloads, Android APK and Windows installer. Proof: the page plays the app's own mechanism (pouring glaze into a tile) in front of them as they scroll, before they install anything. The four things to believe: it looks great, it follows the Atomic Habits method, it is private with no account, phone and PC are equals.

Constraints:
- Inherits the app's world from DESIGN.md (glaze, grout, cobalt accent, Figtree, oxblood for Break). The site may go bigger and must be real 3D (user's words: "etwas mehr" and "auf jeden Fall 3D").
- All Habits shown are examples and are labelled as examples. No invented claims: no prices, user counts or ratings.
- Reduced motion and devices without WebGL get a static tile that still pours.

## Direction contract

THESIS: The visitor watches a first Habit get glazed before installing anything. One oversized ceramic tile in the middle of the page takes every Check-in as they scroll. This refuses the category page of a headline beside a phone mockup above three feature cards.

OWN-WORLD: The whole page is a grout wall with the 26px grid, tinted by a thin wash of the glaze the visitor picked, so the page changes colour with them. One thick tile with a gloss bar, a meniscus and a dark side edge. The twenty kiln glazes are chunky square pots. Bisque panels hold controls. Cobalt is kept for the wordmark and the primary download. Break turns the tile into an oxblood outline with notches. Display type is Figtree 800 at 112px, ink.

STORY: The visitor only scrolls. The hero stays put while Water takes three Check-ins and is Met, then the tile turns to Gym (weekly) and Saving (monthly), each in its own glaze. Scrolling on sets that same tile into a wall of twelve weeks, where one missed tile does not break the Streak. The tile flips to Break and takes its second notch. It then appears on a phone and in a window at once, where one more Check-in arrives on the phone and the PC catches up, synced through the visitor's own OneDrive with no account. The page ends on the two downloads.

FIRST VIEWPORT: One centred headline line across the top ("Glasier dein erstes Habit."). Below it three parts: a bisque panel on the left (three example Habits with the one on show marked, six glazes with the one in use marked, and what one Check-in adds), the 440px tile in the centre turned in 3D and filled to its Progress, and on the right the Streak numeral at 132px with the two download buttons under it, Android in cobalt and Windows in bisque. On a phone the order is headline, tile, controls, downloads.

FORM: The Kiln ("Der Brennofen"), position 4 of 7 on my ordered list. seed:01c275f9ac46d728. Signature move: scrolling checks in, and glaze rises one Step with a settle on the pour easing `cubic-bezier(.16,1,.3,1)`; at the Goal the cobalt Met rim fires with a gloss sweep. Motion grammar: the tile is one object that never leaves the page. It tilts with the pointer, scroll checks it in and moves the camera around it (pull back to the wall, flip to Break, split onto two devices). Nothing else animates on its own.

FINISH: unreviewed and undocumented is unfinished; this build ends with the finish review, the verdict, DESIGN.md, and every shipping raster carrying its provenance

## Decisions

- 3D is WebGL with three.js, vendored in `website/vendor/` so the page loads nothing from a third party.
- The site lives in `website/` as a static page with no build step.
- Downloads point at the latest GitHub Release of the repository.
- The chosen sketch is `.impeccable/mocks/decision/brennofen.html`; the build matches its arrangement.
- Four things belong to the site alone and are not part of DESIGN.md: grout tinted by the chosen glaze, the dark ceramic side edge on buttons and pots, the cobalt download tile, and the Met rim drawn as a 3D frame.
- On phones the tile's stage sticks to the top while the controls scroll beneath it.
- The close is one large cobalt tile set into the wall (`.field`, with a ceramic edge) that holds the headline, the tile and the two downloads. The six questions and the update notes follow on the grout wall in ink, not on cobalt: the owner found the full cobalt field too glaring (28 December 2026).
- The newest version's update notes stand under the questions (`#neu`, nav link "Updates"), in both languages. Only what is new stays in view; Changed, Removed and Good to know sit behind one summary. For a release the block in `index.html` is replaced; `docs/changelog.md` holds the German text. The owner asked for the log, and for this split from now on, on 28 December 2026.
- Between the downloads and the notes stand six questions people ask before a download (price, iPhone, where the data is, installing on Android, starting on Windows, updates). "No purchase, no subscription, no ads" is the owner's wording, confirmed on 28 December 2026.
- The wall always shows Water, the daily example, whatever Habit the visitor picked: its tiles are days, and its Streak is the one its misses add up to. The copy says so.
- No screenshots of the real app (the owner's choice). The three method points are small pieces of the app drawn as bisque slabs with a ceramic edge, set straight on the wall (the owner found them odd when they leaned, 28 December 2026); phone and window are turned towards each other with a side edge, their tiles lie flat on them (`data-flat`), and a dot runs along the OneDrive line while a change travels to the PC.
- `legal.html` carries the legal notice and the privacy policy, taken from the owner's portfolio and changed only where this site differs (what it is, fonts and three.js, downloads from GitHub, the `lang` entry in local storage, a paragraph on the app). Its hosting paragraph names the portfolio's server and is only true if the site is hosted there.
- `og.png` (1200 by 630) is a headless capture of the site's own hero tile at its Goal, beside the wordmark and the glaze ramp; no outside imagery.
- The visitor only scrolls and never taps, picks or types (the owner asked for this on 28 December 2026): the page plays three example Build Habits (water daily, gym weekly, saving monthly) in the hero and coffee to Break in its own section, each with its own icon, unit and glaze. What has happened depends on the scroll position alone, so scrolling back undoes it. On a wide screen at least 720 px high the hero is pinned for 3.4 screens; elsewhere the Check-ins come while it scrolls by. Six of the app's twenty glazes are shown, in the panel; the strip of twenty pots is gone.

## Unresolved decisions

- No GitHub Release exists yet, so the download buttons lead nowhere useful until one is published. The page must not be hosted before then.
- The Android and Windows buttons link straight to `releases/latest/download/Habitan.apk` and `Habitan-Windows.zip`, the two files `.github/workflows/release.yml` publishes; the nav button points at `/releases/latest`. The links are dead until that workflow has run once.
- Hosting is not set up. Until it is, `og:image` holds a relative address, which link previews do not accept: it needs the site's full address.
