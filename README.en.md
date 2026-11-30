<h1 align="center">
  <img src="assets/logo.png" width="80" alt="AVOROVA"><br>AVOROVA
</h1>

<p align="center">Themes, skins, live wallpapers, text and bubble customization, and a remaining-quota battery for the ChatGPT desktop app / Codex on Windows.</p>

<p align="center">
  <a href="README.md">简体中文</a> · English · <a href="https://avorova.app/?utm_source=github">Website</a> · <a href="docs/FAQ.en.md">FAQ</a> · <a href="mailto:8849412@qq.com">Contact</a>
</p>

<p align="center">
  <a href="https://avorova.app/?utm_source=github"><img src="assets/website-entry-en.svg" width="840" alt="Visit the AVOROVA website · avorova.app"></a>
</p>

<p align="center"><strong>Website access:</strong> Some proxy connections may fail to load the website. Try setting <code>avorova.app</code> and <code>www.avorova.app</code> to DIRECT in your proxy app, or temporarily disconnect the proxy and retry. <a href="docs/FAQ.en.md#what-if-the-website-will-not-open">Troubleshooting</a></p>

<p align="center">
  <a href="#meet-avorova">Interface</a> · <a href="#text-and-bubbles">Text &amp; bubbles</a> · <a href="#themes">Themes</a> · <a href="#quota-battery">Quota battery</a> · <a href="#compatibility">Compatibility</a> · <a href="#availability">Availability</a>
</p>

> **Current app: V6.0.3 · Windows x64.** [Update notes](docs/RELEASE-V6.0.3.md#english). For a new installation, download the verified **V6.0.2 standalone installer** from [GitHub](https://github.com/campbelljian/AVOROVA/releases/download/v6.0.2/AVOROVA-Setup-V6.0.2.exe) or the [website](https://avorova.app/#download), then check for V6.0.3 inside AVO. [Setup and file verification](docs/RELEASE-V6.0.2.md#english).

## What is AVOROVA?

AVOROVA is a theme and skin manager for the ChatGPT desktop app / Codex on Windows, with its own dedicated interface. Use image backgrounds, video wallpapers, animated backgrounds, or transparent glass themes inside the workspace you open every day.

OpenAI now calls the desktop application **ChatGPT**, with Codex still available inside it. The themes and demonstrations here focus on the Codex interface; supported app versions will be listed in the release notes. [Learn about naming and compatibility](docs/FAQ.en.md#which-product-does-it-work-with).

It also puts a **quota battery** in the Codex title bar to show remaining plan usage and reset times, and retains official announcement display. **The Brainstorm interface, text capture, excerpts, and source navigation were removed starting with V6.0.2. Existing local records are retained.**

## Meet AVOROVA

Choose a theme, preview it, and apply it. Your theme library, preview, and everyday settings are together in one window.

The first release is designed for **original Codex**: choose a theme, preview it, then select “Launch & apply theme”. Once running, you can pause motion or switch themes.

![AVOROVA interface illustration in English, with Violet Halo, theme management, a preview, and the launch button](assets/app-interface-showcase-en.webp)

*Historical interface illustration with a concept background. Older entries shown here are not current features. See the [current release notes](docs/RELEASE-V6.0.2.md#english). [Historical V6.0.1 app screenshot (Chinese)](assets/app-interface-v6.0.1-zh.png).*

- **Manage and preview themes:** import a theme and see its appearance before applying it.
- **Make adjustments:** adjust the theme, conversation bubbles, and text color.
- **Create your own themes:** use your own images or videos.
- **Control motion:** pause and resume playback from the Codex title bar.

## Text and bubbles

**Your text. Your bubbles. Your way.** Choose text and bubble colors, then adjust the opacity of your messages and assistant replies separately. Keep your favorite background and your conversations easy to read.

![Text changes to warm apricot and bubbles to rose violet, followed by separate opacity adjustments for your messages and assistant replies](assets/appearance-en.gif)

*Recorded from the website's interactive demo, not the desktop app. Color adjustments affect the illustration only; adjust your actual theme in AVOROVA.*

## Themes

![A workspace that feels like yours — Video, image, motion, and glass themes](assets/section-themes-en.webp)

The theme library includes video, image, motion, and glass themes, bringing wallpapers and backgrounds into the Codex sidebar, composer, and workspace. Watch a live preview, then download a theme package or let AVOROVA download, import, and apply it from the website.

![Full Codex window demonstration cycling through Neon Nocturne, Lunar Orbit, and Luminous Flow](assets/themes-en.gif)

*See the theme, sidebar, composer, and title-bar tools together. The loop shows three themes; [open the Neon Nocturne still](assets/neon-window-en.webp) for a closer look.*

*Animations are recordings of historical website demonstrations, not desktop recordings. The older Brainstorm panel and title-bar entry have been removed from the current version. All conversations, notes, and quota values are examples.*

| Lunar Orbit · Moon and stars | Luminous Flow · Colors in motion |
| :---: | :---: |
| ![Lunar Orbit in a complete Codex window demonstration](assets/lunar-window-en.webp) | ![Luminous Flow in a complete Codex window demonstration](assets/flow-window-en.webp) |

*Open either image to see the full window. The animation above shows motion; these stills make interface details easier to inspect.*

Motion themes have been tested by the author and use CPU and GPU resources. On less powerful computers, choose according to actual performance. [Motion theme notes](docs/FAQ.en.md#can-motion-themes-affect-performance).

## Quota battery

![See what remains, at a glance. — Remaining usage and reset times](assets/section-quota-en.webp)

The title-bar battery shows remaining Codex plan quota. Hover over it for details.

- Remaining usage for periods such as the five-hour and weekly windows.
- Reset times and countdowns.
- A read-only reset-card count, when that information is available.

![Quota battery demonstration: hover over the title-bar battery to inspect five-hour usage, weekly usage, and reset cards](assets/quota-en.gif)

*Hover over the battery → inspect usage and reset times → move away to close. [Open the quota details close-up](assets/quota-en.png).*

*Percentages, times, and card counts are sample data. Available information depends on the account; the battery does not increase or reset plan limits.*

## Compatibility

**An unlisted Codex version is not necessarily incompatible.** Codex has updated frequently during development, and AVOROVA has undergone multiple rounds of compatibility work. Existing records cover runtime tests on at least **18 Windows Store package versions**. This is a verification history, not an allowlist; other versions may work too.

The historical record includes **Codex Windows Store package 26.1027.6604.0**, tested by the author on **November 1, 2026**. V6.0.3 adjusts theme recognition for some existing-chat pages; see the [update notes](docs/RELEASE-V6.0.3.md#english).

Historical tests differ in scope, and the current AVOROVA build has not been retested against every older package. [See the full version history and known boundaries](docs/COMPATIBILITY.en.md).

## Availability

| Item | Current status |
| --- | --- |
| Platform | ChatGPT desktop app / Codex on Windows |
| How to use | Original Codex; use your existing sign-in, then launch and apply themes through AVOROVA |
| Quota display | Remaining Codex plan quota and reset times |
| Current app | **V6.0.3**; check for and download updates inside AVO |
| Standalone installer | **V6.0.2 · Windows x64**; [website](https://avorova.app/#download) / [GitHub Releases](https://github.com/campbelljian/AVOROVA/releases/tag/v6.0.2) |
| Compatibility record | [Verified versions and compatibility notes](docs/COMPATIBILITY.en.md); not a version allowlist |
| Theme community | Not open yet |
| Repository purpose | Product information, documentation, and release materials |

[Setup, bundled themes, and file verification](docs/RELEASE-V6.0.2.md#english) · [V6.0.3 update steps](docs/RELEASE-V6.0.3.md#english). This repository does not contain the AVOROVA application source code or Codex source code.

The V6.0.2 installer has no Windows publisher signature, so Windows may show a prompt during installation. [View installation notes](docs/FAQ.en.md#what-if-i-see-a-security-warning-during-installation).

## Other standalone tools

**[BattleAxLight · GPU lighting](docs/BattleAxLight.en.md)** is a portable tool for one Colorful NVIDIA GPU with the known `5501` lighting protocol. Nine effects, colors, brightness, a light switch and optional startup. [Guide and download](docs/BattleAxLight.en.md) · [GPU-only source (GPL-2.0-or-later)](tools/BattleAxLight). The update adds a breathing glow floor and smooth color transitions; no fan-lighting implementation is included. No computer/account binding or fixed model restriction. Only the BattleAx RTX 5060 has been tested on real hardware; multiple NVIDIA GPUs are unsupported.

## Learn more

- [Website](https://avorova.app/?utm_source=github)
- [Frequently asked questions](docs/FAQ.en.md)
- [中文介绍](README.md)
- [Contact the author: 8849412@qq.com](mailto:8849412@qq.com)

Questions and suggestions are welcome. For a bug report, include your AVOROVA and Codex versions, steps to reproduce, and relevant screenshots. Do not send passwords or API keys.

---

**How themes work**

AVOROVA’s theme customization does not rewrite Codex’s original installation files; theme effects load at runtime.

AVOROVA is an independent project, not affiliated with or endorsed by OpenAI. The ChatGPT and Codex names identify the products it works with.
