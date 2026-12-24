# NekoPKG Catgirl Wallpaper Workshop

[简体中文](https://github.com/mocssd/NekoPKG/blob/main/README.md) | [English](https://github.com/mocssd/NekoPKG/blob/main/README.en.md)

NekoPKG is a Windows desktop utility for scanning Wallpaper Engine Workshop wallpapers and extracting their assets through the third-party `RePKG.exe`. The GUI, detection logic and wrapper are original implementations; the core unpacking engine is provided by NotScuffed under the MIT License.

Current version: **v1.4.0**

### Interface Preview

#### Wallpaper Library

Defaults to the Scene category. Click cards to multi-select; the bottom bar offers "Add to queue", "Import to editor" and "Extract images".

![Wallpaper Library](https://raw.githubusercontent.com/mocssd/NekoPKG/main/screenshots/wallpaper-library-en.png)

#### Video Library

Video wallpapers are shown in the same card grid without launching a player. Click cards to multi-select, then extract individually or batch-copy.

| Video Library | Multi-select |
| --- | --- |
| ![Video Library](https://raw.githubusercontent.com/mocssd/NekoPKG/main/screenshots/video-library-en.png) | ![Multi-select](https://raw.githubusercontent.com/mocssd/NekoPKG/main/screenshots/video-multiselect-en.png) |

#### Extraction Queue

Select wallpapers in the library and click "Add to queue", then start them sequentially on the Extraction Queue page. Per-item and overall progress, cancel, retry failed items and clear finished entries are all available here.

![Extraction Queue](https://raw.githubusercontent.com/mocssd/NekoPKG/main/screenshots/batch-queue-en.png)

#### Settings & Diagnostics

Appearance theme, UI language, startup animation toggle, update checks, copyable environment summary, diagnostic export and legal document buttons live here; the bottom row provides "Terms of Use", "Disclaimer", "Open Source Licenses" and "Privacy Policy" for reading the full texts at any time.

![Settings & Diagnostics](https://raw.githubusercontent.com/mocssd/NekoPKG/main/screenshots/settings-en.png)

### Features

- **Wallpaper library**: scans Steam / Wallpaper Engine Workshop subscriptions, with category filters (All / Scene / Video / Web / Other; defaults to Scene), keyword search, click-to-multi-select (click again to deselect), open-source-folder and import-to-editor actions.
- **Video library**: shows Wallpaper Engine video wallpapers (such as director's cut movies or comic dramas) in the same card grid as the wallpaper library, with title, source, size and file path, without launching any player. Click cards to select multiple videos (click again to deselect). With one selected, click "Extract video" to choose a destination and file name; with several selected, choose a destination folder to batch-copy them with their original file names (duplicate names get a numeric suffix). Copying shows overall progress and supports cancellation; it writes to a temporary file first, so canceling or failing never damages an existing file. The last successful destination is saved locally and reused as the default next time.
- **Batch queue**: click cards in the library to select multiple wallpapers (click again to deselect). "Add to queue" puts all selected scene wallpapers into the same queue without starting it, so you can click Start manually on the Extraction Queue page; "Extract images" first opens an in-app confirmation dialog and then queues and starts extraction immediately. Extract-all scenes and manual PKG files also add to the sequential queue with per-item and overall progress bars. Cancel the current job, retry failed items and clear finished entries; new jobs can still be added while the queue runs. When every job succeeds, a completion dialog shows the completed count, image count, elapsed time and output folder, with a button to open the output folder directly.
- **Consistent in-app dialogs**: message and confirmation prompts use themed in-app dialogs that match light/dark themes and the Chinese/English UI. Extract-selected confirmation, extract-all confirmation, manual output overwrite confirmation, multi-file confirmation and unhandled-error notices no longer use the default system message box.
- **Extraction failure dialog and diagnostic bundle**: when extraction fails, a dialog lists the failed items, input/output paths and error reasons, and offers retry or diagnostic export. The ZIP bundle is generated locally and never uploaded automatically; export automatically redacts local paths to `<REDACTED_PATH>` and replaces the user name and machine name with `<USER>` and `<HOST>`. It contains a report, settings, scan log, queue and extraction logs to help diagnose problems; Settings can export a bundle, open the local data folder and copy the environment summary in one click.
- **Manual PKG / MPKG extraction**: click or drop one or more `.pkg` / `.mpkg` files. `.mpkg` files are copied to a temporary `.pkg` first, leaving the original unchanged. Multiple files are extracted into per-file subfolders.
- **Images only**: after extraction, removes only intermediate files created by that extraction and never deletes pre-existing files in the output directory (can be disabled in Settings; importing to the wallpaper editor keeps the full project).
- **Startup animation and toggle**: plays a mascot-themed intro on launch (click or press Esc / Space / Enter to skip). It can be disabled in Settings and is enabled by default; when disabled, the next launch goes straight to the main window.
- **Chinese and English UI**: switch between 简体中文 and English instantly; settings, dialogs, component prompts, error messages and extraction logs follow the selected language.
- **Dark mode and clickable mascot bubble**: automatic, light and dark themes, with a softer neutral blue-gray dark palette; a random Chinese/English sidebar line is shown on each launch, and clicking the mascot bubble cycles to the next line in order with a click sound.
- **Update check**: contacts the official GitHub Releases API only when clicked and shows a built-in dialog with the new version, release notes, repository link and download link. It never downloads or runs an update automatically.
- **Third-party component check**: verifies the presence, version and SHA-256 of `RePKG.exe` locally. `RePKG 0.4.0` is the default component, and its archive and executable SHA-256 baselines are compiled into `NekoPKG.exe`. If it is missing or fails verification, a third-party disclaimer is shown first; download, double verification, backup and install (with rollback on failure) happen only after confirmation.
- **Upstream component update notice**: clicking "Check engine and components" queries the latest `notscuffed/repkg` Release. If a newer version exists, the app shows its version and downloads only after the user confirms the disclaimer, then records the locally computed hash in `%LOCALAPPDATA%\NekoPKG\repkg-trusted.json`.
- **First-run license**: on first launch (or after a license version update), the app shows the EULA/Disclaimer and requires agreement before entering the main window; the four buttons at the bottom of Settings reopen Terms of Use, Disclaimer, Open Source Licenses and Privacy Policy at any time.
- **Settings & Diagnostics**: manages the output folder, Images Only mode, theme, UI language and startup animation toggle; environment detection is shown as a summary card with one-click copy (the full detection log remains below); export diagnostic bundle and open local data folder buttons sit beside the log, and legal documents open in themed in-app dialogs.

### Before You Start

1. Install Steam and Wallpaper Engine and subscribe to the Workshop wallpapers you want to process.
2. Download the latest build from [Releases](https://github.com/mocssd/NekoPKG/releases). The recommended full package is `NekoPKG-v1.4.0-win-x64.zip` (includes `NekoPKG.exe`, `RePKG.exe` and documentation). You may also download `NekoPKG.exe` alone and let the app obtain the missing component when prompted.
3. Extract the files to a folder where you have write permission and run `NekoPKG.exe`. `RePKG.exe` must be in the same folder as `NekoPKG.exe`.
4. On a shared computer or if the release folder is broadly writable, consider tightening its ACL in File Properties → Security so only your account can write to it; this helps prevent other accounts from replacing `RePKG.exe` or the local trusted records. Back up the folder before changing permissions.

### Usage

1. Read and accept the EULA/Disclaimer on first launch to enter the main window.
2. The app automatically detects Steam, Wallpaper Engine and the Workshop directory. If detection fails, specify the Wallpaper Engine installation directory, Workshop directory or a Steam library directory manually in Settings.
3. Click cards in the wallpaper library to select multiple wallpapers (click again to deselect; the default filter is Scene, and Video / All remain available): "Add to queue" only adds the selected scene wallpapers to one queue so you can start it manually on the Extraction Queue page, while "Extract images" opens a confirmation dialog and then queues and starts extraction immediately. To browse or copy video wallpapers separately, open Video Library: click cards to select multiple videos; with one selected, click "Extract video" to choose a destination and file name, while selecting several lets you choose a destination folder and batch-copy them with their original file names. The bottom panel shows overall progress and remembers the last saved destination. You can also switch to Manual PKG Extraction for local `.pkg` / `.mpkg` files (multiple selection and multi-file drop are supported). The Extraction Queue page shows per-item and overall progress and lets you cancel, retry failed items or clear records.
4. Settings lets you change the default output directory, Images Only mode, theme, UI language and the startup animation toggle, check component status, copy the environment summary, view the detection log, export an automatically redacted diagnostic bundle, open the local data folder, and read Terms of Use, Disclaimer, Open Source Licenses and Privacy Policy via the four bottom buttons.
5. Click "Check for updates" to check for a newer release. Click "Check engine and components" to re-verify the local component and check for an upstream component update.
6. If extraction fails, retry the failed items or export a diagnostic bundle from the failure dialog. The ZIP bundle is saved to a local location you choose, is automatically redacted for local paths, user name and machine name on export, and is never uploaded automatically.

### Privacy and Network Access

- No personal data is collected or uploaded. There is no telemetry, analytics, account system or advertising.
- Settings are stored locally in `%LOCALAPPDATA%\NekoPKG\settings.json`; hashes of a user-approved newer component are stored in `%LOCALAPPDATA%\NekoPKG\repkg-trusted.json`.
- A diagnostic bundle is generated and saved locally only when you choose to export it; it is never uploaded and does not contain wallpaper or PKG file contents. Export automatically redacts local paths (`<REDACTED_PATH>`), user names (`<USER>`) and machine names (`<HOST>`); settings and logs stay on your machine.
- Network access occurs only for manual update checks (`api.github.com`), downloads of the default or a newer component after confirming the disclaimer (`github.com` / `*.githubusercontent.com`), and upstream component version checks (`api.github.com`).
- Startup scans and regular use do not perform unrelated network access. See the [Privacy Notice](legal/PRIVACY.md) for details.

### License and Notices

- This is an independent, unofficial tool and is not affiliated with, endorsed by or authorized by Valve, Steam, Wallpaper Engine or their affiliates.
- The tool is free of charge. The only official release channel is GitHub `mocssd/NekoPKG`; reposts, file-hosting mirrors, modified builds, bundles and paid versions are unofficial.
- Original parts are licensed under **CC BY-NC 4.0**. Non-commercial reuse and modification are allowed if `mocssd` attribution, the original repository link and the license notice are retained. Commercial use is prohibited. Modified builds are the sole responsibility of their authors.
- The core unpacking component `RePKG.exe` is provided by NotScuffed under the MIT License and is not subject to the non-commercial restriction above.
- NekoPKG does not provide, host or distribute Workshop or third-party wallpaper content. Users are responsible for confirming the source and usage rights of any content and must not distribute unlawful or infringing material.
- Full documents:
  - [LICENSE](LICENSE) (CC BY-NC 4.0)
  - [Attribution and Reuse Notice](legal/NOTICE.md)
  - [EULA and Disclaimer](legal/DISCLAIMER.md)
  - [Privacy Notice](legal/PRIVACY.md)
  - [Third-Party and Open-Source Notices](legal/THIRD_PARTY_NOTICES.md)

### Build and Run

Requirements: Windows 10 / 11 x64, .NET SDK 10 (build) or .NET 10 Desktop Runtime (run the published build).

```powershell
dotnet build .\src\NekoPKG\NekoPKG.csproj -c Release

dotnet publish .\src\NekoPKG\NekoPKG.csproj -c Release -r win-x64 --self-contained false `
  -p:PublishSingleFile=true -p:DebugType=None -p:DebugSymbols=false -o .\release
```

During build/publish, root-level `vendor\repkg\RePKG.exe` is copied next to `NekoPKG.exe` in the output directory. Build outputs such as `bin/` and `obj/` are not committed.

### Repository Layout

```text
NekoPKG/
├─ src/NekoPKG/                    WPF project (all source and resources)
│  ├─ NekoPKG.csproj
│  ├─ App.xaml / App.xaml.cs       Entry point and first-run license gate
│  ├─ MainWindow.xaml(.cs)         Main window
│  ├─ app.manifest
│  ├─ Views/                       License, update, component prompt, download, internal message, extraction result and legal document dialogs
│  │  ├─ AppMessageDialog.xaml(.cs)
│  │  ├─ BatchCompletedDialog.xaml(.cs)
│  │  ├─ ComponentDownloadDialog.xaml(.cs)
│  │  ├─ EulaDialog.xaml(.cs)
│  │  ├─ ExtractionFailedDialog.xaml(.cs)
│  │  ├─ LegalDocumentDialog.xaml(.cs)
│  │  ├─ RepkgUpdateDialog.xaml(.cs)
│  │  └─ UpdateDialog.xaml(.cs)
│  ├─ Models/                     Wallpaper, extraction job and failure models
│  ├─ Localization/               Simplified Chinese and English UI strings (embedded JSON)
│  ├─ Services/                    Detection, settings, localization, queue log, redacted diagnostic bundle, legal documents, update and component services
│  ├─ Themes/Styles.xaml           Light / dark themes and control styles
│  └─ Assets/                      Original mascot art, banner, app icon and bubble click sound
├─ vendor/repkg/RePKG.exe          Bundled third-party RePKG.exe (MIT, unmodified)
├─ legal/                          EULA, privacy notice, third-party and attribution notices
├─ tools/stamp_assets.py           Asset maintenance script
├─ .github/SECURITY.md             Security reporting policy
├─ LICENSE                         CC BY-NC 4.0 legal code
├─ CHANGELOG.md                    Changelog
├─ SHA256SUMS                      Source and documentation checksum manifest
├─ .gitignore
├─ .gitattributes
├─ README.md                       Simplified Chinese documentation
├─ README.en.md                    This file (English)
└─ screenshots/                    Interface preview images used in the READMEs
```

### Repository and Releases

- Repository: <https://github.com/mocssd/NekoPKG>
- Releases: <https://github.com/mocssd/NekoPKG/releases>