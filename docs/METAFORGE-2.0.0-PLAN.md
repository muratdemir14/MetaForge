# MetaForge 2.0.0 — Product and Engineering Plan

> **Status:** Planning document. This file defines the intended 2.0.0 scope; it does not claim that the features below are already implemented.
>
> **Target release:** `2.0.0` (the next public major release)
>
> **Working branch:** `feature/metaforge-2.0.0`
>
> **Protected boundary:** Do not commit this work to `main`. Do not merge this branch into `main` until the implementation, validation, and release review are complete.

## 1. Product vision

MetaForge 2.0.0 will be a substantial product upgrade, not just a visual refresh. It will make metadata editing easier for first-time users while adding efficient workflows for advanced users.

The release has five goals:

1. A distinctive, polished desktop interface that uses the operating system's native visual materials where supported.
2. A simpler workflow that reduces unnecessary typing, navigation, and repeated actions.
3. Batch editing, reusable templates, history, and file analysis.
4. A complete localization system, including language selection during installation and language changes inside the app.
5. A proper Windows installation and uninstall experience, including removal from Windows Settings.

The existing metadata capabilities remain the foundation. Existing supported formats and write behavior must not silently regress.

## 2. Repository and platform boundaries

The repository currently has separate platform UI projects and shared metadata functionality:

- **Windows:** WPF on .NET 8, built from the root `MetaForge.csproj`.
- **Linux:** Avalonia UI on .NET 8, built from `MetaForge.Linux/MetaForge.Linux.csproj`.
- **Shared functionality:** Existing metadata reading/writing services and data models.

### Architecture rules

- Keep Windows-only APIs in a Windows-only namespace/project area. Never let Linux compile-time dependencies reference DWM, Win32, Windows App SDK, or Windows Runtime APIs.
- Keep Avalonia UI and Linux packaging independent from WPF UI and Windows installer code.
- Reuse shared metadata services and models where they are genuinely platform-neutral.
- Do not rewrite a working metadata library merely to change the UI.
- Avoid introducing paid services, cloud dependencies, telemetry requirements, or a mandatory account.
- Prefer MIT-compatible dependencies and verify every new dependency's license before adoption.
- Preserve local-first processing and the existing privacy model.

## 3. Visual design and native Windows integration

MetaForge must have its own visual identity. It must **not** imitate the Windows Settings app. Mica is a native window material, not the application's entire design language.

### Windows 11

- Use the native DWM system-backdrop API for Mica on supported Windows 11 builds.
- Prefer documented APIs such as `DwmSetWindowAttribute` and the supported system-backdrop attributes for the detected OS build.
- Integrate the title bar, caption buttons, dark/light mode, borders, and window resizing carefully.
- Keep readable, opaque or appropriately tinted content surfaces above the Mica window backdrop.
- Do not fake Mica by placing a static image or a translucent gradient behind the whole application.
- Handle unsupported Windows 11 builds and DWM failures with a clean Fluent-style fallback.
- Do not make the app unusable when transparency, animations, or other visual effects are disabled in Windows accessibility settings.

### Windows 10

- Use a Windows 10-compatible visual system: familiar window controls, appropriate corner treatment, system-aware light/dark colors, and clear contrast.
- Use Acrylic/blur only where it can be implemented and validated reliably on the supported Windows 10 versions. Any implementation based on undocumented composition behavior must be isolated, optional, and guarded.
- Never require a Windows 11-only API on Windows 10.
- If an effect is unavailable or fails, use a polished opaque fallback rather than displaying a broken or unreadable window.

### Linux

- Keep the Avalonia interface platform-appropriate.
- Do not attempt to apply Windows Mica or DWM effects on Linux.
- Share design tokens and interaction principles where practical, not Windows-specific window chrome.

### New interface structure

The Windows interface should be redesigned around a clear workflow rather than a Settings-style page:

- A compact, recognizable MetaForge application header.
- A left navigation area that can collapse or expand.
- A prominent file drop/open area on the home screen.
- Clear quick-entry destinations for Images, Audio, PDF, Custom Fields, Batch Studio, Templates, History, and Settings.
- A focused editor workspace with file identity, metadata groups, editable values, and save status.
- A clear primary action and visible unsaved-change state.
- Responsive layout behavior for window resizing and high-DPI displays.
- Consistent iconography, spacing, typography, keyboard focus, tooltips, and empty states.

### Themes and accessibility

- Light and dark themes.
- Follow the Windows app/system theme by default, with a user override.
- Respect Windows high contrast and reduced-motion preferences where possible.
- Maintain readable contrast and visible keyboard focus.
- Support keyboard navigation and meaningful accessible names.
- Avoid relying on color alone to communicate errors, changes, or status.

## 4. Ease-of-use improvements

The app should reduce manual typing without hiding advanced controls.

- Detect the file type and show only relevant metadata sections.
- Use checkboxes, date/time pickers, dropdowns, toggles, and other suitable editors when a field has a known constrained value.
- Keep free-text inputs for fields that genuinely need arbitrary text.
- Explain technical fields in plain language with concise descriptions and tooltips.
- Show examples or safe suggestions where they help, without inventing metadata values.
- Make drag-and-drop and the native file picker obvious.
- Show recent files only if they can be stored locally and safely; provide a way to clear the list.
- Show unsaved changes clearly.
- Provide a review step before potentially destructive writes.
- Explain unsupported, read-only, encrypted, signed, or malformed files in actionable language.
- Use clear success, warning, and error messages. Do not report success until the write operation has actually succeeded.

## 5. Metadata Editor improvements

Build a unified editor experience over the existing format-specific services.

- Group fields into understandable sections (for example: Basic information, Author, Dates, Technical metadata, and Advanced).
- Preserve format-specific capabilities and limitations.
- Mark fields that are unavailable or read-only.
- Distinguish values read from the original file from values stored in MetaForge sidecar files.
- Show which values have changed before saving.
- Validate values before attempting a write.
- Avoid discarding unknown metadata unless the user explicitly requests an operation that removes it.
- Keep the current supported image EXIF/XMP, PDF properties/XMP, audio tags, and custom sidecar fields working.

## 6. Batch Metadata Studio

Add a dedicated batch workspace for working with multiple files.

- Add files and folders through supported, safe file-selection workflows.
- Display a file list with file type, status, and selected operation.
- Filter and group files by type and processing status.
- Select a set of files and apply compatible metadata changes to that set.
- Show fields common to the selected file types; clearly explain fields that cannot be applied to every file.
- Preview intended changes before execution.
- Process files with visible progress, per-file results, and cancellation where safe.
- Do not claim that an operation can be rolled back after a file has already been written unless a verified backup exists.
- Reuse existing backup behavior and extend it consistently for formats where safe backups can be made.
- Keep custom sidecar metadata behavior explicit; do not imply that sidecar fields are embedded in the original file.

## 7. Metadata Templates

Add local reusable templates.

- Create, rename, duplicate, edit, and delete templates.
- Templates can contain metadata values and the target field mappings they apply to.
- Organize templates by user-defined names or categories.
- Preview a template against the selected file before applying it.
- Validate compatibility with the target file format.
- Store templates locally in a documented, versioned format.
- Do not overwrite existing metadata without preview and user confirmation.
- Do not include personal example values as built-in defaults.

## 8. Metadata History and recovery

Add a local history system, preferably using SQLite if the dependency and deployment footprint remain acceptable.

- Record successful MetaForge operations with timestamp, file reference, operation type, and changed field names.
- Store prior values only when doing so is safe and privacy-conscious.
- Provide a history view with search and filters.
- Allow restoring prior values when the required prior data or backup is available.
- Clearly distinguish a metadata-value restore from restoring an entire original file.
- Provide controls to clear history and configure retention.
- Keep history local; no cloud sync or account is required.
- Do not promise recovery for changes made outside MetaForge.

## 9. File analysis

Add an analysis view that helps users understand a file before editing it.

- Show file name, extension, detected format, size, and supported metadata groups.
- Identify missing or empty metadata fields where that check is meaningful.
- Explain format-specific limitations and unsupported fields.
- Detect read-only files and report relevant access problems.
- Warn when editing a digitally signed PDF can invalidate its signature.
- Do not label a file as corrupt based only on an unsupported metadata field.
- Keep analysis read-only unless the user explicitly starts an edit operation.

## 10. Localization and language selection

The application is currently English-only. Version 2.0.0 must introduce a real localization system for both the installer and application.

### Initial language set

- English (`en-US`) — default and fallback.
- Turkish (`tr-TR`).
- German (`de-DE`).
- French (`fr-FR`).
- Spanish (`es-ES`).

The initial release languages must be fully translated across the installer, main interface, dialogs, validation, errors, tooltips, and accessibility labels. Do not ship a language selector that leads to mostly untranslated screens. If a language is not complete, do not advertise it as fully supported.

### Installer language flow

- Show a language-selection page before the main installation steps.
- Use the selected language for all subsequent installer pages and messages.
- Persist the selected language into the installed app's initial configuration.
- Provide a clear default selection and allow the user to change it.
- Keep installer localization independent from application runtime localization.

### In-app language settings

- Add a language setting in the app.
- Allow switching language without reinstalling.
- Apply the new language consistently; restart only if a specific WPF/Avalonia resource cannot safely refresh at runtime, and explain that requirement.
- Use stable resource keys rather than hard-coded UI strings.
- Keep metadata values and user-authored content unchanged when changing the UI language.
- Use locale-aware date and number formatting while preserving the original metadata representation when writing format-specific values.

### Suggested localization layout

Use the localization mechanism appropriate to each UI framework. For WPF, use resource dictionaries and/or .resx resources with stable keys. For Avalonia, use its own compatible resource approach. Shared resource keys and translation source files may be shared, but do not force a Windows-only resource implementation into Linux.

## 11. Windows installer, registration, and uninstall

Replace or substantially upgrade the current Windows setup flow so MetaForge behaves like a properly installed Windows desktop application.

### Installer

- Keep the installer separate from the main WPF application.
- Provide language selection before installation.
- Detect the required .NET 8 Windows Desktop Runtime.
- If the runtime is missing, explain the requirement and offer the official Microsoft installer; do not silently download or install unrelated software.
- Support a predictable install location and a user-selectable location if feasible.
- Install the app executable, required dependencies, icon, and uninstaller.
- Create Start Menu shortcuts; offer a desktop shortcut only as an optional choice.
- Register the installed app correctly for Windows.
- Ensure upgrades do not overwrite user data or templates.

### Windows Settings uninstall integration

Register MetaForge in the standard Windows uninstall registry location so it appears in:

- Windows 11: Settings → Apps → Installed apps.
- Windows 10: Settings → Apps → Apps & features.
- Control Panel: Programs and Features.

Provide accurate values for display name, display version, publisher, install location, display icon, estimated size, and uninstall command. Use the appropriate registry view for the supported architecture.

The uninstaller must:

- Remove installed application binaries, shortcuts, and installer-created registry entries.
- Never delete user documents or original files.
- Ask whether the user wants to keep or remove MetaForge settings, templates, and local history where appropriate.
- Avoid deleting user data by default without clear consent.
- Be safe to run repeatedly and report failures accurately.
- Support uninstall from Windows Settings, Start Menu, and Control Panel.

### Windows compatibility

- Windows 10 remains supported by the Windows build.
- Windows 11 receives the native Mica experience on supported builds.
- Windows 10 must never show broken Windows 11-only effects.
- Installer and uninstaller behavior must be tested on clean Windows 10 and Windows 11 environments.

## 12. Existing features that must be preserved

The following existing capabilities must be included in regression testing:

- Audio tag reading and writing for currently supported formats.
- Image EXIF and XMP reading and writing for currently supported formats.
- PDF document properties and supported XMP handling.
- Custom metadata fields stored in the existing `.metaforge.json` sidecar format.
- Windows drag-and-drop and file selection.
- Existing Windows batch custom-field behavior.
- Existing text report export.
- Existing backup behavior for supported audio metadata writes.
- Linux Avalonia application and Linux packaging.
- Existing local-first behavior and privacy expectations.

Do not claim universal metadata support. The actual capabilities remain dependent on file format, container, library, permissions, and file state.

## 13. Data compatibility and migration

- Preserve the existing sidecar JSON schema unless a versioned migration is explicitly designed and tested.
- New templates and history must use versioned local data formats.
- Do not move or rewrite user data during an ordinary application upgrade without a migration plan.
- Make migrations transactional where possible and retain a recovery copy before changing user data.
- Keep application settings, templates, history, and user files in clearly separated locations.
- Document the locations and behavior of user data.
- Test upgrades from the latest 1.x installation to 2.0.0.

## 14. Performance and reliability

- Keep file parsing and writes off the UI thread.
- Use cancellation for long-running operations where cancellation is safe.
- Show progress for batch jobs.
- Avoid loading large files fully into memory when the underlying library supports streaming or incremental processing.
- Handle locked files, permission errors, disk-full conditions, unsupported formats, and interrupted writes.
- Use atomic replacement or backup-and-replace patterns where supported.
- Keep the app responsive during large batches.
- Do not add background network activity or telemetry as a requirement.

## 15. Testing and release acceptance criteria

A feature is not complete merely because it compiles.

### Build and platform tests

- Build the Windows WPF project in Release configuration.
- Build the Linux Avalonia project in Release configuration.
- Confirm Windows-only references do not leak into Linux builds.
- Run existing metadata tests and add regression tests for new workflows.
- Verify package and installer contents.

### Windows visual and behavior tests

- Windows 10: launch, resize, maximize, restore, minimize, light/dark behavior, file selection, drag-and-drop, metadata editing, and uninstall.
- Windows 11: same checks plus native Mica, title bar integration, caption buttons, and fallback behavior.
- Test with transparency disabled and high contrast enabled.
- Test common display scaling settings and keyboard-only navigation.
- Verify that the UI remains readable when the native backdrop is unavailable.

### Functional tests

- Read, edit, preview, and save each supported metadata family.
- Verify batch operations across compatible and incompatible file types.
- Verify template creation, application, editing, and deletion.
- Verify history entries and only the recovery paths that are genuinely supported.
- Verify localization completeness and runtime language switching.
- Verify that user-entered metadata is not translated or altered by UI language changes.
- Verify upgrade and uninstall behavior, including the user's choice about preserving local data.

### Release gates

Do not publish `v2.0.0` until:

1. Windows and Linux Release builds pass.
2. Existing metadata capabilities pass regression tests.
3. Windows 10 and Windows 11 installer/uninstaller tests pass.
4. All advertised languages are complete.
5. No critical data-loss or file-corruption issue remains open.
6. Release notes document supported formats, platform differences, and known limitations.

## 16. Proposed implementation phases

1. **Audit and baseline:** inspect the current solution, installer, packaging, tests, and existing behavior. Record the baseline before editing.
2. **Architecture preparation:** define shared contracts, platform boundaries, settings storage, localization keys, and data migration rules.
3. **Design foundation:** implement the new visual tokens, navigation shell, themes, accessibility, and OS-aware window materials.
4. **Core editor experience:** redesign file opening, metadata grouping, field editors, validation, preview, and save feedback.
5. **Batch Metadata Studio:** implement compatible multi-file operations, progress, cancellation, and per-file results.
6. **Templates and history:** implement local template storage, history, recovery constraints, and retention controls.
7. **File analysis:** add read-only analysis and actionable format limitations.
8. **Localization:** complete installer and app localization, language persistence, and runtime switching.
9. **Installer and uninstall:** implement language-first setup, runtime detection, Windows registration, and safe uninstallation.
10. **Linux adaptation:** apply shared interaction and design improvements to Avalonia without Windows-specific APIs.
11. **Validation:** run the full platform, format, installer, upgrade, accessibility, and regression matrix.
12. **Release preparation:** update documentation, version metadata, release notes, and packaging for `2.0.0`.

## 17. Scope control and non-goals

Unless separately approved, 2.0.0 will not:

- Replace the existing metadata engine without a demonstrated technical need.
- Require a user account, cloud service, paid API, or subscription.
- Upload user files or metadata.
- Promise editing of every metadata standard or every file format.
- Promise undo for writes that have no verified recovery data.
- Force Windows 11 visual effects on Windows 10 or Linux.
- Merge the feature branch into `main` automatically.
- Publish a release before the release gates are satisfied.

## 18. Definition of done

MetaForge 2.0.0 is ready when the redesigned app is easier to use, all advertised features work, Windows 11 uses native Mica where supported, Windows 10 remains compatible, the installer offers a complete language choice, the app can be removed from Windows Settings, Linux remains buildable and functional, and existing metadata workflows pass regression tests.

The version must be set consistently to `2.0.0` across application metadata, installer metadata, package names where applicable, documentation, and GitHub Release notes. Do not create a public `2.0.0` release merely by changing version strings; the release gates above must pass first.
