# MetaForge

**MetaForge**, dosyaların standart ve özel üstverilerini görüntülemek ve düzenlemek için geliştirilen bir masaüstü uygulamasıdır. Windows ve Linux sürümleri aynı üstveri servisinin ortak bölümlerini kullanır; platforma uygun ayrı arayüzlerle sunulur.

- **Windows:** WPF ve .NET 8
- **Linux:** Avalonia UI ve .NET 8
- **Lisans:** MIT (iText bağımlılığı için ayrıca lisans notuna bakın)

## İndir

| Platform | Paketler | Mimariler |
|---|---|---|
| Windows | ZIP kurulum paketi | x64 |
| Linux | DEB ve RPM | x64 (AMD64) ve ARM64 |

[GitHub Releases](https://github.com/muratdemir14/MetaForge/releases) sayfasında Windows sürümünü bulabilirsiniz.

**Linux paketleri:** [En son başarılı Linux derlemesinin GitHub Actions sayfasını açın](https://github.com/muratdemir14/MetaForge/actions/runs/48224897430). Sayfanın **Artifacts** bölümünde x64 ve ARM64 için ayrı paket arşivleri bulunur. Her mimari arşivinde DEB ve RPM paketleri yer alır. Actions yapıtları geçici olarak saklanır; kalıcı Linux indirmeleri GitHub Releases bölümüne eklendiğinde bu bölüm güncellenecektir.

## Özellikler

### Ortak özellikler

- Desteklenen dosya biçimlerinde standart üstverileri görüntüleme ve düzenleme.
- Özel anahtar-değer alanları oluşturma, düzenleme ve silme.
- Özel alanları özgün dosyanın yanındaki `.metaforge.json` eşlikçi dosyasında saklama.
- Dosya biçimine göre üstverileri doğrudan dosyaya yazma.

### Windows sürümü

- Dosyaları dosya seçicisinden ekleme veya pencereye sürükleyip bırakma.
- Desteklenen ses dosyalarının standart etiketlerini görüntüleme ve düzenleme.
- JPEG, TIFF ve PNG görsellerinde desteklenen EXIF alanlarını ve XMP paketini düzenleme.
- PDF belgelerinde Başlık, Yazar, Konu, Anahtar Kelimeler ve Oluşturan gibi belge özelliklerini düzenleme ve XMP üstverisi yazma.
- Dosya listesindeki dosyalara toplu özel alan uygulama.
- Standart ses etiketlerini kaydetmeden önce zaman damgalı yedek oluşturma.
- Seçili dosya için UTF-8 metin raporu dışa aktarma.
- Windows 11 Ayarlar tasarımından esinlenen ayrı kurulum aracı.

### Linux sürümü

- Avalonia tabanlı masaüstü arayüzü.
- Dosya seçiciyle dosya açma.
- JPEG, PNG ve TIFF görsellerinin desteklenen üstverilerini düzenleme.
- PDF belge özelliklerini ve desteklenen XMP verilerini düzenleme.
- MP3, FLAC, OGG/OGA, Opus, WMA, M4A/MP4 ses, WAV ve AIFF gibi desteklenen biçimlerde standart ses etiketlerini düzenleme.
- Özel üstveri alanları ekleme, düzenleme, silme ve eşlikçi JSON dosyasına kaydetme.
- Ses üstverisi kaydedilmeden önce özgün dosyanın zaman damgalı yedeğini oluşturma.

> Özellikler platforma göre farklılık gösterebilir. Windows'a özel toplu işlem, sürükle-bırak ve metin raporu dışa aktarma özellikleri Linux sürümünde şu anda bulunmaz.

## Desteklenen biçimler ve sınırlar

MetaForge tüm dosya türlerinde tüm üstveri standartlarını desteklediğini iddia etmez. Kullanılabilen alanlar dosya biçimine ve ilgili kütüphaneye bağlıdır.

### Ses dosyaları

TagLib# / TagLibSharp aracılığıyla MP3, FLAC, OGG/OGA, Opus, WMA, M4A/MP4 ses, WAV ve AIFF gibi biçimlerde standart ses etiketleri işlenir. Gerçek destek dosyanın kapsayıcısına ve kodeğine bağlıdır.

### Görseller

Magick.NET aracılığıyla JPEG, TIFF ve PNG dosyalarında desteklenen EXIF alanları ve XMP paketi işlenir. Diğer görsel biçimlerinde aynı desteğin bulunduğu garanti edilmez.

### PDF belgeleri

iText aracılığıyla PDF belge özellikleri ve XMP üstverisi yazılır. Şifrelenmiş, dijital imzalı, bozuk veya izinleri kısıtlanmış PDF dosyaları düzenlenemeyebilir. Dijital imzalı bir PDF'yi değiştirmek imzayı geçersiz kılar.

### Özel alanlar

Özel alanlar, özgün dosyanın yanına `dosya-adi.uzanti.metaforge.json` biçiminde ayrı bir JSON dosyası olarak kaydedilir. Bu bilgiler özgün dosyanın içine gömülmez. Özel alanları korumak için JSON dosyasını ilgili dosyayla birlikte saklayın.

## Windows kurulumu

1. [GitHub Releases](https://github.com/muratdemir14/MetaForge/releases) sayfasından Windows ZIP paketini indirin.
2. ZIP arşivini bir klasöre tamamen çıkartın.
3. Çıkartılan klasördeki `MetaForgeSetup.exe` dosyasını çalıştırın.
4. Kurulum sihirbazındaki yönergeleri izleyin.

Kurulum paketi, kurulum sihirbazını ve uygulama dosyalarını içerir. `MetaForgeSetup.exe` ile `payload/` klasörü aynı dizinde bulunmalıdır. Kurulum aracı .NET 8 Windows Desktop Runtime gereksinimini denetler ve gerekirse Microsoft'un resmî yükleyicisini başlatır. Çalışma zamanını indirmek için internet bağlantısı gerekebilir.

## Linux kurulumu

Linux için kullandığınız dağıtıma ve işlemci mimarisine uygun paketi indirin:

| Dağıtım ailesi | Paket | x64 dosyası | ARM64 dosyası |
|---|---|---|---|
| Debian, Ubuntu, Linux Mint ve uyumluları | DEB | `MetaForge-1.0.0-linux-x64.deb` | `MetaForge-1.0.0-linux-arm64.deb` |
| Fedora, openSUSE ve uyumluları | RPM | `MetaForge-1.0.0-linux-x64.rpm` | `MetaForge-1.0.0-linux-arm64.rpm` |

Dosyayı indirdiğiniz dizinde ilgili komutu çalıştırın.

**DEB:**

```bash
sudo apt install ./MetaForge-1.0.0-linux-x64.deb
```

**RPM:**

```bash
sudo dnf install ./MetaForge-1.0.0-linux-x64.rpm
```

ARM64 sistemlerde dosya adındaki `linux-x64` bölümünü `linux-arm64` ile değiştirin.

Kurulum paketi uygulamayı `/opt/metaforge` altına yerleştirir; `metaforge` komutunu, uygulama menüsü girdisini ve simgeyi ekler. Kaldırmak için dağıtımınızın paket yöneticisini kullanın:

```bash
sudo apt remove metaforge
# RPM tabanlı sistemlerde:
sudo dnf remove metaforge
```

Linux uygulaması **self-contained .NET 8** olarak yayımlanır. .NET çalışma zamanını ayrıca kurmanız gerekmez. Paket yöneticisi, sistemde bulunması gereken yerel masaüstü kütüphanelerini paket bağımlılıkları üzerinden yükler.

## Geliştirme ortamı

### Windows

- Windows 10 veya Windows 11
- .NET 8 SDK
- İlk NuGet paket geri yüklemesi için internet bağlantısı

### Linux

- .NET 8 SDK
- Desteklenen bir Linux masaüstü ortamı
- İlk NuGet paket geri yüklemesi için internet bağlantısı

## Derleme

### Windows uygulaması

Komutları depo kök dizininde PowerShell üzerinden çalıştırın:

```powershell
dotnet restore .\MetaForge.csproj
dotnet build .\MetaForge.csproj -c Release
dotnet run --project .\MetaForge.csproj
```

### Linux uygulaması

Komutları depo kök dizininde çalıştırın:

```bash
dotnet restore MetaForge.Linux/MetaForge.Linux.csproj
dotnet run --project MetaForge.Linux/MetaForge.Linux.csproj
```

Linux için self-contained x64 yayımlama örneği:

```bash
dotnet publish MetaForge.Linux/MetaForge.Linux.csproj \
  --configuration Release \
  --runtime linux-x64 \
  --self-contained true
```

ARM64 için `linux-x64` yerine `linux-arm64` kullanın. DEB ve RPM paketleri oluşturmak için `dpkg-deb` ve `rpm` araçları gerekir; paketleme betiği `MetaForge.Linux/packaging/package-linux.sh` konumundadır.

## Depo dosya ve klasör yapısı

```text
MetaForge/
├── .github/
│   └── workflows/
│       ├── build.yml
│       └── linux-build.yml
├── Assets/
│   └── MetaForge-Icon.ico
├── MetaForge.Linux/
│   ├── App.axaml
│   ├── App.axaml.cs
│   ├── MainWindow.axaml
│   ├── MainWindow.axaml.cs
│   ├── MetaForge.Linux.csproj
│   ├── Program.cs
│   ├── README.md
│   └── packaging/
│       ├── metaforge.desktop
│       ├── metaforge.svg
│       └── package-linux.sh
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
- Özel alanların korunması için eşlikçi JSON dosyasını özgün dosyayla birlikte saklayın.

## Kullanılan teknolojiler

- [WPF](https://learn.microsoft.com/dotnet/desktop/wpf/) ve .NET 8 — Windows masaüstü arayüzü.
- [Avalonia UI](https://avaloniaui.net/) — Linux masaüstü arayüzü.
- [TagLib#](https://github.com/mono/taglib-sharp) / TagLibSharp — desteklenen ses üstverilerini okuma ve yazma.
- [Magick.NET](https://github.com/dlemstra/Magick.NET) — görsel EXIF/XMP üstverileri.
- [iText](https://itextpdf.com/) — PDF belge özellikleri ve XMP üstverisi.

### iText lisans notu

iText, AGPLv3 veya ticari lisans kapsamında sunulur. MetaForge'u dağıtmadan önce lisans koşullarını inceleyin. Kapalı kaynaklı veya özel mülk bir dağıtım için ticari lisans gerekebilir; dağıtım modelinizin AGPLv3 koşullarıyla uyumlu olduğundan emin olun.
