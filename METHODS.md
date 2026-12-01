# HidroLab Sera Stüdyosu · Yöntem ve kanıt

Bu belge Model 8.1 ve veri 3.0 ile üretilen sonuçları açıklar. Bir senaryo tek bir serayı, seçilen ürünün partilerini ve sezon başlangıcından sonraki bir yılı kapsar. Üst şeritte açık gün başına ortalama, sezon toplamı ve yıl toplamı elektrik gösterilir. Sezonun son günü hesaba dahildir. Yıl boyu işletme kapalıysa sezon dışındaki günlerin tüketimi sıfırdır.

## Yerleşim, ışık ve uygunluk

Sera tabanı, zarfı ve iç hacmi seçilen en, boy, saçak ve çatı yüksekliğinden hesaplanır. Kenar boşlukları, geçiş yolları, ürün yüksekliği ve lamba mesafesi sığan rafları, katları, su kanallarını ve bitki yerlerini sınırlar. Raf yüzeyi ekili zemin alanından farklıdır. NFT pompasında hidrolik güç hesabı seçilirse debi, basma yüksekliği ve toplam verim kullanılır.

Armatürün yaprak düzeyindeki PPFD değeri kullanıcı ölçümünden veya seçilen mesafe/iki yükseklik kalibrasyonundan gelir. Lüksten dönüşüm ışık spektrumuna bağlıdır. Günlük ışık integrali foton akısının zaman integralidir. Uygunluk 0–100 puanla gösterilir. Bu değer bir başarı olasılığı değildir. Geçersiz ışık ölçümünde sayısal verim ve buna bağlı mali sonuçlar için ölçüm istenir.

## Isı, hava ve su

Motor 15 dakikalık adımlarla iç sıcaklık, su buharı ve CO₂ derişimini birlikte ilerletir. Güneş, örtü ve zeminden iletim, hava değişimi, cihaz ısısı ve gizli ısı iç sıcaklığı etkiler. Isıtma ve soğutma kapasiteyle sınırlıdır. Isıl yük COP’a bölünerek elektriğe çevrilir. Sisleme ve nem alma talebe göre çalışır. Yoğuşma ve nem alıcının saldığı ısı odaya döner. Bitki terlemesi, açık su ve blok buharlaşması, yoğuşma ve alınan su ayrı izlenir. Bu tek hacimli hesapta raflar arası sıcaklık ve nem değişimi çözülmez.

Bitkilerde genel Penman–Monteith denklemi radyasyon, buhar basıncı açığı, yaprak alanı ve yüzey/hava direncini kullanır. Radyasyon yaprak düzeyinde soğurulan PAR ile yaklaştırılır. Uzun dalga ışınımı ayrıca ölçülmemiştir. Mantar modunda solunum evreye, kullanılabilir kuru maddeye, neme ve sıcaklığa bağlıdır. Ölçülmüş bir toplam taze hava debisi varsa fan programı yerine seçilebilir. [FAO-56](https://www.fao.org/4/x0490e/x0490e06.htm), [Stanghellini](https://doi.org/10.18174/202121), [marul ölçümleri](https://doi.org/10.3390/horticulturae9121255), [domatesin evre LAI ölçümleri](https://doi.org/10.25165/j.ijabe.20181106.3972).

## Hasat tarihi ve ürün miktarı

Bitkilerde her adımın iç sıcaklığı üst eşikte kesilir ve taban sıcaklığını aşan bölüm °C·gün olarak birikir. Seçilen bitkinin eşiği geçilince ilk hasat gerçekleşir. Takip eden kesimler ve yeni partiler kendi gelişim ve bekleme sürelerini izler. Marulda dört saha denemesinin hasat eşikleri 481, 590, 782 ve 793 °C·gün, referans senaryoda kullanılan medyan 686 °C·gündür. Bazı diğer türler için ilk ticari hasat eşiği çeşit denemesinden, bazıları için ürün grubunun referans sıcaklığı ve katalogdaki gün sayısından gelir. [Marul denemeleri](https://doi.org/10.3389/fpls.2016.00343), [Croptime hıyar çeşitleri](https://uspest.org/CROPTIME/cucumber_varieties_models2.pdf), [FAO56rev sıcaklık eşikleri](https://doi.org/10.1016/j.agwat.2025.109758).

**Biyofizik → Hasat eşiğini kalibre et** ekranına her parti için dikim ve ilk hasat tarihi girilir. CSV başlığı `dikim;ilk_hasat;ort_ic_C` biçimindedir. Son sütun isteğe bağlıdır. Ölçülmüş dönem ortalaması verilirse eşik bu ortalamadan hesaplanır. Gün içinde taban veya üst sınırın aşılması bu yaklaşımda hata yaratabilir. Sıcaklık verilmezse model tarihli dış havayı kullanır ve eksik günlerde aylık normale döner. Ekran her yöntemin kaç parti veya günde kullanıldığını bildirir. Her iki tarih de süreye dahildir. Yerel medyan, destekleyen parti eşikleri ve tarihler senaryoya kaydedilir.

- **Sade verim modeli** referans ürün kütlesine günlük çevre tepkilerini uygular. Kök bölgesi ve minerallerde en sınırlayıcı tepki dikkate alınır. Işık ve sıcaklık eğrileri bazı ürünlerde deneylerden gelir. [Fesleğen ve adaçayı deneyi](https://doi.org/10.1371/journal.pone.0294905), [domates EC deneyi](https://www.mdpi.com/2673-7655/2/3/23).
- **Işık yakalama modeli** her adımda yaprak düzeyine gelen fotonları ekili raf alanı ve Beer–Lambert yakalama oranı `1 − exp(−k × LAI)` ile çarpar. Yakalanan mol × LUE (g kuru madde/mol) × çevresel stres, kuru madde artışını verir. Yenilebilir kuru madde payı ve ürünün kuru madde oranı ile taze ürüne çevrilir. Foton miktarı bu dalda bir kez sayılır. Marulun erken ve geç evrelerinde 0,4 ve 0,8 g/mol kullanılır. Bunlar düşük ışıkta NFT marul deneyine dayanır. Diğer türlere aktarım ve taze ağırlığa dönüşüm yerel ölçüm gerektirir. İki yöntem aynı serada yan yana çalıştırılabilir. [Becker, NFT marul deneyi, §4.3.2](https://api-depositonce.tu-berlin.de/server/api/core/bitstreams/6ce9685c-a520-48f3-a735-9adfd158346b/content).

Mantarda taze ürün, tür–substrat biyolojik etkinliği, kalan kuru madde, su ve flaş koşullarıyla sınırlanır. Başlangıç suyu kuru substrattan ve yaş bazlı nemden hesaplanır. Solunum, buharlaşma, yeniden sulama ve hasat stoklara işlenir. Satılabilir ürün için kullanıcı firesi bir kez düşülür. Tek flaş ölçen bir deney o hasadı temsil eder. Diğer flaşlar ve deney dışındaki eşleşmeler ekranda belirtilir. [İstiridye ve saman](https://pmc.ncbi.nlm.nih.gov/articles/PMC12663327/), [shiitake](https://pmc.ncbi.nlm.nih.gov/articles/PMC10142386/), [aslan yelesinde flaşlar](https://doi.org/10.20289/zfdergi.528957), [solunum ve ısı](https://doi.org/10.3390/su152416740).

**Kanıt düzeyi** tür listesinde ve Biyofizik → Katsayılar ekranında görünür. “Ölçülmüş” ilgili eşiğin veya mantar–substrat veriminin bir deneyde ölçüldüğünü belirtir. “Grup profili” benzer ürün grubundan aktarımı, “planlama varsayımı” doğrudan eşik ölçümü bulunmayan kabulü belirtir. Aynı üründe bir katsayı ölçülmüş, diğerleri varsayım olabilir. Kaynak, veri kapsamı ve yerel ayarlar birlikte gösterilir.

## Geçmiş iklim ve tahmin bantları

Aylık normalle hesaplanan ana senaryo, geçmiş günlerden üretilen risk dağılımından ayrı gösterilir. Riskte NOAA GSOD günlük minimum, maksimum, ortalama sıcaklık ve çiy noktası, en yakın NASA POWER ızgara hücresinin günlük yatay tüm-gökyüzü kısa dalga ışınımı ile aynı UTC tarihinde birleşir. Işınım birimi kWh/m²/gündür. POWER, SRB ve CERES SYN1deg uydu temelli ürünlerini kullanır. Seradaki piranometre ile uydu hücresi farklı alanları temsil eder. [NOAA GSOD](https://www.ncei.noaa.gov/products/land-based-station/global-summary-of-the-day), [NASA POWER günlük veri hizmeti](https://power.larc.nasa.gov/docs/services/api/temporal/daily/).

| İstasyon | NOAA kimliği | Ortak gözlem günü, 1991–2020 |
|---|---|---:|
| Ankara Esenboğa | 17128099999 | 10.591 |
| Antalya Havalimanı | 17300099999 | 10.956 |
| İzmir Adnan Menderes | 17219099999 | 10.588 |
| Konya Havalimanı | 17244099999 | 9.127 |
| İstanbul Atatürk | 17060099999 | 10.955 |

Her örnek yılda aynı takvim tarihinde başlayan yedi ardışık ve eksiksiz günlük bloklar çekilir. Sıcaklık, nem ve ışınım aynı bloğu izler. Günlük ışınım hem ısı bütçesine hem senaryodaki doğal yaprak ışığının o aya göre değişimine girer. Yapay ışık programı ayrı kalır. Saat içi bulut geçişleri ve gelecekteki iklim eğilimi bu arşivden türetilemez.

Hasat eşiği örneklemesi açıkken her örnek yıla bir eşik çekilir. Marulun dört denemesine eşit ağırlık verilir. Yerel kalibrasyon en az iki parti içeriyorsa yerel dağılım kullanılır. Tek parti veya elle girilmiş eşik, taban sıcaklığı çalışmadakiyle aynıysa yayımlanmış göreli yayılımın merkezini değiştirir. Dağılımı belgelenmemiş türde tek eşik kullanılır. P10 ve P90, koşullu simülasyon sonuçlarının orta %80’ini çevreler. İlk hasat günü yalnız hasat görülen yıllar üzerinden, kütle her koşunun verim aralığı orta değeri üzerinden özetlenir.

## Tesis ölçümleri ve tanımlanabilirlik

**İklim ve enerji → Saha Kalibrasyonu** sıcaklık, bağıl nem ve elektrik ölçümü kabul eder. CSV’de zaman sütunu `zaman`, ölçüm sütunu `sicaklik_C`, `nem_pct`, `sayac_kwh` veya `aralik_kwh` olabilir. Sayaç endeksleri ardışık farklara çevrilir. Sıfırlamadan sonraki ilk okuma yeni başlangıçtır. Aralık tüketimi satırdaki anda sona erer ve seçilen kayıt süresinin integraline karşılık gelir. Saat dilimi, gecikme, eksik ve yinelenen kayıtlar yükleme ekranında izlenir.

Sıcaklıkla örtü U ve sızıntı, nemle sızıntı, dış nem, nem alma veya yaprak direnci, elektrikle ısıtma/soğutma COP’u, U veya sızıntı tek tek tahmin edilir. Ekran, gerçek ölçüm zamanlarında her girdinin yerel değişimine verilen RMS tepkiyi ve benzer tepki örüntülerini gösterir. Yakın doğrusal bağımlılıkta katsayılar birbirine karışabilir. Yerel duyarlılık tek başına bir parametrenin kesin belirlendiğini göstermez. En az dört günle son günler değerlendirmeye ayrılır. RMSE, MAE ve işaretli sapma ölçümün birimiyle gösterilir. Farklı bir döneme ait pilot ölçümleri model kartının saha bölümüne girer.

## Ekonomi ve tasarım kararı

**Ekonomi → Fiyat ve giderler** ekranında yatırım, birim maliyetler, satış kanalı, kalite payı, talep, kredi ve analiz dönemi düzenlenir. Sera yapısı taban alanı, raflar yetiştirme yüzeyi, aydınlatma kurulu watt ve pompalar kurulu adetle fiyatlanır. Tersinir iklimlendirme için ısıtma ve soğutma kapasitesinden büyük olan kullanılır. Giderlerde simüle edilen elektrik, geri kazanım varsayılmadan ilave edilen su, çözeltiye katılan gübre, dikilen tohum veya satın alınan yaş substrat ile işçilik ve bakım bulunur. Varsayılanlar tarihli perakende teklifler veya tarifelerdir. Vergi kapsamları kaynağa göre farklıdır. Teklif alınmamış nakliye, altyapı ve diğer giderler kullanıcı tarafından girilebilir. [Ankara örnek yatırımı](https://www.yatirimadestek.gov.tr/pdf/assets/upload/fizibiliteler/ankara_ili_jeotermal_kaynakli_sera_yatirimi_on_fizibilite_raporu-2021.pdf), [ASKİ](https://aski.gov.tr/Yukle/Dosya/SuTarifesi.pdf), [ÇSGB işveren maliyeti](https://www.csgb.gov.tr/poco-pages/asgari-ucret/).

Ürün satışında 12 Kasım 2026 Ankara hal bültenindeki fiyat ve özgün birim kullanılır. Adet ve bağ fiyatı, düzenlenebilir kg/birim üzerinden dönüştürülür. Listede eşleşmeyen tür için kullanıcı fiyat girer. Hasat firesi biyolojik plandan gelir. İkinci kaliteye fiyat indirimi uygulanır. Talebi aşan ürün o ay için satışa yazılmaz. Belgelenmiş bir geçmiş fiyat veya talep dağılımı bulunmadığından fiyat alt–üst arasında, talep belirtilen sapma içinde uniform çekilir. Pazar çekilişleri iklimden bağımsızdır ve o örnek yılın hasatlarıyla aynı aylık nakit akışına girer. [Ankara hal bülteni](https://www.asemkom.org.tr/wp-content/uploads/2026/11/12_11_2026.pdf).

Aylık dönemler senaryonun başlangıç gününden itibaren kurulur. Sabit satın alma gücüyle, vergi öncesi çalışılır. İlk gün özkaynak yatırımı düşülür. Borç eşit aylık taksitlerle ödenir. Analiz ufku krediden kısaysa kalan borç son ayda kapatılır. NPV aylık ödeme tarihlerinde yıllık efektif reel iskonto ile hesaplanır. IRR aynı nakit akışının NPV’sini sıfırlayan yıllık orandır. Tek bir kök bulunmadığında oran boş gösterilir. Amortisman doğrusal olarak muhasebe sonucuna girer. Analiz ekonomik ömrü aşarsa aynı reel tutarla yenileme yatırımı nakde girer. Son değer sıfırdır. Başa baş fiyatı işletme maliyetinin birinci kalite eşdeğeri satış kg’ına bölümüdür. Basit geri ödeme iskonto uygulanmadan hesaplanır.

Risk ekranı analiz dönemi boyunca her ayın net nakdini, özkaynak NPV’sini, IRR’yi, başa başı ve geri ödemeyi P10–medyan–P90 ile gösterir. Analiz ufku boyunca her simülasyonun kendi ilk yılındaki üretim ve piyasa örüntüsü tekrar eder. NPV’nin sıfırı geçtiği örneklerin oranı bu varsayımlara koşullu kârlılık olasılığıdır. Geri ödeme ve IRR bantları yalnız tanımlı örnekleri içerir, örnek sayısı yanlarında gösterilir.

Tasarım araması en/boy, raf sırası/katı, lamba gücü ve ısıtma/soğutma kapasitesinin iki seviyeli bileşimlerini dener. Armatürde aynı verim ve ışık dağılımı varsayılır. Tüm tasarımlarda aynı hava, eşik ve pazar çekilişleri kullanılır. Daha düşük yatırım ile daha yüksek P10 ve medyan NPV hedeflerinde baskılanmayan seçenekler Pareto olarak işaretlenir. Bu sonuç yalnız taranan seçenekler için geçerlidir. Senaryo kıyasındaki tornado grafiği her değişkeni A’daki değerden B’dekine tek başına geçirip koşullu NPV farkını gösterir.

## Model 7 uyumluluğu

Eski senaryolar kayıtlı hesap yöntemiyle açılır. Model 7 temsilî hava, basitleştirilmiş terleme, takvim gününe dayanan hasat ve uygunlukla ölçeklenen verim kullanır. **Biyofizik → Sürüm kıyası** iki motoru aynı girdilerle çalıştırır. Elektrik, ürün ve hasat farkları gerekçeleriyle listelenir. Güncel matematiksel tutarlılık kontrolleri ve bağımsız pilotun durumu çalıştırılan sürümün **İnceleme → Model kartı** ekranındadır.
