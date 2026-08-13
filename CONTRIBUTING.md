# Contributing to Nowz

Thank you for helping improve Nowz. Bug fixes, translations, accessibility work, naming-vocabulary suggestions, and UI improvements are all welcome.

## Development principles

- Keep Nowz offline, lightweight, and low-permission.
- Never read or modify a user's business files.
- Do not add telemetry, advertising, or undisclosed network behavior.
- Prefer capabilities built into Windows and .NET Framework. Explain the need before adding a dependency.
- Keep interface text short, clear, and keyboard-accessible.
- Preserve usability across common Windows display scaling settings.

## Submitting a change

1. Fork the repository and create a focused branch.
2. Make the change and update related documentation or tests.
3. Run `build.cmd` and confirm that compilation, smoke tests, and DPI layout tests pass.
4. Open a pull request describing the motivation, behavior change, and validation performed.

For bug reports, include the Windows version, Nowz version, reproduction steps, expected behavior, and actual behavior. Do not attach screenshots or configuration files containing customer names, real filenames, or other sensitive information.

## Translation contributions

Nowz currently has a Chinese-first interface and built-in naming vocabulary. Pull requests that improve internationalization or add carefully reviewed translations are especially welcome. Please keep translated field values concise so the compact naming bar remains usable.
