# Product

<!-- impeccable:product-schema 1 -->

## Platform

web

(The UI is HTML/CSS rendered by .NET MAUI Blazor Hybrid inside a native app on Android and Windows. Its design language is the app's own, not Material or Fluent, but it must respect native expectations on both devices: the Android back gesture, touch targets, and Windows window resizing with mouse and keyboard.)

## Stack

.NET MAUI Blazor Hybrid. Targets are Android and Windows. Local storage is SQLite, and sync goes through the user's OneDrive. See docs/adr/0001 and docs/adr/0002.

## Users

One person, the owner. They track their own habits *Atomic Habits*-style on an Android phone and a Windows PC, and use both devices equally: logging and reviewing are both done on each, so neither layout leads.

## Product Purpose

A personal habit tracker for daily, weekly and monthly Habits, both Build and Break. It has never-miss-twice Streaks, Habit Stack cues, a Scorecard and heat maps, and syncs through OneDrive with no effort from the user. Success means it replaces Table Habit, which works fine but doesn't look good. Full scope: docs/spec-v1.md. Vocabulary: GLOSSARY.md.

## Positioning

It is built around the *Atomic Habits* method rather than generic task-ticking:
- Habits have Periods with no due dates.
- Habits can be built or broken.
- Streaks forgive a single miss, and single misses are never flagged.
- Habit Stacks and a Scorecard are built in.

Amounts log in one tap.

## Operating Context

- On the phone: quick taps through the day, sometimes on the go.
- On the PC: a larger window, used for the same jobs.
- Logging must take about a second.
- Reviewing happens on the heat maps and the Habit detail screen.

## Capabilities and Constraints

- These are fixed by the spec:
  - Each Habit has a colour, an icon and one of four display styles (bar, ring, dots, mini heat map of 12 Periods).
  - Tap adds one Step, and a long-press enters a custom amount.
  - The user can step back through dates to backfill.
- One theme only, with no light/dark switch. The user chooses one of three accent colours in settings.
- Build and Break Habits must be clearly distinguishable.
- The tone is encouraging, never scolding: no flags for a single missed Period.
- Out of scope: reminders, identity grouping, import/export (spec, Out of Scope).
- The app is named **Habitan**.

## Brand Commitments

The name is **Habitan**. The look should be much better than Table Habit, which serves as an anti-reference.

## Evidence on Hand

There is no real content yet. Example Habits used in the design discussion: drink 2 L water daily, gym 3× per week, review finances monthly, no cigarettes, at most 2 coffees.

## Product Principles

1. Logging is instant: one tap, no dialogs for the common case.
2. Encourage, don't scold: progress is celebrated and misses are quiet.
3. History is honest: archiving or changing a Goal never rewrites the past.
4. Sync is invisible: no conflict prompts and no sync chores.
5. A personal tool, not a platform: no accounts, sharing or social features.

## Design Guardrails

The first glance must show the current Period's Progress and a sense of momentum, with equal weight. It must not feel busy (too many colours or widgets competing), and it must not look like a generic app template.

## Accessibility & Inclusion

No specific needs beyond good practice: readable contrast, comfortable touch targets, and meaning never carried by colour alone.
