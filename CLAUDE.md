# Temari

İki kişilik öğrenci takımının (Team Sushi) Unity oyunu. Hem Digital Game Development dersi projesi hem mezuniyet projesi.

## Nasıl çalışıyoruz

- **Değişiklikleri kullanıcı kendisi yapar.** Ne yapılacağını adım adım Türkçe anlat; açıkça istenmedikçe dosyaları düzenleme, sahne (.unity) ve .meta dosyalarına hiç dokunma.
- Unity Editor'deki adımları menü yoluyla tarif et (ör. Add Component → Capsule Collider). Kullanıcı Unity'de yeni; kısa ve somut ol.
- Sorun ayıklarken önce sahne dosyasını ve ilgili script'i oku, tahmin yürütme.
- Her çalışan adımdan sonra commit + push hatırlat.

## Teknik

- Unity **2022.3.49f1** (dersin sürümü, değiştirme), 3D URP, C#, hedef Windows PC.
- Giriş: eski Input Manager. Tüm tuş okumaları `TemariInput` içinde; başka script doğrudan `Input` kullanmasın.
- Ayar değerleri ScriptableObject'lerde (`TemariSettings`, `Ingredient`, `Recipe`); koda sabit sayı gömme.
- Modüller C# event'leriyle haberleşir (ör. `OrderManager.IngredientCollected`, `TemariHealth.HeartsChanged`). UI ve ses bu olayları dinler.
- Topun üstündeki malzemeler topun çocuğu değildir; dönmeyen ayrı bir anchor'a eklenir (`TemariToppings`).

## Oyun (GDD özeti)

Oyuncu bir pirinç topu (Temari). Her level bir sipariş fişiyle başlar: fişteki malzemeleri topla, süre bitmeden aktifleşen tabağa gir.

- Kontroller: WASD yuvarlan, Space zıpla, Shift boost, Ctrl/sağ tık dash, sol tık pirinç at, Esc pause.
- Başlangıç değerleri (playtest ile ayarlanacak): hız 5 m/s, boost 8 m/s ve 3 s stamina, dash 2 m ve 2 s bekleme, zıplama 1 m, 5 kalp, Level 1 süresi 60 s, karides 6 m/s, pirinç atışı 3 s bekleme ve 2 s %50 yavaşlatma.
- Kazanma: tarif tamam + süre bitmeden tabağa giriş. Kaybetme: süre 0 ya da kalp 0.
- Wasabi teması: -1 kalp, savrulma, 2 s %50 yavaşlama, kısa koruma. Düşme: -1 kalp, level başına dönüş, toplananlar kalır, süre akar. Çubuklar: sadece savurur.
- Fazladan malzeme sayılmaz. Tabak yalnızca tarif tamamlanınca aktifleşir.
- Ayarlar menüsünde yalnızca ses ve kamera hassasiyeti var.

## Durum

**Bitti (M1'in büyük kısmı):**
- Yuvarlanma, zıplama, boost, dash, takip kamerası (`TemariController`, `TemariCamera`)
- Kalpler, düşme, respawn (`TemariHealth`)
- Sipariş döngüsü: malzeme toplama, topun üstünde malzeme, tabak (`OrderManager`, `IngredientPickup`, `TemariToppings`, `ServingPlate`)
- Geçici yazı HUD'u (`TemariDebugHUD`, gerçek HUD gelince silinecek)

**Sıradaki (M1'in son adımı):** oyun durumu yöneticisi: süre sayacı, kazan/kaybet, yazı tabanlı Start ve Retry. Gelince `TemariHealth`'teki `temporaryReviveOnDeath` kapatılacak.

**Sonra:**
- M2, haftada bir özellik: kaçan karides + pirinç atışı → Wasabi + dönen çubuklar → konveyör + itilebilir kutular
- M3: ikonlu HUD, menüler ve level haritası, yıldızlar, sesler, GDD'deki 5 test

## Bilinen notlar

- 49f1 ile alınan build'ler CVE-2025-59489'dan etkilenir; oyun yayınlanacaksa yamalı bir 2022.3 sürümüyle (62f2+) build alınmalı. Önce hocaya sorulacak.
- İki kişi aynı sahne dosyasını aynı anda düzenlemesin.
