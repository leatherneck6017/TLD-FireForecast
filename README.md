# Fire Forecast

[![Total Downloads](https://img.shields.io/github/downloads/leatherneck6017/TLD-FireForecast/total.svg?label=total%20downloads)](https://github.com/leatherneck6017/TLD-FireForecast/releases)
[![Latest Downloads](https://img.shields.io/github/downloads/leatherneck6017/TLD-FireForecast/latest/total.svg?label=latest%20downloads)](https://github.com/leatherneck6017/TLD-FireForecast/releases/latest)

Vanilla's ADD FUEL panel already shows how long a fire has left and how hot it is. It doesn't show what the highlighted piece of fuel will add. Fire Forecast does: a label under the stats box, like `ADDS +1H 30M, +6°C`. Units follow the game's °C/°F and duration formatting.

![ADDS label under the stove's stats box with CEDAR FIREWOOD highlighted](imgs/FireForecastInGame.jpg)

If a piece is too big for the fire's remaining room, you'll see `WON'T FIT` instead. Coal that's too early shows `TOO SOON FOR COAL` with the minutes left, like `TOO SOON FOR COAL (12M)`, and `TOO WINDY` when the fire would blow out. A piece that won't fit is refused outright. Vanilla doesn't add part of it.

Vanilla fire mechanics only. If [FireOverhaul](https://github.com/Fuar11/FireOverhaul) is installed, the label is hidden. That mod replaces fuel adding entirely.

## Features

- Shows how much burn time and heat the highlighted fuel will add, just below the stats box.
- Accounts for the item's condition and your Fire Starting skill (read live, so skill mods are picked up automatically).
- Heat is a delta, so in Fahrenheit a +5°C add shows as +9°F, not +41°F.
- If you've got [FireAddons](https://github.com/ttr/tld-fireAddons) installed with embers turned on, the preview already accounts for that. For wood, coal, and charcoal (not cattail, tinder, sticks, or books), FireAddons takes a cut of the burn time, 20% of the item's raw hours by default, and banks it as embers, as long as the fire is under 11 hours and the ember bank isn't full. The `ADDS` time you see is what's left after that cut, so it matches what the fire actually gains.
- FireAddons takes that ember cut even when the fuel is refused. If a log shows `WON'T FIT`, clicking ADD FUEL still shortens the fire. That's FireAddons doing it, not this mod. When that would happen, the label warns you, e.g. `WON'T FIT (EMBERS STILL TAKE 24M)`.

## Requirements

- The Long Dark (tested on v2.61)
- MelonLoader 0.7.2

## Installation

1. Download the latest release and extract it.
2. Copy the `FireForecast` folder into your game's `Mods` folder (for example, `E:\SteamLibrary\steamapps\common\TheLongDark\Mods`), so it looks like this:

   ```
   TheLongDark
   └── Mods
       └── FireForecast
           ├── FireForecast.dll
           └── manifest.json
   ```

   MelonLoader only loads a mod in a subfolder when `manifest.json` is next to the DLL, so keep both files together.
3. Launch the game.

If you previously installed the FuelPreview probe, remove `Mods\FuelPreview\` so you don't have both loaded.

## Settings

Run the game once, then open `UserData/MelonPreferences.cfg` and look for `[FireForecast]`:

- `DebugLog` (default `false`): writes extra diagnostics to the MelonLoader log. Turn it on if the add time looks wrong, and include `MelonLoader/Latest.log` when you report it.

## Credits

- Hinterland Studio for creating this amazing game
- Other TLD modders for inspiration and reference materials
- The TLD Modding Discord server for guidance, testing, and feedback
- Modding Framework and Libraries: MelonLoader, Harmony (HarmonyLib), and Il2CppInterop

## Building from Source

1. Clone or open the project in Visual Studio / .NET SDK targeting `net6.0`.
2. Update `TLDPath` in `src/FireForecast/FireForecast.csproj` to point to your The Long Dark installation directory (currently set to `E:\SteamLibrary\steamapps\common\TheLongDark`).
3. Build the project so references from `$(TLDPath)\MelonLoader\net6\*.dll` and `$(TLDPath)\MelonLoader\Il2CppAssemblies\*.dll` resolve.
4. On a successful build, `BuildActions.targets` copies `FireForecast.dll` and `manifest.json` into `Mods\FireForecast\` automatically.

## Issues

If you encounter any, please report them on the [GitHub Issues](https://github.com/leatherneck6017/TLD-FireForecast/issues) page or contact me directly on the [TLD Modding Discord](https://discord.gg/tldmodding) (@leatherneck6017).

## AI Disclaimer

AI tools were consulted during the development of this mod as part of my learning process for exploring The Long Dark's IL2CPP APIs and troubleshooting. All code was tested and verified in-game.

## License

This project is open source and available under the [MIT License](LICENSE.txt).
