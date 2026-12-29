# FleaUI for SPT 5.0.0

[Русский](README.ru.md) · [Downloads](https://github.com/sptkitchen/FleaUI/releases)

Browse the flea market by item, compare trader and player offers next to a 3D preview, and collect purchases in a cart. Pick the packages you want. KitchenItemStudio also works on its own.

| Download | What it adds | Requires |
| --- | --- | --- |
| `FleaUI-0.5.15.zip` | Catalog, item details, ammo comparison, shopping and weapon build carts | Both client and server files in the ZIP |
| `FleaUI.Brands-1.9.12.zip` | Manufacturer badges for 3,216 mapped item templates and name matching for additional items | FleaUI 0.5.15 or a later 0.5.x build |
| `KitchenItemStudio-0.1.4.zip` | Lighting, highlights, reflections and anti-aliasing for item previews | SPT only |

These are release candidates for **SPT 5.0.0 on Windows**. The project targets EFT 1.3.5.1.48982 and the IL2CPP client. The UI follows the game language in English and Russian. Other languages fall back to English for custom labels.

## Install

1. Close the game and server. Back up your profile and any custom settings. Download the mod ZIPs from **Releases**. GitHub's automatic source archives are for developers.
2. When upgrading, move previous plugin folders outside the SPT directory first. Check for older copies named `AlternativeFleaMarket`, `AlternativeFleaMarket.Brands` and the server folder `alternative-flea-market`. Keep your BepInEx configuration and any `logo-overrides.json` you want to restore.
3. Extract each ZIP into the SPT folder containing `BepInEx` and `SPT_Runtime`. Merge folders. For FleaUI, check that both `BepInEx/plugins/FleaUI/FleaUI.Client.dll` and `SPT_Runtime/user/mods/FleaUI/FleaUI.Server.dll` exist. On separate machines install the server part on the SPT host.
4. Start the server, then launch the client. Open the flea market. Press **F12** and look under **SPTKitchen** to configure your plugins. Settings from older IDs are imported when no new configuration exists.

## Using the mods

**FleaUI.** Choose **Available** to see offers your character has unlocked, including barters. An orange warning tells you what you still need to pay. A gray lock indicates a restriction such as trader loyalty. **Back** retraces your steps. **Catalog** opens the selected item's category. To restore the original interface, set **Flea Market UI Mode** to **Original**.

**FleaUI.Brands.** The public ZIP displays manufacturer names. To use your own artwork, create `BepInEx/plugins/FleaUI.Brands/Assets/` and add a transparent PNG named after a key in [brands.json](BrandAddon/brands.json), for example `colt.png`. Restart the game and press **Left Ctrl + F8** in the catalog to adjust the logos. Monochrome display and full opacity are enabled by default. Per-brand changes are stored in `BepInEx/plugins/FleaUI.Brands/logo-overrides.json`.

**KitchenItemStudio.** Choose a lighting preset or disable individual screens in F12. The mod works in inspection, handbook, weapon build and modding screens and in FleaUI. When FleaUI is present its hue and saturation control the accent light. Select **Native** under **Model AA** to reduce GPU load. Depth effects depend on the preview camera and Direct3D 11. Raid lighting is unchanged.

## Compatibility and support

UI Fixes is optional. Its slot searches require its matching server support. Other mods that replace the same marketplace or preview cameras can interfere. If the catalog is empty, check both FleaUI versions and the server log. To report an issue, include the SPT and plugin versions, game language, steps to reproduce and relevant log lines. Redact profile IDs, personal paths and session data.

To uninstall, close the game and server, then remove only the installed mod folders under `BepInEx/plugins` and `SPT_Runtime/user/mods/FleaUI`. Remove Brands together with FleaUI. KitchenItemStudio can stay installed.

## Data and network use

FleaUI sends search filters and item identifiers to your configured SPT server at `POST /alternative-flea/catalog`. The server uses the current session to check offer eligibility. Item lookups and purchases use the normal game session. Preview images are cached under `BepInEx/cache/FleaUI`. Brands and KitchenItemStudio use local files. The mods have no analytics, update checks or third-party network calls.

## Build and test

Use the .NET 10 SDK and a local SPT 5.0.0 install. Start the game once to generate the BepInEx interop assemblies. From this directory in PowerShell run

```powershell
.\build.ps1 -Test
.\build.ps1 -GameRoot "D:\Games\SPT"
```

Tests compile the production catalog, offer search, purchase planning, preview scheduling, manufacturer matching and localization code with stand-ins for game APIs. They require no player profile. The second command produces three installation ZIPs under `dist/`. The project reads references from your installation and does not install any files there.

KitchenItemStudio embeds two generated Unity bundles. To change them, install Python with UnityPy and lz4 on Windows, then run `python KitchenItemStudio/Shaders/build.py "D:\Games\SPT"` before building. The generator uses the included HLSL, a procedural reflection map and Unity 6000.5.7f1 serialization metadata from your install.

## License

Code and documentation © 2026 SPTKitchen, [MIT](LICENSE). Manufacturer names and artwork belong to their owners. No affiliation or endorsement is implied. The repository excludes third-party logo artwork.
