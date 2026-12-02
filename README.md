<p align="center">
  <img src="icon.png" width="96" alt="Amazon Luna (Cloud) plugin icon">
</p>

<h1 align="center">Amazon Luna (Cloud) for Playnite</h1>

<p align="center">
  <b>Your whole Amazon Luna catalogue in Playnite: covers, descriptions, tags and one-click play.</b>
</p>

<p align="center">
  <a href="https://github.com/MusaibUmar/LunaCloud_playnite/releases/latest"><img src="https://img.shields.io/github/v/release/MusaibUmar/LunaCloud_playnite?label=Download&style=for-the-badge" alt="Download the latest release"></a>
</p>

<p align="center"><img src="docs/library.png" alt="Playnite library showing Luna games"></p>

> Unofficial community plugin. Not affiliated with, endorsed by, or sponsored by Amazon. Amazon Luna is a trademark of Amazon.com, Inc. or its affiliates.

## Install in 3 steps

1. Download the `.pext` from the [latest release](https://github.com/MusaibUmar/LunaCloud_playnite/releases/latest) and drag it onto Playnite.
2. Pick your Luna country and which games to add in the setup screen that opens.
3. Run **Update Game Library → Amazon Luna (Cloud)**.

## Features

- **26 countries:** all 14 Luna streaming countries, with descriptions in your language, plus 12 countries where Luna only offers free PC games to claim
- **Pick your games:** Luna Standard, Premium, claimable PC games, or everything
- **Full metadata:** covers, backgrounds, genres, developers, release dates, Metacritic scores, age ratings and features
- **Weekly tags:** Luna's Top 10, Editor's Pick, New This Week and Featured
- **One-click play** in Edge or Chrome, as an app window, fullscreen or kiosk
- **Playtime tracking:** launch a game from Playnite and it records roughly how long the Luna window was open (see [Limitations](#limitations))
- **Claim reminders:** get notified about new free games to claim and before a claim runs out, with the store each one is redeemed on (Amazon Games, Epic, GOG, …)
- **Steam store banner:** an optional browser userscript that tells you on Steam when a game is free to claim or playable on Luna (see [below](#steam-store-banner))
- **Claim calendar:** add every free claim's deadline to Google, Apple or Outlook calendar, with no Playnite needed (see [below](#claim-deadline-calendar))
- **Stays in sync:** new Luna games are announced, and games that leave Luna are tagged, hidden or removed (your choice)
- **No login, no scraping:** reads a free public catalogue API, with an offline fallback

<p align="center">
  <img src="docs/details.png" width="300" alt="Game details page">
  &nbsp;
  <img src="docs/setup.png" width="560" alt="Setup screen">
</p>

<p align="center">
  <img src="docs/settings.png" width="560" alt="Claim, library-change and browser settings">
</p>

## Updating

- **Game catalogue:** updates by itself. The plugin fetches Luna's weekly catalogue from the API, once a day by default.
- **The plugin:** Playnite's add-on database isn't taking new submissions yet, so updates aren't automatic. The plugin checks GitHub once a day and shows a Playnite notification when a new version is out. Click it, download the `.pext` and drag it onto Playnite; your settings are kept. You can turn the check off under **Advanced** in the settings.

## First start

Right after you install the plugin, Playnite opens its settings so you can choose:

1. **Your Luna country.** The list is split by what Luna offers there ([Amazon's list](https://www.amazon.com/gp/help/customer/display.html?nodeId=TXHVI0WFpYnGXsA0Gm)):
   - **Cloud streaming + claimable games:** United Kingdom, United States, Canada, Germany, Austria, France, Italy, Spain, Portugal, Poland, Netherlands, Belgium, Luxembourg, Sweden. Descriptions come in that country's language.
   - **Claimable PC games only:** Australia, Brazil, Egypt, India, Ireland (through Prime Video), Japan, Mexico, Saudi Arabia, Singapore, South Africa, Turkey, United Arab Emirates. Luna can't stream games there, so only claimable games are added, in English.
2. **Which games to add** (streaming countries only):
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
| Claim store (Amazon Games, Epic, GOG, …) | Tag `Luna: Claim on Epic Games Store` etc., and a "Claim on Luna, then redeem in …" line in the description |
| Claim deadline | Notes ("Claim by …"), tags `Luna: Claim Ends This Week` / `Luna: Claim Expired`, and notifications |

Streamed games use the platform **Luna Cloud** and launch in Edge or Chrome as an app window. Claimable games use the platform **PC (Windows)**, show as not installed, and have a "Claim on Luna" link. Their source stays **Amazon Luna** even when they're redeemed on Epic or GOG, so they're never confused with games you own there.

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

## Claim deadline calendar

Don't use Playnite, or want reminders on your phone too? Open **[the claim calendar page](https://luna-api.lunaplaynite.workers.dev/calendar)**, check your country and tap **Add to Google Calendar**, **Apple Calendar** or **Outlook**.

- Every free Luna claim appears as an event at the moment it ends, with the store it's redeemed on and a link to claim it.
- Times show in your own time zone.
- The calendar keeps itself up to date as new claims arrive.
- Apple and Outlook remind you a day and two hours before each deadline. In Google Calendar, turn on notifications in that calendar's settings.

## Steam store banner

A small browser userscript that adds a banner to Steam store pages when the game is on Luna, so you don't pay for something you already have access to:

- **Free to claim with Prime until 16 Dec**, with the store it's redeemed on and a link to claim it
- **Playable on Amazon Luna with Prime (Luna Standard)** or **with Luna Premium**: cloud streaming, so you can play it without buying, though you don't own a copy

**Install:**
1. Install the free [Tampermonkey](https://www.tampermonkey.net/) extension for your browser (Chrome, Edge, Firefox, Safari or Opera).
2. Open **[luna-steam.user.js](https://raw.githubusercontent.com/MusaibUmar/LunaCloud_playnite/main/userscript/luna-steam.user.js)** and click **Install**. It updates itself from then on.

**How it works:**
- It uses your Steam store country. You can change it from Tampermonkey's menu (**Set Luna country**).
- Once a day, it downloads the public Luna catalogue for your country. Matching happens in your browser, and which Steam pages you visit is never sent anywhere.
- It matches games by title, ignoring edition names like "Deluxe Edition" or "Game of the Year". It never guesses, so a game listed under a very different name on Steam may not show a banner.

## Notifications

Notifications appear in Playnite's own notification panel (the bell icon at the top right), not as Windows pop-ups. Clicking one selects the game. They're checked whenever the library updates, which happens on startup if *Update library on startup* is on in Playnite's settings:

- a claim ends within the number of days you set (default 3)
- new free games to claim
- new games on Luna (after the weekly Friday update)

## Privacy and safety

- **What the plugin sends:** one request a day (by default) to `luna-api.lunaplaynite.workers.dev`, with your chosen country code. No account, login or personal data is sent.
- **Steam banner:** a daily request for the public catalogue of your chosen country. Nothing about the Steam pages you visit leaves your browser.
- **Claim calendar:** the calendar page and feed are served by the same API. They use no cookies and no tracking. The page uses your country only to pre-select it in the list.
- **Update check:** once a day, a request to `api.github.com` for this repository's latest release. Nothing about you is sent, and you can turn it off in the settings.
- **When nothing has changed:** the API answers with a tiny "not modified" response (ETag).
- **Untrusted data:** everything from the API is treated as untrusted.
  - Descriptions are HTML-escaped.
  - Links and images must be `https` on Luna or Amazon media hosts.
  - The play button only opens validated `https://luna.amazon.*` addresses, encoded so they can't pass extra arguments to your browser.

## Limitations

- **Playtime is approximate.** Playnite counts how long the browser window it opened stays open, not time actually spent in a game. It can't see sessions on other devices (TV, phone, Fire Stick) or games you start from Luna's website yourself.
- **Close your browser first for accurate playtime.** If Edge or Chrome is already running, the new window is handed to it and Playnite may record only a few seconds.
- **Claim-only countries** get the claims list from luna.amazon.com, because they have no Luna site of their own. So far it has matched every Luna country, but a game may occasionally be missing or unavailable for your account.
- Luna's age ratings depend on where the catalogue is fetched from; the API runs in the US, so ratings are ESRB everywhere.
- Images are only set when a game is first added; existing games keep their images.

## Building

```
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

This compiles with `csc` against `Playnite.SDK.dll` (SDK 6.18) from `%LOCALAPPDATA%\Playnite` and writes the `.pext` to `dist\`.
