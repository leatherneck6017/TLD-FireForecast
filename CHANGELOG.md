# Changelog

## 1.0.0

- First release of Fire Forecast: a label on the Add Fuel panel that shows how much burn time and heat the highlighted piece will add (`ADDS +1H 30M, +6°C`), or `WON'T FIT` / `TOO SOON FOR COAL` / `TOO WINDY` when those apply. The label sits just below the stats box, centered under the fire icon.
- Vanilla fire mechanics only. The preview hides itself when FireOverhaul is detected.
- Burn time uses the game's modified duration (condition and Fire Starting skill are already in that value). Heat is a delta, so Fahrenheit is converted without the +32 offset.
- The preview accounts for FireAddons embers, so the `ADDS` time is what's left after FireAddons takes its cut (wood, coal, and charcoal; default 20% of raw hours).
- FireAddons takes that ember cut even when the fuel is refused, so the fire's time drops on each try. That's FireAddons behavior, not this mod. When it would happen, the label warns you, e.g. `WON'T FIT (EMBERS STILL TAKE 24M)`.
- `DebugLog` defaults to false.
