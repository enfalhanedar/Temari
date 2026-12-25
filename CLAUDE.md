# Temari

Team Sushi tarafından geliştirilen, Unity tabanlı 3D platform oyunu. Oyuncu bir pirinç topunu (Temari) yöneterek sipariş fişindeki malzemeleri toplar ve süre dolmadan servis tabağına ulaşır.

## Çalışma şekli

- **Değişiklikleri kullanıcı uygular.** Yapılacakları adım adım Türkçe anlat. Açıkça istenmedikçe dosya düzenleme; sahne (`.unity`) ve `.meta` dosyalarına hiçbir koşulda dokunma.
- Unity Editor adımlarını menü yoluyla tarif et (ör. Add Component → Capsule Collider). Anlatım kısa ve somut olsun.
- Hata ayıklarken önce sahne dosyasını ve ilgili script'i oku; varsayımla ilerleme.
- Çalışan her adımın sonunda commit hatırlat ve commit mesajı öner. **Push'u kullanıcı kendisi, istediği zaman yapar.**
- İlerleme yalnızca en alttaki **Güncel durum** bölümünde kısaca tutulur. Ayrıntı için `Assets/Scripts`, sahne ve commit geçmişine (`.git/logs/HEAD`) bak. Diğer bölümleri yalnızca bir kural ya da tasarım kararı değiştiğinde değiştir.
- Unity MCP ile gerçekten test edilmemiş hiçbir şeyi "test edildi" ya da "çalışıyor" diye raporlama.
- Rastgele optimizasyon yapma, görsel kaliteyi düşürme. Çalışan mekanikleri ve Momentum Arena'yı koru.
- İndirme yapmadan önce açık onay al. MCP `execute_code`'u `safety_checks:false` ile çalıştırma.

## Sürüm kontrolü

- Commit ve push'u **yalnızca kullanıcı**, GitHub Desktop üzerinden elle yapar. Claude, kullanıcının o iş için açık izni olmadan commit oluşturmaz, push yapmaz, geçmişi değiştirmez (reset, amend, rebase, force-push).
- Commit mesajlarına **hiçbir koşulda** Claude veya Anthropic co-author satırı (`Co-Authored-By: Claude …`) ya da başka bir Claude imzası eklenmez.
- Commit mesajları İngilizce ve Conventional Commits formatındadır: `type(scope): description`
  - Tipler: `feat`, `fix`, `refactor`, `chore`, `docs`, `balance` (denge ve ayar değerleri).
  - Açıklama küçük harfle başlar, emir kipindedir (`add`, `fix`, `remove`), nokta ile bitmez ve yaklaşık 60 karakteri geçmez.
  - Scope isteğe bağlıdır: modül (`input`, `health`, `orders`, `game`, `ui`) ya da sahne (`level01`).
  - Örnek: `feat(game): add GameManager with timer and win/lose states`
- Mesaj Summary alanına yazılır. Description yalnızca gerekçe açıklamak gerektiğinde doldurulur.
- Her commit tek ve çalışır durumda bir değişiklik içerir. Yeni dosyaların `.meta` dosyaları aynı commit'e dahil edilir.
- Çalışmaya başlamadan önce Fetch/Pull yapılır. Aynı sahne dosyası aynı anda iki kişi tarafından düzenlenmez; sahneyi değiştiren commit'lerde scope olarak sahne adı kullanılır.

## Teknik esaslar

- **Platform:** Unity 2022.3.49f1 (sabit sürüm, yükseltilmez), Built-in Render Pipeline, Linear renk uzayı, C#, hedef Windows PC. URP'ye geçilmez; materyaller Standard ya da projeye ait Built-in shader'lardır (`Assets/Art/Shaders`). Görüntü efektleri Post Processing v2 paketiyle yapılır.
- **Sahneler ve akış:** `MainMenu` → `Level01_Kitchen` (sokak lokantası mutfağı) → `Level02_MomentumArena`. Sıra `Assets/Data/LevelList.asset`'ten okunur; her sahne Build Settings'te de bulunur. Momentum Arena'nın haritası, mekanikleri ve görselleri korunur.
- **Sanat hattı:** Blender modelleme ve asset üretimi içindir; nihai görsel kalite (ışık, gölge, sis, post-processing, rüzgâr, sıvı, partikül, animasyon) Unity'de, gerçek oyun kamerasında değerlendirilir. Blender kaynakları (`../Blender`, script'ler `../Blender/scripts`) düzenlenebilir kalır; Unity'ye FBX olarak `Assets/Art/Blender/<Level>` altına export edilir. Tarz V2'dir: sıcak, cozy, stilize Japon; fotogerçekçi değil. Ek paket ve shader bağımlılığı yalnızca gerektiğinde eklenir.
- **Yedek ve korunan objeler:** Blender dosyası değiştirilmeden önce `../Blender/backups` altına yedeklenir. `USER_WIP_Protected` collection'ındaki kişisel WIP modellere dokunulmaz.
- **Giriş:** Eski Input Manager. Tüm tuş ve fare okumaları `TemariInput` üzerinden yapılır; başka hiçbir script doğrudan `Input` çağırmaz.
- **Ayarlar:** Sayısal değerler ScriptableObject'lerde tutulur, koda sabit olarak gömülmez. Yeni bir sistemin ayarları mevcut bir ayar asset'ine ya da kendi ScriptableObject'ine eklenir.
- **Haberleşme:** Modüller C# event'leriyle haberleşir (ör. `OrderManager.IngredientCollected`, `TemariHealth.HeartsChanged`, `GameManager.StateChanged`). UI ve ses yalnızca bu event'leri dinler.
- **Oyun durumu:** `GameManager` yönetir: `Ready`, `Playing`, `Won`, `Lost`. Oyun `Playing` dışında `Time.timeScale = 0` ile durur. Retry sahneyi yeniden yükler; her level sahnesi Build Settings listesinde bulunmalıdır.
- **Malzemeler:** Topun üzerindeki malzeme parçaları level başında, topun alt objesi olan `ToppingAnchor` altında gizli olarak kurulur; malzeme toplanınca ilgili parça gösterilir (`TemariToppings`). Yerleşim toplanma sırasından bağımsızdır: hangi sırayla toplanırsa toplansın tamamlanan yemek aynıdır. Parçalar topla birlikte döner, kendi dönüşleri yoktur; üzerlerinde collider ve Rigidbody bulunmaz.
- **Yemek modeli:** Yerleşim malzemeye değil yemeğe aittir. Her tarifin tam modeli `Recipe.dishPrefab` alanına bağlanır; prefab içindeki malzeme parçaları `ToppingPart` bileşeniyle bir `Ingredient`'a eşlenir ve konumlarını prefab'dan alır (Blender'da parça origin'leri pirinç topunun merkezindedir). `dishPrefab` atandığında yalnızca eski top görseli (MeshRenderer) kapatılır; Temari objesi, Rigidbody ve SphereCollider değişmez.
- **Toplanabilir malzemeler:** Topun üzerindeki parçalardan ayrı modellerdir (origin kendi merkezlerinde). Kökte `IngredientPickup` ve trigger collider, model alt objede bulunur.
- **Yer tutucular:** Nihai modeller eklenene kadar objeler temel şekiller ve renklerle temsil edilir. Prefab ve model alanları isteğe bağlı bırakılır; boş bırakıldıklarında yer tutucular çalışmaya devam eder.
- **Klasör yapısı:** Script'ler `Assets/Scripts/<Modül>`, veri asset'leri `Assets/Data`, ayarlar `Assets/Settings`, sahneler `Assets/Scenes`.
- **Derlemeler (T5, 2026-12-24):** `Assets/Scripts` altındaki runtime kod `Temari.Runtime`, editör kodu `Temari.Editor` derlemesindedir (`Level/Editor/Temari.Editor.asmdef`; diğer `Editor` klasörlerinde `Temari.Editor.asmref`).
  - `Assets/Scripts` altında **yeni bir `Editor` klasörü açılırsa içine `Temari.Editor.asmref` konur**; konmazsa editör kodu runtime derlemesine girer ve player build'i bozulur.
  - Runtime kod yeni bir paket ya da derleme kullanırsa referans `Temari.Runtime.asmdef`'e eklenir. Modül başına derleme yoktur (modüller birbirine döngüsel bağlı).
  - **Testler:** `Assets/Tests/EditMode` (`Temari.Tests.EditMode`, yalnız Editor). Testlerin objelere eklediği bileşenler `Assets/Tests/Support` (`Temari.Tests.Support`, `UNITY_INCLUDE_TESTS` koşullu) içindedir; ikisi de player build'e girmez. Window → General → Test Runner → EditMode → Run All.
    - Testler yalnız Test Runner'ın kaydedilmemiş sahnesinde obje oluşturur ve siler; kayıtlı sahne, asset ya da PlayerPrefs yazmaz.
    - P2, P9, P5, `KitchenSetupTool.SetRef`, Adventure ilerlemesi/harita kilidi ya da Challenge skoru (`ChallengeScoring`) değişince testler çalıştırılır; testi geçmeyen değişiklik commit edilmez.
    - PlayerPrefs kullanan testler gerçek anahtarlara dokunmaz: benzersiz sahte adlar kullanır ve kendi anahtarlarını siler.
- **Geçici kod:** Adında `Debug` geçen ya da açıklamasında "geçici" olarak işaretlenen script'ler, M3'te nihai HUD ve menüler eklendiğinde kaldırılır.

## Oyun tasarımı (GDD özeti)

Her level bir sipariş fişiyle başlar. Oyuncu fişteki malzemeleri toplar; tarif tamamlandığında servis tabağı aktifleşir ve süre dolmadan tabağa girilmesi gerekir.

**Oyun modları** (2026-12-14 kararı)

- **Adventure:** mevcut Level01 ve Level02 ile ileride eklenecek hikâye levelleri. Level01 giriş ve tutorial levelidir. Zorluk seçimi yoktur; zorluk levelden levele doğal olarak artar. Mevcut sahneler, menüler ve ilerleme korunur.
- **Challenge:** bağımsız, tekrar oynanabilir açık arenalar: serbest keşif, malzeme toplama, momentum ve düşmandan kaçış. Easy, Normal, Hard ve Impossible zorluk preset'leri vardır. Zorluk ayarları Adventure'dan yalıtılmıştır.
  - İlk Challenge arenası `SE417_OpenArena`'dır.
  - **Toplanabilir ve topping yönü (2026-12-22 onaylandı; hedeftir, henüz uygulanmadı).** Ayrıntı [`SE417_ARENA.md`](SE417_ARENA.md) "Challenge collectibles and Temari toppings".
    - Kazanma skora dayanır; zorunlu tarif ya da malzeme yoktur. **Uygulandı (2026-12-22, commit `5cd2cb2`):** dört preset'te `requireRecipe` kapalı. Challenge metinleri buna göre değişti (fiş "BONUS", mühür "PLATE OPEN"). Testler `SE417_ARENA.md` "Score-only victory"de.
    - Malzemeler puan verir ve Temari'yi süsler. Görsel kapasite dolsa da puan vermeye devam eder.
    - Yerleşim bölgelidir: üst yüzey, alt yüzey, kuşak, üst kutup ve karşı kutup. Bölge doluysa karşıdaki uyumlu yüzey seçilir.
    - Üç katman vardır: pirinç, yüzey topping'leri ve garnitür. Uyumlu garnitür topping'in üstüne oturabilir.
    - Toplama sırası ne olursa olsun kompozisyon güzel kalır.
    - Küre silüeti, collider ve hareket değişmez.
    - Nadirlik parıltısı takım arkadaşıyla birlikte yapılır.
    - Aksesuarlar topping'lerden bağımsızdır.
    - Referans: zarif, renkli temari sushi; topa rastgele yapışmış objeler değil.
- **SE417 teslimi:** ayrı bir `SE417_MainMenu` (Play, Difficulty, Settings, Quit) mevcut menü görselleri ve UI sistemleriyle yapılır. Build'e yalnız bu menü ve arena girer.
- **Tam oyun (2026-12-17 kararı):** `MainMenu` sırası Play (Adventure), Challenge Arena (zorluk ekranı → arena), Settings, Quit.
  - Ayrı bir tam oyun build'i iki modu birlikte içerir.
  - Menüden açılan Challenge'da free roam kapalıdır. Pause ve sonuç ekranı açan menüye döner.
  - SE417 menüsü ve build'i teslim için ayrı kalır.
- Liderlik tablosu, ek arena ya da yeni mod kapsam dışıdır.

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
| Level 1 (mutfak) süresi | 150 s |
| Level 2 (Momentum Arena) süresi | 60 s |
| Karides hızı | 6 m/s |
| Pirinç atışı | 3 s bekleme; hedefi 2 s boyunca %50 yavaşlatır |

**Kurallar**

- Kazanma: tarif tamamlanır ve süre dolmadan tabağa girilir.
- Kaybetme: süre ya da kalpler sıfırlanır.
- Tarifte olmayan ya da fazladan toplanan malzeme sayılmaz.
- Düşme: -1 kalp ve level başlangıcına dönüş. Toplanan malzemeler korunur, süre akmaya devam eder.
- Wasabi teması: -1 kalp, savrulma, 2 s boyunca %50 yavaşlama ve kısa süreli hasar koruması.
- Dönen çubuklar: yalnızca savurur, hasar vermez.
- Ayarlar menüsü ses, kamera hassasiyeti ve grafik kalitesini içerir (grafik kalitesi 2026-12-23 kararı). Grafik kalitesi Adventure ve Challenge'da tek ve kalıcı bir tercihtir. SE417 menüsünde ayrıca Advanced Camera (Invert Y), çözünürlük ve tam ekran vardır.

## Yol haritası

Aşamalar sırayla tamamlanır.

- **M1 — Temel döngü:** hareket ve kamera, kalpler ve respawn, sipariş döngüsü ve servis tabağı, oyun durumu (süre, kazanma/kaybetme, başlat/tekrar dene).
- **M2 — Mekanikler:**
  1. Kaçan karides ve pirinç atışı
  2. Wasabi ve dönen çubuklar
  3. Konveyör ve itilebilir kutular
- **M3 — Cila:** ikonlu HUD, menüler (pause dahil) ve level haritası, yıldız sistemi, sesler, GDD'de tanımlı 5 test.
- **Level01 iyileştirme fazı:** [`LEVEL01_ROADMAP.md`](LEVEL01_ROADMAP.md) içindeki 8 faz:
  1. Oyuncu fiziği
  2. Blender sanatı
  3. Işık ve materyaller
  4. Soya sosu
  5. Etkileşimli çevre
  6. Malzemeler ve tarifler
  7. Tutorial ve HUD
  8. Karakter animasyonu (ileride; Level01 wasabi modeli onaylandıktan sonra)
  - Fazlar tek tek ve yalnız kullanıcı onayıyla başlar. İlerleme durumu roadmap'teki tabloda tutulur.

## Yayın notu

Unity 2022.3.49f1 ile alınan build'ler CVE-2025-59489'dan etkilenir. Oyun kamuya açık biçimde dağıtılacaksa build, yamalı bir 2022.3 sürümüyle (62f2 veya üzeri) alınmalıdır.

## Araçlar ve MCP

- **Unity MCP:** CoplayDev `unity-mcp` paketi (`Packages/manifest.json`). Ekran görüntüleri `output_folder: Library/ClaudeCaptures` altına alınır. Sahneyi yalnızca editör kaydeder (`manage_scene save`).
- **Blender MCP:** `blender` ve `blenderwright` sunucuları canlı Blender 5.3'e bağlanır (`C:\Program Files (x86)\Steam\steamapps\common\Blender\blender.exe`).
- **Koordinat dönüşümü:** Unity = (−x_b, z_b, −y_b).
- **Level01 hattı:**
  1. Faz script'leri: `../Blender/scripts/temari_kitchen_phaseN_*.py` (lib: `temari_kitchen_lib.py`).
  2. `temari_kitchen_export.py`, FBX'leri `Assets/Art/Blender/Level01_Kitchen` altına yazar.
  3. Unity'de refresh → **Temari > Kitchen > Build Level** → sahneyi kaydet.
  - Obje adları sabittir; Unity FBX parçalarını adla eşler. `_COL` objeleri collider'dır.
  - **Eski Momentum haritası build'de ayıklanır (P9):** Build Level'ın kapattığı `Level01_Map`, `Level01_Hazards` ve `Terrain_Ground` kayıtlı sahnede ve editörde kalır; yalnız player build'inde `LegacyBuildStrip` onları build kopyasından çıkarır (`Settings/Level01LegacyBuildStrip.asset`). Bu köklere dokunan bir değişiklikten sonra **Temari > Build > Validate Level01 Legacy Build Strip** "SONUÇ: tamam" vermelidir; koşul tutmazsa build eski davranışla sürer ve Console'a uyarı düşer. Clean olmayan bir build önbellekteki eski veriyi kullanabilir; ölçüm için Clean Build alınır.
- **Adventure static batching build adımı (P2):** Level02'deki hareketsiz `Level01_Map` geometrisi yalnız player build'inde, sahnenin build kopyasında birleştirilir (`StaticBatchBuildStep`, `Settings/AdventureStaticBatching.asset`). Kayıtlı sahnelerde statik bayrak yoktur ve yazılmaz; editör ve Play Mode eskisi gibi.
  - Hareketli, animasyonlu, etkileşimli, transparan, `Temari/*` shader'lı ve çalışma anında mesh'i okunan objeler dışlanır.
  - **Aday sayısı birebir doğrulanır:** her sahnede kurallardan geçen renderer sayısı tam olarak ayardaki `expectedRendererCount` (şu an 492) olmalıdır. Bir eksik ya da fazla olursa o sahnede hiçbir şey birleştirilmez, build eski davranışla sürer ve Console'a uyarı düşer. Bu sahnelerde haritaya obje, script ya da referans eklenince **Temari > Build > Validate Static Batching Build Step** "SONUÇ: tamam" vermelidir; sayı bilerek değiştiyse önce görüntü ve oynanış kontrol edilir, sonra ayar güncellenir.
  - **Clean Build gerekir:** clean olmayan build önbellekteki sahne verisini kullanıp adımı atlayabilir; ölçüm ve teslim build'leri Clean Build ile alınır.
  - **Unity sürümü sınırlaması:** 2022.3.49f1, build sırasında (`IProcessSceneWithReport`) yazılan `BatchingStatic` bayrağını uygulamıyor (clean build'de 0 renderer batch'lendi); bu yüzden adım `StaticBatchingUtility.Combine` kullanır. Unity sürümü değişirse (ör. CVE için 62f2+) bir clean build'de birleştirmenin hâlâ çalıştığı (Console'da "491 renderer … static batch'e alındı" ve oyunda `isPartOfStaticBatch`) yeniden doğrulanır.
  - MainMenu 2026-12-25'te listeden çıktı (eski harita kaldırıldı, yeni menü ortamı zaten birleşik mesh kullanır). Level01 ve SE417_MainMenu bilerek listede değildir; eklenmeleri kullanıcı onayı ister.
- **Manuel Unity düzenlemeleri:** Build Level bunları korur (`LevelBuildLedger`). Blender değişmeden önce **Temari > Kitchen > Export Scene Edits** çalıştırılır (`../Blender/sync/Level01_Kitchen_unity_edits.json`), ardından `temari_apply_unity_edits.py` `run(save=False)`. Son senkron: 2026-12-09, 0 fark.
- **Bot testi (execute_code, C# 6):**
  - Döngü `EditorApplication.update` ile kurulur; top `rb.AddForce` ile sürülür.
  - Klonlanmış `TemariSettings` (braking 0) reflection ile `settings` alanına atanır.
  - Oyun açık tutulur: private `SetState(Playing)` ve `TimeLeft = 150` reflection ile.
  - Unity odakta değilken oyun zamanı yavaş akar.

## Blender çalışma kuralları (Level01)

- **Tek doğruluk kaynağı, kayıtlı Blender sahnesidir:** `C:\Users\enfal_3mm7nhb\OneDrive\Masaüstü\Temari_Kitchen_recovered_v13.blend` (2026-12-14; v12 + hero sakura shell hizası). `_v12`, `_v11`, `_v10`, `_v9` ve `_v8` yedek olarak durur. Bu dosya kullanıcının elle yaptığı son düzenlemeleri içerir.
  - `../Blender/Temari_Kitchen.blend` eskidir (Faz 8, 2026-12-09); referans alınmaz. Dosyanın yerini veya adını yalnızca kullanıcı değiştirir.
- **Elle yapılan düzenlemeler korunur:** eklemeler, silmeler, transformlar ve geometri. Faz script'leri (özellikle `temari_kitchen_phase10_terrace.py`) sahnedeki objeleri yeniden üretir ve bu düzenlemeleri siler. Bu yüzden **mevcut objelere karşı tekrar çalıştırılmaz.** Gerekirse yalnızca belirli bir obje için, kullanıcı onayıyla ve önce yedek alınarak hedefli değişiklik yapılır.
- Script'lerdeki ve bu dosyanın eski sürümlerindeki ölçüler **geçersizdir**. Konum ve ölçü her zaman sahneden okunur.
- **Sahneye dokunmadan önce:**
  - Yedek alınır: `bpy.ops.wm.save_as_mainfile(copy=True)` ile `../Blender/backups` altına.
  - Ana dosya kullanıcı onayı olmadan kaydedilmez.
  - `USER_WIP_Protected`'a dokunulmaz.
- **Salt okunur inceleme:** `blender.exe -b --factory-startup <dosya> --python <script>` kullanılır ve hiçbir şey kaydedilmez. Canlı oturumdaki dosya değiştirilmez.
- **Kullanıcı onayına bağlı adımlar:** export, Unity asset güncellemesi, Build Level ve sahne değişikliği.

## Level01_Kitchen

- **Top fiziği:** yarıçap 0.6. Hız 5, ivme 20, airControl 0.5, zıplama vy ≈ 4.43, boost 8, dash 13.3 m/s × 0.15 s. Sürtünme 0.6, sekme 0.
- **Rota:** High Shelf → 5 senbei kraker + Senbei Saibashi (doğuya) → torii → Sakura Terrace → `GP_SeiroDeck` inişi → buhar sepetleri A → B → C → nijiriguchi → salon.
  - Deck, Momentum Arena tarzı kavisli rampadır; **kullanıcı bu kıvrımı çok seviyor.**
- **Buhar (SteamVent):** değerler korunur.
  - `PropSettings`: lift 15, maxRise 4, horizontalDrag 1.4, centering 1.2.
  - Sepet başına taban, yükseklik, yarıçap, slack ve drift değerleri `STEAM_Vent_*` marker'larının custom property'lerinde durur. Sepetler (`GP_Seiro_A/B/C`) y −18.55 ekseninde, x 39.8 / 35.38 / 31.06.
- **Nijiriguchi:** kōshi duvarın doğu yüzü (x 28.95, y −16.3..−20.2, eşik 12). Engawa üstü 7.0, ocak (`GP_SteamHearth`) 7.78.

## SE417 işbirliği (kalıcı kurallar)

- **Tek sahip (2026-12-25, kullanıcı kararı):** takım arkadaşı projeden ayrıldı; `ArtKit`, ışık, ses ve VFX dahil bütün dosyalar kullanıcınındır. Aşağıdaki iki kişilik sahiplik ve haberleşme kuralları geçmiş kaydıdır; commit, pull ve teknik kurallar geçerlidir.
- **Tek ortak dal (2026-12-16 kararı):** iki geliştirici de doğrudan `se417/arena`'ya commit eder. Kişisel, feature ya da ortam dalı ve SE417 içi pull request yoktur; `main` Level01/Level02 için stabil kalır.
  - **Önce pull:** çalışmaya başlamadan önce (Unity kapalıyken ya da yerel değişiklik yokken), her commit ve push'tan önce Fetch/Pull yapılır.
  - **Sık commit:** her küçük, çalışır adım ayrı commit olur. En az 1–2 saatte bir ve gün sonunda commit edilip kısa sürede push edilir.
  - **Push edilmiş geçmiş değiştirilmez:** rebase, amend ve force-push yapılmaz. Reddedilen push'ta önce pull (merge), sonra kontrol, sonra push.
  - **Katı sahiplik:** her dosyanın tek sahibi vardır; herkes yalnız kendi dosyalarını commit eder, gerisini discard eder. Başkasının dosyasındaki değişikliği o dosyanın sahibi yapar.
    - Kullanıcının dosyaları: arena sahnesi ve ışık klasörü, Greybox/TerrainData, BlenderEdits, `Assets/{Scripts,Settings,Data,Prefabs}`, `ProjectSettings`, `Packages`, `.gitattributes`/`.gitignore`, paylaşılan fontlar ve dokümanlar.
    - Takım arkadaşının dosyaları: `ArtKit/**` ve `SE417_ArtSandbox`.
  - **Çakışma önleme:** aynı dosyayı iki kişi düzenlemez. Binary/LFS dosyalarını yalnız sahibi değiştirir. Alan dışı bir dosyaya dokunmadan önce takım sohbetinde haber verilir. Çakışmada dosya sahibinin sürümü alınır.
  - Ayrıntı: [`SE417_ARENA.md`](SE417_ARENA.md) "Git workflow", [`SE417_ONBOARDING.md`](SE417_ONBOARDING.md) bölüm 3 ve 6.
- **Sahiplik:**
  - Kullanıcı: Blender/Tripo, level tasarımı ve geometri, terrain şekli ve collider'lar, senkron, `SE417_OpenArena` sahnesi, oynanış, düşmanlar, toplanabilirler, zorluk ve UI.
    - TerrainData (yükseklik ve boya) yalnız kullanıcınındır. Yüzey profilini arenaya yalnız kullanıcı uygular.
    - Arena bake'i ve entegrasyonu da kullanıcınındır.
  - Takım arkadaşı: materyal, doku, shader, terrain layer'ları ve yüzey profilleri, gökyüzü, ışık ve post, çevre VFX'i, Wasabi görsel profilleri ve ses.
    - Bunları yalnız `Assets/Art/Arena/ArtKit/`, `Arena_Art` prefab'ı ve `SE417_ArtSandbox` içinde yapar.
    - Terrain boyasını sandbox kopyasında önizler. Sandbox bake çıktısı git'e girmez.
  - Role = Art makinesinde arena sahnesi, ışık klasörü ve TerrainData kaydedilmez, level owner araçları ve arena bake'i engellenir.
  - Ayrıntı: [`SE417_ONBOARDING.md`](SE417_ONBOARDING.md), [`SE417_ARENA.md`](SE417_ARENA.md) "Collaboration fixes".
- **Araç gereksinimi:** Unity MCP paketi bir commit'e sabitlidir. Her makinede PATH'te Git for Windows ve Git LFS gerekir; GitHub Desktop'ın kendi Git'i yetmez.
- **Wasabi görselleri** oynanış tanımından ayrıdır. `WasabiVariant` yalnız oynanışı tutar; görünüm `ArtKit/Wasabi` profillerindedir.
- **Paylaşılan fontlar** (`Assets/Art/UI/Fonts`):
  - Bilerek yapılmayan değişiklikleri commit edilmez.
  - Yeni metin karakteri eklenince **Temari > Fonts > Prewarm Shared Font Atlases** çalıştırılır.
- **Makineye özel senkron bilgisi** `UserSettings/Temari_SE417_BlenderSync.json` içindedir (git dışı).
- **Arena geometrisinin kaynağı Blender'dır.** Unity'ye yalnız **Apply Blender Edits** (`ArenaBlenderBridge`) ile gelir.
  - Senkron yıkıcı değildir: material map girdisi her zaman kazanır; yoksa Unity'de atanmış materyal korunur. Statik bayraklar ve collider'lar yalnız ilk oluşturmada yazılır; collider hiç kaldırılmaz. Terrain boyası `ArenaTerrainSurface` kurallarıyla yeniden uygulanır.
  - Senkron formatı 2 ([`SE417_SYNC_PIPELINE.md`](SE417_SYNC_PIPELINE.md)): export policy, nesne durumları, gizli nesnelerde parent zinciri ve kısmi export.
    - Blender'da silinen objeler yalnız raporlanır. Kapatma yalnız açık retire kaydıyla yapılır; hiçbir obje silinmez.
    - Korunan objeler ve MonoBehaviour taşıyanlar (ör. nehir boyamasının `LiquidSurface`'ı) emekliye ayrılamaz.
  - Canlı uygulamadan önce **Test Blender Edits In Sandbox** çalıştırılır: ikinci geçiş 0 değişiklik vermelidir.
  - Senkrondan önce Unity yedeği alınır. Eşlenen obje adları değiştirilmez.
  - Temel değer, Unity export'u ayrı ve tarihli bir klasöre alınıp `temari_se417_baseline_reconcile.py` ile .blend'in bir kopyasında yenilenir. Çalışma dosyası Unity export'undan yeniden kurulmaz. Exporter her değişiklikte sürüm alır ve `../Blender/scripts/versions/` altına kopyalanır.
- **Arena su yüzeyleri static batching'e girmez (2026-12-24):** `LiquidSurface` taşıyan su objelerinde `BatchingStatic` kapalıdır. Açılırsa mesh birleşik ve okunamaz olur, nehir/göl tespiti (`TemariRiverStain` su ızgarası) sınır kutusuna düşer ve kuru kıyı suda sayılır. Yeni su yüzeyi eklenince bayrak kaldırılır.
- **Challenge Mode yalıtımı:**
  - Arenaya özel her şey `Assets/{Scripts,Settings,Data,Art,Prefabs}/Arena` altındadır.
  - Paylaşılan bileşenlere yalnız geriye uyumlu kancalar eklenir (`Configure`, isteğe bağlı alan ya da özellik). Boş bırakılınca davranış aynıdır. Her eklemeden sonra Level01 regresyonu yapılır.
  - Paylaşılan `LevelList` değişmez. Build Settings yalnız sona `SE417_OpenArena` eklenerek değişti (2026-12-23, kullanıcı kararı); mevcut sahne sırası ve SE417 build listesi aynı.
- **Kurulum araçları** bir kez çalışır ve var olanın üzerine yazmaz: **Setup Art Kit**, **Setup Challenge Content**.
  - **Generate Arena Greybox** ve **Temari > Setup Terrain** arenada çalıştırılmaz.
- **Arena yol ağı bake'i (P5):** arena NavMesh'i `Assets/Data/Arena/Navigation/SE417_OpenArena_NavMesh.asset`'ten yüklenir; arena wasabi ayarları (`Settings/Arena/Wasabi`, `navBake`) ona bağlıdır. Level01 ve Level02'de bake yoktur.
  - Arenanın yürünebilir geometrisi değişince (Apply Blender Edits, collider taşıma/açma/kapama, Boundary değişikliği, terrain, wasabi yol ayarları ya da Unity sürümü) sahne kaydedilip **Temari > SE417 > Navigation > Rebake Arena NavMesh**, ardından **Validate Arena NavMesh Bake** çalıştırılır. Validate "EŞDEĞER" ve 18/18 vermelidir.
  - Bake eskiyse oyun bozulmaz: parmak izi uyuşmaz, Console'a uyarı düşer ve ağ eskisi gibi çalışma anında üretilir (yalnız yükleme yavaşlar).
- **Arena tekrarlanan mesh instancing'i (P6):** çok kez kullanılan arena mesh'leri static batching yerine GPU instancing ile çizilir. Liste `Settings/Arena/ArenaInstancingSetup.asset`; araç **Temari > SE417 > Rendering > Apply / Validate Repeated Mesh Instancing**.
  - Yalnız `BatchingStatic` kaldırılır; diğer statik bayraklar, LOD, collider ve transform aynı kalır. Instancing yalnız arena materyallerinde açılır.
  - Level01 ile paylaşılan `KM_Bamboo`, `AM_BambooLeaf`, `KM_SakuraBark` değiştirilmez; arenada birebir kopyaları (`Art/Arena/Materials/Instanced/*_ArenaInstanced`) kullanılır. Sınır bambu prefab'ları da kopyaları kullanır.
  - Sakura yaprak kartları (G2) bilerek static batching'de kalır: `Temari/Foliage` kart titreşimini nesne uzayında eklediği için instancing'de titreşim ağaç ölçeğiyle küçülür.
  - **Apply Blender Edits, Rebuild Boundary Dressing ya da Build Bamboo Clump Prefabs'tan sonra** Apply Repeated Mesh Instancing yeniden çalıştırılır, sahne kaydedilir ve Validate "SONUÇ: tamam" vermelidir (bu araçlar yeni objelere `BatchingStatic` ve Level01 materyalini yazabilir). Validate, listede olmayan yeni tekrarlanan mesh'leri de raporlar.
- **Arena uzak bitki gölgeleri (2026-12-25):** bitki LOD gruplarında lodBias 1'de ≥ 40 m'de başlayan LOD seviyeleri gölge düşürmez (`Settings/Arena/ArenaFoliageShadows.asset`, **Temari > SE417 > Rendering > Apply / Validate Distant Foliage Shadows**). Yakın seviyeler ve LOD0 ile paylaşılan renderer'lar değişmez; materyal, shader ve geometri aynı. Aynı araçlardan (Apply Blender Edits, Rebuild Boundary Dressing, Build Bamboo Clump Prefabs) sonra Apply yeniden çalıştırılır ve Validate "SONUÇ: tamam" vermelidir.

## Güncel durum (2026-12-24)

- **Geçici öncelik: SE417 (2026-12-14).** Level01 roadmap'i duraklatıldı. Ekip (2 kişi, 10 gün) SE417 üniversite projesi için Temari içinde yeni, bağımsız bir açık arena leveli yapıyor.
  - Faz 1–4 tamamlandı ve korunur. Mevcut leveller (MainMenu, Level01, Level02) değiştirilmez.
  - Faz 5 ertelendi. Planı `LEVEL01_ROADMAP.md` Faz 5'te kayıtlı. `InteractiveProp` ve `MeshIslandSplitter` henüz yazılmadı. Faz 5'e yalnız kullanıcı onayıyla dönülür.
  - **SE417 planı ve kararları:** [`SE417_ARENA.md`](SE417_ARENA.md).
    - Kullanıcı oynanış ve level tasarımının sahibidir. Takım arkadaşı ortam görselleri, materyaller, ışık (bake ve light probe serbest) ve sesten sorumludur.
    - Zorluk değerleri ve nehir cezaları geçicidir.
    - Zorluk için onaylanan yol: mevcut bileşenlere küçük, geriye uyumlu `Configure()` metotları eklenir; Level01 ve Level02 için regresyon kontrolü yapılır.
    - Arena ilk Challenge arenasıdır (bkz. "Oyun modları").
  - **2026-12-16 otonom oturum** (ayrıntı ve testler `SE417_ARENA.md`'de; tüm değerler geçici):
    - v04 Unity'ye işlendi.
    - İşbirliği altyapısı kuruldu (Art Kit, sandbox, yıkıcı olmayan senkron, LFS).
    - Çift zıplama, hava dash'i ve kamera eklendi (`AerialAbilities_Arena`).
    - 46 toplanabilir eklendi; mağarada nadir Kin-Temari var. Üç Wasabi varyantı var.
    - Dört zorluk preset'i, skor ve toplama hedefi, HUD ve sonuç ekranı eklendi.
    - Kalan: `SE417_MainMenu`, nehir cezaları, elle oyun testi ve denge. `ArenaSession.freeRoam` hâlâ açık.
  - **2026-12-16 işbirliği düzeltmeleri** (ayrıntı `SE417_ARENA.md` "Collaboration fixes"):
    - MCP paketi sabitlendi. TerrainData LFS'e alındı ve yalnız kullanıcıya ait.
    - "Apply Material Map To Arena" eklendi. Wasabi görsel profilleri eklendi.
    - Font prewarm yapıldı. Senkron bilgisi UserSettings'e taşındı.
    - Terrain tavanı 32 → 48 m yapıldı ve otomatik genişliyor. Yerleşim değişmedi.
  - **2026-12-16 yapışkan pirinç görünümü:** `TemariSoftBody`'ye `SoftBodySettings.riceMass` modu eklendi.
    - Varsayılan kapalı; yalnız `SoftBodySettings_Arena`'da açık. Level01 orijinal yolda.
    - Yalnız görseldir: kalıcı alt sıkışma, yerel çarpma ezilmesi, tane tane yassılma ve gecikmeli toparlanma, organik uzama.
    - Değerler geçicidir. Ayrıntı `SE417_ARENA.md` "Sticky rice soft body".
  - **2026-12-17 pirinç kafesi v2 (kullanıcı onayladı):** `riceLattice` ile global elipsoid ölçek yerine viskoelastik hacimsel kafes (`TemariSoftBodyLattice.cs`).
    - Uygulama ve `SoftBodySettings_Arena` değerleri olduğu gibi korunur; kullanıcı istemedikçe değiştirilmez.
    - Yalnız arenada açık. Adventure'da (Level01, Level02) kullanıcı istemeden açılmaz.
    - Kapalıyken v1, `riceMass` kapalıyken orijinal yol çalışır.
    - Ayrıntı `SE417_ARENA.md` "Sticky rice lattice v2".
  - **2026-12-17 Sakura nehri pirinç boyaması (değerler geçici):** `TemariRiverStain` + `RiverStainSettings` (`RiverStain_Arena.asset`).
    - Level01 soya kaplamasının yolunu kullanır: tane başına köşe rengi ve `Temari/RiceSoyCoat`, pembe tint. Level01 soya dosyaları değişmedi.
    - Nehirde taneler kademeli boyanır, hafif ıslak parlar ve ~15 s'de ilk renge döner. Yeniden giriş tazeler.
    - Boya kafes deformasyonunda kendi tanesinde kalır. Malzeme renkleri değişmez.
    - `ArenaPlayer` bileşeni oyun başında ekler; sahne değişmedi. Nehir cezası yok.
    - Ayrıntı `SE417_ARENA.md` "Sakura River rice staining".
  - **Kafes yumuşaklık ayarı ertelendi (2026-12-17).** Hareket ve kafes iyileştirmeleri kabul edildi.
  - **2026-12-17 kafes temas yayılması (kullanıcı şimdilik kabul etti; olduğu gibi korunur):** `SoftBodySettings`'e "Kafes temas yayılması" alanları eklendi.
    - Varsayılan kapalı; yalnız `SoftBodySettings_Arena`'da açık.
    - Zemin ve duvar ayrı izlenir. Temas yaması yüzey boyunca genişler ve sıkışan pirinç yana taşar. Uyum ve yapışma, süren temasla artar; temas bitince yavaşça soyulur.
    - Yuvarlanırken etki söner. Dinlenme sarkması ve iniş/kalkış tepkisi korunur.
    - Yedek: `../Blender/backups/Unity_SE417_before_lattice_contact_20261217_041153/`. Ayrıntı `SE417_ARENA.md` "Lattice contact spreading".
  - **2026-12-17 kafes iniş/kalkış tepkisi (kullanıcı şimdilik kabul etti; olduğu gibi korunur):** `SoftBodySettings`'e "Kafes iniş" ve "Kafes kalkış" alanları eklendi.
    - Varsayılanlar onaylı v2'dir; yalnız `SoftBodySettings_Arena`'da açık.
    - İnişte bütün kütle çöker, alt yanlar şişer, üst taneler gecikir. Kalkışta alt kütle daha uzun tutunur ve yumuşak kopar.
    - Dinlenme şekli, taneler, yuvarlanma ve hareket fiziği değişmedi.
    - Onaylı hal yedeklendi: `../Blender/backups/Unity_SE417_before_lattice_landing_20261217_035507/`. Ayrıntı `SE417_ARENA.md` "Lattice landing and takeoff response".
  - **2026-12-17 yumuşak yönlendirme ve hava dash'i çıkışı (kullanıcı onayladı; olduğu gibi korunur):** `RiceBallPhysicsSettings.smoothSteering` ve `AerialAbilitySettings` çıkış alanları eklendi.
    - Yalnız arena asset'lerinde açık; Level01 ve Level02 değişmedi.
    - Dönüş artık hıza bağlı kavisle, girdi geçişleri kademeli. Hava dash'i hızı tek adımda düşmüyor, ~0.6 s'de sönüyor.
    - Değerler geçicidir. Ayrıntı `SE417_ARENA.md` "Smooth steering and air dash exit".
  - **2026-12-17 otonom oturum: menü, kamera, efektler, build (commit `412f626`; değerler geçici).** Ayrıntı, testler ve dosya listesi `SE417_ARENA.md` "Menus, camera, effects and build".
    - Kamera yörüngesi −40…82°, çarpışma ve zemin payı (`ArenaPlayer.asset`; Level01 orijinal yolda).
    - `SE417_MainMenu` sahnesi (Play, Difficulty, Settings, Quit). Ayarlar kalıcı: ses, hassasiyet, invert Y, grafik, çözünürlük, tam ekran.
    - Challenge olayları, HUD banner'ı, ses/VFX cue'ları (`ArtKit/Feedback`, boş) ve minimal oynanış efekti altyapısı. Aktif güçlendirme ya da ceza yok.
    - Ayrı Windows build menüsü (yalnız iki SE417 sahnesi). Development build alındı: `../Builds/SE417_Windows_Dev/`. Adventure build ayarları değişmedi.
    - Kalan: elle oyun testi (kamera hissi, ayarların kalıcılığı, build'de çözünürlük), cue'ların doldurulması (takım arkadaşı), `freeRoam` hâlâ açık.
    - Yedek: `../Blender/backups/Unity_SE417_before_menus_effects_20261217_045706/`.
  - **2026-12-17 öğretici ve hedef HUD'u (Faz 1; görsel onay bekliyor, commit `b08dfad`, metinler geçici).** Ayrıntı ve testler `SE417_ARENA.md` "Tutorial and objective HUD".
    - Ortak, veri odaklı modül `Assets/Scripts/Tutorial/`. Yalnız Challenge kurar (`Challenge.asset › tutorial` = `Tutorial_Challenge.asset`); Adventure değişmedi.
    - Giriş kartı yalnız ilk girişte çıkar; açıkken zaman durur, Enter ile kapanır.
    - Yetenek dersleri sırayla gelir; bağlamsal ve teslim ipuçları var. Ekranda tek ipucu olur, eylemle kapanır.
    - Hedef kartı sipariş fişinin altında. Pause menüsüne Controls eklendi. Ayarlara Tutorial On/Off ve Reset eklendi.
    - Paylaşılan kanca: `PauseMenuView.Panel` / `AddButton`. Level01 regresyonu temiz.
    - Gelecek dünya tasarımı yalnız belgelendi: [`SE417_WORLD_DESIGN_V2.md`](SE417_WORLD_DESIGN_V2.md).
    - Yedek: `../Blender/backups/Unity_SE417_before_tutorial_20261217_145636/`.
  - **2026-12-17 menü navigasyonu (commit `7d3af4e`; görsel yenileme ayrıca yapılacak).** Ayrıntı ve testler `SE417_ARENA.md` "Menu navigation".
    - `MainMenu`'ye Challenge Arena butonu ve zorluk ekranı eklendi (`ChallengeMenuEntry`; sahnede yalnız bu bileşen eklendi).
    - `ChallengeLaunch`: menüden açılınca free roam kapanır ve pause/sonuç açan menüye döner. Editörde doğrudan açılan arenada free roam korunur.
    - Tam oyun build menüsü: **Temari > Build > Full Game**. SE417 build'i, Build Settings ve LevelList'ler değişmedi.
    - Paylaşılan kancalar: `MainMenuView.AddButtonAfterPlay` ve `GameManager.SetMainMenuScene`. Level01 regresyonu temiz.
    - Yedek: `../Blender/backups/Unity_before_menu_navigation_20261217_155811/`.
  - **2026-12-17 UI yenilemesi "Sakura Reverie", temel (görsel onay bekliyor, commit `82dabf5`).** Ayrıntı, testler ve istenen illüstrasyon listesi `SE417_ARENA.md` "UI redesign: Sakura Reverie".
    - Yalnız iki ana menü ve ortak zorluk ekranı yenilendi (`DifficultyScreen.prefab`, gerçek preset istatistikleri). Giriş, HUD, pause/kontroller/ayarlar ve sonuç ekranları onaydan sonra yapılacak.
    - Yeniden kullanılabilir tema: `UiSkin` (`Settings/Ui/Reverie/SakuraReverie.asset`) ve `UiButtonStyle`; araç **Temari > UI > Sakura Reverie > Build Menu Foundation**.
    - Paylaşılan kanca: `InkButton` isteğe bağlı stil alanları (boşken eski görünüm). Level01 regresyonu temiz. Menü arka planı geçici olarak aynı.
    - Yedek: `../Blender/backups/Unity_before_ui_reverie_20261217_172051/`.
  - **2026-12-17 Yardım, dünya haritası ve Reverie ekranları (görsel onay bekliyor, commit `82dabf5`).** Ayrıntı ve testler `SE417_ARENA.md` "Help, world map, settings and Reverie screens".
    - Giriş kartında pirinç topu uzaması düzeldi: `TemariSoftBody.SettleToRest` (giriş açılınca dinlenme şekli). Oyun içi yumuşak gövde değerleri değişmedi.
    - Challenge'da modal olmayan Yardım var: HUD'da "?" ve F1. Oyunu ya da süreyi durdurmaz, ilerlemeyi sıfırlamaz. Tıklamak için Alt basılı tutulur.
      - Bu kanca isteğe bağlıdır: `TemariCamera.AllowCursorHold`, `TemariInput.HelpPressed`/`CursorHeld`/`UiCursor`.
    - Ayarlar: Reset Tutorial kaldırıldı. Invert Y, "Advanced Camera" altına alındı (kapalı başlar, varsayılan Off).
    - Adventure dünya haritası: tam oyunda Play açar (`MainMenuView.worldMap`, `Assets/Data/AdventureMap.asset`).
      - Kilit ve bitiş durumu kalıcıdır (`AdventureProgress`). Level02, Level01 bitince açılır; otomatik geçiş aynı kalır.
      - Harita görseli geçicidir.
    - Challenge'da giriş adımları ve washi kartları eklendi (`ReverieRestyle`). Adventure ekranları değişmedi.
    - Level01, SE417 ve tam oyun menüsü regresyonu temiz.
    - Yedek: `../Blender/backups/Unity_before_help_worldmap_20261217_175438/`.
  - **2026-12-17 ışık regresyonu ve sonuç/HUD düzeltmeleri (görsel onay bekliyor, commit `82dabf5`).** Ayrıntı `SE417_ARENA.md` "Lighting regression, results and HUD refinements".
    - Arena hiç bake edilmediği için menüden açılınca ortam ışığı ve yansıma siyahtı. `ArenaEnvironment` oyun başında ortamı yeniden hesaplıyor; ışık değerleri değişmedi.
    - Sonuç ekranında mühür köşede ve animasyonlu, HUD gizleniyor. Skor kartı, kontrast ve kompakt Yardım ("To serve") eklendi.
    - Spawn sivrilmesi: yumuşak gövde kare başına en fazla 1/20 s işliyor; ayarlar değişmedi.
    - Yedek: `../Blender/backups/Unity_before_lighting_ui_fix_20261217_183507/`.
  - **2026-12-17 Blender → Unity senkron hattı v2 (Faz 2; 2026-12-18 onaylandı, canlı arenaya uygulanmadı, repo kısmı commit `5a5f96c`).** Ayrıntı ve testler [`SE417_SYNC_PIPELINE.md`](SE417_SYNC_PIPELINE.md).
    - Exporter ve `ArenaBlenderBridge` değişti. Policy, durumlar, açık emeklilik, kısmi export, çift kayıt koruması, no-op senkron ve sandbox testi eklendi.
    - V05 çıktısı eski exporter'la birebir aynı. V09 varsayılan policy ile hiçbir şey export etmez.
    - Yedek: `../Blender/backups/Unity_SE417_before_sync_v2_20261217_234402/`.
  - **2026-12-18 temel değer uzlaştırması (onay bekliyor; repo kısmı commit `5a5f96c`, Blender dosyaları git dışında).** Ayrıntı `SE417_SYNC_PIPELINE.md` "Baseline reconciliation".
    - Arena çalışma kopyası artık `C:\Users\enfal_3mm7nhb\Downloads\Temari_SE417_Arena_v09_reconciled.blend`. V09 değişmedi; yedek `../Blender/backups/SE417_before_baseline_reconcile_20261218_025130/`.
    - 666 eski kayıt unity_id ile uzlaştırıldı. V09'dan farkı yalnız temel değer metaverisi (fingerprint ile doğrulandı).
    - Açık kalanlar etiketli (`temari_baseline_state`): 4 mağara objesi ve terrain `unresolved_pending`. Unity'de sonradan taşınan 23 obje (Mochi, chopsticks, Nori) `unity_newer`; export bunları geri almaz.
    - Temel değer artık .blend'i yeniden kurarak değil, `temari_se417_baseline_reconcile.py` ile yenilenir. Unity export'u ayrı, tarihli klasöre alınır.
    - Exporter sürümlü: `EXPORTER_VERSION` ve sha256 her `edits.json`'da; kopyalar `../Blender/scripts/versions/`.
    - Tripo akışı sandbox'ta doğrulandı (ortak mesh, bağımsız `_COL`, görsel değişiminde collider korunur). LOD desteği yok.
    - Faz 3 bitki planı: [`SE417_PHASE3_VEGETATION_PLAN.md`](SE417_PHASE3_VEGETATION_PLAN.md).
  - **2026-12-18 Faz 3 bitki örtüsü (onay bekliyor; canlı arenaya uygulanmadı; repo kısmı commit `5a5f96c` ve `6845978`, Blender dosyaları git dışında).** Ayrıntı, istatistik ve kapsam `SE417_PHASE3_VEGETATION_PLAN.md` § 7.
    - Çalışma kopyası `C:\Users\enfal_3mm7nhb\Downloads\Temari_SE417_Arena_v10_vegetation.blend` (reconciled'dan; reconciled değişmedi).
    - Yalnız V05 sakura, bambu ve çalılar, orijinal materyalleriyle kullanıldı. 49 katalog çerçevesinden 47'si kaplandı: 19 V05 objesi taşındı, 21 yeni LOD grubu eklendi, 7 çerçeveye klümp kondu.
    - Ayrıca 24 kuşak ağacı zemine oturtuldu, 52 çalı korundu, 6 çalı emekliye ayrıldı.
    - Gövde proxy'leri ayrı `_COL`. Yaprakta ve LOD üyelerinde collider yok; V05 ağaç ve çalı MeshCollider'ları kapatılır, silinmez.
    - Exporter 2.2.0, senkron formatı 3: LODGroup, FBX mesh referansı, dokulu placeholder, collider kapatma (`SE417_SYNC_PIPELINE.md`). Sandbox: 723 → 0 değişiklik.
    - V09 terrain'ine göre yerleştirildi; canlı terrain hâlâ V05. Bu yüzden V09 terrain'iyle birlikte ya da ondan sonra uygulanmalı.
  - **2026-12-18 Faz 4 Tripo altyapısı (onay bekliyor; entegrasyon ilk gerçek Tripo asset'ini bekler; dokümanlar commit `6845978`, içe aktarıcı git dışında).** Ayrıntı [`SE417_TRIPO_PIPELINE.md`](SE417_TRIPO_PIPELINE.md).
    - Toplu içe aktarıcı `../Blender/scripts/temari_se417_tripo_import.py` 1.0.0; kullanıcı komutu `../Blender/SE417_Arena/tripo/tripo_import.ps1`.
    - Dosya adı katalog ID'sine eşlenir. Ölçü, yön ve pivot normalize edilir. Parça, UV, materyal ve dokular korunur; orijinaller `source/` altında saklanır.
    - LOD profilleri ve bağımsız `_COL` proxy'leri yapılandırılabilir. Kopya tespiti ve tris/doku/materyal raporu var.
    - Sonuç ayrı review kütüphanesine yazılır; arena .blend'i, terrain ve Unity değişmez.
    - Yalnız sentetik test dosyalarıyla doğrulandı (scratchpad); gerçek Tripo dosyası henüz yok.
    - V05 bitkilerine LOD: unity_id değiştirmeden mümkün (anchor'a LODGroup). Yalnız analiz edildi, uygulanmadı.
  - **2026-12-18 V05 bitki LOD'u ve Tripo PBR (onay bekliyor; canlı arenaya uygulanmadı; repo kısmı commit `6845978`).** Ayrıntı `SE417_TRIPO_PIPELINE.md` ve `SE417_SYNC_PIPELINE.md` "Sync format 4".
    - Exporter 2.3.0, senkron formatı 4: LODGroup mevcut anchor'a eklenir. LOD0 mevcut renderer'lardır; kimlik, transform, materyal ve collider değişmez. Yeni seviyeler paylaşılan mesh'lerle çocuk olarak eklenir.
    - Yardımcı script `../Blender/scripts/temari_se417_v05_lod.py` 1.0.0, v10'un kaydedilmeyen kopyasında çalışır. 115 anchor, 381 üye, 227 paylaşılan mesh; policy'de emekli 6 çalı atlanır.
    - Sandbox: üçgenler 490.322 → LOD1 251.022 / LOD2 81.128. Geçiş 2 ve 3: 0. 293 mesafe bandından 291'i tam beklenen LOD'u gösterdi (kalan 2'si görsel olarak aynı). Çift çizim yok.
    - Bridge düzeltmesi: mevcut objeler önce parent sırasıyla taşınıyor; sandbox gerçek hiyerarşiyi kopyalıyor. Faz 3 artık 419 → 0. Faz 3 + V05 LOD birlikte: 915 → 0.
    - Tripo içe aktarıcı 1.1.0: metallic/roughness → `_MetallicGlossMap` (R metallic, A smoothness), AO → `_OcclusionMap`, emission → `_EmissionMap` + HDR renk. Yalnız sentetik dosyayla test edildi.
    - **Altyapı donduruldu (2026-12-18, kullanıcı onayladı):** exporter 2.3.0, senkron formatı 4, Tripo içe aktarıcı 1.1.0. Yedekler, sürümlü script'ler ve dokümanlar korunur. Altyapı yalnız gerçek bir asset bir hata gösterirse değişir.
    - Sıradaki iş: Tripo'dan inen ilk gerçek dokulu FBX ile içe aktarma, materyal, parçalama, LOD ve collider akışının tamamı doğrulanır (canlı arenaya uygulanmaz).
  - **2026-12-21 V16 canlı entegrasyonu (sahne kaydedildi; Play Mode testi bekliyor, commit `e602e26`).** Rapor: `Downloads\Temari_SE417_V16_review\entegrasyon_20261221\RAPOR.md`.
    - Kaynak `Temari_SE417_Arena_V16_WORKING.blend`, policy `V16_Live_20261221.json`. Terrain + 2587 yeni obje + 445 LOD grubu Apply Blender Edits ile uygulandı; dry run 0.
    - Su: V16 nehir kanalı mevcut `Arena_River_Surface` mesh'i; göl/havuzlar `M_Arena_SakuraRiver` + `LiquidSurface`, şelaleler yalnız materyal.
    - Korunan objeler Blender konumlarında; zemine bağlı toplanabilir ve Wasabi spawn'ları yeni zemine taşındı. Chopsticks_07.001 Unity kopyası, kimliği Blender'a yazıldı.
    - Yalnız `BlenderEdits/Textures` import ayarları (2048/1024/512, streaming). Quality'de texture streaming kapalı bırakıldı (Level01/02'yi etkiler).
    - Unity yedeği: `../Blender/backups/Unity_SE417_before_v16_live_20261221_181138/`. Blender baseline henüz yenilenmedi.
    - Eski çevre temizliği (aynı gün, sahne kaydedildi): 202 eski kök obje `SetActive(false)` ile kapatıldı (eski kale, çatı köyü, SE417_New grupları, Greybox köprü/süsleri, eski şelale, arşivli köyler, eski nehir yaprakları); silme yok. Sınır duvarları/kayaları ve `Arena_V04_Mochi` belirsiz, dokunulmadı. Rapor: `Temari_SE417_V16_review\temizlik_20261221\RAPOR.md`; yedek `../Blender/backups/Unity_SE417_before_legacy_cleanup_20261221_183419/`.
    - İlk oyun testi düzeltmeleri (aynı gün, sahne kaydedildi). Rapor: `Temari_SE417_V16_review\playtest_duzeltme_20261221\RAPOR.md`; yedek `../Blender/backups/Unity_SE417_before_playtest_fixes_20261221_185847/`.
      - YAGURA_A LOD0 yüzleri ters çevrildi.
      - Aynalı kopyalardan gelen 3 ters proxy düzeltildi.
      - 10 V04 mochi kapatıldı. 12 Tripo mochi'ye `MochiBounce` (PropSettings) eklendi, 4 pivot tabana alındı; Play Mode'da 20/20 sekti.
      - Terrain yüzeyi (V16 5 dokulu boya) aktarılmadı; öneri raporda.
    - Terrain yüzeyi aktarıldı (aynı gün, görsel onay bekliyor). Elle boyanan `V16_zemin` → 6 TerrainLayer (çim iki tonu, yosun, toprak, patika, yamaç), splat 1024; yükseklik değişmedi.
      - Araç: **Temari > SE417 > Terrain > Apply V16 Surface** (`ArenaV16TerrainSurfaceTool`, ayar `Settings/Arena/ArenaV16TerrainSurface.asset`, dosyalar `Art/Arena/Terrain_V16`). Senkron hattı ve ArtKit değişmedi.
      - Yüksekliği değiştiren bir Apply Blender Edits yüzeyi ArtKit kuralıyla yeniden boyar (`applyAfterBlenderImport`); sonra bu menü yeniden çalıştırılır.
      - Rapor: `Temari_SE417_V16_review\terrain_yuzey_20261221\RAPOR.md`; yedek `../Blender/backups/Unity_SE417_before_terrain_surface_20261221_192100/`.
    - Yol materyalleri ve mantar çevresi (aynı gün, görsel onay bekliyor). Rapor: `Temari_SE417_V16_review\yol_collider_olcek_20261221\RAPOR.md`.
      - `V16 • pastel path` dokuyu Blender'da dünya koordinatından alıyor. 7 yol mesh'ine Blender'da UV0 = dünya XY (m) yazıldı (`temari_world_uv_20261221`), export + Apply ile geldi. Geometri ve collider aynı.
      - Güney mantar kümesindeki görünmez duvarlar: görselleri taşınmış 5 `Arena_Perimeter/Boundary/Bamboo_*/Bamboo_COL` görsellerinin altına taşındı (silinmedi). Dokukinoko'da collider yok.
      - Oyuncu/dünya ölçeği yalnız ölçüldü; öneriler raporda, değişiklik yok.
      - Kamera testi (geçici, yalnız editör, Play Mode): **Temari > SE417 > Camera Test** (`ArenaCameraTestPresets.cs`). A 8,6 m/60°, B 10,5/60, C 10,5/65 (F6–F8); spawn/saray/köy bakış noktaları (Shift+F6–F8). Asset yazmaz. Kullanıcı seçince seçilen değer `ArenaPlayer` ayarlarına işlenir ve araç silinir. Not: `Temari_SE417_V16_review\kamera_testi_20261221\NOT.md`.
      - Yedekler: Unity `../Blender/backups/Unity_SE417_before_path_material_colliders_20261221_193952/`, Blender `D:\Temari_SE417_V16_backups\V16_WORKING_before_path_world_uv_20261221_194208.blend`.
    - Etkileşimli çevre (aynı gün, sahne kaydedildi; elle oyun testi bekliyor, değerler geçici). Rapor: `Temari_SE417_V16_review\etkilesim_20261221\RAPOR.md`; yedek `../Blender/backups/Unity_SE417_before_interactive_env_20261221_204157/`.
      - **Senkron artık yalnız `V16_Live_20261221b.json` ile yapılır.** Bu policy kullanıcının elle taşıdığı mochi, raf, seiro, kaya, Honden feneri, chopstick pivotları ve iki Bentendo'yu dışarıda tutar. Bunların collider'ları görsellerine hizalandı; silinen mochi'lerin collider'ları kapatıldı.
      - Honden feneri (`DEC-TORO-L_A__HondenForecourtW_01`) kullanıcının yerleşiminde; LOD ve collider ona hizalı, dokunulmaz.
      - Şelale Bentendo ayrı obje (`ARC-BENTENDO_A__Waterfall`, ×1.8, kendi LOD/collider'ı). Kale collider'ında çiçek merdiveni açıklığı (`ARC-KEEP_A_COL_FlowerGate`). İkisi de botla geçildi.
      - `NerikiriSquash` (9 çiçek) ve `DokukinokoReactor` (38 küme; tetikleyici, katı collider yok, zehir yok): yalnız görsel. Ayar `Settings/Arena/ArenaInteractiveProps.asset`, kurulum **Temari > SE417 > Interactive > Setup Nerikiri and Dokukinoko**.
      - Top çapı testi (geçici, yalnız editör): **Temari > SE417 > Player Scale Test** A 1.46 / B 1.33 / C 1.20 m (`ArenaPlayerScaleTest.cs`, `ArenaPlayer` SessionState geçersiz kılması). Asset yazmaz. Kullanıcı seçince `ArenaPlayer.asset`'e işlenir ve araç silinir.
  - **2026-12-22 keşif ve çevre iyileştirmesi (sahne ve TerrainData kaydedildi; elle oyun testi bekliyor, commit `ae57bb2`, değerler geçici).** Rapor: `Temari_SE417_V16_review\kesif_20261222\RAPOR.md`; yedek `../Blender/backups/Unity_SE417_before_exploration_refine_20261222_002723/`.
    - **Temari > SE417 > Align Colliders And LODs** (`ArenaTransformAlignTool`): elle taşınan objelerin collider/LOD'larını önizlemeyle hizalar. Mağara collider'ı alçaltılmış kopya mesh'te (`Art/Arena/ManualEdits`).
    - Boyuta bağlı mochi: `ArenaMochiSizeTier` + paylaşılan kanca `MochiBounce.HeightScale` (varsayılan 1; Level01 regresyonu temiz). Kademeler ×1 / 1.35 / 1.7 / 2.1.
    - Lotus platformları `NerikiriSquash` Lotus profiliyle yalnız görsel esniyor. West quay.003'e eksik collider eklendi. Chabatake .02–.04 kapatıldı.
    - Dokukinoko zemini **Temari > SE417 > Interactive > Paint Dokukinoko Ground** ile boyandı (Apply V16 Surface'tan sonra yeniden çalıştırılır). Üçüncü küme ve süs taşları senkron dışı `SE417_ManualDressing` kökünde.
    - Skyblock boşlukları ve bozulan 7 toplanabilir 2026-12-22'de uygulandı (aşağıda). LOD'da değişiklik gerekmedi.
  - **2026-12-22 doğal sınırlar (sahne kaydedildi; görsel onay ve elle oyun testi bekliyor, commit `ae57bb2`).** Rapor: `Temari_SE417_V16_review\sinir_20261222\RAPOR.md`; yedek `../Blender/backups/Unity_SE417_before_boundaries_20261222_010001/`.
    - `SE417_ManualDressing/Boundary` (195 obje, senkron dışı): Tripo kaya sırtı, sakura ve `P3_Grove_01`'den kesilen bambu kümeleri (`Prefabs/Arena/Boundary`, LOD + dışbükey `_COL`). 27 köşeli `Arena_Perimeter/Boundary/Bamboo_*` kapatıldı, silinmedi.
    - Liste `Settings/Arena/ArenaBoundaryDressing.asset`. Araçlar **Temari > SE417 > Boundary** (Rebuild, Validate; Validate bağlantı testi de yapar). Sınır değişince Validate çalıştırılır.
    - Sonuç: 0,73 ve 0,60 m topla bağlantı testinde duvara yol yok; Play Mode botu 99 açıda 0 duvar teması. `Arena_SafetyWall_COL` yedek olarak duruyor. TerrainData değişmedi.
    - Kullanıcı aynı gün bambuyu elle 123 objeye azalttı; bu hali geçerlidir. Sınır otomatik yeniden kurulmaz, Validate yalnız raporlar (doğal görünüm, her yolu kapatmaktan önceliklidir).
  - **2026-12-22 Skyblock ilerlemesi ve toplanabilir düzeltmesi (sahne kaydedildi; elle oyun testi bekliyor, commit `e34a2b1`).** Rapor: `Temari_SE417_V16_review\skyblock_20261222\RAPOR.md`; yedek `../Blender/backups/Unity_SE417_before_skyblock_progression_20261222_032110/`.
    - A sabit; B, C, D, E, Cloud, Ceramic ve Wagasa üstlerindekiyle (Chopsticks, bonsai, mochi, WingDais, fenerler) yalnız XZ'de taşındı. Ana rota 4,5–8,6 m, normal zıplamayla geçilir. Kısayollar B → C 11,5 m (boost) ve D → C 18,5 m (boost, tek yön).
    - Taşınan objeler `V16_Live_20261221b.json` exclude listesinde; Blender'a çekilince kaldırılır.
    - Bot testi kısmi (0,73 m tam, 1,33 m kısmi, 1,20 m yok); kullanıcı elle test edecek.
    - Bozulan 7 toplanabilir erişilebilir yere taşındı.
  - **2026-12-22 keşif oynanışı (sahne kaydedildi; elle oyun testi bekliyor, commit `f97d75a`, değerler geçici).** Rapor: `Temari_SE417_V16_review\gameplay_20261222\RAPOR.md`; yedek `../Blender/backups/Unity_SE417_before_exploration_gameplay_20261222_035211/`.
    - +18 toplanabilir (10 yaprak, 6 senbei, 2 Star Mochi; toplam 64). Yeni grup `Collectibles/Skyblock`. Hedefler ve puanlar değişmedi.
    - Buhar: Level01 `SteamVent` + arenaya özel `Settings/Arena/PropSettings_Arena.asset` (kopya). Kök `SE417_ManualDressing/SteamVents`.
      - Çay bahçesi zinciri TeaBridge → HashiStand2 → Kagami: akış yok, oyuncu yön verir.
      - Skyblock A asansörü: Pilgrim road'da seiro kopyası, otomatik akış.
    - Dokukinoko zehri: `ArenaInteractiveProps.poisonEffect` = `Settings/Arena/Effects/Effect_DokukinokoPoison.asset` (4 s, hız −%30, zıplama −%25, can kaybı yok). Ortak kayıt, en fazla 1 s'de bir yenilenir. Çift zıplama ve mochi sekmesi etkilenmez.
  - **2026-12-22 zorluk ilerlemesi (sahne ve Challenge.asset kaydedildi; elle oyun testi bekliyor, commit `1d51656`, denge değerleri geçici).** Ayrıntı, değer tablosu, spawn listesi ve ölçümler `SE417_ARENA.md` "Difficulty progression"; yedek `../Blender/backups/Unity_SE417_before_difficulty_20261222_095757/`.
    - Wasabi: Easy 5 / Normal 8 / Hard 12 / Impossible 18; hız ×0.85 / 1 / 1.2 / 1.35; ölçek her zorlukta 1.5 (prefab'a göre). Hasar her zaman 1 kalp. Süre, kalp, hedef, tarif ve toplanabilirler değişmedi.
    - 18 spawn noktası (10 yeni). Hunter'lar Hard'da başlar ve oyuncu spawn'ından ≥ 57 m uzaktadır (spawn kampı testi temiz).
    - Yeni preset alanları (nötr varsayılan): ölçek, fark etme gecikmesi, savrulma, yavaşlama süresi, koruma süresi, Dokukinoko zehir şiddeti. Paylaşılan kancalar: `WasabiHazard.Configure`, `TemariHealth.ConfigureInvulnerability`, `WasabiSettings.navIncludeTerrain` → `LevelNavMesh.AgentProfile.includeTerrain`.
    - Yol ağı Terrain'i atlıyordu; arenada artık dahil (yalnız arena kopyalarında açık). Level01 ve Level02'de de terrain var; onlar eski yolda kalır, regresyon temiz.
    - Editörde menüden açılınca `overrideDifficultyInEditor` yok sayılır.
    - Açık: wasabi nehir yatağına girebiliyor; NavMesh üretimi eşzamanlı (editörde 0,2–0,64 s).
  - **2026-12-23 merge öncesi temizlik (commit `d28e124`, `e02764a`, `0b45551`, `c3b753b`).** Yedek: `../Blender/backups/Unity_SE417_before_merge_cleanup_20261223_125631/`.
    - `BND_088_BambooC` (LOD0 görseli silinmiş, yalnız collider kalmıştı) tamamen kapatıldı; sınır yeniden kurulmadı. Validate: ~85–87° yönünde `Arena_SafetyWall_COL`'a yeni bir açık var.
    - Standart Build Settings'e `SE417_OpenArena` en sona eklendi.
    - Toon Shader karşılaştırma sahnesi ve 16 materyali proje dışına arşivlendi (`../Archive/SE417_ToonShaderComparison_20261223/`); `com.unity.toonshader` paketi kaldırıldı.
  - **2026-12-23 main birleşimi (elle doğrulama bekliyor).** `se417/arena` push edildi ve `main` fast-forward ile `c3b753b`'ye alındı (merge commit yok, force-push yok); yerel ve uzak `main` = `se417/arena` = `c3b753b`. `feature/se417-smart-toppings` (`6428c0a`) yalnız yerelde, birleşime girmedi. Git LFS fsck temiz.
    - Önceki Release build (`D:\Temari_Builds\PreMerge_20261223\Temari_Full_Windows_Release\Temari.exe`, 0 hata, 7 bilinen uyarı) yalnız açılış testinden geçti. Elle oyun testi bir PC performans sorunu yüzünden yarıda kaldı; tam elle doğrulama yapılmadı.
  - **2026-12-23 performans temel değeri ve P1 (kısmi; sonuçlar kabul edildi, elle oyun testi bekliyor).** Optimizasyon öncesi temel değer: `D:\Temari_Builds\PerfBaseline_20261223\BASELINE_REPORT.md`; önce/sonra: `P1_RESULTS.md`. Yedek: `../Blender/backups/Unity_before_p1_quality_20261223_154652/`.
    - `SceneShadowRange` yalnız High ve üstünde uygulanır (`AmbienceSettings.minQualityLevel` = 3; 0 eski davranış). Medium kendi 20 m / 1 kademe sert gölgesini kullanır; High, Very High ve Ultra aynı.
    - Grafik seçeneği Adventure ayarlarında da var (`SettingsView.InstallGraphicsOption`); Adventure ve Challenge tek `temari.quality` tercihini paylaşır. Build'de kayıtlı kalite açılışta uygulanır; kayıt yoksa hiçbir şey yazılmaz. Otomatik GPU seçimi ertelendi.
    - Unity MCP ile doğrulandı: derleme, altı kademede gölge değerleri (Level01 ve arena), dört ayar ekranı, kalıcılık.
    - Build açılışı doğrulandı (`verify_startup\verify.log`): kayıt Medium, build varsayılanı Ultra iken P1 build'i Medium'da açılıyor; eski build Ultra'da kalıyor. Kayıt yokken tercih oluşturulmuyor. PlayerPrefs geri yüklendi.
    - **Bekliyor:** elle oyun testi. **Ertelendi:** otomatik GPU'ya göre kalite seçimi (yalnız VRAM'e göre sınıflandırma yapılmaz).
    - Ölçüm (Intel UHD, pilde, 1280×720, Development build): arena Medium GPU 17–18 → 12,9–13,6 ms, 48–51 → 56–60 FPS. Level01 Medium değişmedi (~52 FPS); GPU'ya değil CPU tarafına bağlı görünüyor (P4/P7'de profillenecek).
  - **2026-12-23 P5 arena NavMesh bake'i (kullanıcı test edildiği haliyle onayladı ve yerelde commit edildi, push yok; elle oyun testi bekliyor).** Rapor: `D:\Temari_Builds\PerfBaseline_20261223\P5_RESULTS.md`; yedek `../Blender/backups/Unity_before_p5_navmesh_bake_20261223_174107/`. Kural: "SE417 işbirliği" › "Arena yol ağı bake'i".
    - `NavMeshBake` + `LevelNavMesh` parmak izi (collider'lar, mesh'ler, etkinlik, terrain yükseklik/delik, ajan ölçüsü, Unity sürümü) ve çalışma anı yedeği. `WasabiSettings.navBake` yalnız arena ayarlarında dolu.
    - Unity MCP ile doğrulandı: bake = çalışma anı ağı (6391 üçgen, aynı geometri), dört zorluk tek bake, 18/18 spawn bağlı, 36 rota aynı, eski bake'te geri dönüş (taşıma, kapatma, mesh, terrain, ajan, sahne, sürüm), Level01/02 ağları aynı.
    - Fix C (kullanıcı onayladı): arenada yol ağı `ChallengeManager.Start` sonunda bir kez kurulur (`WasabiNavigator.EnsureNavMesh`; sonraki Start'lar yeniden kurmaz). Bütün Awake'ler bitmiş, hiçbir Update çalışmamıştır; doğrudan açılış, menü ve Retry aynı ağı görür. Parmak izi gevşetilmedi. Level01/02'de Start aynı yoldan kurar.
    - Standalone A/B (medyan, Fix C, yükleme başına): bake 48/48 yüklemede kullanıldı (menüden 12/12). NavMesh: menüden açılış 334 → 7 ms, Retry 373–375 → 8 ms, soğuk açılış 174 → 26 ms.
    - Ertelenen teknik borç: TD1 (yol ağında 64 toplanabilir deliği) ve TD2 (`WasabiSpawn_00` zemin ışını, bugün oluşmuyor) `CODE_REVIEW_TRACKER.md`'de.
    - Düzeltildi (P5 kaynaklı, yalnız editör): Play Mode'dan çıkışta "Removed 1 instance of leaked navmesh data" uyarısı. `LevelNavMesh` artık Play Mode çıkışında bake'i kaldırıyor (`#if UNITY_EDITOR`, build'e girmez); Unity MCP ile doğrulandı, tracker TD3.
  - **2026-12-23 P6 arena tekrarlanan mesh instancing'i (kullanıcı G1 + G3 olarak onayladı ve yerelde commit edildi, push yok; elle oyun testi bekliyor).** Rapor: `D:\Temari_Builds\PerfBaseline_20261223\P6_RESULTS.md`; yedek `../Blender/backups/Unity_before_p6_instancing_20261223_221225/`. Kural: "SE417 işbirliği" › "Arena tekrarlanan mesh instancing'i".
    - G1 (arena Tripo, 873 renderer) ve G3 (Level01 materyalli bambu/sakura gövdesi, 710 renderer; arenaya özel materyal kopyalarıyla) uygulandı. G2 (sakura kartları, 207 renderer) **bilerek hariç tutuldu** (başarısız bir uygulama değil): mevcut yaprak titreşimini ve Adventure ile paylaşılan `Temari/Foliage` shader'ını korumak için static batching'de kalır.
    - Unity MCP ile doğrulandı: grup bazlı görüntü karşılaştırması (G1 ve G3 aynı), P5 bake geçerli (EŞDEĞER, 18/18, 36 rota aynı), Level01/Level02 dosyaları değişmedi.
    - Standalone (Development, Medium, 1280×720, 3+3 dönüşümlü): Mesh Memory 351 → 234 MB, Gfx 587 → 484 MB, build 666 → 558 MB, batch −9…−23 %, SetPass −8…−21 %; kare süresi ölçülebilir biçimde değişmedi.
    - **Doğrulanmadı:** Blender senkron sandbox testi (bu makinenin senkron ayarı eski v04 çıktısını gösteriyor; yalnız kuru çalıştırma yapıldı: 0 materyal, 0 mesh ataması). Bir sonraki gerçek senkrondan sonra Apply + Validate Repeated Mesh Instancing çalıştırılmalı.
    - **Bekliyor:** elle oyun testi.
    - Açık: boş `Assets/P6Diagnostics_TEMP` klasörü (geçici ölçüm aracından kaldı, commit'e girmedi) Unity'den silinecek.
  - **2026-12-23 P8 öğretici önbelleği (kullanıcı onayladı ve yerelde commit edildi, push yok; elle klavye testi bekliyor).** Rapor: `D:\Temari_Builds\PerfBaseline_20261223\P8_P9_RESULTS.md`; ayrıntı `CODE_REVIEW_TRACKER.md` P8. Yedek `../Blender/backups/Unity_before_p8_tutorial_cache_*`.
    - Yalnız `TutorialDirector.cs`, yalnız Challenge. Tamamlanan ipuçları ve açık/kapalı tercihi önbellekte; `MarkDone` ve `TutorialProgress.Changed` (Enabled, ResetAll) önbelleği günceller. Bitmemiş yakınlık ipucu kalmayınca sahne taramaları atlanır.
    - Unity MCP (yansıma ile çağrılan `Update`/`Notify`, elle değil): `Update` 0,193 → 0,005 ms/kare, kare başına PlayerPrefs okuması 18 → 0. Hedef kartı, F1 Yardım, ipucu sırası, yakınlık ipucu, Off/On, deliver ve sıfırlama/Retry davranışı aynı.
    - **Bekliyor:** elle klavye testi (yeni profilde öğretici, F1 Yardım, deliver ipucu, tam oyun menüsünden Reset Tutorial).
  - **2026-12-23 P9 eski harita ayıklama (kullanıcı onayladı ve yerelde commit edildi, push yok; elle klavye testi bekliyor).** Rapor: `D:\Temari_Builds\PerfBaseline_20261223\P8_P9_RESULTS.md`; ayrıntı `CODE_REVIEW_TRACKER.md` P9. Kural: "Araçlar ve MCP" › "Level01 hattı". Yedek `../Blender/backups/Unity_before_p9_legacy_strip_*`.
    - Yeni `LegacyBuildStrip` (yalnız player build'i) + `Settings/Level01LegacyBuildStrip.asset`: Level01 build kopyasından 595 kapalı eski obje çıkarılır. Kayıtlı sahne bayt bayt aynı; editör, Play Mode ve Build Level değişmedi.
    - Clean Development build, 2+2 dönüşümlü: Level01 Total 452 → 370 MB, Gfx 273 → 222 MB, yüklü mesh 1080 → 570, obje 1466 → 871. Build boyutu 304,2 → 303,9 MB (asset'ler MainMenu ve Level02 ile paylaşılıyor). Level01 → Level02 geçişi biraz yavaşlayabilir.
    - Clean olmayan build önbellekteki eski sahne verisini kullanıp ayıklamayı atlayabilir ("script only build"); ölçüm ve teslim build'leri Clean Build ile alınır.
    - Bot (elle değil): menü → Level01 → Retry → Level02 → menü 0 hata; top zeminde, kalp 5, Nori toplandı, tabak ve tarif var.
    - **Bekliyor:** elle klavye testi (build'de tam Level01 rotası, Level01 → Level02 geçişi).
    - Açık: boş `Assets/P9Diagnostics_TEMP` klasörü (geçici ölçüm aracı) Unity'den silinecek.
  - **2026-12-24 P2 Adventure static batching (MainMenu ve Level02; kullanıcı onayladı ve yerelde commit edildi, push yok; elle klavye testi bekliyor).** Rapor: `D:\Temari_Builds\PerfBaseline_20261223\P2_RESULTS.md`; ayrıntı `CODE_REVIEW_TRACKER.md` P2. Kural: "Araçlar ve MCP" › "Adventure static batching build adımı". Yedek `../Blender/backups/Unity_before_p2_static_batching_20261224_000225/`.
    - Clean Development build, Medium 1280×720: MainMenu batch ~619 → 126, ~6,2 → ~5,2 ms; Level02 batch ~883 → 330, kare süresi gürültü içinde (gerileme yok). Bellek MainMenu −9 MB, Level02 −9 MB (mesh ~−8 MB). Build +2,8 MB. SetPass +2…+11.
    - Görüntü editörde 18 bakışta (Medium, Ultra) aynı; build'de yalnız tekil piksel farkları. Editördeki üçgen düşüşü gölge caster ayıklamasındandır; build'de üçgen sayısı aynı.
    - Bot (elle değil): menü etkileşimleri, Level02 çarpışma/toplama/Retry, sahne geçişleri ve P9 aynı build'de temiz. Kayıtlı sahneler değişmedi.
    - **Bekliyor:** elle klavye testi (ana menü görünümü, Settings, Play → dünya haritası; Level02 rotası: çarpışma, toplama, Wasabi, Retry; menü ↔ level geçişleri). SE417_MainMenu, Level01 ve arena değişmedi.
    - Açık: boş `Assets/P2Diagnostics_TEMP` klasörü (geçici ölçüm aracı) Unity'den silinecek.
  - **2026-12-24 T5 derleme ayrımı ve ilk testler (dört adım da yerelde commit edildi, push yok; elle oyun testi bekliyor).** Ayrıntı `CODE_REVIEW_TRACKER.md` T5, plan `D:\Temari_Builds\PerfBaseline_20261223\T5_INVESTIGATION.md`. Kural: "Teknik esaslar" › "Derlemeler". Yedek `../Blender/backups/Unity_before_t5_asmdef_20261224_021553/`.
    - Adım 1: yalnız yeni `.asmdef`/`.asmref` dosyaları; kod, sahne ve paket değişmedi. Unity MCP: derleme temiz, 117 script GUID'i çözülüyor, dört Validate tamam, dört sahnede Play Mode botu 0 hata ve 0 eksik script; clean Full ve SE417 build 0 hata, açılış testi temiz.
    - Adım 2: 38 EditMode testi (P2, P9, P5 parmak izi, T6 `SetRef`, pirinç atışı); 38/38 geçti. Oyun kodu değişmedi; clean Full build'de yalnız `Temari.Runtime.dll`.
    - Adım 3 (`fb2d9d8`): bölüm kilidi testleri (7); gerçek ilerleme kayıtları değişmedi.
    - Adım 4 (`7819c26`): skor hesabı `Arena/Challenge/ChallengeScoring.cs`'e çıkarıldı (davranış aynı: eski hesapla 316 milyon girdide 0 fark) ve 8 testle korunuyor; 53/53 geçti. Arena botunda 6 toplanabilir ve tam set bonusu beklenen puanları verdi. Yalnız arena kodu değişti.
    - **Bekliyor:** elle oyun testi (Challenge'da skor, bonuslar ve sonuç ekranı).
  - **2026-12-24 T4 kafes adımlarının ayrılması (commit `3af51f4`, push yok; elle oyun testi bekliyor).** Ayrıntı `CODE_REVIEW_TRACKER.md` T4, rapor `D:\Temari_Builds\PerfBaseline_20261223\T2_T4_INVESTIGATION.md` "T4 results". Yedek `../Blender/backups/Unity_before_t4_lattice_split_20261224_032708/`.
    - Yalnız `TemariSoftBodyLattice.cs`: `ApplyLattice` adlandırılmış özel adımlara bölündü (`LatticeFrame`); gövdeler birebir, ayarlar ve P4 tane kodu değişmedi.
    - Unity MCP: eski ve yeni kod 3.282 betikli karede bit düzeyinde aynı (0 fark); süre gürültü içinde. 53/53 test, arena/Level01/Level02 botları (elle değil) 0 hata, NavMesh EŞDEĞER, clean Development build 0 hata.
    - **Bekliyor:** arenada pirinç topunun elle görünüm/his testi.
  - **2026-12-24 T2 ortak tane gruplaması ve kaplama katmanı (T2a commit `ed759b1`, T2b commit `dfa348d`; push yok; elle oyun testi bekliyor).** Ayrıntı `CODE_REVIEW_TRACKER.md` T2, rapor `T2_T4_INVESTIGATION.md` "T2a results". Yedek `../Blender/backups/Unity_before_t2a_grain_groups_20261224_035701/`.
    - Yeni `Player/RiceGrainGroups.cs`; soya, nehir ve yumuşak gövde aynı gruplamayı kullanıyor. Tohumlar ve grup başına değerler bileşenlerde kaldı.
    - Unity MCP: gruplama 10 girdide önce/sonra bit düzeyinde aynı. 60/60 test (7 yeni), botlar (elle değil) 0 hata, dört Validate tamam, clean Development build 0 hata.
    - T2b: yeni `Liquid/RiceCoatingLayer.cs`; soya ve nehir tane kaplamasını (boya, ıslaklık, solma, köşe renkleri, materyal kopyası) paylaşıyor. Temas testleri, damlama, su ızgarası, olaylar ve zamanlama bileşenlerde kaldı. Yedek `../Blender/backups/Unity_before_t2b_coating_layer_20261224_041311/`.
    - Unity MCP (T2b): eski kodla yan yana A/B soya 2.100 / nehir 2.300 karede 0 fark; 75/75 test (15 yeni), botlar (elle değil) 0 hata, dört Validate tamam, clean Development build 0 hata.
    - **Bekliyor:** Level01 kâsesi ve arena nehrinde elle görünüm testi.
  - **2026-12-24 O5 göl ve havuz tespiti (commit `56b96c6`, push yok; elle oyun testi bekliyor).** Ayrıntı `CODE_REVIEW_TRACKER.md` O5, rapor `D:\Temari_Builds\PerfBaseline_20261223\O5_POOLS_INVESTIGATION.md`. Yedek `../Blender/backups/Unity_before_o5_water_batching_20261224_044946/`.
    - Static batching göl ve havuz mesh'lerini okunamaz birleşik mesh'e çeviriyordu; nehir tespiti bu yüzeylerde sınır kutusuna düşüyordu. `SE417_OpenArena`'da yalnız beş su objesinin (`LiquidSurface`) `BatchingStatic` bayrağı kaldırıldı; kod, materyal, transform ve diğer bayraklar aynı.
    - Unity MCP (botlar, elle değil): 5/5 ızgara, su hücrelerinin hepsi tespit ediliyor, kıyıda yanlış tespit 0; draw call farkı gürültü içinde. 75/75 test, dört Validate tamam. Clean build son stabilizasyona kaldı.
    - **Bekliyor:** göl kıyısı ve havuzlarda elle görünüm testi.
  - **2026-12-24 oyuncu değerlendirmesi UX iyileştirmeleri (yerelde altı commit, push yok; elle oyun testi bekliyor).** Commit'ler sırayla: `723eaf4` (Medium varsayılanı), `a3e3937` (Adventure kontrolleri), `7b7491c` (yetenek etiketleri), `0342804` (rekorlar ve sonuç ekranı), `9eeb81d` (Akami kalpleri), `415f361` (tabak işareti). Kaynak: `D:\Temari_Builds\PlayerEval_20261224\CONSOLIDATED_REPORT.md`. Yedek: `../Blender/backups/Unity_before_ux_eval_20261224_154723/` (PlayerPrefs dahil).
    - Yeni oyuncu için Standalone varsayılan kalitesi Medium (`QualitySettings` 5 → 2); kayıtlı `temari.quality` aynen uygulanır.
    - Adventure: Pause → Controls ve Level01'de yalnız ilk girişte "How to Play" kontrol kartı (saat Enter'a kadar durur). `AdventureTutorial` (`GameMenus.prefab`) + `Settings/Tutorial_Adventure.asset`; Challenge'da devre dışı.
    - Challenge: tabak açılınca geçici duyuru yok ("The castle plate is open!" ve "Full set!" banner'ları kaldırıldı); süre halkasının hemen altında kalıcı, yatay kırmızı PLATE OPEN etiketi (Reverie kurdelesi) hafifçe belirir; hedef kartı yönlendirmeyi tutar, fişteki mühür Challenge'da gizli. "Serve" ipucu kaldırıldı, skor kartı hazine sayısını gösterir. Duyuru kartları yazılarına sığar.
    - Challenge tabak işareti (`ChallengePlateMarker`, yalnız tabak açılınca): tabağın üstünde fildişi-altın tabak rozeti ve metre; ekran dışı ya da kameranın arkasındaysa ekran kenarında altın ok (arkası her zaman alt kenarda). Engellerin arkasından görünür, HUD öğelerinden kaçar, pause ve sonuçta gizli. Mini harita, yer okları ya da iz yok; oynanış değişmedi.
    - Kişisel rekor zorluk başına, yalnız kazanılan oyunda (`ChallengeRecords`, anahtar `temari.challenge.best.v1.<Zorluk>`); NEW RECORD göstergesi. Skor formülleri değişmedi.
    - Sonuç ekranı (yalnız Challenge, `ChallengeResultsPanel`; görsel yön onaylandı): sayarak yükselen büyük skor, küçük Best satırı, altın NEW RECORD mührü, servis öncesi skora göre hedef çubuğu, ikonlu puan kalemleri, toplama sayaçları ve ileride tamamlanan suşi için ayrılmış (kapalı) yer. Kaybetme nedeni ve Change Difficulty (Reverie zorluk ekranı; seçim arenayı yeniden başlatır). Adventure sonuç kartı değişmedi.
    - Giriş kartında "Press Enter to begin" daha koyu mürekkeple. HUD: "DASH [Ctrl]" ve "RICE [LMB]" etiketleri.
    - Can göstergesi her yerde (Adventure ve Challenge) Akami Heart dolu/boş sprite'larıyla (`Art/UI/UI_AkamiHeartFull/Empty.png`; `HeartsView.heartFull/heartEmpty`, `HUD.prefab`). Alanlar boşsa eski sakura çiçeği görünür; kalp sayısı ve hasar mantığı aynı. Kullanıcı onayladı; olduğu gibi korunur.
    - Tabak işaretinin konumu kare hızından bağımsız yumuşatılır, ekran içi/kenar ve HUD kaçınma geçişlerinde histerezis var (`ChallengePlateMarker` ayarları); kare başına bellek ayırmaz.
    - Unity MCP: 80/80 test; Level01/Level02/arena Play Mode botları (elle değil) ve ekran görüntüleri temiz; sonuç ekranı 1280×720 ve 1920×1080'de, puan kalemleri toplamı skora eşit, rekor Retry ve Play Mode sonrasında kalıcı. Dünya haritası Play'i Release build'de gerçek fareyle 3/3 çalıştı. Raporlanan "Play tepki vermiyor" bulgusu oyun hatası değil: ekranın sağında her zaman üstte duran Claude masaüstü penceresi tıklamayı yakalıyordu.
  - **2026-12-24 kamera NaN düzeltmesi (commit `ab71150`, push yok).** Yedek: `../Blender/backups/Unity_before_camera_nan_fix_20261224_183649/`.
    - Neden: `TemariCamera` dikey takipte `Mathf.SmoothDamp`'i `Time.deltaTime` ile çağırıyordu. Donuk karede (deltaTime 0) değer hedefle tam eşitse Unity hıza 0/0 = NaN yazar. Sahne Ready/Lost'ta ya da giriş kartı açıkken yüklenince (Retry, menüden açılış) bir sonraki karede kamera yüksekliği NaN oluyor ve tek karede ~4.400 render assertion'ı düşüyordu.
    - Düzeltme yalnız tek satır: donuk karede SmoothDamp çağrılmaz, önceki yükseklik kalır (SmoothDamp'in zaten döndürdüğü değer). Kamera hissi, yumuşatma, kontroller ve pause aynı.
    - Unity MCP (botlar, elle değil): Challenge (menüden açılış, oynanış, pause'da Retry, zafer ve kayıp sonrası Retry, pause'da ana menüye dönüş), Level01 (giriş kartı, pause'da Retry, kayıp sonrası Retry) ve Level02 (giriş kartı donukken yükleme, pause'da Retry): 0 NaN kamera karesi, 0 NaN transform/renderer, 0 assertion/hata. 80/80 test.
    - "PlayerLoop called recursively" hataları normal oynanışta oluşmadı; editör test araçlarından kaynaklandığı düşünülüyor.
  - **2026-12-24 Smart Toppings R1 entegrasyonu (Aşama 0 ve 3; yerel dal `se417/smart-toppings-r1`, push yok; mimari seçimi kullanıcıda).** Ayrıntı `SE417_ARENA.md` "Smart toppings R1 integration", rapor `D:\Temari_Builds\SmartToppings_R1_20261224\STAGE3_RESULTS.md`. Yedek `../Blender/backups/Unity_before_smart_toppings_r1_20261224_184935/`.
    - Geçici feature dalı, tek dal kuralına kullanıcının onayladığı bir istisnadır. Eski `feature/se417-smart-toppings` dalı değişmedi.
    - Varsayılan olarak kapalı: commit edilmiş `Challenge.asset`'te `toppingLayout` boş. Adventure değişmedi (Level01 botu: yarıçap 0,462594). Testler 96/96 geçti.
    - R1 varlıkları (`Assets/Art/Arena/Toppings`, `ToppingR1_Set.asset`) LFS kuralı kararlaştırılana kadar commit edilmez. R1 geometrisi değiştirilmez.
    - **Mimari: D2 + temas sıkıştırması (2026-12-24, kullanıcı onayladı; yerelde commit edildi).** Seyrek kontrol noktaları GPU'da (`Temari/ToppingDeform`). Kaynak geometri değişmedi.
      - Mesh bağları arena açılırken ön ısıtılır (Development build'de ~0,57 s; Retry'da tekrar kurulmaz).
      - Diğer modlar yalnız ölçüm ve geri dönüş içindir. Yeni deformasyon denemesi ya da optimizasyon turu yalnız kritik bir sorun çıkarsa yapılır.
      - Development build (Medium, bot): 15 malzemede soft body adımı A 10,8 / D2 1,65 ms (taban 1,67). D2 bağlanma ve katmanlarda A'ya yakın.
      - Sıkıştırma, ters çevrilmiş topta zemine girişi −210'dan −30 mm'ye indiriyor. Rapor: `D:\Temari_Builds\SmartToppings_R1_20261224\OPTION_D_RESULTS.md`.
    - LFS kuralı eklendi; R1 FBX/PNG'leri LFS'te (`1a77396`, `4708566`).
    - **Uyarlanabilir kompozisyonlar, Aşama 6–15 (2026-12-24; görsel onay bekliyor, yerel commit, push yok).** Ayrıntı `SE417_ARENA.md` "Adaptive compositions", rapor ve görüntüler `D:\Temari_Builds\SmartToppings_R1_20261224\COMPOSITIONS_RESULTS.md`. Yedek `../Blender/backups/Unity_before_r1_compositions_20261224_220221/`.
      - `ToppingR1Layout`: beş bölge, `restsOn` katman eşleri (Shrimp → Avocado, Shiso altta, Ikura/Kinpaku üstte), ortak açısal ölçek (6: 0,78 … 15: 0,59). Kökler yalnız döner, küçülür ya da dışa kalkar; R1 geometrisi değişmedi. Aşama 3 aynı.
      - Unity MCP (botlar, elle değil): 107/107 test, Level01 ve arena skoru (144) aynı, Console temiz. Development build alınmadı.
      - Başlanmadı (kullanıcı kararı): harita toplanabilir yerleşimi, nadirlik, puan.
      - Geçici: `ToppingCompositionCapture` (yalnız editör). `Challenge.asset` ve `ToppingLayout_Arena.asset` içindeki R1 ataması commit edilmez.
    - **R1 malzeme yerleşimi ve pickup görünümü (2026-12-25; yerel commit, push yok; toplu elle oyun testi bekliyor).** Plan: `D:\Temari_Builds\SmartToppings_R1_20261224\Placement_Plan\`. Yedekler `../Blender/backups/Unity_before_r1_*`, `Unity_before_shrimp_restore_*`, `Unity_before_living_shrimp_x4_*`.
      - 51 malzeme pickup'ı (`Arena_Challenge/Ingredients/<Nadirlik>`): 47 kabarcık + 4 canlı karides. Kinpaku L1 Cloud A nerikiri çiçeğinin üstünde (sabit), Maguro dev Kagami'nin tepesinde. Şelale çevresi: Otoro E4 Waterfall Bentendo içinde, Ikura I3 alt şelale havuzunda, Kinpaku L2 alt şelale perdesinin arkasındaki mağarada.
      - SE417'den 37 Sakura Petal, 17 Golden Senbei ve 9 Star Mochi kaldırıldı; yalnız Kin-Temari kaldı. Tek hazine türü kaldığı için tam set bonusu (100) artık kazanılamaz (kod değişmedi).
      - Ham puan: malzeme 2.965 + Kin-Temari 250 = 3.215 (Hard 3.858, Impossible 4.825; puan parça başına yuvarlanır). Hedefler değişmedi.
      - Karides özel, canlı toplanabilirdir: Adventure'ın `Prefabs/Pickups/Pickup_Shrimp` kopyaları, kaçar ve zıplar; kabarcık almaz (`ArenaPickupLook.excludedKeys`). Arenada ×1.5 (kök 1.725), zemine oturtuldu; her birinin `Arena_Challenge/ShrimpZones` altında kendi silindir `LevelZone`'u var. Pirinç kütlesi büyütülmüş modelin görünen yüzüne oturur (`RiceCling.fitEnlargedModel`, varsayılan kapalı, yalnız bu dört kopyada açık; Adventure aynı). Karides kopyalarında da zemin halkası ve ışığı kapalı (sahne override'ı; Adventure prefab'ı açık).
      - Kabarcıklar (yalnız `Pickup_R1_*`): nadirlik renginde parlak kenar, saydam iç (`Temari/PickupBubble`), model hafif emisyonlu ve kabarcığın ~%95'ine sığdırılmış; zemin halkası ve ışığı kapalı (`PickupBeacon.showGroundRing/showLight`, varsayılan açık, Adventure aynı). Ayar `Settings/Arena/ArenaPickupLook.asset`, araç **Temari > SE417 > Toppings > Apply Pickup Glow**. Oyuncu topping'leri ve R1 kaynak materyalleri değişmedi.
      - **Bekleyen elle kontroller:**
        - Bot ulaşamadığı yükseltilmiş pickup'lar: kale mochi zinciri (C2, I1, U2, N1), Bentendo içi O2, buhar sütunu Sh1 (11.3 m), Inn çatısı M2, güney yamaç I2, SkyIsle C'deki Uni (E3), Honden çatısı Unagi (U3), Kagami tepesi Maguro (M3), gökyüzü rotası A→B ve E→Cloud.
        - Dört karidesin kovalanması, yakalanınca 45 puan + R1 Shrimp topping'i ve bölge sınırları (su, yamaç).
        - Kabarcık renkleri ve model parıltısının oyun kamerasında uzaktan okunurluğu; bloom ve soluklaşma.
        - Sonuç ekranı ve HUD'da hazine sayaçlarının (yalnız Kin-Temari) doğru görünmesi.
  - **2026-12-25 düşük riskli render iyileştirmeleri (kullanıcı onayladı ve yerelde commit edildi, push yok; elle oyun testi bekliyor; karides gölgeleri ve LOD bias 2 bilerek korunur).** Yedek `../Blender/backups/Unity_before_shadow_vsync_opt_20261225_033625/`.
    - Kabarcık pickup'ları gölge düşürmez (`ArenaPickupLook.castShadows` = false, Apply Pickup Glow). Canlı karidesler gölgesini korur.
    - Uzak bitki LOD'larında gölge kapalı (689 renderer; bkz. "Arena uzak bitki gölgeleri").
    - VSync kaliteden bağımsız: `GameSettings.VSync` (`temari.vsync`), SE417 ayarlarında "VSync: On / Off (Uncapped)". Seçim yokken kademenin değeri geçerli (eski davranış); editörde kaydedilir ama uygulanmaz. Adventure ekranları değişmedi.
    - LOD bias 1.5 yalnız değerlendirildi (−0,2…−1,3 ms, uzak ağaçlarda erken LOD); Quality ayarları değişmedi. Post-processing, foliage shader ve geometri değişmedi.
    - Ölçüm (editör, Ultra, 1920×1080, aynı kamera, 15 render medyanı): spawn manzarası ~37,7 → 35,5 ms, sakura korusu ~34,5 → 33,8 ms. 121/121 test.
  - **2026-12-25 etkileşimli 3B menü ortamı (görünüm kullanıcı onaylı, değiştirilmez; yerel commit, push yok; elle oyun testi bekliyor).** Yedek `../Blender/backups/Unity_before_menu_playground_20261225/` (eski menüler, prototip sahnesi, kaynak prefab'lar ve tek seferlik bake aracı `Prototype/MenuBakeTemp.cs.txt`).
    - `MainMenu` ve `SE417_MainMenu` aynı `Prefabs/MenuPlayground/MenuEnvironment.prefab`'ı kullanır; canvas'lar ve navigasyon değişmedi. Kod `Assets/Scripts/UI/Playground`, değerler `Settings/MenuPlayground.asset`. Prototip sahnesi projeden kaldırıldı.
    - Mutfak ve Temari'ler birleşik mesh/atlastır (`Art/UI/MenuPlayground`, LFS): kamera ve güneşten görünmeyen üçgenler atılmıştır. Kamera kadrajı, güneş yönü ya da Level01 mutfağı değişirse yeniden bake gerekir.
    - Prefab kökündeki `ArenaEnvironment` (profilsiz) yalnız ortam ışığını kurar; kaldırılırsa oyundan dönünce menü karanlık kalır.
    - Alan derinliği Medium altında kapanır (`depthOfFieldMinQuality`).
    - Unity MCP (bot, elle değil): Challenge pause/kayıp/zafer, Level01/Level02 pause ve SE417 dönüşleri yeni menüye iner; 120/120 test. Build alınmadı.
  - **2026-12-25 Soft Cartoon materyalleri (görünümü kullanıcı onayladı; elle oyun testi bekliyor).** Yedek `../Blender/backups/Unity_before_soft_cartoon_20261225_155431/`.
    - Kapsam: oyuncu pirinci, topping'ler, soya/nehir kaplaması, canlı karides, Wasabi, malzeme pickup'ları, fırlatılan pirinç (`RiceSettings.riceMaterial` → `M_Rice_SoftCartoon`), arena mochi ve lotus platformları, Level01 `GP_Mochi_01/02`. Kin-Temari, süs lotusları, Nerikiri, çevre, kabarcıklar ve menü değişmedi.
    - Shader'lar: `Temari/SoftCartoon`, `Temari/SoftCartoonRiceCoat` (`Art/Shaders`), `Temari/SoftCartoonTopping` (`Art/Arena/Toppings/Shaders`; köşe aşaması `Temari/ToppingDeform` ile birebir aynı kalmalıdır). Shader Lab'a referans yoktur.
    - Değerler `Settings/SoftCartoonLook.asset`'te; **Temari > Materials > Apply Soft Cartoon** materyallere yazar. Paylaşılan materyallerin kopyaları `Art/Materials/SoftCartoon`'dadır, kaynaklar Standard kalır. Build Level mochi'leri yeniden kurarsa **Apply Soft Cartoon To Level01 Mochi** çalıştırılır.
    - Işık bake edilmez: bu shader'lar lightmap okumaz, güneş Realtime kalır.
    - Unity MCP (bot, elle değil): Shader Lab ile piksel piksel aynı; 120/120 test. Editör, Medium: kare süresi, draw call ve SetPass farkı gürültü içinde (hızlanma yok). Build alınmadı.
  - **2026-12-25 batı rıhtımı yol parçaları (kullanıcının elle değişikliği; yerel commit, push yok).** Arenada `RV.MOD-PATH-WOOD.01 West quay.001` ve `.002`, `West quay.003` kopyalarıyla değiştirildi: `West quay.003 (1)` ve `(2)`.
    - `V16_Live_20261221b.json` exclude listesine `.001` ve `.002` eklendi; Apply Blender Edits eskileri geri getirmez. Değişiklik Blender'a çekilince kaldırılır. Blender değişmedi, senkron çalıştırılmadı. Policy git dışındadır; yedek `../Blender/backups/SE417_policy_before_west_quay_20261225/`.
    - Kopyalar `West quay.003`'ün mesh'ini paylaşır: `.003`'ün Blender'daki geometrisi değişip senkronlanırsa kopyalar da değişir.
    - Arena NavMesh yeniden bake edildi (6113 üçgen); Validate EŞDEĞER, 18/18, 36 rota aynı.
  - **2026-12-25 son düzeltmeler: ses, yapraklar, sis, collider (commit `50cb009`, push yok; elle oyun testi bekliyor).** Yedek `../Blender/backups/Unity_before_final_fixes_20261225_181742/`.
    - Menü müziği ve tıklama sesi ortak prefab'lardadır (`Prefabs/UI/MenuMusic`, `UI_ClickPlayer`); iki menü sahnesinde de var. Ses değişikliği prefab'da yapılır. MainMenu müziği Adventure'da pause'da da çalar.
    - Yuvarlanma sesi neredeyse sessiz `roll.wav` yerine `Roll_Loop.wav`, üst düzey 0.35 (geçici, kulakla ayarlanacak).
    - Arena yaprakları: 32 üçgenli `Leaf_Petal_*_Low` mesh'leri (yalnız arena, sahne override'ı) ve 21 çift `_LOD1` yayıcısı kapalı. Yaprak maliyeti Medium'da ~6 → ~0,5 ms (editör). Level01/Level02 mesh'leri aynı.
      - **Temari > Setup Leaves arenada çalıştırılmaz:** aynı adlı ağaçları tek ağaç sayıp bütün haritayı kaplayan yayıcılar kurar.
    - `FX_WaterfallMist` alt şelalenin dibine geri kondu (`SE417_ManualDressing` altında).
    - Görseli olmayan 3 `BambooGrove_31_TrunkCOL*` collider'ı kapatıldı ve senkron policy'sinde exclude edildi. NavMesh yeniden bake edildi (6114 üçgen, EŞDEĞER, 18/18).
    - `.DS_Store` repodan kaldırıldı ve `.gitignore`'a eklendi.
  - **2026-12-25 ses geri bildirimi ve ağaç collider'ları (yerel commit, push yok; değerler geçici, elle dinleme bekliyor).**
    - Aynı malzemenin sonraki toplanışlarında ses yoktu: `GameFeedback` artık `OrderManager.IngredientRepeated`'i de dinler (Adventure'da bu olay oluşmaz).
    - `FeedbackCue.duck` (varsayılan 0): önemli ses çalarken öteki sesler, döngüler ve arena ortamı kısılır. Yalnız arenada toplama seslerinde 0.6; toplama ve mochi sesleri 2D.
    - Suda yuvarlanma sesi susar (`TemariFeedback.RollMuted`), su sesi `riverLoop` olarak çalar; eskiden giriş ve çıkışta 30 s'lik klip tek seferlik çalınıyordu. Yuvarlanma üst düzeyi 0.12.
    - Dokukinoko teması sesi geçici kısar ve boğar (`ArenaHearingMuffle`, değerler `ArenaInteractiveProps` › muffle*); AudioListener.volume değişmez. Bileşen açık kalır, kapatılmaz: AudioListener'daki `OnAudioFilterRead` bileşeni kapatılınca Unity son ses tamponunu tekrarlar (cızırtı).
    - Ağaç gövdeleri: `SakuraFar_25_TrunkCOL` taşınmış ağacına hizalandı (eski yeri N4 Nori yanında görünmez engeldi), `SakuraFar_25 (1)` için collider eklendi, ağacı olmayan `SakuraFar_27_TrunkCOL` kapatıldı, `P3_Weeping_05__CliffTop_COL` hizalandı; policy'de exclude. Kin-Temari ağacın içinden arkasına (67.7, 1.4, −73.8) taşındı. NavMesh yeniden bake edildi.
    - `BambooGrove_30` ve `_31` (gövde collider'larıyla) kullanıcı tarafından bilerek silindi; geri eklenmez, policy'de exclude.
    - Hareket sesleri (yalnız arena, kullanıcı seçti): boost `Boost_Mochi`, dash `Dash_Poyon`, pirinç atışı `Rice_Throw_Onigiri` (kodla sentezlendi, telifsiz). Eski klipler duruyor; Level01 ve Level02 aynı.
  - **2026-12-25 oyuncu efektleri (yalnız arena; değerler geçici, elle oyun testi bekliyor).** `ArenaPlayerVfx`, ayar `Settings/Arena/ArenaPlayerVfx.asset` (`ArenaPlayer.asset › playerVfx`; boşsa kapalı), görseller `Art/Arena/VFX`. Yalnız görünüm.
    - Yere çarpınca pirinç taneleri; Dokukinoko zehrinde düz mor, göz boşlukları saydam kurukafa, duman ve hafif morarma; vuruşta kızarma ve kırmızı kızgınlık işareti (düşmede çıkmaz); toplamada nadirlik renginde yalnız sade yıldız parıltıları (kullanıcı abartısız istedi, halkayı beğenmedi). Aynı olayda iki efekt çıkmaz: arenada eski iniş tozu ve toplama parıltıları kaldırıldı (`ArtKit/Feedback`); toplama sesleri duruyor. Wasabi çarpmasında zehir dumanının yeşili çıkar (`FX_WasabiPuff_Arena`, kurukafasız; kullanıcı seçti).
    - Kullanıcının kopyaladığı `TRV-MOCHI-M_B__Zen2 (1)` ve `(2)` için `_COL` (MochiBounce) eklendi; mochi kopyalanınca `_COL` objesi de kopyalanır ve `visual` alanı yeni görsele bağlanır.
    - Kızarma: Soft Cartoon shader'larında `_DamageTint` (varsayılan 0, görünüm aynı); yalnız property block ile yazılır.
    - `ArenaSession.freeRoam` kapatıldı (2026-12-25): arena editörde doğrudan açılınca da hasar ve süre çalışır. Serbest gezinti için geçici olarak açılır.
  - **2026-12-25 sonuç kartı ortada, pul fotoğrafı (yalnız Challenge; değerler geçici).** Kazanma ve kaybetmede o anın fotoğrafı kartın solunda posta pulu olarak çıkar (`ResultPhotoStamp`, ayar `Settings/Arena/ResultPhoto.asset`, bağlantı `Challenge.asset › resultPhoto`; boşsa kapalı). Fotoğrafı oyun kamerası bir karede çeker; diske yazılmaz.
  - **2026-12-25 malzeme fişi (kullanıcı kararı; yalnız Challenge; değerler geçici).** Sol üstte hedef kartı yerine toplanan malzemelerin ikon ve adetle göründüğü "YOUR SUSHI" fişi var (`IngredientTicketView`, ayar `Settings/Arena/IngredientTicket.asset`, bağlantı `Challenge.asset › ingredientTicket`). İlk malzemeyle iner, eksikleri göstermez; tabak açılınca altına teslim yazısı gelir. Tarif isteyen preset'te ya da alan boşken fiş yoktur, hedef kartı çalışır (`score` metni bilerek boş).
  - **Bekleyen hareket ayarları** (yalnız simüle girdiyle doğrulandı; değerler kullanıcının elle oyun testinden sonra ve isteğiyle değişir; liste `SE417_ARENA.md` "Steps" 4):
    - arcade zemin kontrolü,
    - zıplama yayı, çift zıplama ve hava dash zamanlaması,
    - mochi zincirleri, kicker'lar ve çubuk savurması,
    - kamera hissi,
    - yeni yeteneklerle rotalar.
  - **2026-12-16 Git akışı:** kişisel dallar kaldırıldı; iki geliştirici de doğrudan `se417/arena`'da çalışıyor (bkz. "SE417 işbirliği").

- **Git (2026-12-12):** Önceki tüm Level01 çalışması (Faz 8 makisu tezgâhı, yumuşak top, pirinç topu fiziği, v11 entegrasyonu) checkpoint commit `42ad275` ile, hareketli senbei `23546ac` ile `origin/main`'de. İki commit'teki Claude co-author satırı kullanıcı onayıyla kaldırıldı (içerik, yazar ve tarih aynı; force-with-lease). Eski haller yalnız yerel `backup/before-trailer-removal` dalında (`d202e6f`), GitHub'a gönderilmedi.
- **Senbei + Sakura Terrace + Seiro bölümü:** Faz 10 v8'in üzerine kullanıcının elle yaptığı düzenlemeler eklendi.
  - Eski yerleşim kararları (Faz 9, Faz 10 v1–v8 ölçüleri, eski sepet tablosu) bu düzenlemelerle **geçersizdir**.
  - 2026-12-11 13:40'ta export edildi ve Unity'ye işlendi (aşağıda "Unity entegrasyonu").
- **Kayıtlı sahnede elle yapılan önemli değişiklikler** (v8 betiğinin ürettiği hale göre; korunur):
  - `ART_Terrace_Pavilion`: taşındı (37.93, −9.79, 13.6), z'de 25.6° döndürüldü, 1.273 ölçeklendi, geometrisi değişti (kuzeye y 5.07'ye kadar uzanıyor).
  - `ART_Terrace_Torii` x 43.65. `ART_Sakura_Hero_Wood` ve `_Cards` (+0.14, −0.10, +0.04) kaydırıldı.
  - High Shelf çevresi:
    - `GP_HighShelf.001/.002`, `GP_MochiStand_01.001` ve `KIT_Guard_Dansu_East.001` eklendi.
    - `GP_Geta` ve `KIT_Guard_HighShelf_East` silindi.
    - `HZ_Chop_C2` y −0.19'a; `GP_AvocadoDish`, `GP_Mochi_01/02`, `GP_MochiStand_01` (ölçekli) ve `KIT_Wagashi_Set` kuzeye taşındı.
    - `GP_Taikobashi` y ölçeği 1.344.
    - `SPAWN_Checkpoint_02` taşınıp döndürüldü.
  - Geometrisi düzenlenenler: `GP_SakuraTerrace`, `GP_SeiroDeck`, `GP_MainCounter_Bowl`, `GP_RafterTray`, `KIT_Guard_PrepTable_C1A/B`, `ART_Cat`.
- **Collider senkronu (2026-12-11, kayıtlı sahneye işlendi, 00:50):** yedek `Temari_Kitchen_before_colsync_20261211_004212.blend`.
  - Taşınan görsellerin `_COL`'leri yeni yerlerine alındı: mochi, stand, taikobashi, wagashi.
  - `GP_SakuraTerrace_COL` içindeki köşk ve torii parçaları güncellendi; köşk çitine collider eklendi.
  - 22 sakura dal hull'u yeniden üretildi.
  - `GP_SeiroDeck_COL`'ün düz bölgesi görselle eşitlendi (7.78).
  - Kâse, tepsi, tansu ve C1A/B korkuluk collider'ları yeni geometriye uyduruldu.
  - `.001/.002` objeler kalıcı adlar ve `_COL` aldı. Eşleme `../Blender/sync/Level01_Kitchen_name_map.json` dosyasında; eski adlar `temari_renamed_from` property'sinde. Mevcut adlar değişmedi.
  - Export denetimi: tüm objeler bir modülde, noktalı ad yok.
- **v9, 2026-12-11 13:12 (kullanıcı kaydetti):** temizlik, köşk rampası, köşkü taşıyan dal ve deck kenarları/sepet A dolgusu üzerine **kullanıcının son elle düzenlemeleri.** Bunlar önceki tüm talimatların yerine geçer.
  - `GP_SeiroDeck` geometrisi, köşkü taşıyan dal (`ART_Sakura_Hero_Wood` içinde; köşk zeminine bilerek değer) ve `GP_MainCounter_Bowl` olduğu gibi korunur. Bowl'a hiç dokunulmaz; mevcut hali kalır.
  - Bu ayarlardan sonra yalnız UV düzeltmesi yapıldı (v9'a 13:21'de kaydedildi; yedek `Temari_Kitchen_v9_user_1312_before_uvfix_20261211_131313.blend`). Deck'in düz bölümü, kenarları ve dolgusu (KM_TerracePlanks) dünya kutu projeksiyonu 0.5 ile, 22 KM_DarkWood yüzü 0.481 ile. Dalda UV'si çökmüş 28 yüz (eklenen budak ve taban kapağı) kutu 0.455 ile.
- **Ağlayan sakura yaprakları (v9'a 13:30'da kaydedildi; yedek `Temari_Kitchen_v9_before_weeping_foliage_20261211_132518.blend`):** Hero kart formatına geçti.
  - `ART_Sakura_Weeping_Cards` (1893 kart, AM_SakuraCards) ve `_Shell` (AM_SakuraShell, yalnız tepe tacında) `ART_Foliage`'da. Wind R = gövdeden uzaklık + sarkma, G = tel başına faz, B = AO.
  - Eski çiçek ve shell yüzleri `ART_Sakura_Weeping_Blossom` olarak `ART_Legacy_Foliage`'a taşındı (export dışı). `ART_Sakura_Weeping`'te yalnız gövde ve dallar kaldı; bunlar değişmedi.
- **Unity entegrasyonu (2026-12-11 13:40–13:45):** Unity sahnesi kaydedildi. Yedekler:
  - Blender: `Temari_Kitchen_v9_saved_before_unity_integration_20261211_133603.blend`.
  - Unity (sahne, FBX, Textures, Materials/Blender, ayarlar): `Unity_Level01_before_integration_20261211_133603/`.
  - Export Scene Edits: 0 fark.
  - `GP_SeiroDeck_COL`: eksik parçalara 26 dışbükey hull eklendi (2 fener direği, 6 ayak, taş tabanlar). Rampa yüzeyi değişmedi; dış kenarda 0.1–0.25 m yüksek kalıyor.
  - Hero dal hull'ları güncel dalı zaten kapsıyor (≤ 5 cm), değişmedi.
  - Collider değişikliği ve export'un UV'ye işlediği mapping, kullanıcı onayıyla v9'a kaydedildi (13:45). Kopya: `Temari_Kitchen_v9_after_deck_colsync_export_20261211_134317.blend`.
  - Build Level: 20 obje taşındı, `Level01_Kitchen_Cat` korundu, `GP_Geta` ve `KIT_Guard_HighShelf_East` kalktı, `Checkpoint_02` yeni işarete taşındı. Yeni materyal: `AM_Blossom_B`.
  - Referanssız eski tek parça `Level01_Kitchen.fbx` (+ `.meta`) kullanıcı onayıyla Geri Dönüşüm Kutusu'na taşındı; kopyası Unity yedeğinde.
  - Setup Leaves: `FallingLeaves_ART_Sakura_Weeping` eklendi. İki sakura da `AM_SakuraCards`/`AM_SakuraShell` (Temari/Foliage) kullanıyor.
  - Denetim: eksik script, materyal ya da mesh yok. Console'da yalnız bowl'un kendini kesen poligon uyarısı var (bowl'a dokunulmaz).
- **Steam Backdrop açıldı (v9'a 14:22'de kaydedildi; yedek `Temari_Kitchen_v9_before_steam_backdrop_20261211_141624.blend`). 14:25'te export edildi, Build Level çalıştı ve Unity sahnesi kaydedildi (Unity yedeği `Unity_Level01_before_backdrop_*`).**
  - Export, `KIT_SteamBackdrop_COL`'a UV ekledi; bu yalnız canlı oturumda, v9'a kaydedilmedi.
  - `KIT_SteamBackdrop`: 7.26 m kirişinin üstü değişmedi. Sıva panel kirişin üstünde başlıyor.
  - Sürekli taş taban yerine üç taş ayak var. Zemine inen direkler yalnız ocaklar arasında (x 32.9, 36.8) ve doğu ucunda (42.6). Ateş ağızlarının önündeki dört direk kirişte bitiyor.
  - Batı çıkmasını bir dirsek payandası taşıyor.
  - `KIT_SteamBackdrop_COL`: üst duvar kutusu (7.26–11.2) ile direk ve taş ayak kutuları. Zemindeki top artık backdrop ile ocak arasındaki boşluğa girebilir.
- **Yumuşak pirinç topu (2026-12-11):** `TemariSoftBody` + `SoftBodySettings` (`Assets/Settings/SoftBodySettings.asset`). Yalnız görsel; yemek modeli ve malzeme köşeleri her karede deforme edilir. Yalnız Level01'deki Temari'ye eklendi; diğer levellerde bileşen eklenip asset atanır.
  - `ShrimpTemari.fbx` Read/Write açıldı (gerekli). Yedek: `../Blender/backups/Unity_before_softbody_*`.
  - Bot ölçümü: yerde %4 yassılma, 5 m/s %3.7 / 8 m/s %5.7 uzama, 3 m düşüşte %18 ezilme, salınımsız ~0.3 s'de toparlanma. Editörde ~0.8 ms/kare.
- **Pirinç topu fiziği (2026-12-11, test yarım):** `RiceBallPhysicsSettings` (`Assets/Settings/RiceBallPhysics.asset`) + `TemariRice.physicMaterial`. `TemariController.riceBall` alanı yalnız Level01'de atandı. Boşsa ya da `enabled` kapalıysa orijinal davranış geri gelir. `SteamVent.AnyPlayerInside` eklendi (buharda tutunma kapalı). Yedek: `../Blender/backups/Unity_before_ricephysics_*`.
  - Botla test edildi (tutunma düzde de açıkken): senbei 5/8 m/s ve zıplamalı, buhar A→B→C→kapı, deck 5 m/s orijinalle aynı. Deck 8 m/s tepede havada kalma 0.91 → ~0.65 s.
  - Basamağa 8 m/s çarpmada fırlama 3.0 → 3.6 m/s'ye çıktı. Düzeltildi: tutunma yalnız top yüzeyden ayrılırken uygulanıyor. **Düzeltme test edilmedi;** Unity test sırasında kapandı. Mochi ve dash da ayrıca test edilmedi.
- **v10 (2026-12-12 19:40, export edilmedi):** Kullanıcı v9'da terası, köşkü, toriiyi, hero sakurayı, `KIT_Ground_Garden` ve `GP_SeiroDeck`'i +3.862 m x'e taşıdı. Ayrıca gölet, tsukubai ve senbei'leri düzenledi; `GP_Senbei_01/04` silindi, `GP_Senbei_02.001` eklendi. Bunlar korunur.
  - `GP_SeiroDeck` düz bölümü ocağa kadar uzatıldı. x 46.55'in batısı −3.862 kaydırıldı, aradaki yüzler uzatıldı. Batı ucu x 40.85'te sepet A'yı sarıyor. Kıvrımlı iniş değişmedi. UV'ler dünyaya sabit (0.5).
  - `GP_SeiroDeck_COL`: deck'le senkronlandı. Düz bölgede fark ≤ 8 mm.
    - Görselsiz 11 hull silindi: eski batı ayak çifti ve 2 fener direği.
    - Batı uçta kenar collider'larının 8.63'e çıkan uçları 7.98'e indirildi.
    - Deck yüzeyi boyunca görünmez engel taraması temiz.
  - Yedekler: `Temari_Kitchen_v9_before_deck_extend_20261212_192704.blend`, `Temari_Kitchen_v9_deck_extended_before_orphan_hulls_20261212_193525.blend`.
- **v11 (2026-12-12):** v10'daki eski collider'lar güncel görsele senkronlandı. Görsel geometriye ve deck'e dokunulmadı. Yedek: `Temari_Kitchen_v10_before_colsync_20261212_194324.blend`.
  - Transform senkronu: `GP_SakuraTerrace_COL`, `ART_Sakura_Hero_Wood_B00–B22_COL`, `DEC_Tsukubai_Basin_COL`, `GP_Senbei_02/03/05_COL`, `GP_SenbeiSaibashi_COL` ve `GP_KoshiLanding_COL` (180° dönmüştü), görselin taşınma/dönme/ölçek farkıyla taşındı. Pivot görselle aynı kalır (kırılan senbei için).
  - `GP_Senbei_02.001_COL` eklendi (02'nin kopyası). Görseli silinen `GP_Senbei_01/04_COL`, `GP_Geta_COL` ve `KIT_Guard_HighShelf_East_COL` silindi.
  - `GP_SakuraTerrace_COL`: köşk çitinin taşınmadan kalan eski hull'u (0.8 m boşlukta görünmez duvar) yeni çit hull'uyla değiştirildi; teras çitinin batıda görselsiz kalan ucu kırpıldı; 8 teras ayağına hull eklendi.
  - `GP_KoshiLanding_COL`: dönmeyle engawa üstüne gelen 2 direk ve 2 taş tabana hull eklendi.
  - `SPAWN_Checkpoint_06` terasla birlikte +3.862 x'e taşındı (47.86, −4.5); önceki yerinde ayak hull'una 0.27 m'deydi.
  - Doğrulama: COL köşelerinin görsele uzaklığı hero/tsukubai/saibashi ≈ 0, teras ≤ 0.10, koshi ≤ 0.03, senbei ≤ 0.17 (tasarım gereği, baseline'la aynı). Teras ve deck boyunca top yüksekliği taraması temiz; kalan küçük farklar kapsam dışı eski objelerde (`GP_Seiro_A_COL` 0.51, bonsai 0.32, `GP_WasabiSign_COL` 0.31).
- **v11 Unity entegrasyonu (2026-12-12 20:00–20:10, Unity sahnesi kaydedildi):**
  - `GP_Senbei_02.001` → `GP_Senbei_07` (+ `_COL`; eski ad `temari_renamed_from`'da, `name_map.json` güncellendi). 01/04 adları silinmiş kraker oldukları için kullanılmadı. Senbei sayısı ve yerleşimi değişmedi.
  - `GP_Seiro_A_COL` incelendi, değiştirilmedi: görsel sepet açık (taban 7.3), collider ağızda (8.3) kapaklı. Kapak buhar tabanıyla aynı seviyede; kaldırılırsa top sepete düşüp buhara giremez.
  - v10 ↔ v11 görsel karşılaştırması: 568 görsel obje; mesh, UV, materyal ve transform aynı. Yalnız yeniden adlandırma ve `SPAWN_Checkpoint_06` farklı.
  - Hedefli export: Architecture, Gameplay, Nature, Markers, Collision, Foliage. Counters, Props, Decor, Cat ve SenbeiKit değişmediği için export edilmedi. Ardından Build Level (2 yeni, 5 taşındı, 1 eski obje kaldırıldı, 4 kırılan senbei, 7 checkpoint).
  - Senbei 02/03/05'in parça tutucuları eski kurulumdan orijinde kalmıştı; parçalar 10–19 m ötede beliriyordu. Tutucular senbei'lerin altına taşındı (Undo'lu sahne düzenlemesi).
  - Oyunda test edildi (Unity MCP, play mode): 4 senbei kırıldı, parçalar ≤ 0.5 m içinde çıktı ve hepsi yeniden oluştu. Checkpoint_06 respawn noktası oldu, top teras collider'ı üstünde durdu. Koshi direk collider'ları görselin yerinde. Console'da hata yok.
  - Yalnız statik doğrulandı: diğer collider senkronları, markerlar, Level02 (değişmedi), ayar/materyal/doku asset'leri (yedekle aynı).
  - Unity override'ları Blender'a döndürüldü (kullanıcı onayıyla, 2026-12-12). Kullanıcı 2026-12-11 15:04'te Unity'de `GP_Senbei_02/03`, `GP_SenbeiSaibashi` ve `GP_KoshiLanding`'i (+ `_COL`'leri) elle taşımıştı. Bu 8 objenin transform override'ları Reset Selected To Blender ile kaldırıldı; bileşenleri (BreakableSenbei vb.) korundu. 02 ve 03'ün parça tutucuları yeni yerlerine taşındı. Oyunda test edildi: 4 senbei kırılıp yeniden oluştu, top saibashi ve koshi üstünde durdu, Console temiz. Eski override değerleri `../Blender/sync/Level01_Kitchen_unity_edits.json` (20:03) ve yedek sahnede (`Unity_Level01_before_v11_sync_20261212_200322/Scenes/`).
  - Yedekler: Blender `Temari_Kitchen_v11_before_unity_finalize_20261212_200014.blend`, Unity `Unity_Level01_before_v11_sync_20261212_200322/`.
- **Hareketli senbei (2026-12-12):** `SenbeiMotion` (Props) dört senbei'yi geçiş yönüne dik (Unity z) sinüsle kaydırır; `BreakableSenbei` görseli, parçaları ve kırıntıları kaymaya göre taşır. Top, `IMovingGround` üzerinden `TemariController`'da konumla taşınır (hıza dokunulmaz, itme yok). Collider kinematik Rigidbody ile ışınlanır.
  - Inspector değerleri (rota sırası 02 → 03 → 07 → 05; genlik m / periyot s / faz / kırılma s): 0.5/3.4/0/0.8, 0.65/3.0/0.4/0.7, 0.8/2.7/0.75/0.6, 0.45/3.2/0.2/0.7. 05 torii kapısına geçiş için bilerek sakin.
  - `GP_SenbeiSaibashi` (+ `_COL`) kullanıcının isteğiyle sahnede kapalı (o an Unity ve Blender'da açıktı). Altında güvenlik ağı yok; düşen top respawn olur.
  - Oyunda test edildi (Unity MCP): düz, öne nişansız ve havada yönsüz 32 atlayıştan 30'u hedefe indi (2 ıska: 07'ye en kötü fazda). Teras geçişi 8/8. Top 3 s boyunca platformda 0 mm kaydı, ek hız 0. Dört senbei hareket halinde kırıldı (parçalar kaymış merkezden ≤ 0.48 m) ve kaldığı fazdan devam ederek yeniden oluştu. Console temiz.
  - Test edilmedi: gerçek klavye girdisiyle oyun, Level02 (değişmedi).
- **Faz 1 — Oyuncu fiziği (tamamlandı; 2026-12-13 manuel oyun testiyle onaylandı, ayarlar korunur):** Yalnız Level01: `RiceBallPhysics.asset`'e hızlanma (oyun testi sonrası 0.85 / falloff 0.25), dash çıkışı ve havada momentum alanları eklendi; `PropSettings`'te mochi 3/4/0.85 → 2.2/3/0.65. `TemariSettings` ve Level02 değişmedi. Orijinal değerler ve yedek `LEVEL01_ROADMAP.md`'de. `TemariInput.Simulated` yalnız editörde bot testleri içindir. Ölçek/kamera için yalnız öneri yapıldı, hiçbir şey yeniden boyutlandırılmadı.
- **Faz 2 — Mochi (2026-12-13, kullanıcı onayıyla v11’e 05:09’da kaydedildi; Unity’ye export edilmedi):** `GP_Mochi_01/02` yeni yumuşak, hafif yamuk mesh (bbox 2.2×2.2×0.9 aynı) ve `_COL`’leri görselden sadeleştirildi (fark ≤ 1.6 cm; zıplama yüzeyi eski COL’a göre ≤ 4.6 cm). `KIT_Wagashi_Set` içindeki 11 mochi yeniden üretildi; yeşiller `AM_Negi` yerine yeni `KM_MochiYomogi` kullanıyor. `KM_Mochi`/`KM_MochiSakura`: yeni un dokuları (`T_MochiPowder*`, `T_MochiSakuraPowder`, `T_MochiYomogiPowder`, `_Rough`, `_Normal`; `../Blender/textures/custom`). Yedek: `Temari_Kitchen_v11_before_phase2_mochi_20261213_041441.blend`.
  - **Mochi tamamlandı (Blender, 2026-12-13 onaylandı; `_v12.blend` olarak kaydedildi, v11 yedek):** dokular `T_MochiStarch_White/Sakura/Yomogi`, `_Normal`, `_Rough`, `_MetallicSmoothness` (Unity Standard: R 0, A smoothness) ile değiştirildi. `KIT_Wagashi_Set` içine tabak ve tepsi üstüne 18 un izi eklendi (`KM_FlourDust`, `T_FlourDust`, alfa; 3 mm yukarıda, collider yok). Geometri, boyut ve collider değişmedi. Yedek: `Temari_Kitchen_v11_before_mochi_material_refine_20261213_053427.blend`.
  - **Unity entegrasyonu (2026-12-14 03:36, Unity sahnesi kaydedildi):** v13'ten 03:09 export'u (Foliage, Gameplay, Props) + Build Level. `KitchenSetupTool` mochi/un kurallarını `TemariMochiPreset_v1` etiketiyle bir kez uygular (`MochiStarch`, `FlourDust`, doku import ayarları). Un izleri `KIT_Wagashi_Set`'in alt mesh'i olduğundan gölgesi materyalde kapalı (ShadowCaster pass); Fade olduğu için gölge de almaz. Yedek: `../Blender/backups/Unity_Level01_before_phase2_mochi_20261214_033520/`.
    - Build Level ayrıca senbei 02/03/05 ve parça tutucularını yeni FBX'e göre ≤ 0.1 m kaydırdı; `M_Wasabi_Kitchen.mat` (Characters FBX'i) çıkarıldı. `GP_SenbeiSaibashi` Unity override'ı (kapalı) korundu.
    - Doğrulandı (Unity MCP): 4 materyal doğru doku/keyword/mod, Console temiz, kamera görüntüsü. Mochi bot testi 6/6 sekti (2.13 / 2.92 m). Senbei atlayışları bot testinde başarısız oldu (botun atlayışı hatalıydı); kullanıcı elle test edecek, fizik ve senbei değiştirilmedi.
- **Faz 2 tamamlandı (2026-12-14).** Wasabi Unity entegrasyonu (Level01 sahnesi kaydedildi, Build Level yok):
  - `Hazard_Wasabi_Kitchen.prefab` (`Hazard_Wasabi` variant'ı), ölçek 5 (≈ 1.49 × 1.28 m), SphereCollider r 0.62, `WasabiSettings_Kitchen.asset` (navAgentHeight 1.3). Ayrıntılar ve test sonuçları `LEVEL01_ROADMAP.md` Faz 2'de. `Hazard_Wasabi`, `WasabiSettings` ve Level02 değişmedi.
  - **UV eşlemesi (FBX'te doğrulandı):** `UV_Wasabi` = TEXCOORD0, `UV_Face` = TEXCOORD1, `UV_Tripo` = TEXCOORD2. `M_Wasabi_Kitchen.mat` Standard shader ile TEXCOORD0'ı okur.
  - Sahnedeki `Wasabi` adı korunur. Build Level onu yalnız `SPAWN_Wasabi`'ye taşır ve `ZoneConstraint`'ini kurar, prefab'ı değiştirmez. Eski **Temari > Apply Blender Visuals** Level01'de çalıştırılmaz (`Hazard_Wasabi`'yi sahnedeki objeden yeniden yazar).
  - `Assets/Art/Shaders/TemariCharacterUV1.shader` kullanılmıyor; kullanıcı silecek.
  - Faz 8 yüz varlıkları yalnız `Wasabi.blend` ve `../Blender/textures/custom/Wasabi` içinde kalır. Yedek: `../Blender/backups/Unity_Level01_before_wasabi_kitchen_20261214_045330/`.
- **Faz 3 tamamlandı (2026-12-14):** Level01'in ışığı, gökyüzü, post-processing ve materyalleri yenilendi; ayrıntı ve değerler `LEVEL01_ROADMAP.md` Faz 3'te. Level01 sahnesi kaydedildi; Build Level çalıştırılmadı. Level02 ve MainMenu bu asset'leri kullanmaz.
  - **Sanat yönü (korunur):** sıcak, cozy gün batımı / altın saat.
    - Gökyüzü şeftali, pembe ve lavanta tonlarında, yumuşak bulutlu.
    - Güneş alçak (20°) ve altın renkli; gölgeler uzun ve yumuşak. Ortam ışığı serin, sıcak güneşi dengeler.
    - Fener ve pencere ışığı belirgin; uzak tepeler yemyeşil.
    - Sıcaklığı color grading değil, ışık verir: turuncu filtre, ağır sis, ezik gölge ve aşırı pozlama yok.
  - **Yeni asset'ler:** gökyüzü shader'ı `Temari/StylizedSky` (`Assets/Art/Shaders/TemariStylizedSky.shader`) ve materyali `M_Sky_Level01.mat` (`Assets/Art/Materials/Environment`).
  - **Değişen asset'ler:**
    - `Kitchen_PostProcess.asset`.
    - `Materials/Blender` altındaki materyaller: `KM_GardenGrass` ile uzak tepeler yeşil, shoji ve fener ışığı arttı, ahşap/seramik parlaklığı ayarlandı, yiyecek renkleri canlandı.
    - Build Level bu değerleri ezmez: ortam ayarlarını ledger, materyalleri `TemariKitchenPreset_v4` etiketi korur.
  - **Çözülmemiş sorun:** `manage_camera` ile sabit konumdan alınan görüntülerde (Edit ve Play Mode) hero sakura tacı bembeyaz çıkıyor. Oyun kamerasında pembe ve doğru görünüyor; eski ışık ayarlarıyla da beyaz kaldığı için Faz 3'ten kaynaklanmıyor. Nedeni bulunmadı; yaprakları yalnız oyun kamerasında değerlendir.
  - **Yedekler** (`../Blender/backups/` altında):
    - `Unity_Level01_before_phase3_lighting_20261214_051034/`
    - `Unity_Level01_before_golden_hour_*`
    - `Unity_Level01_before_phase3_materials_*`
- **Faz 4 tamamlandı (2026-12-14):** etkileşimli soya sosu. Ayrıntılar `LEVEL01_ROADMAP.md` Faz 4'te; değerler `SoySauceSettings.asset`'te. Level01 sahnesi kaydedildi; Build Level çalıştırılmadı.
  - **Görünüm korunur:** sakin, parlak yüzey ve topun sürdüğü geniş dalgalar (okyanus gibi küçük dalga yok). Kullanıcı görünümü onayladı.
  - **Dalış yalnız görseldir.** Kasenin collider kapağı (10.23) korunur: görsel ~7 cm batar, fizik değişmez. Bu kapak yüzünden tezgâhtan 8 m/s ile gelen top kaseyi aşıyor; bu eski bir durum.
  - **Sıçrama ve damla:** GPU instancing ile çizilir.
  - **Pirinç kaplaması:** tane tane boyanır ve geçicidir (`coatingSeconds` 10 s, tane başına gecikmeli solma, yeniden dalışta tazelenir). Kaplama bileşeni topa oyun sırasında eklenir.
  - Yedek: `../Blender/backups/Unity_Level01_before_phase4_soy_20261214_184922/`.
- **Açık noktalar:**
  - Hero sakura gövdesinin zemin kısmında (≈ 43.2, −6.1, z < 5.5) collider yok; düşme bölgesinde olduğu için oynanışı etkilemiyor. Eski durum.
  - `Pieces_Senbei_01/04/06` (+ Crumbs) tutucuları sahnede artık senbei'si olmadan duruyor; parçaları kapalı, görünmez. Silinmedi.
  - `Level01_Kitchen_Cat` modülü kediyi dünya merkezinde ikinci kez gösteriyor (entegrasyondan önce de vardı). Asıl kedi Props içinde.
  - `GP_Hashioki_C1_COL` görselinden farklı modülde. Bu eski bir durum.
  - Foliage export'unda bahçe azalealarında materyal-slot uyarıları var.
- **Fizik test edilmedi** (Unity MCP artık bağlı, bot testi yapılmadı):
  - kraker atlayışları,
  - deck inişi (v8: %51 ortalama, tepede kopma riski),
  - A'ya iniş,
  - C → kapı drift'i,
  - kestirmeler.
- **Yedekler** `../Blender/backups/` altında (en yenisi `Temari_Kitchen_v11_saved_before_git_push_20261212_204211.blend`, Unity: `Unity_Level01_before_v11_sync_20261212_200322/`). Kurtarma kaynakları masaüstündeki `Temari_Kitchen_45868_autosave*.blend` dosyaları; bunlar silinmez.
  - **2026-12-25 Challenge dengesi ve UX düzeltmeleri (kullanıcı değerleri onayladı; yerel commit, push yok; elle oyun testi bekliyor).** Ayrıntı `SE417_ARENA.md` "Challenge balance audit and UX fixes". Yedek `../Blender/backups/Unity_before_challenge_ux_balance_20261225_042642/`.
    - Hedefler 600 / 1000 / 1400 / 1800 (Easy → Impossible). Süre, kalp, çarpan ve bonuslar aynı. Impossible koruma süresi 1,5 s.
    - Canlı karides Rare (75). Challenge'dan tam set bonusu kaldırıldı; Adventure değişmedi. Ham puan 3.335.
    - Eski Treasures/Rare/Types sayaçları kaldırıldı; sonuç kartı sağda, süslenmiş Temari görünür. Metinler malzeme/suşi; pickup bildirimi ve tuş etiketleri netleşti.
    - Doğrulama yalnız editörde (testler ve doğrudan çağrılarla ekran görüntüleri). Rota tahmini model hesabıdır (±%30), insan oyunu değildir.
