# HidroLab · Geliştirici notları

Windows Forms uygulaması .NET Framework derleyicisiyle oluşturulur. PowerShell 7 ile proje kökünden çalıştırın.

```powershell
./kaynak/build.ps1
./kaynak/build_tests.ps1
```

Sürüm, bilimsel katalogdaki modelVersion ve dataVersion birleşimidir. Derleme şemayı doğrular, kaynakları EXE içine gömer. Testler dağıtılan EXE'ye bağlanır ve aynı dizinde Model-karti.txt oluşturur. Kartta EXE SHA256 özeti yer alır. Yerel commit kancası hazırlanan dosyaların bir kopyasında aynı kontrolleri çalıştırır. Yeni klonda etkinleştirmek için `git config core.hooksPath .githooks` kullanılır. Windows CI tanımı .github/workflows/windows.yml içindedir.

## Windows paketini hazırlama

Derlemeyi ve testleri çalıştırdıktan sonra proje kökünde PowerShell 7 ile aşağıdaki komutu çalıştırın.

```powershell
./ci/package-windows.ps1
```

Paketleyici `Windows/<sürüm>/` altındaki EXE sürümünü, test sonuçlarını ve model kartındaki EXE özetini doğrular. `Windows/` dizinine `HidroLab-<sürüm>-Windows.zip` ile ZIP'in özetini içeren `.zip.sha256` dosyasını yazar. ZIP'in kökünde `HidroLab.exe`, `Model-karti.txt`, `LICENSE` ve `NOTICE.txt` bulunur. Ön sürümde ayrıca `PRE-RELEASE.md` yer alır. Mevcut ZIP'in özeti yeni arşivle eşleşirse aynı dosya kullanılır. Yerel senaryo ve pilot dosyaları paket kapsamı dışındadır.

## GitHub Releases

HidroLab'ın [herkese açık GitHub deposu](https://github.com/modern-khan/HidroLab) ile çalışmak için GitHub Desktop'ta **File → Clone repository** seçeneğini kullanın. Mevcut bir kopyayı **File → Add local repository** ile açabilirsiniz. Aktarım öncesinde `git remote -v` ile hedefi kontrol edin.

Sürüm etiketinin biçimi `v<modelVersion>.<dataVersion>` olur. Örneğin Model 8.5 ve veri 3.3 için etiket `v8.5.3.3` olur. Yeni sürümlerde doğrulanmış commit üzerinde açıklamalı etiket oluşturun. Yayımlanmış etiketleri değiştirmeyin.

```powershell
git tag -a v8.5.3.3 -m "HidroLab 8.5.3.3 Windows sürümü"
git push --atomic -u origin main refs/tags/v8.5.3.3
```

Dal gönderimleri, çekme istekleri ve elle başlatılan iş akışları Windows üzerinde derleme, test ve paketleme yapar. Sürüm etiketi gönderildiğinde katalog ve etiket eşleşirse aynı iş akışının test ettiği ZIP ile SHA-256 dosyası **Releases** bölümüne yüklenir. Yarım kalmış bir taslak aynı etiketin iş akışını yeniden çalıştırarak tamamlanabilir. Yayımlanmış bir sürüm için iki dosyanın varlığı kontrol edilir. Paylaşım için depo adresinin sonuna `/releases/latest` ekleyebilirsiniz. [GitHub sürüm bağlantıları](https://docs.github.com/en/repositories/releasing-projects-on-github/linking-to-releases)

Katalogdaki sayılar birim, aralık, belirsizlik ve kaynakla tanımlıdır. Birincil ölçüm, grup aktarımı ve planlama varsayımını ayırın. Varsayılanları değiştirirken veri sürümünü güncelleyin. Bitki/mantar profillerinin, fiziksel integrallerin, tarih aralıklarının ve dosya geçişlerinin testleri tests altında ve kaynak/HidroLabTests.cs içindedir.

Senaryo biçimi 9, sera metrajı veya toplu taban teklifi seçimini ve birim fiyatları saklar. Eski dosyada standart 6.770 TL/m² korunmuşsa metraj yöntemi etkinleşir. Özel taban fiyatı varsa toplu teklif etkin kalır. Önceki dosyalar bu tutarın katalog fiyatıyla aynı olacak şekilde elle girildiğini ayırt edemez. Biçim 8'den itibaren raf kapasitesi ve sabit stok seçimi saklanır. Biçim 3–7 dosyalarında önceki varsayılan 10 kg raf kapasitesine geçirilir, farklı bir miktar varsa stok sınırı olarak korunur.

Mantar oda koşulları `biophysics.Rooms`, deney birimleri ve takvim başlangıçları `biophysics.Pairs`, türlerin başvuru deneyleri `biophysics.ReferencePairs` içindedir. Bir deney kendi oda koşulunu `RoomKey` ile bağlayabilir. `Transfer` alanı, fiziksel substrat biçimi gibi deneyden farklı özelliklerin ekranda grup profili olarak belirtilmesini sağlar.

## İklim arşivini üretme

NOAA GSOD Global Hourly istasyonlarından türetilmiş yıllık CSV dosyalarını `gsod-İSTASYON-YIL.csv` adıyla ve NASA POWER JSON yanıtlarını `hidrolab-power-İL.json` adıyla aynı dizine koyun. NASA sorgusunda parametre ALLSKY_SFC_SW_DWN, community RE, time-standard UTC, start 19910101, end 20201231, format JSON seçilir. Noktalar (en, boy) Ankara (40.1281, 32.9951), Antalya (36.8987, 30.8005), İzmir (38.2924, 27.1570), Konya (37.9790, 32.5619), İstanbul (40.9769, 28.8146) şeklindedir. Günlük sıcaklık ve çiy noktası ortalamalarının her birinde en az dört gözlem ve geçerli günlük uçlar gerekir. Boş ışınım değerleri elenir. Isı 0,1 °C, güneş 0,0001 kWh/m² çözünürlüğünde saklanır. [GSOD](https://www.ncei.noaa.gov/products/land-based-station/global-summary-of-the-day), [NASA POWER API](https://power.larc.nasa.gov/docs/services/api/temporal/daily/).

```powershell
node ci/pack-weather.mjs C:/veri/iklim kaynak/assets/daily-weather.gz
```

## Bağımsız pilot

Sıcaklık, bağıl nem veya elektrik sayacının tarihli ölçümlerini ve ölçülen sera ayarlarını verin. Bir dosyadaki tanınan sütunlar ayrı ayrı değerlendirilir. Nem ve elektrik için hata kendi biriminde, elektrik için toplamdaki yüzde sapma da raporlanır. Kalibrasyon için kullanılan dosya ve dönem pilotla örtüşemez. Saat ayarları ve kabul eşiği parametrelerle değiştirilebilir. Varsayılan RMSE eşiği 1,5 °C proje tercihidir. Ölçüm yoksa kartın saha bölümünde durum açıkça bildirilir.

```powershell
./kaynak/build_tests.ps1 -PilotCsv C:/olcum/pilot.csv -PilotScenario C:/olcum/tesis.sera -MaxPilotRmse 1.5
```

pilot/olcum.csv ile pilot/tesis.sera birlikte mevcutsa test bunları kendiliğinden kullanır. Dosyalar sürüm kontrolü dışında kalır. Sentetik test verisi bağımsız saha ölçümü olarak kaydedilmez.


## Modern .NET geçişi (8.6.3.4)

`modern/Core/HidroLab.Core.csproj` platformdan bağımsız .NET 10 simülasyon kütüphanesidir. `modern/Desktop/HidroLab.csproj` Windows Forms istemcisidir. Bilimsel katalog ve diğer gömülü kaynaklar çekirdek kütüphaneye aittir. Eski kaynak dosyaları iki derleme hattında da kullanılır; iki ayrı model kopyası tutulmaz. Modern derlemede eski JSON çağrılarının veri biçimini korumak için `System.Text.Json` tabanlı sınırlı uyumluluk katmanı vardır. Sürüm değişiminde katalogla `modern/Directory.Build.props` içindeki AssemblyVersion değerini birlikte güncelleyin.

```powershell
dotnet build modern/Core/HidroLab.Core.csproj -c Release
dotnet build modern/Desktop/HidroLab.csproj -c Release
dotnet run --project modern/Tests/Base/ModernBaseChecks.csproj -c Release
dotnet publish modern/Desktop/HidroLab.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o build/modern-windows
```

Modern CI ayrı olarak çekirdek, masaüstü ve mevcut regresyon/arayüz testlerini derleyip çalıştırır. Modern tek dosyalı paket bir geçiş çıktısıdır; mevcut .NET Framework dağıtım doğrulamasının yerine geçmez ve otomatik Release oluşturmaz. Test ve saha kartı doğrulaması ile Windows kullanıcı denemesi tamamlanmadan yayımlanmış sürümün dağıtım hattı değiştirilmez.


## Ön sürüm adayı (RC1)

`ci/prerelease.json` bu kaynak ağacını `v8.6.3.4-rc.1` kanalına kilitler. Düz `v8.6.3.4` etiketi bu ağaçta kabul edilmez. Normal CI, aday adıyla ZIP ve SHA-256 üretir; paket `PRE-RELEASE.md` içerir. GitHub Releases yayını yalnız açıkça gönderilen etiketle başlar ve `--prerelease --latest=false` kullanılır. Ana kararlı sürüm bağlantısı korunur. Etiketi göndermeden önce hem Windows hem Modern .NET CI aynı commit üzerinde yeşil olmalıdır. Aşağıdaki komut **yayını başlatır**, hazırlık aşamasında çalıştırılmaz:

```powershell
git tag -a v8.6.3.4-rc.1 -m 'HidroLab 8.6.3.4 RC1' <doğrulanmış-commit>
git push origin refs/tags/v8.6.3.4-rc.1
```

Senaryo biçimi 10 yeni biyofizik ve fiyat alanları taşır. Biçim 3–9 okunup yükseltilir; 10 ve sonrası eski uygulamalarda açılamaz. Yeni biçimde gerekli alanlar eksikse yükleme reddedilir. Temiz Windows masaüstü başlangıcı, dosya açma/kaydetme, sıralı Pareto tablosundan seçim, iptal ve rapor kontrolleri için [ön sürüm notları](PRE-RELEASE.md) kullanılır. Modern self-contained paket ayrı CI çıktısıdır; bu adayda doğrulanmış klasik EXE esas dağıtım dosyasıdır.

## Lisans ve dağıtım

HidroLab özgün yazılımı AGPL-3.0-only lisanslıdır. `LICENSE` ve `NOTICE.txt` dağıtımlarda korunur. Yayımlanmış eski ZIP dosyaları değiştirilmez; eski sürümlerin özgün yazılımına uygulanan lisans için güncel kök `NOTICE.txt` belgesine bakın. Dağıtımdan önce üçüncü taraf materyallerin kullanım koşullarını kontrol edin. Yerel değiştirilmiş derlemeler dağıtılırsa karşılık gelen değiştirilmiş kaynak ayrıca sunulmalıdır.

## Güvenlik ve ekran görüntüleri

`python ci/audit-history.py` erişilebilir ref'lerin Git geçmişini yaygın sır desenleriyle denetler. Sonuçlar eşleşen sır içeriği olmadan raporlanır. `ci/capture-screenshots.ps1` gerçek derlenmiş uygulamanın WinForms yüzeyini örnek senaryolarla PNG olarak render eder; görseller veri veya ekran maketi değildir. CI çıktısında kaynak commit ve EXE sürümü saklanır.
