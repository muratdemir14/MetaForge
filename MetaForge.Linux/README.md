# MetaForge Linux

The Linux desktop application uses Avalonia UI and shares the existing
`EmbeddedMetadataService.cs` metadata engine with the Windows application.

## Supported architectures

- Linux x64 (`linux-x64`)
- Linux ARM64 (`linux-arm64`)

## Supported formats

- JPEG
- PNG
- TIFF
- PDF

The current Linux interface reads and edits the embedded EXIF/XMP fields
provided by the shared metadata service and the PDF document information/XMP
fields provided by the existing iText implementation.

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

For ARM64, replace `linux-x64` with `linux-arm64`.

## GitHub Actions

The `MetaForge Linux Build` workflow publishes self-contained x64 and ARM64
archives independently. Download the matching artifact from the workflow run.
