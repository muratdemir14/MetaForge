# MetaForge Linux

MetaForge Linux is an installable Avalonia desktop application. It shares
`EmbeddedMetadataService.cs` with the Windows application.

## Supported architectures

- Linux x64 (`linux-x64`)
- Linux ARM64 (`linux-arm64`)

## Installer packages

GitHub Actions creates both package formats for each architecture:

- **DEB** for Debian, Ubuntu, Linux Mint and compatible distributions.
- **RPM** for Fedora, openSUSE and compatible distributions.

Install a DEB package:

```bash
sudo apt install ./MetaForge-1.0.0-linux-x64.deb
```

Install an RPM package:

```bash
sudo dnf install ./MetaForge-1.0.0-linux-x64.rpm
```

Use the matching ARM64 package on ARM64 systems.

The installer adds the application under `/opt/metaforge`, a `metaforge`
launcher, an application-menu entry and an icon. Remove it with the normal
package manager:

```bash
sudo apt remove metaforge
# or
sudo dnf remove metaforge
```

## .NET requirement

The application is published as a **self-contained .NET 8 application**.
The .NET runtime is bundled with the application, so users do not need to
install .NET 8 separately. The package manager installs the required Linux
desktop/native system libraries through package dependencies.

The .NET 8 SDK is required only by the GitHub Actions build environment or
when building the project locally.

## Supported formats

- JPEG, PNG and TIFF image metadata
- PDF document metadata
- Supported audio tags through TagLibSharp
- Companion custom metadata stored in `.metaforge.json` files

## Build locally

Install the .NET 8 SDK, then run:

```bash
dotnet restore MetaForge.Linux/MetaForge.Linux.csproj
dotnet run --project MetaForge.Linux/MetaForge.Linux.csproj
```

To publish for the current machine:

```bash
dotnet publish MetaForge.Linux/MetaForge.Linux.csproj -c Release -r linux-x64 --self-contained true
```

To create DEB and RPM packages from a publish directory, install `dpkg-deb`
and `rpm`, then run:

```bash
MetaForge.Linux/packaging/package-linux.sh linux-x64 ./bin/Release/net8.0/linux-x64/publish 1.0.0
```

## GitHub Actions

The `MetaForge Linux Installers` workflow builds x64 and ARM64 packages
independently and uploads the DEB and RPM installers as workflow artifacts.
