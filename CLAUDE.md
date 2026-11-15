# Temari

Team Sushi tarafından geliştirilen, Unity tabanlı 3D platform oyunu. Oyuncu bir pirinç topunu (Temari) yöneterek sipariş fişindeki malzemeleri toplar ve süre dolmadan servis tabağına ulaşır.

## Çalışma şekli

- **Değişiklikleri kullanıcı uygular.** Yapılacakları adım adım Türkçe anlat. Açıkça istenmedikçe dosya düzenleme; sahne (`.unity`) ve `.meta` dosyalarına hiçbir koşulda dokunma.
- Unity Editor adımlarını menü yoluyla tarif et (ör. Add Component → Capsule Collider). Anlatım kısa ve somut olsun.
- Hata ayıklarken önce sahne dosyasını ve ilgili script'i oku; varsayımla ilerleme.
- Çalışan her adımın sonunda commit + push hatırlat ve commit mesajı öner.
- **Bu dosya ilerleme takibi tutmaz.** Mevcut durumu `Assets/Scripts` altındaki script'lerden, sahne dosyasından ve commit geçmişinden (`.git/logs/HEAD`) belirle; sıradaki işi yol haritasıyla karşılaştırarak bul. Bu dosyada değişikliği yalnızca bir kural ya da tasarım kararı değiştiğinde öner.

## Sürüm kontrolü

- Commit ve push **GitHub Desktop** üzerinden yapılır; komut satırında git yoktur. Commit'leri kullanıcı atar.
- Commit mesajları İngilizce ve Conventional Commits formatındadır: `type(scope): description`
  - Tipler: `feat`, `fix`, `refactor`, `chore`, `docs`, `balance` (denge ve ayar değerleri).
  - Açıklama küçük harfle başlar, emir kipindedir (`add`, `fix`, `remove`), nokta ile bitmez ve yaklaşık 60 karakteri geçmez.
  - Scope isteğe bağlıdır: modül (`input`, `health`, `orders`, `game`, `ui`) ya da sahne (`level01`).
  - Örnek: `feat(game): add GameManager with timer and win/lose states`
- Mesaj Summary alanına yazılır. Description yalnızca gerekçe açıklamak gerektiğinde doldurulur.
- Her commit tek ve çalışır durumda bir değişiklik içerir. Yeni dosyaların `.meta` dosyaları aynı commit'e dahil edilir.
- Çalışmaya başlamadan önce Fetch/Pull yapılır. Aynı sahne dosyası aynı anda iki kişi tarafından düzenlenmez; sahneyi değiştiren commit'lerde scope olarak sahne adı kullanılır.

## Teknik esaslar

- **Platform:** Unity 2022.3.49f1 (sabit sürüm, yükseltilmez), 3D URP, C#, hedef Windows PC.
- **Giriş:** Eski Input Manager. Tüm tuş ve fare okumaları `TemariInput` üzerinden yapılır; başka hiçbir script doğrudan `Input` çağırmaz.
- **Ayarlar:** Sayısal değerler ScriptableObject'lerde tutulur, koda sabit olarak gömülmez. Yeni bir sistemin ayarları mevcut bir ayar asset'ine ya da kendi ScriptableObject'ine eklenir.
- **Haberleşme:** Modüller C# event'leriyle haberleşir (ör. `OrderManager.IngredientCollected`, `TemariHealth.HeartsChanged`, `GameManager.StateChanged`). UI ve ses yalnızca bu event'leri dinler.
- **Oyun durumu:** `GameManager` yönetir: `Ready`, `Playing`, `Won`, `Lost`. Oyun `Playing` dışında `Time.timeScale = 0` ile durur. Retry sahneyi yeniden yükler; her level sahnesi Build Settings listesinde bulunmalıdır.
- **Malzemeler:** Topun üzerindeki malzeme parçaları level başında, topun alt objesi olan `ToppingAnchor` altında gizli olarak kurulur; malzeme toplanınca ilgili parça gösterilir (`TemariToppings`). Yerleşim toplanma sırasından bağımsızdır: hangi sırayla toplanırsa toplansın tamamlanan yemek aynıdır. Parçalar topla birlikte döner, kendi dönüşleri yoktur; üzerlerinde collider ve Rigidbody bulunmaz.
- **Yemek modeli:** Yerleşim malzemeye değil yemeğe aittir. Her tarifin tam modeli `Recipe.dishPrefab` alanına bağlanır; prefab içindeki malzeme parçaları `ToppingPart` bileşeniyle bir `Ingredient`'a eşlenir ve konumlarını prefab'dan alır (Blender'da parça origin'leri pirinç topunun merkezindedir). `dishPrefab` atandığında yalnızca eski top görseli (MeshRenderer) kapatılır; Temari objesi, Rigidbody ve SphereCollider değişmez.
- **Toplanabilir malzemeler:** Topun üzerindeki parçalardan ayrı modellerdir (origin kendi merkezlerinde). Kökte `IngredientPickup` ve trigger collider, model alt objede bulunur.
- **Yer tutucular:** Nihai modeller eklenene kadar objeler temel şekiller ve renklerle temsil edilir. Prefab ve model alanları isteğe bağlı bırakılır; boş bırakıldıklarında yer tutucular çalışmaya devam eder.
- **Klasör yapısı:** Script'ler `Assets/Scripts/<Modül>`, veri asset'leri `Assets/Data`, ayarlar `Assets/Settings`, sahneler `Assets/Scenes`.
- **Geçici kod:** Adında `Debug` geçen ya da açıklamasında "geçici" olarak işaretlenen script'ler, M3'te nihai HUD ve menüler eklendiğinde kaldırılır.

## Oyun tasarımı (GDD özeti)

Her level bir sipariş fişiyle başlar. Oyuncu fişteki malzemeleri toplar; tarif tamamlandığında servis tabağı aktifleşir ve süre dolmadan tabağa girilmesi gerekir.

**Kontroller**

| Girdi | Eylem |
|---|---|
| WASD | Yuvarlanma |
| Space | Zıplama |
| Shift | Boost |
| Ctrl / sağ tık | Dash |
| Sol tık | Pirinç atışı |
| Enter | Başlat / tekrar dene |
| Esc | Pause |

**Başlangıç değerleri** (denge çalışmasıyla ayarlanır; güncel değerler asset'lerdedir)

| Parametre | Değer |
|---|---|
| Hız | 5 m/s |
| Boost | 8 m/s, 3 s stamina |
| Dash | 2 m, 2 s bekleme |
| Zıplama yüksekliği | 1 m |
| Kalp | 5 |
| Level 1 süresi | 60 s |
| Karides hızı | 6 m/s |
| Pirinç atışı | 3 s bekleme; hedefi 2 s boyunca %50 yavaşlatır |

**Kurallar**

- Kazanma: tarif tamamlanır ve süre dolmadan tabağa girilir.
- Kaybetme: süre ya da kalpler sıfırlanır.
- Tarifte olmayan ya da fazladan toplanan malzeme sayılmaz.
- Düşme: -1 kalp ve level başlangıcına dönüş. Toplanan malzemeler korunur, süre akmaya devam eder.
- Wasabi teması: -1 kalp, savrulma, 2 s boyunca %50 yavaşlama ve kısa süreli hasar koruması.
- Dönen çubuklar: yalnızca savurur, hasar vermez.
- Ayarlar menüsü yalnızca ses ve kamera hassasiyetini içerir.

## Yol haritası

Aşamalar sırayla tamamlanır.

- **M1 — Temel döngü:** hareket ve kamera, kalpler ve respawn, sipariş döngüsü ve servis tabağı, oyun durumu (süre, kazanma/kaybetme, başlat/tekrar dene).
- **M2 — Mekanikler:**
  1. Kaçan karides ve pirinç atışı
  2. Wasabi ve dönen çubuklar
  3. Konveyör ve itilebilir kutular
- **M3 — Cila:** ikonlu HUD, menüler (pause dahil) ve level haritası, yıldız sistemi, sesler, GDD'de tanımlı 5 test.

## Yayın notu

Unity 2022.3.49f1 ile alınan build'ler CVE-2025-59489'dan etkilenir. Oyun kamuya açık biçimde dağıtılacaksa build, yamalı bir 2022.3 sürümüyle (62f2 veya üzeri) alınmalıdır.