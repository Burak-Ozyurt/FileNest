<p align="center">
  <img src="FileNest/Assets/FileNestLogo.png" alt="FileNest logosu" width="84">
</p>

<h1 align="center">FileNest</h1>

<p align="center">
  Windows için dosya düzenleme aracı
</p>

<p align="center">
  <img alt="C#" src="https://img.shields.io/badge/C%23-512BD4">
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-512BD4">
  <img alt="WPF ve XAML" src="https://img.shields.io/badge/WPF-XAML-BE123C">
  <img alt="MVVM" src="https://img.shields.io/badge/MVVM-27272A">
  <img alt="xUnit" src="https://img.shields.io/badge/test-xUnit-166534">
  <a href="LICENSE"><img alt="MIT lisansı" src="https://img.shields.io/badge/Lisans-MIT-BE123C"></a>
  <a href="https://github.com/Burak-Ozyurt/FileNest/actions/workflows/ci.yml"><img alt="Windows derleme ve test durumu" src="https://github.com/Burak-Ozyurt/FileNest/actions/workflows/ci.yml/badge.svg?branch=main"></a>
</p>

<p align="center">
  <a href="https://github.com/Burak-Ozyurt/FileNest/releases/download/v1.0.0/FileNest-v1.0.0-win-x64.zip"><img src="https://img.shields.io/badge/Windows%20x64%20i%C3%A7in%20indir-v1.0.0-BE123C?style=for-the-badge&labelColor=27272A" alt="Windows x64 için FileNest v1.0.0 ZIP paketini indir"></a>
</p>

<p align="center">
  <a href="https://github.com/Burak-Ozyurt/FileNest/releases/tag/v1.0.0">Sürüm notları</a> · <a href="https://github.com/Burak-Ozyurt/FileNest/issues">Geri bildirim</a>
</p>

FileNest, bir klasördeki dosyaları uzantılarına göre gruplandırır. Taşımadan önce her dosyanın nereye gideceğini görebilir, yerinde kalmasını istediklerinin işaretini kaldırabilir ve son düzenlemeyi geri alabilirsin.

![Yedi dosyanın kategorileri, boyutları ve hedef konumlarıyla birlikte önizlemesi](docs/images/preview.png)

[İlk kullanım](#ilk-kullanım) · [Düzenleme modları](#düzenleme-modları) · [Geri alma](#geri-alma) · [Geliştirme](#geliştirme)

## İlk kullanım

Windows x64 için [ZIP paketini indir](https://github.com/Burak-Ozyurt/FileNest/releases/download/v1.0.0/FileNest-v1.0.0-win-x64.zip), **Tümünü Ayıkla** seçeneğini kullan ve çıkarılan klasördeki `FileNest.exe` dosyasını aç. Ayrıca .NET kurman gerekmez.

1. **Klasör Seç** ile düzenlemek istediğin klasörü aç. İlk deneme için paketteki 11 dosyayı içeren **Örnek Dosyalar** klasörünü seç.
2. Düzenleme konumunu seç ve **Tara** düğmesine bas. FileNest yalnızca seçilen klasörün doğrudan içindeki dosyaları tarar. Alt klasörleri, gizli dosyaları ve sistem dosyalarını atlar.
3. **Hedef konum** sütununu kontrol et. **Seçimi Temizle** ile seçimi sıfırlayabilir veya **Tümünü Seç** ile uygun dosyaların tamamını işaretleyebilirsin. Alt bölüm seçilen dosyaların sayısını ve toplam boyutunu gösterir.
4. **Düzenle** düğmesine bas. FileNest seçilen dosyaları taşır ve işlem sonunda taşınan, atlanan ve taşınamayan dosya sayılarını gösterir.

> **Düzenle** dosyaların konumunu değiştirir. **Tara** ile dosyaları taşımadan önizleme yapabilirsin.


> [!NOTE]
> **Windows SmartScreen Bilgilendirmesi**
>
> FileNest henüz dijital kod imzalama sertifikasına sahip olmadığından ilk çalıştırmada Windows SmartScreen uyarısıyla karşılaşabilirsiniz.
>
> Uygulamayı yalnızca resmi GitHub Releases sayfasından indirmeniz önerilir. Kaynak kodun tamamı incelemeye açıktır.
>
> Herhangi bir tehdit algılanması durumunda uygulamayı çalıştırmadan önce GitHub Issues üzerinden bildirebilirsiniz. 

## Düzenleme modları

**Seçilen klasör içerisinde düzenle** seçeneği, dosyaları aynı klasörün altında tutar. **Windows'un kişisel klasörlerine düzenle** seçeneği ise Windows hesabında tanımlı Belgeler, Resimler, Müzik, Videolar ve İndirilenler konumlarını kullanır.

| Dosya | Seçilen klasörün altında | Windows kişisel klasörlerinde |
| --- | --- | --- |
| Aylık Bütçe.xlsx | `Belgeler\Excel` | `Belgeler\Excel` |
| Gezi Fotoğrafı.jpg | `Görseller` | `Resimler` |
| Proje Arşivi.zip | `Arşivler` | `İndirilenler\Arşivler` |
| Ses Kaydı.mp3 | `Sesler` | `Müzik` |

Modu değiştirdiğinde önizlemedeki hedefler güncellenir. Zaten hedef konumunda bulunan dosyalar **Zaten hedefte** olarak işaretlenir ve yeniden taşınmaz.

<details>
<summary>Başlangıç, Windows modu, düzenleme ve geri alma ekranları</summary>

Aşağıdaki görüntüler örnek dosya adları ve yollarıyla hazırlanmıştır.

**Başlangıç**

![Klasör seçilmeden önce FileNest ana ekranı](docs/images/home.png)

**Windows kişisel klasörlerinde önizleme**

![Windows kişisel klasörlerine göre hesaplanan hedef yollar](docs/images/windows-folders.png)

**Düzenleme sonucu**

![Yedi dosyanın taşındığını gösteren işlem özeti](docs/images/organized.png)

**Geri alma sonucu**

![Geri alınan dosyalar ve temizlenen boş klasörler](docs/images/undo.png)

</details>

## Dosya türleri

FileNest uzantıları büyük ve küçük harf ayrımı yapmadan değerlendirir. Örneğin `.PDF` ve `.pdf` aynı klasöre gider.

| Kategori | Uzantılar |
| --- | --- |
| Belgeler | `.pdf`, `.doc`, `.docx`, `.xls`, `.xlsx`, `.ppt`, `.pptx`, `.txt`, `.csv` |
| Görseller | `.jpg`, `.jpeg`, `.png`, `.gif`, `.webp`, `.bmp`, `.svg` |
| Videolar | `.mp4`, `.mkv`, `.avi`, `.mov`, `.webm` |
| Sesler | `.mp3`, `.wav`, `.flac`, `.m4a`, `.ogg` |
| Arşivler | `.zip`, `.rar`, `.7z`, `.tar`, `.gz` |
| Kurulum Dosyaları | `.exe`, `.msi` |
| Diğer | Tanınmayan uzantılar ve uzantısız dosyalar |

Belgeler kendi içinde PDF, Word, Excel, PowerPoint, Metin ve CSV klasörlerine ayrılır.

## Geri alma

Son düzenlemeyi geri almak için **aynı kaynak klasörü** seç, **Son İşlemi Geri Al** düğmesine bas ve gösterilen yolu kontrol ederek onayla. İşlemden sonra FileNest önizlemeyi yeniler.

- **Ad çakışması** — Hedefte `rapor.pdf` varsa FileNest uygun olan ilk numaralı adı kullanır, örneğin `rapor (1).pdf`. Geri alırken eski konumda aynı adlı bir dosya veya klasör varsa onun üzerine yazmaz.
- **Boş klasörler** — Oturumdaki tüm dosyalar başarıyla geri alındığında FileNest yalnızca o işlemde oluşturduğu, kimliğini doğrulayabildiği ve hâlâ boş olan klasörleri temizlemeyi dener. Bu özellik yerel NTFS klasörleriyle sınırlıdır. Önceden var olan veya sonradan içine dosya eklenen klasörler korunur.
- **İşlem kaydı** — FileNest son düzenlemenin kaynak ve hedef yollarını, işlem zamanlarını ve klasör bilgilerini `%LOCALAPPDATA%\FileNest\operations.json` dosyasında saklar. Yeni bir düzenleme oturumu kaydedildiğinde önceki oturumun yerini alır.

> İşlem kaydı dosya içeriklerini saklamaz. Geri alma, silinen dosyaları kurtaramaz ve önemli dosyaların yedeğini tutmanın yerini almaz.

## Geliştirme

Kaynak koddan çalıştırmak için Windows, Git ve .NET 10 SDK gerekir. Depoya erişimin varsa PowerShell üzerinden şu komutları çalıştırabilirsin.

```powershell
git clone https://github.com/Burak-Ozyurt/FileNest.git
Set-Location FileNest
dotnet run --project .\FileNest\FileNest.csproj
```

Visual Studio kullanıyorsan `FileNest.slnx` çözümünü açıp başlangıç projesi olarak `FileNest` seçebilirsin.

### Mimari

FileNest, C# ve WPF ile geliştirilmiştir. MVVM yapısında XAML görünümü kullanıcıya seçenekleri sunar, ViewModel işlem akışını yönetir ve servisler dosya sistemiyle çalışır.

| Konum | Sorumluluk |
| --- | --- |
| [MainWindow.xaml](FileNest/MainWindow.xaml) | Dosya tablosu, hedef seçimi ve ilerleme göstergesi |
| [MainViewModel.cs](FileNest/ViewModels/MainViewModel.cs) | Tarama, seçim, taşıma ve geri alma akışı |
| [Models](FileNest/Models) | Dosya önizlemesi, işlem kayıtları ve klasör kimlikleri |
| [Services](FileNest/Services) | Sınıflandırma, hedef hesaplama, taşıma, kayıt ve geri alma |
| [Converters](FileNest/Converters) | Dosya boyutları ve durumların arayüzde gösterimi |
| [FileNest.Tests](FileNest.Tests) | xUnit testleri |

### Testler

Çözüm klasöründe Release derlemesini ve testleri çalıştırmak için aşağıdaki komutları kullan.

```powershell
dotnet build .\FileNest.slnx --configuration Release
dotnet test .\FileNest.slnx --configuration Release --no-build
```

Son yerel Release doğrulamasında **135 testin tamamı geçti**. Testler arasında ad çakışmaları, geri alma, boş klasörlerin korunması ve taşınan her dosya için tek işlem kaydı oluşturulması bulunur.

[GitHub Actions](https://github.com/Burak-Ozyurt/FileNest/actions/workflows/ci.yml), her push işleminde ve `main` dalına açılan pull request’lerde Windows üzerinde Release derlemesini ve testleri çalıştırır.

## Lisans

FileNest, [MIT Lisansı](LICENSE) ile sunulmaktadır. © 2026 Burak Özyurt.

---

Geliştirici · [Burak Özyurt](https://github.com/Burak-Ozyurt)
