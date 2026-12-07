# MetaForge Website

Statik, duyarlı, Türkçe/İngilizce MetaForge tanıtım sitesi. GitHub Pages üzerinden yayınlanır.

## URL ile dil ve renk

Site ayarları URL yolunda taşınır:
- `/MetaForge/tr` — Türkçe
- `/MetaForge/en` — English
- `/MetaForge/tr/A78BFA` — Türkçe ve özel HEX vurgu rengi
- `/MetaForge/en/1A73E8` — English ve özel HEX vurgu rengi
- `/MetaForge/1A73E8` — yalnızca renk; dil tarayıcı diline göre seçilir

Renk kodu `#` olmadan altı haneli HEX biçiminde yazılır. Üst menüdeki Renk/Color panelinden renk seçici veya HEX alanı kullanılabilir. Dil ve renk değişiklikleri URL'ye yansıtılır; bağlantı paylaşılınca aynı görünüm açılır.

## GitHub Pages

`.github/workflows/deploy-pages.yml` workflow'u `website/` klasörünü yayınlar. GitHub Pages kaynağı GitHub Actions olarak seçilmelidir.

Yayın adresi: https://muratdemir14.github.io/MetaForge/
