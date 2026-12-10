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

Paketleyici `Windows/<sürüm>/` altındaki EXE sürümünü, test sonuçlarını ve model kartındaki EXE özetini doğrular. `Windows/` dizinine `HidroLab-<sürüm>-Windows.zip` ile ZIP'in özetini içeren `.zip.sha256` dosyasını yazar. ZIP'in kökünde `HidroLab.exe` ve `Model-karti.txt` bulunur. Mevcut ZIP'in özeti yeni arşivle eşleşirse aynı dosya kullanılır. Yerel senaryo ve pilot dosyaları paket kapsamı dışındadır.

## GitHub Releases

İlk yayın için bu Git deposunu GitHub'daki hedef depoya bağlayın. GitHub Desktop'ta **File → Add local repository** ile HidroLab proje klasörünü seçip **Publish repository** adımında hesabı, depo adını ve görünürlüğü belirleyebilirsiniz. [GitHub Desktop ile yerel depoyu yayımlama](https://docs.github.com/en/desktop/adding-and-cloning-repositories/adding-an-existing-project-to-github-using-github-desktop?platform=windows)

Sürüm etiketinin biçimi `v<modelVersion>.<dataVersion>` olur. Örneğin Model 8.4 ve veri 3.3 için etiket `v8.4.3.3` olur. Yeni sürümlerde doğrulanmış commit üzerinde açıklamalı etiket oluşturun. Aşağıdaki örnekte yerel etiket henüz yoksa ilk komutu çalıştırın.

```powershell
git tag -a v8.4.3.3 -m "HidroLab 8.4.3.3 Windows sürümü"
git push -u origin main
git push origin v8.4.3.3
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
