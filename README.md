# Amazon Luna (Cloud) for Playnite

> Unofficial community plugin. Not affiliated with, endorsed by, or sponsored by Amazon. Amazon Luna is a trademark of Amazon.com, Inc. or its affiliates.

Adds Amazon Luna games to your Playnite library, with full metadata, for any of the 15 Luna countries. The plugin reads the weekly-updated Luna catalogue from a free public API, so there's nothing to scrape or schedule on your PC.

## First start

Right after you install the plugin, Playnite opens its settings so you can choose:

1. **Your Luna country:** United Kingdom, United States, Canada, Ireland, Mexico, Germany, Austria, France, Italy, Spain, Portugal, Poland, Netherlands, Belgium or Sweden. Descriptions come in that country's language.
2. **Which games to add:**
   - Luna Standard only
   - Luna Standard + Luna Premium
   - Luna Standard + claimable PC games
   - Claimable PC games only
   - Everything

Then run **Update Game Library → Amazon Luna (Cloud)**.

## What you get in Playnite

| Luna data | Playnite |
|---|---|
| Description (in your country's language), languages, video quality | Description |
| Genres, developers, publishers, release date | Native fields |
| Metacritic score | Critic Score (empty when Luna has none) |
| Age rating | Age Rating, e.g. "ESRB Mature 17+" |
| Game modes, controllers, GameNight | Features, e.g. "GameNight", "Use phones as controllers" |
| Cover, background, icon | Images |
| Luna page, trailer | Links |
| Country | Region |
| Standard / Premium / Claim | Tags `Luna: Standard`, `Luna: Premium`, `Luna: Claim (PC)` |
| Top 10, Editor's Pick, Recently Added, Featured | Tags `Luna: Top 10` and so on, refreshed weekly |
| Claim deadline | Notes ("Claim by …"), tags `Luna: Claim Ends This Week` / `Luna: Claim Expired`, and notifications |

Streamed games use the platform **Luna Cloud** and launch in Edge or Chrome as an app window. Claimable games use the platform **PC (Windows)**, show as not installed, and have a "Claim on Luna" link.

## Settings

| Section | Options |
|---|---|
| Filters | GameNight: all / only / none. Skip genres |
| Metadata | Fill empty fields only (default) or overwrite. Turn each field group on or off. Platform name. Tag prefix. Which ranking tags to add |
| Claims | Warn N days before a claim ends. Notify about new claims. When a claim expires: tag, hide or remove |
| Library changes | Notify about new Luna games. When a game leaves Luna: tag, hide or remove |
| Playing | Browser path. App window, fullscreen or kiosk |
| Advanced | How often to check for catalogue updates (default 24 hours, 1–168) |

The catalogue is saved locally, so if the API can't be reached the plugin uses the last copy.

## Changing your choices later

- **Settings:** open them any time from **Add-ons → Extensions settings → Libraries → Amazon Luna (Cloud)**, or from the main menu with **Extensions → Amazon Luna (Cloud) → Run setup again**.
- **Applying changes:** after saving, run **Update Game Library → Amazon Luna (Cloud)**.
- **Reinstalling:** your choices are saved in `%AppData%\Playnite\ExtensionsData\8e6edfad-5ea7-40e8-a7b9-7d53be7898ef\` and survive uninstalling. To start completely fresh, delete that folder while Playnite is closed.
- **Hiding a single game for good:** remove it from Playnite and tick *Exclude from future imports*. The plugin won't add it back.

## Notifications

Notifications appear in Playnite's own notification panel (the bell icon at the top right), not as Windows pop-ups. Clicking one selects the game. They're checked whenever the library updates, which happens on startup if *Update library on startup* is on in Playnite's settings:

- a claim ends within the number of days you set (default 3)
- new free games to claim
- new games on Luna (after the weekly Friday update)

## Privacy and safety

- **What the plugin sends:** one request a day (by default) to `luna-api.lunaplaynite.workers.dev`, with your chosen country code. No account, login or personal data is sent.
- **When nothing has changed:** the API answers with a tiny "not modified" response (ETag).
- **Untrusted data:** everything from the API is treated as untrusted.
  - Descriptions are HTML-escaped.
  - Links and images must be `https` on Luna or Amazon media hosts.
  - The play button only opens validated `https://luna.amazon.*` addresses, encoded so they can't pass extra arguments to your browser.

## Limitations

- Luna's age ratings depend on where the catalogue is fetched from; the API runs in the US, so ratings are ESRB everywhere.
- Images are only set when a game is first added; existing games keep their images.
- If your browser is already open, Playnite may record only a very short play session.

## Install

Download the `.pext` from the [latest release](https://github.com/MusaibUmar/LunaCloud_playnite/releases/latest) and drag it onto Playnite.

## Building

```
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

This compiles with `csc` against `Playnite.SDK.dll` (SDK 6.18) from `%LOCALAPPDATA%\Playnite` and writes the `.pext` to `dist\`.
