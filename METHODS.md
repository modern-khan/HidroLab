# HidroLab • Yöntem, Varsayımlar ve Sınırlar

## Model 8.0 ve veri 2.0 · Birleşik sera modeli

Yeni senaryolar model 8 ile açılır. Önceki .sera dosyaları model 7 ile kendi sonuçlarını yeniden üretir. Biyofizik → Model ayarları üzerinden aynı dosya için hesap modeli seçilebilir. Elektrik, ürün ve hasat kartları sezon başlangıcından itibaren aynı günlük simülasyonu kullanır. Biyofizik sekmesindeki eğri seçilen ayın ilk açık işletme gününü gösterir. Günlük kayıtlar tüm tarihleri içerir.

**B1 · Isı, su buharı ve CO₂.** Tek sera hacmi 15 dakikalık adımlarla izlenir. İç sıcaklık, havadaki su kütlesi ve CO₂ derişimi günler arasında taşınır. Havalandırma ve sızıntı her üç dengeyi etkiler. Bitki terlemesi, açık su ve substrat buharlaşması, sisleme, kontrollü nem alma ve yüzeyde yoğuşma ayrı izlenir. Hava karışımı sabit debili adımın üstel çözümüyle hesaplanır. Yoğuşmanın açığa çıkardığı ısı termostatla birlikte çözülür. Nem alıcının yoğuşma ve elektrik ısısı odaya döner. Cihazın elektrik tüketimi çekilen su miktarı ile kWh/L değerinin çarpımıdır. Mantar odasında toplam taze hava değişimi ölçülmüşse fan ve kaçak debileri yerine bu ölçüm seçilebilir. Bitki modunda da bağıl nem kontrollü sisleme cihazı eklenebilir.

**B2 · Terleme.** Genel Penman–Monteith denkleminde buhar basıncı açığı, doygun buhar basıncı eğimi, ışınım ve yüzey/hava direnci kullanılır. Etkin yüzey direnci yaprak direncinin aktif yaprak alanına bölümüdür. Raf ışınımı, yaprak düzeyindeki foton ölçümünden hesaplanan soğurulmuş PAR ile yaklaştırılır. Uzun dalga ışınımı ayrı ölçülmemiştir. Açık su yüzeyi ve mantar bloklarının buharlaşma katsayıları planlama girdileridir. Marulun yaprak alanı ve iletkenliği sera deneyinden, domatesin evre LAI değerleri ayrı bir sera deneyinden alınır. Diğer türlerde türe bağlı ürün grubu profilleri kullanılır. [FAO-56](https://www.fao.org/4/x0490e/x0490e06.htm), [Stanghellini](https://doi.org/10.18174/202121), [marul ölçümleri](https://doi.org/10.3390/horticulturae9121255), [domates LAI ölçümleri](https://doi.org/10.25165/j.ijabe.20181106.3972).

**B3 · Isı toplamı ve hasat.** Her adımda üst eşikle sınırlanan iç sıcaklığın taban üzerindeki bölümü °C·gün olarak birikir. Marulun dört tarla denemesindeki son hasat değerleri 481, 590, 782 ve 793 °C·gündür. Varsayılan 686 bu dört değerin medyanıdır. Domates, biber, hıyar ve brokolide Croptime çeşit deneylerinin ilk ticari hasat eşikleri kullanılır. °F·gün farkları 5/9 ile çevrilir. Tarla eğrisinin kontrollü ortama aktarımı ve çeşit farkı belirsizlik oluşturur. Diğer bazı türlerde yayımlanmış taban ve üst eşik kullanılır. Ölçülmüş ilk hasat eşiği bulunmayan türlerde eşik, katalog gün sayısı × referans iklimde günlük ısı toplamıdır. Toplamın ara evrelere dağılımı ve yeniden toplama eşikleri kaynak bulunmadığında planlama varsayımıdır. Türe özel yerel eşikler .sera dosyasına kaydedilir. [Marul denemeleri](https://doi.org/10.3389/fpls.2016.00343), [Croptime brokoli](https://uspest.org/CROPTIME/broccoli_varieties_models.pdf), [hıyar](https://uspest.org/CROPTIME/cucumber_varieties_models2.pdf), [FAO56rev tür eşikleri](https://doi.org/10.1016/j.agwat.2025.109758).

**B4 · Taze ürün.** Uygunluk puanı ayrı bir tanı göstergesidir. Model 8 ürün kütlesini partideki bitki sayısı, referans kütle, büyüme süresince biriken günlük çevre tepkisi ve satış kaybıyla hesaplar. Besin çözeltisi, tekil mineraller ve kök bölgesindeki en sınırlayıcı tepki kullanılır. Sıcaklık ve aydınlatma tepkileri buna çarpan olarak katılır. Fesleğen ve adaçayı için deneydeki ışık tepkileri, domateste iki EC uygulaması arasındaki yaklaşık %20 taze verim farkı ve marulda iki EC düzeyindeki yakın biyokütle dikkate alınır. Diğer eğrilerin şekli ve ölçüt üsleri yerel ölçümle sınanmalıdır. Armatür yoksa yapay ışık katkısı sıfırdır. Geçersiz optik ölçümde verim yerine ölçüm gereksinimi gösterilir. [Sıcaklık ve ışık deneyi](https://doi.org/10.1371/journal.pone.0294905), [domates EC deneyi](https://www.mdpi.com/2673-7655/2/3/23), [NFT marul deneyi](https://pmc.ncbi.nlm.nih.gov/articles/PMC11214494/).

**B5 · Mantar.** Başlangıç substrat nemi yaş bazdadır. Başlangıç suyu = kuru kg × nem kesri / (1 − nem kesri). Her gün biyolojik oksidasyon, metabolik su, buharlaşma, kullanıcı sulaması ve flaşta alınan taze kütle izlenir. Solunumdaki 44 g CO₂, karbonhidrat eşdeğeri olarak 30 g kuru madde ve 18 g metabolik su ile ilişkilendirilir. Taze ürünün kuru madde payı için kullanılan %10, değişebilen bir planlama katsayısıdır. Stok bilançosu ürün aralığının orta değeriyle yürür. Her iki uç da kullanılabilir su ve kuru maddeyle sınırlıdır. Her yeni partide yeni blok yüklenir. Hazır meyvelendirme bloklarıyla başlandığında dışarıda geçirilen misel dönemi sera elektriğine eklenmez. Katalog sekiz türün her biri için en az bir substrat deneyini içerir. Ölçüm bulunmayan eşleşmelerde kaynak durumu ve kullanılan tür varsayımı ekrandadır. Çalışmanın kapsadığı flaş sayısı, kuru/yaş kütle dayanağı, suş, katkı ve yeniden sulama sonuçları etkiler. [İstiridye ve saman](https://pmc.ncbi.nlm.nih.gov/articles/PMC12663327/), [shiitake ve substrat](https://pmc.ncbi.nlm.nih.gov/articles/PMC10142386/), [misel solunumu ve oda ısısı](https://doi.org/10.3390/su152416740), [aslan yelesi](https://doi.org/10.20289/zfdergi.528957).

**B6 · Gözleme dayalı iklim riski.** Biyofizik → İklim riski üzerinden örnek sayısı ve rastgele tohum seçilir. Her senaryo yılında aynı takvim tarihinden başlayan, geçmişte birlikte gözlenen yedi ardışık günlük bloklar geri koymalı çekilir. Bir blok gözlem boşluğu içeremez. Artık gün uyuşmazlığında yeni takvim gününe uygun blok seçilir. Dış hava sıcaklığı ve çiy noktası aynı istasyondan gelir. İç ortam ve hasat dinamiği her sentetik yılda yeniden hesaplanır. Saatlik dış sıcaklık günlük uçlardan ve ortalamadan enterpole edilir. İklim riski yalnız gözlemi kullanılan hava değişkenlerini kapsar. Işınım aylık normal, tesis ve bitki katsayıları seçili senaryodaki değerlerdir. Sürekli çıktılarda doğrusal enterpolasyonla P10, medyan ve P90, ayrık hasat sayılarında ampirik sıra yüzdelikleri kullanılır. Taze ürün yüzdelikleri her koşunun kütle aralığı orta değeri üzerindendir. Bu tarihsel dağılım gelecek iklim değişikliği projeksiyonu içermez. [NOAA GSOD verisi ve tanımı](https://www.ncei.noaa.gov/products/land-based-station/global-summary-of-the-day).

| İl ve istasyon | NOAA numarası | Gözlem yılı | Kullanılabilir gün |
|---|---|---:|---:|
| Ankara Esenboğa | 17128099999 | 29 | 10.591 |
| Antalya Havalimanı | 17300099999 | 30 | 10.956 |
| İzmir Adnan Menderes | 17219099999 | 29 | 10.588 |
| Konya Havalimanı | 17244099999 | 25 | 9.127 |
| İstanbul Atatürk | 17060099999 | 30 | 10.955 |

Arşiv 1991–2020 döneminden 52.217 istasyon-gün içerir. Eksik kayıtlar doldurulmaz. Günlük minimum ve maksimum geçerli olmalı, ortalama sıcaklık ve çiy noktasının her biri için en az dört gözlem bulunmalıdır. Fahrenheit değerleri °C'ye çevrilir ve 0,1 °C'ye yuvarlanır. GSOD uçları istasyonun raporladığı ya da gün içi ölçümlerden belirlenen değerleri içerebilir. Havalimanının rakımı ve konumu tesisinkinden farklı olabilir. Paket çalışma anında ağ bağlantısı kullanmaz. Kaynak CSV adları gsod-İSTASYON-YIL.csv biçimindedir. Arşivi aynı girdilerden yeniden üretmek için ci/pack-weather.mjs kullanılır. [NOAA açık arşivi](https://registry.opendata.aws/noaa-gsod/).

**B7 · Sürüm değişikliği ve saha karşılaştırması.** Biyofizik → Sürüm kıyası aynı girdilerle model 7 ve 8'in günlük, sezonluk ve yıllık elektriğini, taze ürünü ve hasat sayısını karşılaştırır. Duyarlılık hesabında örtü U, hava sızıntısı ve bir biyolojik girdi ayrı ayrı değiştirilir. Aylık parametre duyarlılığı ile yıllık istasyon yüzdelikleri ayrı sonuçlardır. İklim ve enerji → Saha Kalibrasyonu, tarihli CSV için iki sürümün aynı ölçümler üzerindeki RMSE, MAE ve işaretli ortalama sapmasını verir. Model kartı sürüm farklarını, duyarlılık sonuçlarını, testleri, derleme kimliğini ve bağımsız pilotun durumunu kaydeder. Pilot CSV sağlanana kadar saha hatası bilinmiyor.

## Önceki sürüm · Model 7.0 ve veri 1.0

**Elektrik dökümü.** Üst şeritte açık gün başına ortalama kWh, sezondaki toplam kWh ve yıllık toplam kWh gösterilir. “Döküm” düğmesi günleri ve ayları ısıtma, soğutma ve diğer cihazlara ayırır. Başlangıç günü hasat planından gelir. Sezon son günü dahildir. Yıllık dönem başlangıçtan bir sonraki yıl dönümüne kadardır. Motor her tarihi kendi ayının temsilî havasında beş dakikalık adımlarla çalıştırır ve iç sıcaklığı ertesi güne taşır. “Yalnız sezonda” seçeneğinde sezon dışı tüm yükler kapalı kabul edilir. “İklim ve enerji” sekmesindeki hedefe ilk erişim hesabı, seçilen ayın başlangıç deneyidir.

**A1 · Bilimsel veri.** Çalıştırılabilir dosya tek bir sayısal katalog kullanır. `kaynak/assets/catalog.json` içindeki her parametre değer, birim, aralık, kaynak kaydı, kaynak yılı ve belirsizlik içerir. Bilinmeyen yıl ve belirsizlik JSON içinde `null` olarak saklanır. Ön tasarım varsayımlarının yılı model kaydına aittir. Hasat profillerine bağlı yayınlar, tek tek katsayıların doğrudan deneysel dayanağı teyit edilene kadar ilgili okuma olarak gösterilir. Arayüzden **İnceleme → Veri kataloğu** ile değer aranabilir ve kaydın ilişkili kaynakları açılabilir. JSON Şeması dosya yapısını, çalışma zamanı denetimi de aralıkları ve kaynak başvurularını doğrular.

**A2 · Birimler.** Elektrik integrali ve dönem bütçeleri `Kilowatt`, `Hours` ve `KilowattHour` kullanır. Isıl çözücüye gün başlangıçları `Celsius` olarak geçer. Işık hesabında foton akı yoğunluğu, aydınlatma süresiyle çarpılarak günlük ışık integraline dönüşür. Eski senaryo dosyalarındaki sayılar yükleme sınırında dönüştürülür. Eski raporlama alanları ve çözümün iç nümerik adımları sayısal gösterimlerini korur.

**A3 · Test ve saha doğrulaması.** `kaynak/build_tests.ps1` kurulan EXE'ye bağlanır. Analitik kontroller ısıl geçiş, güneş, pompa, ışık ve enerji integralini içerir. Üç sabit v6 senaryosunun girişleri ve sekizer beklenen çıktısı `tests/regression-v6.json` içindedir. Test sonucu, EXE'nin SHA256 özeti ve pilot ölçüm durumu sürümün yanındaki `Model-karti.txt` dosyasına yazılır. Arayüzde **İnceleme → Model kartı** ile açılır.

Gerçek tesisin tarih damgalı gözlemleri `pilot/olcum.csv`, o tesise ait ayarlar `pilot/tesis.sera` adıyla yerleştirildiğinde test bunları her çalışmada kullanır. Farklı yollar için aşağıdaki komut kullanılabilir. Pilot tarihleri kalibrasyon döneminden ayrı tutulur. Veri bulunmadığında kart bunu belirtir. Varsayılan 1,5 °C RMSE eşiği örnek bir değerlendirme tercihidir ve değiştirilebilir.

```powershell
./kaynak/build.ps1
./kaynak/build_tests.ps1 -PilotCsv C:/olcum/pilot.csv -PilotScenario C:/olcum/tesis.sera -MaxPilotRmse 1.5
```

**A4 · Sürüm ve Windows CI.** Model ve veri sürümleri birleşerek EXE sürümünü oluşturur. Örneğin model 7.0 ve veri 1.0 için sürüm 7.0.1.0'dır. Git deposundaki Windows iş akışı her push ve pull request için derleme, test ve model kartı üretir. Bu bilgisayardaki commit kancası aynı kontrolleri commit'e eklenecek dosyaların geçici bir kopyasında çalıştırır. Yeni bir klonda bu kanca `git config core.hooksPath .githooks` ile etkinleştirilir. Pilot klasörü sürüm kontrolü dışında tutulur.

**A5 · Saha kalibrasyonu.** **İklim ve enerji → Saha Kalibrasyonu (CSV)** ekranına tarih/saat ve iç sıcaklık yüklenir. `zaman;sicaklik_C` başlığında sıcaklık ondalık virgül kullanabilir. Virgülle ayrılan dosyalarda ondalık nokta kullanılır. UTC farkı içeren ISO zaman damgaları, Türkiye yerel saati, UTC ve sabit UTC farkı desteklenir. Gecikme kayıt saatinden çıkarılır. Aynı andaki eş değer ölçümler birleştirilir, çelişenler ve eksik değerler ayrı sayılır. Modelin 15 dakikalık sıcaklıkları ölçüm anına doğrusal olarak enterpole edilir. Yalnız saat içeren eski dosyalar seçilen referans günüyle karşılaştırılabilir.

En az dört tarihli günle, örtü U değeri veya sızıntı hava değişimi tek tek tahmin edilir. Günlerin ilk yaklaşık dörtte üçü eğitimde, sonraki günler hata değerlendirmesinde kullanılır. Diğer parametreler sabit tutulur. Katalog aralığında 49 adayın hata kareleri taranır ve en iyi aday civarında ikinci dereceden enterpolasyon yapılır. Eğitim günleri blok olarak 400 kez yeniden örneklenir. Ekrandaki yaklaşık %95 aralığı bu dağılımın 2,5 ve 97,5 yüzdeliklerinden gelir. Az sayıda gün, temsilî dış hava ve günler arası bağımlılık aralığın yorumunu sınırlar. Termostatla tamamen düzlenen veride katsayının etkisi ayırt edilemiyorsa tahmin uygulanmaz.

**Senaryoya uygula** katsayıyı ve aralığını, eğitim ve ayrılan dönem hatalarını, ölçüm metninin özetini ve zaman ayarlarını senaryoya ekler. **Kaydet** ile bunlar `.sera` dosyasına yazılır. Tesis dış havası ayrıca ölçülmediyse katsayı, seçilen ilin temsilî havasına koşullu bir tahmindir.

## Model 6 arşivi

Aşağıdaki 1–11 numaralı bölümler sürüm 6'nın hesap yöntemlerini ve o sürümdeki doğrulama durumunu kaydeder. Güncel hesaplar ve saha doğrulamasının durumu yukarıdaki Model 8 bölümünde ve dağıtılan EXE'nin model kartında yer alır.

## 1. Uygunluk puanı (`Model.cs`, `Model.Evaluate`)

Her ölçüt için puan:

    puan = max(0, 1 − uzaklık / tolerans)

`uzaklık`, değerin hedef aralığa olan en kısa mesafesidir (aralık içindeyse 0).

Gruplar (`Su ve besin`, `İklim`, `Aydınlatma`) için grup puanı:

    grup = (ortalama(puanlar) + min(puanlar)) / 2

Genel puan:

    toplam = round(100 · (0,45·grup₁ + 0,30·grup₂ + 0,25·grup₃) · √(en düşük ölçüt puanı))

Ağırlıklar (0,45 / 0,30 / 0,25) ve kök çarpanı bir tasarım tercihidir. Fizyolojik bir türetmeden gelmez ve saha verisiyle doğrulanmamıştır.

### Tolerans değerleri

Çoğu ölçüt için tolerans `catalog.json` içindeki ilgili `plantInput` kaydının `tolerance` alanından gelir.

| Ölçüt | Tolerans | Kaynak |
|---|---|---|
| pH | 1,4 | plantInput.ph |
| EC | 1,6 mS/cm | plantInput.ec |
| Su sıcaklığı | 10 °C | plantInput.water |
| Hava sıcaklığı | 12 °C | plantInput.air |
| Bağıl nem | 35 % | plantInput.humidity |
| Kanal debisi | 1 L/dk | constant.nftFlowTol |
| Alkalinite | 80 mg/L CaCO₃ | constant.alkTol |
| Drenaj | 20 % | constant.drainTol |
| Mineraller (N, P, K, Ca, Mg, Fe) | alt sınırın kendisi | kodda |
| DLI | alt sınırın kendisi | kodda |

Çözünmüş oksijen toleransı `plantInput.oxygen` kaydından alınır ve varsayılanı 5 mg/L'dir.

## 2. Aydınlatma (`Model.CalculateLight`)

- Ölçüm yöntemi `sensor` ise PPFD doğrudan kullanılır.
- `lux` ise lüks değer armatürün lüks/PPFD katsayısıyla çevrilir.
- `point` (noktasal kaynak) ise `PPFD · (referans/mesafe)² · dimmer`.
- `map` (iki yükseklik) ise iki ölçüm arasında doğrusal enterpolasyon yapılır, dışarıda hata döner.

Günlük ışık integrali (DLI):

    DLI = PPFD · saat · 0,0036 + doğal DLI    (güneş/doğal ışık yoksa doğal DLI = 0)

## 3. Gün uzunluğu, güneş öğlesi ve güneş ışınımı (`Greenhouse.cs`, `Ankara`)

- Enlem 39,93°K, boylam 32,86°D, saat dilimi 45°D (UTC+3).
- Gün uzunluğu FAO-56 (Denklem 24–25, 34): `N = 24/π · arccos(−tanφ · tanδ)`, `δ = 0,409 · sin(2πJ/365 − 1,39)`, `J` ayın ortası.
- Güneş öğlesi (yerel saat): `12 + (45 − 32,86)·4/60 − EoT/60`. Denklem zamanı (EoT) Spencer/Duffett-Smith formülüyle hesaplanır. Yıl boyunca 12:34 ile 13:03 arasında değişir.
- Yatay ışınım Ankara 14 yıllık ortalama satırından gelir ve MJ/m²/gün cinsindendir. Güneş girdisi `ışınım/3,6 · pay · alan · net güneş %`.

## 4. Sıcaklık seyri (`Ankara.Outside`)

Bir gün için sıcaklık sinüs bileşenleriyle üretilir:

    T(h) = orta + (Yüksek − orta)·cos(φ) + (Ortalama − orta)·(1 − cos 2φ),   φ = (h − 15)·π/12

Bu biçim en yüksek değeri 15:00'te, en düşük değeri yaklaşık 03:00'te verir ve günlük ortalamayı aylık ortalamada tutar. Gerçek saatlik kayıt değildir.

## 5. Isıl denge (`Energy.Run`)

Tek hava hacmi ve zemin/örtü kayıpları:

- Isıl kapasite `c = (ρ·cp·V + 4180·m_eş) / 3,6·10⁶` (kWh/K). `ρ = 1,10 kg/m³`, `cp = 1005 J/kgK`.
- Örtü kaybı `U·A_zarf/1000` (kW/K), zemin kaybı `U_zemin·A_taban/1000` (kW/K).
- Havalanma `ρ·cp·debi/3,6·10⁶` (kW/K). Debi = sızıntı (`ach · V`) + zamanlanmış egzoz fanı debisi.
- Kazançlar: dış ısı (`H · T_dış`), zemin (`H_zemin · T_zemin`), güneş ve cihaz ısısı (`güç · ısıya dönüşen pay`).
- 5 dakikalık adımlarda (288 adım/gün) sıcaklık analitik olarak ilerletilir. Hedefe ulaşıldığında gerekli ısıtma/soğutma gücü hesaplanır, kapasite ile sınırlandırılır.
- Isıtma ve soğutma elektrik tüketimi COP ile bölünerek bulunur.

Aylık toplam, ayın temsilî günü bir kez `günlük sayı` kadar tekrarlanarak elde edilir. Her gün önceki günün son sıcaklığından başlar.

### Bilinçli olarak modellenmeyen etkiler

- Dinamik bağıl nem dengesi (yoğuşma ve nem alma su bütçesi; terleme gizli ısısı 1. derece yaklaşıklıkla modellenir, ancak oda bağıl nemi kullanıcı girdisi olarak sabit kalır).
- Dinamik CO₂ kütle dengesi ve termostatik havalandırma kontrolü (mantar solunum ısısı ve CO₂ hızı tür/evre bazlı 1. derece yaklaşıklıkla hesaplanır).
- Rüzgâr, ısıl köprü ve raflar arası sıcaklık farkı.
- Termostatik havalandırma ve CO₂ dengesi.
- Gün-gün hava değişkenliği (bulutluluk dâhil).

## 6. Pompa (`Energy.PumpWatts`)

Yalnızca NFT ve "pompa hidrolik hesabı" seçili olduğunda kullanılır:

    P = ρ·g·Q·H / η     (Q: m³/s, H: m, η: prizden suya verim)

Q = sığan kanal sayısı × kanal debisi. Basma yüksekliği kullanıcı girdisidir; pompa eğrisi ve çalışma noktası modellenmez.

## 7. Hasat (`Harvest.cs`)

- Mantar: biyolojik etkinlik (BE) veya profil değeri, kuru substrat ve kayıp payıyla çarpılır. BE, `taze verim / kuru substrat · 100` olarak hesaplanır.
- Sebze: verim değeri × bitki sayısı/1000 × (1 − kayıp).
- Partiler, hasat aralığı, dönüş süresi ve ilk gelişme süresi ile zamanlanır.

Hasat tahmini ekonomi, işçilik veya büyüme dinamiği içermez.

## 8. Doğrulama durumu

- Saha veya sıcaklık kaydıyla kalibrasyon **yapılmadı**.
- Puanlama ağırlıkları ve toleranslar **bağımsız bir veriyle doğrulanmadı**.
- Kaynak DOI ve URL'ler bu belgede listelenmiştir, ancak **yeniden kontrol edilmedi**.
- Otomatik birim testleri `HidroLabTests.cs` ile sağlanır, ancak derlenip çalıştırılması gerekir.

## 9. Sonuçların kullanımı

Çıktılar ön tasarım tahminidir. Yatırım, ürün planı veya işletme kararları için kullanılmadan önce sıcaklık ve elektrik sayaç kayıtlarıyla kalibre edilmelidir.

## 10. Güncel Fizik Yaklaşıklıkları, Yıllık Uyum Puanı ve Duyarlılık Bandı

- **Uyum puanı (0–100):** Arayüzde olasılık veya verim yüzdesi yanılgısını önlemek için puanlar `X / 100` (uyum puanı) biçiminde gösterilir.
- **Periyodik temsilî gün (spin-up):** Yıllık uyum puanı (`DayFit.EvaluateYear`), her ay için `Energy.RunRepresentativeDay` ile sıcaklık periyodik dengeye (`|T_son − T_baş| < 0,05 °C`, en çok 60 gün) ulaşana dek çalıştırılarak hesaplanır; böylece yüksek ısıl kütlelerde (`500 000 kg`) soğuk başlangıç bağımlılığı ortadan kaldırılır.
- **Bitki terleme gizli ısısı (1. derece yaklaşıklık):** `latentKw = solar · 0,35 · min(0,85, raf_yüzeyi / taban_alanı)`. Tam stoma/VPD su dengesi yerine güneş radyasyonunun kanopi payına orantılı ön tasarım gizli ısı ayrımıdır.
- **Mantar metabolik solunum ısısı ve CO₂ (1. derece yaklaşıklık):** Kuru substrat kütlesine bağlı olarak meyvelendirmede `8,5 W/kg` (`1,4 g CO₂/kg·sa`), inkübasyonda `4,5 W/kg` (`0,8 g CO₂/kg·sa`) kullanılır; tür bazlı kalorimetri yerine ön tasarım büyüklük mertebesidir.
- **Duyarlılık / belirsizlik bandı:** `İklim ve tesisat` sekmesindeki kullanıcı tanımlı `Örtü U belirsizlik payı (%)` ve `Dış sıcaklık belirsizliği (°C)` ile aylık elektrik alt/üst bandı hesaplanır.
- Her toplama turunun kütlesi o ayın uyum puanıyla (`aylık_puan / 100`) ölçeklenir. Bu doğrusal ilişki bir ön tasarım varsayımıdır. Windows kopyası geçersiz ışık ölçümünde yalnızca takvimi gösterir. Kütle tahminleri, ölçüm düzeltildiğinde yeniden hesaplanır.

## 11. Sürüm v6 Düzeltmeleri (Doğrulama, Provenans ve Kalibrasyon)

- **Kalibrasyon CSV ayrıştırıcısı (`CalibrationResult.CompareCsv`):** Satırda `;` varsa Türkçe ondalık virgül (`14:30;21,5`), `,` varsa İngilizce ondalık nokta (`14.5,21.5`) uygulanır; `SS:DD` saat biçimi desteklenir ve reddedilen satırlar satır numarasıyla raporlanır.
- **İl iklim provenansı (`ClimateCatalog`):** Her il için sıcaklık (`TempSource`) ve ışınım (`RadiationSource`) kaynağı ayrı tanımlıdır. Ankara dışındaki illerde ışınım serileri açıkça *"Ön tasarım tahmini (yerel ışınım kaydıyla doğrulanmalı)"* olarak etiketlenir.
- **Spin-up toplam düzeltmesi:** Periyodik temsilî gün (`RunRepresentativeDay`) yalnızca son yakınsamış 24 saatlik günün enerji toplamlarını döndürür; spin-up günleri birikimli toplamlara eklenmez.
- **Mantar biyolojik belirsizliği:** Her türün `RespUncertaintyPct` (±%25) payı, mantar modunda aylık elektrik duyarlılık bandına dahil edilir.
- **Dinamik VPD:** Günlük ortalama iç VPD, simüle edilen saatlik iç sıcaklık (`Indoor[]`) üzerinden hesaplanır.
- **Terim ve puan birliği:** Tüm ekranlarda puanlar `X / 100` (uyum puanı) biçiminde gösterilir; ağırlık duyarlılığı en düşük puanlı grubu `WeakestGroup` olarak döndürür.
