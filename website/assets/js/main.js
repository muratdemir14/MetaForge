
const translations = {
  tr: {
    navFeatures:"Özellikler",navFormats:"Biçimler",navPrivacy:"Gizlilik",navGithub:"GitHub",
    eyebrow:"WINDOWS İÇİN MASAÜSTÜ ARACI",heroTitle:'Dosyalarınızın <span>metadata</span> bilgileri, kontrolünüzde.',
    heroDescription:"MetaForge; ses dosyalarının etiketlerini, görsellerin EXIF/XMP bilgilerini ve PDF belge özelliklerini tek bir masaüstü uygulamasından yönetmenizi sağlar.",
    download:"v1.0.0 ZIP paketini indir",downloadShort:"İndir",viewSource:"Kaynak kodu",freeLabel:"Ücretsiz · MIT lisansı",
    previewWorkspace:"ÇALIŞMA ALANI",previewTitle:"Dosya özellikleri",previewStandard:"Standart etiketler",previewTitleField:"Başlık",previewArtist:"Sanatçı",previewAlbum:"Albüm",previewReady:"Değişiklikler yerel olarak hazırlanır",localProcessing:"Yerel dosya işleme",
    trustAudio:"Ses etiketleri",trustImages:"Görsel EXIF / XMP",trustPdf:"PDF özellikleri",trustCustom:"Özel alanlar",
    featuresEyebrow:"DAHA DÜZENLİ DOSYALAR",featuresTitle:'İhtiyacınız olan araçlar,<br><span>tek bir yerde.</span>',
    featuresIntro:"Farklı dosya türlerinin desteklenen üstverilerini görüntüleyin, düzenleyin ve dışa aktarın.",
    audioTitle:"Ses etiketleri",audioText:"MP3, FLAC, OGG, Opus, WMA, M4A, WAV ve AIFF gibi desteklenen ses biçimlerinin standart etiketlerini yönetin.",
    imageTitle:"Görsel üstverileri",imageText:"JPEG, TIFF ve PNG dosyalarındaki desteklenen EXIF alanlarını ve XMP paketlerini düzenleyin.",
    pdfTitle:"PDF özellikleri",pdfText:"Başlık, yazar, konu, anahtar kelimeler ve oluşturan gibi PDF belge özelliklerini güncelleyin.",
    customTitle:"Özel alanlar",customText:"Kendi anahtar-değer alanlarınızı oluşturun, düzenleyin, silin ve birden fazla dosyaya topluca uygulayın.",
    reportTitle:"Metin raporu",reportText:"Seçili dosyanın üstverilerini UTF-8 metin raporu olarak dışa aktarın.",
    backupTitle:"Ses etiketi yedeği",backupText:"Standart ses etiketlerini kaydetmeden önce zaman damgalı yedek oluşturun.",
    batchTitle:"Toplu düzenleme",batchText:"Özel metadata alanlarını dosya listesindeki birden fazla dosyaya tek işlemle uygulayın.",
    dragTitle:"Kolay dosya ekleme",dragText:"Dosyaları seçici üzerinden ekleyin veya uygulama penceresine sürükleyip bırakın.",
    localTitle:"Yerel çalışma",localText:"Seçtiğiniz dosyalar MetaForge tarafından herhangi bir sunucuya yüklenmez.",
    formatsEyebrow:"BİÇİM DESTEĞİ",formatsTitle:'Dosyanı tanı.<br><span>Sınırlarını bil.</span>',
    formatsText:"Üstveri desteği dosya biçimine ve kullanılan teknolojiye bağlıdır. MetaForge desteklemediği alanlar için garanti vermez.",
    formatCustom:"Dosyanın yanında JSON eşlikçi dosyası",privacyEyebrow:"GİZLİLİK ÖNCELİKLİ",
    privacyTitle:'Dosyalarınız <span>bilgisayarınızda</span> kalır.',
    privacyText:"MetaForge, seçtiğiniz dosyaları bir sunucuya yüklemez. Özel üstveri alanları, ilgili dosyanın yanında ayrı bir JSON dosyasında saklanır.",
    inspectSource:"Kaynak kodunu inceleyin",ctaEyebrow:"METAFORGE v1.0.0",ctaTitle:"Dosyalarınızı daha yakından tanıyın.",
    ctaText:"MetaForge'u Windows bilgisayarınıza indirin ve dosya üstverilerinizi tek yerden yönetin.",ctaButton:"v1.0.0 paketini indir",
    downloadNote:"ZIP arşivini çıkarın; MetaForgeSetup.exe dosyasını payload klasörüyle aynı dizinde tutun.",
    footerText:"Dosya üstverisi yönetimi için Windows masaüstü aracı.",footerMade:"Bağımsız bir yazılım projesi",licenseLink:"MIT Lisansı",
    menuOpen:"Menüyü aç",menuClose:"Menüyü kapat"
  },
  en: {
    navFeatures:"Features",navFormats:"Formats",navPrivacy:"Privacy",navGithub:"GitHub",
    eyebrow:"DESKTOP TOOL FOR WINDOWS",heroTitle:'Your files’ <span>metadata</span>, under control.',
    heroDescription:"MetaForge helps you manage audio tags, image EXIF/XMP information, and PDF document properties in one Windows desktop application.",
    download:"Download v1.0.0 ZIP",downloadShort:"Download",viewSource:"Source code",freeLabel:"Free · MIT License",
    previewWorkspace:"WORKSPACE",previewTitle:"File properties",previewStandard:"Standard tags",previewTitleField:"Title",previewArtist:"Artist",previewAlbum:"Album",previewReady:"Changes are prepared locally",localProcessing:"Local file processing",
    trustAudio:"Audio tags",trustImages:"Image EXIF / XMP",trustPdf:"PDF properties",trustCustom:"Custom fields",
    featuresEyebrow:"A CLEARER FILE WORKFLOW",featuresTitle:'The tools you need,<br><span>in one place.</span>',
    featuresIntro:"View, edit, and export supported metadata across different file types.",
    audioTitle:"Audio tags",audioText:"Manage standard tags in supported audio formats such as MP3, FLAC, OGG, Opus, WMA, M4A, WAV, and AIFF.",
    imageTitle:"Image metadata",imageText:"Edit supported EXIF fields and XMP packets in JPEG, TIFF, and PNG images.",
    pdfTitle:"PDF properties",pdfText:"Update PDF document properties such as title, author, subject, keywords, and creator.",
    customTitle:"Custom fields",customText:"Create, edit, and delete your own key-value fields, and apply custom fields to multiple files at once.",
    reportTitle:"Text report",reportText:"Export metadata for a selected file as a UTF-8 text report.",
    backupTitle:"Audio tag backup",backupText:"Create a timestamped backup before saving standard audio tag changes.",
    batchTitle:"Batch editing",batchText:"Apply custom metadata fields to multiple files in the file list in one operation.",
    dragTitle:"Easy file adding",dragText:"Add files using the file picker or drag and drop them into the application window.",
    localTitle:"Local processing",localText:"Files you select are not uploaded to any server by MetaForge.",
    formatsEyebrow:"FORMAT SUPPORT",formatsTitle:'Know your files.<br><span>Know the limits.</span>',
    formatsText:"Metadata support depends on the file format and the underlying libraries. MetaForge does not guarantee support for every field or file type.",
    formatCustom:"A companion JSON file stored next to the original",privacyEyebrow:"PRIVACY MINDED",
    privacyTitle:'Your files stay <span>on your computer.</span>',
    privacyText:"MetaForge does not upload selected files to a server. Custom metadata fields are stored in a separate JSON file alongside the related file.",
    inspectSource:"Inspect the source code",ctaEyebrow:"METAFORGE v1.0.0",ctaTitle:"Get to know your files a little better.",
    ctaText:"Download MetaForge for your Windows PC and manage file metadata from one place.",ctaButton:"Download v1.0.0",
    downloadNote:"Extract the ZIP archive and keep MetaForgeSetup.exe in the same folder as the payload directory.",
    footerText:"A Windows desktop tool for file metadata management.",footerMade:"An independent software project",licenseLink:"MIT License",
    menuOpen:"Open menu",menuClose:"Close menu"
  }
};
const languageToggle=document.getElementById("languageToggle");
const menuToggle=document.getElementById("menuToggle");
const siteNav=document.getElementById("siteNav");
const supportedLanguages=["tr","en"];
let currentLanguage="tr";
function setLanguage(language){
  currentLanguage=supportedLanguages.includes(language)?language:"tr";
  document.documentElement.lang=currentLanguage;
  document.querySelectorAll("[data-i18n]").forEach(element=>{
    const value=translations[currentLanguage][element.dataset.i18n];
    if(value) element.innerHTML=value;
  });
  languageToggle.textContent=currentLanguage==="tr"?"EN":"TR";
  languageToggle.setAttribute("aria-label",currentLanguage==="tr"?"Switch language to English":"Dili Türkçeye değiştir");
  menuToggle.setAttribute("aria-label",siteNav.classList.contains("open")?translations[currentLanguage].menuClose:translations[currentLanguage].menuOpen);
  document.title=currentLanguage==="tr"?"MetaForge — Dosya üstverisi kontrolünüzde":"MetaForge — File metadata, under control";
  try{localStorage.setItem("metaforge-language",currentLanguage)}catch{}
}
languageToggle.addEventListener("click",()=>setLanguage(currentLanguage==="tr"?"en":"tr"));
menuToggle.addEventListener("click",()=>{
  const open=siteNav.classList.toggle("open");
  menuToggle.setAttribute("aria-expanded",String(open));
  menuToggle.setAttribute("aria-label",open?translations[currentLanguage].menuClose:translations[currentLanguage].menuOpen);
});
siteNav.querySelectorAll("a").forEach(link=>link.addEventListener("click",()=>{
  siteNav.classList.remove("open");
  menuToggle.setAttribute("aria-expanded","false");
  menuToggle.setAttribute("aria-label",translations[currentLanguage].menuOpen);
}));
document.addEventListener("keydown",event=>{
  if(event.key==="Escape"){
    siteNav.classList.remove("open");
    menuToggle.setAttribute("aria-expanded","false");
    menuToggle.setAttribute("aria-label",translations[currentLanguage].menuOpen);
  }
});
let preferredLanguage="tr";
try{
  const saved=localStorage.getItem("metaforge-language");
  const browser=(navigator.language||"tr").toLowerCase().startsWith("tr")?"tr":"en";
  preferredLanguage=saved||browser;
}catch{}
setLanguage(preferredLanguage);
document.getElementById("year").textContent=new Date().getFullYear();
