# HidroLab Sera Stüdyosu

HidroLab, Windows masaüstünde bir sera yerleşimi kurup **ne kadar ürün alınabileceğini, ne kadar elektrik gerekeceğini ve tesisin başlangıç maliyetini** karşılaştırmak için geliştirilmiş bir simülasyondur. Katalogda 25 bitki ve 8 mantar türü bulunur. Ankara için hazır gelen senaryoda sera ölçülerini, yetiştirme sistemini ve cihazları değiştirebilirsiniz.

## Windows sürümünü indirme

1. GitHub depo sayfasında **Releases** bölümünü ve **Latest** olarak işaretli sürümü açın.
2. **Windows için HidroLab indir** bağlantısını kullanın veya **Assets** altında adı `-Windows.zip` ile biten paketi seçin. Örneğin 8.4.3.3 sürümünün dosyası `HidroLab-8.4.3.3-Windows.zip` adını taşır.
3. ZIP dosyasına sağ tıklayıp **Tümünü Ayıkla** seçeneğini kullanın. Açılan klasörde **HidroLab.exe** dosyasını çalıştırın.

Uygulama Windows Forms ve .NET Framework kullanır. Katalog, iklim arşivi ve çizimler uygulamanın içinde gelir. Sürümle birlikte gelen **Model-karti.txt**, indirilen programın test sonuçlarını ve saha doğrulamasının durumunu gösterir. İndirmenin bütünlüğünü kontrol etmek için ZIP'in SHA-256 değerini aynı sürümdeki `.sha256` dosyasıyla karşılaştırabilirsiniz.

## İlk karşılaştırma

![HidroLab 8.4'te Ankara için üç boyutlu sera planı, raf ölçüleri, hasat tahminleri ve elektrik tüketimi](docs/sera-plani.png)

Marul ve NFT su kanalı sistemiyle başlayın. **Sera planı** ekranında serayı 8 × 16 m, boyuna raf modülünü 1 ve raf başına katı 2 seçin. Enine raf sırasını 1'den 3'e çıkarın.

- **Sera planı** seraya sığan rafları ve kanal uzunluğunu gösterir. **Başlangıç yatırımı** tutarına tıklayarak ek raf, kanal ve aydınlatmanın maliyetini görebilirsiniz.
- **Hasat planı** sezonluk ve yıllık ürün miktarını, hasat turlarını ve tamamlanan partileri gösterir.
- **İklim ve enerji** ile üstteki elektrik göstergeleri, şehir iklimi, hedef sıcaklık ve cihaz seçiminin günlük, sezonluk ve yıllık tüketime etkisini gösterir.

Mantar modunda tür ve substrat seçilir. Biyolojik etkinlik (BE), aynı partideki taze mantar ağırlığının başlangıçtaki kuru substrat ağırlığına yüzde oranıdır. **Hasat planı** içinde yayımlanmış deney reçetesini kullanabilir veya kendi tartımınızı kaydedebilirsiniz.

## Sonuçları yorumlama

Hasat ve yatırım tutarları senaryo tahminleridir. Model kartında matematiksel kontroller ve bağımsız saha doğrulaması ayrı gösterilir. Bir türün deney koşulları, başka bir substrata aktarılan değerler ve planlama varsayımları uygulamada belirtilir. [Hesap yöntemleri ve bilimsel kaynaklar](METHODS.md)

Kaynaktan derleme, Windows testleri, yerel paketleme ve yeni sürüm yayımlama adımları geliştirici belgesindedir. [Geliştirici notları](DEVELOPMENT.md)
