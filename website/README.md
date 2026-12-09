# MetaForge Website

Static, responsive, bilingual Turkish/English website published with GitHub Pages.

## Discoverability files
- `llms.txt`: concise, curated project facts and canonical links for AI assistants.
- `llms-full.txt`: detailed project description, workflows, limitations and source links.
- `robots.txt`: crawler directives and sitemap location.
- `sitemap.xml`: language-specific canonical URLs.
- JSON-LD `SoftwareApplication` structured data, canonical URL, hreflang, Open Graph and Twitter metadata are embedded in the page head.

These files describe only features documented in the repository. They deliberately distinguish embedded metadata from companion JSON custom fields and document file-format limitations.

## Routes
- `/MetaForge/tr` — Turkish
- `/MetaForge/en` — English
- `/MetaForge/tr/A78BFA` — language and custom accent HEX
- `/MetaForge/en/1A73E8` — language and custom accent HEX
- `/MetaForge/tr/light` — Turkish light appearance
- `/MetaForge/en/dark` — English dark appearance
- `/MetaForge/en/1A73E8/light/demo` — combined language, color, appearance and section
- Section names: `download`, `features`, `formats`, `privacy`, `screenshots`, `demo`, `why-metaforge`

Dark is the default appearance. The appearance toggle, language switch and accent picker update the URL so the current view can be shared.

## GitHub Pages
The `.github/workflows/deploy-pages.yml` workflow publishes the `website/` directory. Set the Pages source to GitHub Actions.
