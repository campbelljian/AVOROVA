# BattleAxLight · GPU lighting

[Repository home](../README.en.md) · [简体中文](BattleAxLight.zh-CN.md) · English

A small portable tool for **a single Colorful NVIDIA GPU**, identified through the known `5501` lighting identity and protocol. Choose an effect, colors, and brightness, then apply. It runs independently of AVOROVA, does not require Colorful Control Center, and has no computer or account binding.

**[Download the Windows x64 portable ZIP](https://github.com/campbelljian/AVOROVA/releases/download/battleaxlight-2026.11.29-r2/BattleAxLight-Windows-x64-2026.11.29-r2.zip)** · [Release notes and SHA256 checksums](https://github.com/campbelljian/AVOROVA/releases/tag/battleaxlight-2026.11.29-r2)

This is the **2026-11-29 R2 date-labelled release**. The EXE is **188,928 bytes (184.5 KiB)**. The fixed RTX 5060 device-ID and name restrictions have been removed; the interface title is now “战斧灯光” (BattleAx Lighting). The UI is currently Chinese; Chinese and English instructions are included.

![Current Chinese BattleAxLight interface with nine effects, colors, brightness, speed, and a light switch](../assets/battleaxlight-interface.png)

*Rendered from the current application using default settings, without sending GPU commands. This is an interface preview, not a photograph of the GPU lighting.*

## Features

- **Nine effects:** Static, Breathing, Rainbow, Two-color fade, Heartbeat, Flash, Candle, Color breathing, and Two-color alternating.
- **Independent light switch:** turn the actual lighting off immediately, then restore the last applied settings when turned on.
- **Color and brightness:** primary color, a secondary color for applicable effects, HEX / RGB input, and a brightness slider.
- **Per-effect speed:** each animated effect remembers its own speed.
- **Preview before applying:** color edits and effect selection update the interface preview; “应用” (Apply) sends the settings. The light switch takes effect immediately.
- **Tray and optional startup:** “应用并收起” (Apply and minimize to tray) releases the settings window. Optionally apply saved lighting after signing in to Windows.

![Chinese primary and secondary color picker with HEX and RGB controls](../assets/battleaxlight-color-picker.png)

## Compatibility

| Item | Current scope |
| --- | --- |
| Platform | Windows x64 with .NET Framework 4.8 and an installed NVIDIA driver |
| Identification | NVAPI must enumerate exactly one NVIDIA GPU; NVIDIA vendor `10DE`, Colorful subsystem vendor `7377`, then the known `5501` identity response, format, and checksum must match |
| Model and binding | No fixed DeviceID, subsystem device-ID, GPU-name, computer, or account restriction |
| Tested on real hardware | Colorful BattleAx RTX 5060 only; other models remain untested |
| Multiple GPUs | Unsupported; stops if NVAPI enumerates multiple NVIDIA GPUs. Intel / AMD integrated graphics are not part of NVAPI enumeration |
| Lighting zones | One overall zone; no individual-LED chase effects |
| Permissions | Tested as a standard user; running as administrator is not required |

**Removing model restrictions does not establish compatibility with every GPU.** The tool queries the known `5501` identity using the existing port and address, then sends the existing RGB / brightness packet only after a matching response. It refuses colors if the identity, format, or checksum fails. It does not scan other ports/addresses or try other protocols. `5501` is a protocol-returned identity, not a verified chip-package marking. Compatibility with the entire BattleAx 50 series or all Colorful GPUs is not guaranteed.

## Getting started

1. Download the ZIP and **extract all files** into a folder you can write to. Do not run it from inside the archive.
2. Open `BattleAxLight.exe`, choose an effect, colors, brightness, and speed, then click “应用” (Apply).
3. Choose “应用并收起” (Apply and minimize to tray). Double-click its tray icon to reopen settings.
4. For startup at sign-in, select “登录后自动应用” and click Apply. This applies after the current user signs in.

Static lighting and light-off send once. Animated effects require the application to keep running in the background. Closing the window or choosing “停止灯效并退出” (Stop effects and exit) from the tray stops playback; the GPU keeps the last color sent.

After the first successful application, `settings.json` is created beside the EXE. `settings.json.bak` holds the previous settings, and `last-result.json` records the latest operation. The download does not contain the author's personal settings or logs.

Before moving the folder, disable startup and apply. Enable it again from the new location; shortcuts and startup paths do not follow a moved folder automatically. To remove the tool, disable startup, exit normally, and delete its folder. Keep a separate copy of `settings.json` if you want to preserve your settings.

## Known limits

- Controls lighting color, brightness, and software animation. It has no fan control, overclocking, firmware, or EEPROM-writing feature.
- Animated effects are calculated and sent by the computer, rather than stored as permanent GPU effects. Lighting persistence after a real computer restart has not been verified. There is no factory-effect reset feature.
- The current EXE has no Windows publisher signature. Check the download source and SHA256; Windows prompts depend on local security policy.
- This release contains the portable executable and instructions, without application source code, drivers, or vendor DLLs.

## Verification and feedback

After extraction, check the EXE in PowerShell:

```powershell
Get-FileHash .\BattleAxLight.exe -Algorithm SHA256
```

Expected EXE SHA256:

```text
845c2c71453f53d720b4ee10e5226c501cf10634d82a714ce0abb90d4aba45df
```

The release's `SHA256SUMS` file contains the checksum for the ZIP itself. Report issues through [GitHub Issues](https://github.com/campbelljian/AVOROVA/issues) or [email](mailto:8849412@qq.com), with the full GPU model, Windows version, reproduction steps, and relevant screenshots. Do not include account credentials or complete personal logs.

BattleAxLight is independently developed, is not affiliated with Colorful or NVIDIA, and is not required by AVOROVA. Brand and model names identify the supported hardware.
