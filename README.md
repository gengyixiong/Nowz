# Nowz

**A lightweight Windows tool for generating standardized, searchable filenames.**

[![Build](https://github.com/gengyixiong/Nowz/actions/workflows/build.yml/badge.svg)](https://github.com/gengyixiong/Nowz/actions/workflows/build.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/gengyixiong/Nowz)](https://github.com/gengyixiong/Nowz/releases/latest)

![Nowz filename generator](docs/nowz-screenshot.png)

## Why Nowz?

Files are often named casually: `report.docx`, `final.pptx`, or `proposal-v2.pdf`. Copies with the same name then end up scattered across different folders. A desktop search tool may find every copy, but the filename still does not tell you what each file contains, who it is for, or where it should be used. You have to open them one by one.

Nowz solves this by turning a small set of meaningful fields into a consistent filename. At a glance, you can understand a file's status, date, category, audience, scenario, subject, language, and version. Structured names also make searches in Windows Explorer or [Everything](https://www.voidtools.com/) faster and more precise.

For example:

```text
【草稿】_20260813_产品资料_通用_功能需求_GstarBIM_完整技术介绍_中文_v0.1
```

Even without opening the file, the name communicates its purpose and context.

## How it works

1. Press the global hotkey to open the compact naming bar.
2. Choose values from the dropdown fields and type a subject.
3. Click **Copy** or press `Enter`; Nowz copies the generated name and hides itself.
4. Rename a file in Explorer and press `Ctrl+V`.

Nowz stays in the Windows system tray between uses. Its default hotkey is `Ctrl+Alt+N`, and both the hotkey and launch-at-login behavior can be changed from **Settings** in the tray menu.

## Features

- Compact naming bar designed for quick keyboard and mouse use
- Responsive selector layout: one row on normal screens and two rows on narrow displays
- Per-monitor DPI support for Windows display scaling from 100% to 200% and beyond
- Draggable handle on the left edge for repositioning the popup
- Editable dropdowns with built-in defaults, one-time values, and saved custom options
- Category-based default audience and scenario selection
- Real-time filename preview
- Safe normalization of characters that Windows does not allow in filenames
- Preserves valid characters such as underscores
- `Enter` to copy and hide; `Esc` to hide without copying
- Optional launch at Windows sign-in
- Customizable global hotkey
- Local-only settings with no telemetry, ads, or network requirement
- No file access: Nowz only generates text and writes it to the clipboard

## Naming structure

```text
【Status】_Date_Category_Audience_Scenario_Subject[_Language][_Version]
```

Language and version are optional. Every dropdown also accepts a one-time custom value. Right-click a dropdown to save its current value as a reusable option.

The current built-in vocabulary is Chinese-first:

- **Category:** 产品资料, 演示案例, 市场品牌, 汇报报告, 人财行政
- **Audience:** 通用, 客户, 代理商
- **Scenario:** 解决方案, 功能需求, 竞品分析, 产品Bug, 学习, 投标, 成功故事
- **Language:** 中文, EN, 其他

Translations and improvements to the built-in naming vocabulary are welcome through pull requests.

## Use cases

Nowz is useful for people and teams who work with large collections of:

- product documentation and feature requirements;
- customer presentations, demos, and success stories;
- sales proposals, bids, and solution documents;
- market research and competitive analysis;
- reports, administrative files, and learning materials;
- any files that need to remain understandable outside their original folder.

## Download

Download the latest Windows package from [GitHub Releases](https://github.com/gengyixiong/Nowz/releases/latest). Nowz supports Windows 10 and Windows 11 and targets .NET Framework 4.8.

This open-source build is not commercially code-signed, so Microsoft Defender SmartScreen may show a warning the first time it runs. Verify `Nowz.exe` against the included `SHA256SUMS.txt` before continuing.

## Privacy and local data

Nowz does not read, move, modify, or rename your files. It does not monitor the clipboard; it only writes the generated filename when you ask it to copy. Settings and custom options are stored locally at:

```text
%LOCALAPPDATA%\Nowz\settings.json
```

When launch-at-login is enabled, Nowz adds an entry for the current user at:

```text
HKCU\Software\Microsoft\Windows\CurrentVersion\Run
```

No administrator permission is required.

## Build from source

Requirements: Windows 10 or 11 and .NET Framework 4.8. The project has no third-party NuGet dependencies.

Double-click `build.cmd`, or run:

```powershell
.\build.ps1
```

The build compiles Nowz, runs smoke tests and DPI layout tests, writes `dist/Nowz.exe`, and creates a release archive under `releases/`.

## Contributing

Bug fixes, translations, naming-vocabulary ideas, accessibility improvements, and UI refinements are welcome. Please read [CONTRIBUTING.md](CONTRIBUTING.md) before opening a pull request.

## License

Nowz is available under the [MIT License](LICENSE).
