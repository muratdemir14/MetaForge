# MetaForge

**MetaForge**, Windows 10 ve Windows 11 için geliştirilen, dosyaların standart ve özel üstverilerini yönetmeye yönelik bir masaüstü uygulamasıdır. WPF ve .NET 8 ile geliştirilir. Arayüz tasarımı Windows 11 Ayarlar uygulamasından esinlenir.

## Özellikler

- Dosyaları dosya seçiciden ekleme veya pencereye sürükleyip bırakma.
- Desteklenen ses dosyalarının standart etiketlerini görüntüleme ve düzenleme.
- JPEG, TIFF ve PNG görsellerinde desteklenen EXIF alanlarını ve XMP paketini düzenleme.
- PDF belgelerinde Başlık, Yazar, Konu, Anahtar Kelimeler ve Oluşturan gibi belge özelliklerini düzenleme ve XMP üstverisi yazma.
- Özel anahtar-değer alanları ekleme, düzenleme ve silme.
- Dosya listesindeki dosyalara toplu özel alan uygulama.
- Standart ses etiketlerini kaydetmeden önce zaman damgalı yedek oluşturma.
- Seçili dosya için metin raporu dışa aktarma.
- Windows 11 Ayarlar tasarımından esinlenen ayrı bir kurulum aracı.

## Desteklenen biçimler ve sınırlar

MetaForge tüm dosya türlerinde tüm üstveri standartlarını desteklediğini iddia etmez. Destek, dosya biçimine ve kullanılan kütüphaneye bağlıdır.

### Ses dosyaları

TagLib# aracılığıyla MP3, FLAC, OGG/OGA, Opus, WMA, M4A/MP4 ses, WAV ve AIFF gibi biçimlerde standart ses etiketleri okunup yazılabilir. Gerçek destek dosyanın kapsayıcısına ve kodeğine bağlıdır.

### Görseller

Magick.NET aracılığıyla JPEG, TIFF ve PNG dosyalarında açıklama, sanatçı, telif hakkı ve tarih/saat gibi desteklenen EXIF alanları ile XMP paketi işlenir. Diğer görsel biçimlerinde aynı desteğin bulunduğu garanti edilmez.

### PDF belgeleri

iText aracılığıyla PDF belge özellikleri ve XMP üstverisi yazılır. Şifrelenmiş, dijital imzalı, bozuk veya izinleri kısıtlanmış PDF dosyaları düzenlenemeyebilir. Dijital imzalı bir PDF'yi değiştirmek imzayı geçersiz kılar.

### Özel alanlar

Özel alanlar, özgün dosyanın yanına `dosya-adi.uzanti.metaforge.json` biçiminde ayrı bir JSON dosyası olarak kaydedilir. Bu bilgiler özgün dosyanın içine gömülmez; özel alanları korumak için JSON dosyasını ilgili dosyayla birlikte saklayın.

## Kurulum

GitHub Actions tarafından oluşturulan `MetaForge-Setup-win-x64` yapıtını indirin ve ZIP arşivini çıkartın. Ardından `MetaForgeSetup.exe` dosyasını çalıştırın.

Kurulum aracı:

1. .NET 8 Windows Desktop Runtime gereksinimini denetler.
2. Gerekli çalışma zamanı sistemde yoksa Microsoft'un resmî yükleyicisini başlatır.
3. MetaForge dosyalarını seçtiğiniz klasöre kopyalar.
4. İsteğe bağlı olarak masaüstü ve Başlat menüsü kısayolları oluşturur.

Kurulum aracının kendisi bağımsız yayımlandığından başlatılabilmesi için önceden .NET kurulmuş olması gerekmez. Çalışma zamanını indirmek için internet bağlantısı gerekebilir. Program Files gibi korumalı klasörlere yükleme sırasında yönetici onayı istenebilir.

## Geliştirme ortamı

- Windows 10 veya Windows 11
- .NET 8 SDK
- İlk NuGet paket geri yüklemesi için internet bağlantısı

## Derleme

Komutları depo kök dizininde çalıştırın:

```powershell
dotnet restore
dotnet build -c Release
```

Uygulamayı başlatmak için:

```powershell
dotnet run --project .\MetaForge.csproj
```

Derleme çıktısı `bin\Release\net8.0-windows\` dizininde oluşturulur.

## Depo dosya ve klasör yapısı

Aşağıdaki ağaç, depodaki kaynak dosyaların gerçek konumlarını gösterir. Ana uygulama dosyaları depo kök dizinindedir; yalnızca kurulum aracının kaynakları `Setup/` klasöründe tutulur.

```text
MetaForge/
├── .github/
│   └── workflows/
│       └── build.yml
├── Assets/
│   └── MetaForge-Icon.ico
├── Setup/
│   ├── App.xaml
│   ├── App.xaml.cs
│   ├── MainWindow.xaml
│   ├── MainWindow.xaml.cs
│   └── MetaForgeSetup.csproj
├── App.xaml
├── App.xaml.cs
├── EmbeddedMetadataService.cs
├── LICENSE
├── MainWindow.xaml
├── MainWindow.xaml.cs
├── MetaForge.csproj
└── README.md
```

## Gizlilik ve veri güvenliği

- Seçilen dosyalar MetaForge tarafından herhangi bir sunucuya yüklenmez.
- Özel üstveriler bilgisayarda, ilgili dosyanın yanında bulunan JSON dosyasında saklanır.
- Desteklenen ses etiketleri kaydedilmeden önce özgün dosyanın zaman damgalı yedeği oluşturulur.
- Dışa aktarılan raporlar UTF-8 metin dosyalarıdır.
- Özel alanların korunması için eşlikçi JSON dosyasını özgün dosyayla birlikte saklayın.

## Kullanılan teknolojiler ve bağımlılıklar

- [WPF](https://learn.microsoft.com/dotnet/desktop/wpf/) ve .NET 8 — Windows masaüstü arayüzü.
- [TagLib#](https://github.com/mono/taglib-sharp) — desteklenen ses üstverilerini okuma ve yazma.
- [Magick.NET](https://github.com/dlemstra/Magick.NET) — görsel EXIF/XMP üstverileri.
- [iText](https://itextpdf.com/) — PDF belge özellikleri ve XMP üstverisi.

### iText lisans notu

iText, AGPLv3 veya ticari lisans kapsamında sunulur. MetaForge'u dağıtmadan önce lisans koşullarını inceleyin. Kapalı kaynaklı veya özel mülk bir dağıtım için ticari lisans gerekebilir; dağıtım modelinizin AGPLv3 koşullarıyla uyumlu olduğundan emin olun.

## Test durumu

**MetaForge v1.0.0, Windows üzerinde başlatılarak arayüz ve dosya seçimi açısından test edilmiştir.**

Test sırasında uygulamanın Üstveri düzenleyicisi ekranı açılmış ve bir JPG dosyası dosya listesine eklenmiştir. Standart üstveriler tablosunun görüntülendiği de kontrol edilmiştir.

**Test kapsamı ve mevcut durum:**

- [x] Windows uygulamasının başlatılması.
- [x] Üstveri düzenleyicisi ekranının açılması.
- [x] JPG dosyasının dosya listesine eklenmesi.
- [ ] EXIF alanlarına yeni değer yazılması ve dosyaya kaydedilmesi.
- [ ] XMP verisinin yazılması ve yeniden okunarak doğrulanması.
- [ ] PDF belge özelliklerinin ve XMP verisinin düzenlenmesi.
- [ ] Özel alanların JSON dosyasına kaydedilip yeniden yüklenmesi.
- [ ] Kurulum aracının temiz bir Windows ortamında uçtan uca test edilmesi.

Bu nedenle v1.0.0 için arayüzün açılması ve dosya seçimi test edilmiş olsa da bütün metadata düzenleme özelliklerinin veya kurulum sürecinin başarıyla test edildiği iddia edilmez. Özelliklerin gerçek dosyalarda doğrulanması gerekir. Destek, dosya biçimine ve ilgili metadata standardına bağlıdır.
