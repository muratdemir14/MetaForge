# MetaForge Website

MetaForge için Türkçe ve İngilizce destekli, statik ve duyarlı tanıtım/indirme sitesi.

## Dosya yapısı

- `index.html` — ana sayfa, SEO ve sosyal paylaşım meta etiketleri
- `assets/MetaForge-Icon.ico` — ana depodaki `Assets/MetaForge-Icon.ico` dosyasının kopyası; kaynak dosya yerinde bırakılmıştır
- `assets/css/style.css` — masaüstü, tablet ve telefon ekranlarına uyumlu tasarım
- `assets/js/main.js` — Türkçe/İngilizce dil seçimi ve mobil gezinme menüsü
- `robots.txt` ve `sitemap.xml` — arama motoru tarama/yol haritası dosyaları

## İndirme

Ana sayfadaki indirme düğmeleri doğrudan GitHub Releases içindeki MetaForge v1.0.0 kurulum ZIP paketine gider:

https://github.com/muratdemir14/MetaForge/releases/download/v1.0.0/MetaForge-Setup-win-x64.zip

ZIP dosyasını çıkardıktan sonra `MetaForgeSetup.exe` dosyasını `payload/` klasörüyle aynı dizinde tutun.

## Yerel önizleme

`index.html` dosyasını modern bir tarayıcıda açın. Derleme veya paket yükleme adımı gerekmez.

## GitHub Pages

Repository Settings → Pages bölümünde:

- Source: Deploy from a branch
- Branch: `main`
- Folder: `/website`

Yayın adresi: https://muratdemir14.github.io/MetaForge/

## Uyumluluk

Duyarlı yerleşim telefon, tablet, dizüstü ve masaüstü ekranları için hazırlanmıştır. Site statik HTML, CSS ve JavaScript kullanır.
