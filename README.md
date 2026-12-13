# HidroLab Sera Stüdyosu

HidroLab, Windows masaüstünde bir sera yerleşimi kurup **ne kadar ürün alınabileceğini, ne kadar elektrik gerekeceğini ve tesisin başlangıç maliyetini** karşılaştırmak için geliştirilmiş bir simülasyondur. Katalogda 25 bitki ve 8 mantar türü bulunur. Ankara için hazır gelen senaryoda sera ölçülerini, yetiştirme sistemini ve cihazları değiştirebilirsiniz.

## Lisans / License

HidroLab özgün yazılımı **GNU Affero General Public License v3.0 only (AGPL-3.0-only)** kapsamında sunulur. [Tam lisans metni](LICENSE) · [Telif ve kaynak bildirimi](NOTICE.txt).

Bu lisans, daha önce yayımlanmış 8.5.3.3 ve 8.6.3.4 RC1 sürümlerindeki özgün yazılımı da kapsar. Üçüncü taraf veri ve materyallerinin kendi hakları ve kullanım koşulları saklıdır. Yazılım garanti olmaksızın sunulur; bağımsız saha doğrulaması tamamlanmamıştır.

[Ticari kullanım ve beta politikası](LICENSING.md) · [Güvenlik bildirimi](SECURITY.md) · [Geri bildirim](https://github.com/modern-khan/HidroLab/issues/new/choose)

## Windows sürümünü indirme

**Herkese açık beta:** [8.6.3.4 RC1 — Windows ZIP ve sürüm notları](https://github.com/modern-khan/HidroLab/releases/tag/v8.6.3.4-rc.1). Kararlı sürüm aşağıdaki bağlantıdan edinilebilir.

1. [Son kararlı Windows sürümünü](https://github.com/modern-khan/HidroLab/releases/latest) açın.
2. **Windows için HidroLab indir** bağlantısını kullanın veya **Assets** altında adı `-Windows.zip` ile biten paketi seçin. 8.5.3.3 için dosya adı `HidroLab-8.5.3.3-Windows.zip` olur.
3. ZIP dosyasına sağ tıklayıp **Tümünü Ayıkla** seçeneğini kullanın. Açılan klasörde **HidroLab.exe** dosyasını çalıştırın.

Uygulama Windows Forms ve .NET Framework kullanır. Katalog, iklim arşivi ve çizimler uygulamanın içinde gelir. Sürümle birlikte gelen **Model-karti.txt**, indirilen programın test sonuçlarını ve saha doğrulamasının durumunu gösterir. İndirmenin bütünlüğünü kontrol etmek için ZIP'in SHA-256 değerini aynı sürümdeki `.sha256` dosyasıyla karşılaştırabilirsiniz.

## 8.6.3.4 RC1 beta yenilikleri

- Çok yıllı Monte Carlo finansal risk ve fiyat artışları.
- Latin hiperküp ve NSGA-II tipi tasarım araması; asgari üretim kısıtı.
- Deneysel çok bölgeli iklim, dinamik karbon ve altı elementli besin tankı.
- .NET 10 çekirdek ve masaüstü geçiş altyapısı.

[Beta yöntemleri](https://github.com/modern-khan/HidroLab/blob/v8.6.3.4-rc.1/METHODS.md) · [Beta notları](https://github.com/modern-khan/HidroLab/blob/v8.6.3.4-rc.1/PRE-RELEASE.md). Eski senaryoları yedekleyin: yeni biçim 10 dosyaları eski sürümde açılmaz.

## 8.5 sürümünde neler değişti?

- **Sera planı** sığan rafları ve raf başına kat sayısını gösterir. Örneğin 8 raf istediğinizde seraya 6 raf sığıyorsa **Sığan planı uygula** ile girişleri düzeltebilirsiniz.
- Üstteki **verim kartları** aylık alt ve üst tahminleri, **Yıllık hasat** kartı planlanan tarihleri açar. **Yıllık uyum** kartında ayar puanını simülasyonla karşılaştırabilir, aylık sıcaklık, nem ve CO₂ değerlerini inceleyebilirsiniz.
- **Ekonomi** ekranında başlangıç yatırımı, ilk yıl gideri, satış geliri ve finansman öncesi faaliyet nakdi yan yana gösterilir. Fiyatı eksik ürünlerde **Satış fiyatı gir** düğmesini kullanın.
- Yeni senaryo için **Ctrl+N**, dosya açmak için **Ctrl+O**, kaydetmek için **Ctrl+S** kullanın. Kaydedilmemiş değişiklikler varsa senaryodan ayrılırken uyarı alırsınız.

## İlk karşılaştırma

### Güncel beta ekranları

Görseller, 8.6.3.4 RC1 sonrası lisans ve dokümantasyon güncellemelerini içeren derlenmiş uygulamadan alınmıştır. Bunlar saha ölçümü değil, örnek senaryo çıktılarıdır. [Üretim bilgileri ve kaynak commit](docs/screenshots/README.txt).

![HidroLab 8.6.3.4 beta — Ankara için üç boyutlu sera planı](docs/screenshots/sera-plani.png)

| İklim ve enerji | Hasat planı |
| --- | --- |
| ![İklim ve enerji](docs/screenshots/iklim-enerji.png) | ![Hasat planı](docs/screenshots/hasat-plani.png) |
| **Ekonomi** | **Deneysel biyofizik** |
| ![Ekonomi](docs/screenshots/ekonomi.png) | ![Deneysel biyofizik](docs/screenshots/biyofizik.png) |

Marul ve NFT su kanalı sistemiyle başlayın. **Sera planı** ekranında serayı 8 × 16 m, boyuna raf modülünü 1 ve raf başına katı 2 seçin. Enine raf sırasını 1'den 3'e çıkarın.

- **Sera planı** seraya sığan rafları ve kanal uzunluğunu gösterir. **Başlangıç yatırımı** tutarına tıklayarak ek raf, kanal ve aydınlatmanın maliyetini görebilirsiniz.
- **Hasat planı** sezonluk ve yıllık ürün miktarını, hasat turlarını ve tamamlanan partileri gösterir.
- **İklim ve enerji** ile üstteki elektrik göstergeleri, şehir iklimi, hedef sıcaklık ve cihaz seçiminin günlük, sezonluk ve yıllık tüketime etkisini gösterir.

Mantar modunda tür ve substrat seçilir. Biyolojik etkinlik (BE), aynı partideki taze mantar ağırlığının başlangıçtaki kuru substrat ağırlığına yüzde oranıdır. **Hasat planı** içinde yayımlanmış deney reçetesini kullanabilir veya kendi tartımınızı kaydedebilirsiniz.

## Sonuçları yorumlama

Hasat ve yatırım tutarları senaryo tahminleridir. Model kartında matematiksel kontroller ve bağımsız saha doğrulaması ayrı gösterilir. Bir türün deney koşulları, başka bir substrata aktarılan değerler ve planlama varsayımları uygulamada belirtilir. [Hesap yöntemleri ve bilimsel kaynaklar](METHODS.md)

Kaynaktan derleme, Windows testleri, yerel paketleme ve yeni sürüm yayımlama adımları geliştirici belgesindedir. [Geliştirici notları](DEVELOPMENT.md)
