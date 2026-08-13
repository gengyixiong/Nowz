# Changelog

This project follows Semantic Versioning.

## [0.2.3] - 2026-08-13

### Fixed

- Completed responsive narrow-screen coverage using the Windows runner's real screen bounds.

## [0.2.2] - 2026-08-13

### Fixed

- Made DPI layout simulations independent of the CI runner's physical screen width.

## [0.2.1] - 2026-08-13

### Fixed

- Kept the popup inside narrower screen working areas.
- Made selector fields wrap into two rows on narrow displays while remaining on one row at normal widths.
- Extended layout tests to catch clipped titles, inputs, dropdowns, and buttons.

## [0.2.0] - 2026-08-13

### Changed

- Reworked the main window into a compact two-row naming bar that remains clear on high-DPI displays.
- Added a double-line drag handle on the left edge and remembered its position for the current session.
- Updated the built-in category, audience, scenario, and language vocabularies.
- Preserved underscores in custom subjects while continuing to replace characters that Windows prohibits in filenames.

## [0.1.1] - 2026-08-13

### Fixed

- Fixed overlapping text and controls at 125%, 150%, 175%, and 200% Windows display scaling.
- Enabled Per-Monitor V2 DPI scaling for the main window and settings dialog.
- Made DPI layout tests load the same manifest as the production application and validate key control boundaries.

## [0.1.0] - 2026-08-13

### Added

- Windows system tray operation and single-instance behavior.
- Customizable global hotkey.
- Optional launch at Windows sign-in.
- Status, date, category, audience, scenario, subject, language, and version fields.
- Category-linked default audiences, scenarios, and common scenario options.
- One-time custom values and reusable saved options.
- Live filename preview, safe character normalization, and clipboard copy.
- Automatic hiding after copy and keyboard shortcuts.
- Local JSON settings storage.
- Dependency-free build and smoke-test scripts.
