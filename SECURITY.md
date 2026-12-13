# Güvenlik / Security

## Destek kapsamı

Güncel herkese açık beta ve en son kararlı sürüm için güvenlik bildirimleri kabul edilir. Beta güvenlik garantisi veya belirli bir yanıt süresi taahhüdü değildir.

## Özel bildirim

Güvenlik açığını herkese açık issue, PR veya ekran görüntüsünde paylaşmayın. [GitHub Security Advisories](https://github.com/modern-khan/HidroLab/security/advisories) sayfasında özel bildirim seçeneği varsa kullanın. Yoksa [proje sahibinin GitHub profili](https://github.com/modern-khan) üzerinden özel iletişim kanalı isteyin; ayrıntıyı veya kimlik bilgilerini açık issue'ya koymayın.

Sürüm, etkilenen bileşen, güvenli yeniden üretme adımları ve etkiyi belirtin. Gerçek tesis verileri, API anahtarları, parola, erişim belirteci veya kişisel bilgileri gönderimden önce çıkarın.

## Otomatik kontroller

[History security audit](https://github.com/modern-khan/HidroLab/actions/workflows/security-audit.yml) erişilebilir Git dal ve etiketlerinden ulaşılabilen benzersiz nesneleri tarar. Tarama yaygın kimlik bilgisi desenleri ve riskli dosya adlarını arar; eşleşen sırrı CI günlüğüne yazmaz. Bu, manuel güvenlik incelemesi veya tüm sırların bulunacağının garantisi değildir. Ulaşılamayan/silinmiş nesneler, dış servisler ve ikili dosyaların içindeki gizli bilgiler bu kontrolün kapsamı dışındadır. Olası sızıntıda önce kimlik bilgisini iptal edin/döndürün; geçmişi yeniden yazmak ayrıca planlanır.

Dağıtım SHA-256 değerleri bütünlük içindir, dijital kod imzası değildir.
