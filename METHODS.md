# HidroLab • Yöntem, Varsayımlar ve Sınırlar

Bu belge kodun gerçekte ne hesapladığını açıklar. Her formül, ilgili kaynak dosyasına ve sınıfa göre yazılmıştır. Bir değer burada yoksa, kodda kabul edilmiş bir varsayımdır ve sonuçlar bu varsayıma bağlıdır.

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

Çoğu ölçüt için tolerans `profiles.json > fields` içindeki altıncı alandan gelir:

| Ölçüt | Tolerans | Kaynak |
|---|---|---|
| pH | 1,4 | profiles.json |
| EC | 1,6 mS/cm | profiles.json |
| Su sıcaklığı | 10 °C | profiles.json |
| Hava sıcaklığı | 12 °C | profiles.json |
| Bağıl nem | 35 % | profiles.json |
| Kanal debisi | 1 L/dk | kodda sabit |
| Alkalinite | 80 mg/L CaCO₃ | kodda sabit |
| Drenaj | 20 % | kodda sabit |
| Mineraller (N, P, K, Ca, Mg, Fe) | alt sınırın kendisi | kodda |
| DLI | alt sınırın kendisi | kodda |

**Çözünmüş oksijen toleransı:** `Model.Evaluate` artık `profiles.json` içindeki 5 mg/L toleransını doğrudan okur; önceki sabit 6 tutarsızlığı giderilmiştir.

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
