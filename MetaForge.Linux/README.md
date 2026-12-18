# MetaForge Linux 2.0.0

MetaForge Linux is the Avalonia desktop edition of MetaForge 2.0.0. It provides a file-first metadata workspace with embedded metadata editing, custom sidecar fields, reusable templates, local change history and recovery, file analysis, SHA-256 calculation, batch custom-field editing with progress and cancellation, five interface languages, and theme/accessibility preferences.

## Languages
English, Turkish, German, French and Spanish. Change the language in Settings; the selection is stored locally.

## Themes and accessibility
System, light and dark theme variants, high-contrast mode and larger interface text are available in Settings. Theme behavior follows the Linux desktop environment when System is selected.

## Recovery and privacy
Snapshots, templates and preferences are stored locally in the user's application data directory. Batch custom metadata is written to companion `.metaforge.json` files; existing fields not included in a batch are preserved. A snapshot is created before edits.

## Supported architectures
- Linux x64 (`linux-x64`)
- Linux ARM64 (`linux-arm64`)

## Installer packages
GitHub Actions builds DEB packages for Debian/Ubuntu/Mint and RPM packages for Fedora/openSUSE. Install with `sudo apt install ./MetaForge-2.0.0-linux-x64.deb` or `sudo dnf install ./MetaForge-2.0.0-linux-x64.rpm`. Uninstall through the distribution package manager: `sudo apt remove metaforge` or `sudo dnf remove metaforge`.

The application is published self-contained with .NET 8. Native desktop libraries are installed through package dependencies.

## Build
```bash
dotnet restore MetaForge.Linux/MetaForge.Linux.csproj
dotnet run --project MetaForge.Linux/MetaForge.Linux.csproj
dotnet publish MetaForge.Linux/MetaForge.Linux.csproj -c Release -r linux-x64 --self-contained true
```
