---
name: Bug report
about: Report a reproducible bridge or adapter problem
title: "[Bug] "
---

For security issues, follow SECURITY.md instead. Remove personal identifiers, full local paths and unrelated logs.

## Expected and actual behavior

Describe the action, what you expected to feel and what happened.

## Setup

- Bridge and adapter versions, if installed
- Windows build, GERONIMO build and OpenXR runtime
- Controller, vest model and bHaptics Player version
- Master strength, weapon override, audio, Flash assist, Grip assist and adapter status
- For recoil, include firing hand, Calibration trigger indication, hand lock, stock side, trigger filtering and raw rumble setting
- For explosions, include Dynamic blasts, retrigger interval and approximate number of bangs heard and felt

## Reproduction

1. Start from a known profile.
2. Describe the smallest repeatable sequence.
3. Include frequency and whether a single Test preview works.

## Diagnostics

Use **Diagnostics → Export log** and paste only a few redacted rows with source, event, result and delay. Say whether the effect was absent, filtered or submitted without a felt pulse. Include whether the issue occurred during solo play, simulation or replay.
