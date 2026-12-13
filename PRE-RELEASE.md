# HidroLab 8.6.3.4 RC1 — Ön sürüm

Bu sürüm adayı kontrollü kullanıcı testine yöneliktir. Sonuçlar henüz bağımsız saha ölçümleriyle doğrulanmadı.

## Yenilikler

- Her işletme yılı ayrı iklim ve pazar çekimiyle modellenen finans riski; üç bağımsız yıllık fiyat artışı.
- Latin hiperküp ve NSGA-II tipi altı amaçlı tasarım optimizasyonu.
- Raf bölgelerinde ayrı sıcaklık, bağıl nem ve CO₂ hesabı.
- Deneysel karbon kinetiği, VPD etkisi, CO₂ dozlama ve maliyeti.
- Altı elementli rezervuar, su telafisi ve gübre kütlesi hesabı.
- .NET 10 Core ve Windows Forms projeleri; klasik Windows paketi dağıtım için korunmuştur.

## Düzeltilen hesaplar ve ekranlar

- Satılabilir hasat sayısı, kayıp sonrasında gram hassasiyetinde ürün veren turları gösterir. Boş turlar ve %100 kayıplı ürünler bu sayıya girmez.
- Tank açıkken uyum hesabı, bitki profilindeki mineral hedeflerini her 15 dakikada bir tanktaki derişimlerle karşılaştırır.
- Dinamik karbon açıkken iki verim yöntemi de gece solunumunu hesaba katar. Hasat döneminin net karbon kazanımı sıfır veya altındaysa ürün miktarı sıfırdır.
- Eksik zorunlu fiyat ve biyofizik alanlarıyla kaydedilmiş senaryolar açıklamalı hatayla durdurulur. Eski biçimlerde yalnız sonradan eklenen alanlar tamamlanır.
- Tasarım aramasında yıllık asgari ürün miktarı seçilebilir. Ürün vermeyen veya bu sınırın altında kalan tasarımlar tabloda görülebilir, ancak Pareto önerilerine girmez.
- HTML raporu ve karşılaştırma ekranı aynı verim yöntemini gösterir. Dinamik karbon seçildiğinde etkisiz LUE ayarları kapanır. Raporda deneysel seçenekler ve fiyatı girilmemiş CO₂ beslemesi belirtilir.
- Aynı tohum ve örnek sayısıyla yatırım süresini değiştirirken ilk yılın iklim ve pazar koşulları korunur.

## Kurulum ve veri güvenliği

1. ZIP'i yeni bir klasöre tamamen çıkarın; eski sürümün üzerine yazmayın.
2. Paket SHA-256 değerini PowerShell ile karşılaştırın: `Get-FileHash -Algorithm SHA256 .\HidroLab-8.6.3.4-rc.1-Windows.zip`.
3. `HidroLab.exe` dosyasını açın. .NET Framework 4.x destekli Windows ortamı gerekir; modern ayrı CI adayı Windows x64 için self-contained olarak üretilir.
4. Eski .sera dosyalarının kopyasını alın. Yeni sürüm biçim 10 kaydeder; eski sürüm bu dosyayı açamaz.
5. Model-karti.txt dosyasından test ve saha validasyonu durumunu okuyun. SHA-256 bütünlüğü doğrular, yayımlayanın kimliğini doğrulayan kod imzası değildir.

## Bilinen sınırlamalar

- Bağımsız saha ölçümleriyle yeni biyofizik modellerinin doğruluğu kanıtlanmadı.
- Çok bölgeli model CFD değildir; bölgeler arasında homojen karışım varsayımı vardır. Dinamik karbon C3 benzeri indirgenmiş modeldir, tam Farquhar değildir.
- Besin tankı sabit hacimli element bilançosudur; pH, EC, iyon türleşmesi, çökelme ve antagonizma çözülmez. Varsayılan alım katsayıları planlama girdileridir.
- Her yatırım yılında bitki partisi ve iç iklim yeniden başlatılır. Fiyat artışları ile iskonto ve kredi oranlarının nominal/reel temeli kullanıcıya bağlıdır.
- Az Monte Carlo örneğiyle yüzdelikler ve zarar olasılığı yalnız ön taramadır. Büyük nüfus, nesil, yıl ve örnek sayısı hesap yükünü hızla büyütür.
- CO₂ dozlaması kullanılıyorsa tedarik fiyatı ve gerekli kurulum giderleri girilmelidir. Vergi, sigorta ve finansal yükümlülükler eksiksiz muhasebe modeli değildir.
- Deneysel seçenekler varsayılan kapalıdır (tek bölge). Ön sürüm, kararlı dağıtımın yerine geçmez.

## Test kullanıcısı kontrol listesi

- [ ] Temiz Windows klasöründe açılış, DPI ve pencere boyutları.
- [ ] Eski senaryoyu kopyadan açma, biçim 10 ile kaydetme ve yeniden açma.
- [ ] Bitki/mantar modları, deneysel bölge/karbon/tank seçenekleri.
- [ ] Kârlılık riski, düşük örnek uyarısı, iptal ve Pareto tablo sıralama/seçim.
- [ ] HTML raporu, model kartı, hata mesajları.
- [ ] Sorun bildirirken sürüm, Windows sürümü, tekrar adımları ve anonimleştirilmiş örnek senaryo. Ticari veya kişisel verileri paylaşmayın.

HidroLab özgün yazılımı AGPL-3.0-only lisanslıdır. [LICENSE](LICENSE) ve [NOTICE.txt](NOTICE.txt) dosyalarına bakın. Üçüncü taraf hakları saklıdır.

Beta kullanımı AGPL-3.0-only lisansı kapsamındadır; ek bir kısıtlayıcı beta EULA'sı yoktur. [Lisans ve ticari kullanım politikası](LICENSING.md). Güvenlik sorunlarını [SECURITY.md](SECURITY.md) üzerinden bildirin.
