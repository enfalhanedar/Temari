# Code review remediation tracker

Source: "Temari kod inceleme raporu", 22 Aralık 2026, Mehmet Kaan İldiz. Reviewed commit: `5cd2cb2`.
The report covers 198 C# files, the scenes and the project settings. Findings came from reading the files only: no Unity compile, playtest or profiling was done for the report.

IDs, descriptions, recommended fixes and evidence levels are copied from the report in its original Turkish. The Status, Session and Notes columns are ours.

**Evidence levels** (from the report)
- **Koddan doğrulandı** (18): the problem is clearly visible in the code or a settings file.
- **Unity'de doğrulanmalı** (6): the problem is likely, but depends on execution order, the scene or a measurement.

**Status values:** `open` · `in progress` · `fixed (awaiting approval)` · `partially resolved` · `deferred` · `verified` (manual test only) · `won't fix`

## Recommended implementation order (from the report)

1. O1, O2 ve O3'ü birlikte düzelt; mochi, pause ve respawn'ı elle dene.
2. T1'i düzelt; o zamana kadar Setup Main Menu'yü çalıştırma.
3. O4, O5 ve O9'u düzelt.
4. O6, O7 ve O8'i Unity'de doğrula, görülürse düzelt.
5. Build'de başlangıç profili al: kare süresi, yükleme süresi ve bellek.
6. P1'i düzelt; tümleşik GPU'da en geniş etkiyi bu yapar.
7. P5, P6, P8 ve P9'u düzelt.
8. P2, P3, P4 ve P7'yi tek tek uygula, her birinden sonra yeniden ölç.
9. T3 ve T6'yı düzelt, ardından T5 ile testleri kur.
10. T2 ve T4'ü testler hazır olduktan sonra yap.

## Oynanış ve doğruluk (gameplay and correctness)

| ID | Order | Sorun, etkisi ve yeri | Düzeltme | Kanıt | Status | Session | Notes |
|---|---|---|---|---|---|---|---|
| O1 | 1 | Temas anına yakın Space'e basılınca mochi zıplaması iptal oluyor. Level01'de top 2,2–3 m yerine yaklaşık 1 m yükseliyor. `TemariController.cs:891` | Launch dalında `groundIgnoreTimer` ver; `coyoteTimer`, `jumpBufferTimer` ve `fallSpeed` değerlerini sıfırla, `IsGrounded` değerini false yap. | Koddan doğrulandı | fixed (awaiting approval) | 2026-12-23 | See "Session 2026-12-23". |
| O2 | 1 | Pause'da basılan zıplama veya dash, oyuna dönünce çalışıyor. Top kenardan düşebilir. `TemariController.cs:148` | Oynanmıyorken girdiyi yok say, devam karesinde temizle. | Koddan doğrulandı | fixed (awaiting approval) | 2026-12-23 | |
| O3 | 1 | Respawn sonrası önceki yavaşlama ve bekleyen girdi kalıyor. `TemariController.cs:868` | Bütün hareket durumunu sıfırlayan tek bir `ResetMotionState()` yaz, `Teleport` içinden çağır. | Koddan doğrulandı | fixed (awaiting approval) | 2026-12-23 | `ResetMotionState()` deliberately does not clear Dokukinoko poison; since E2 a real respawn removes it (`clearOnRespawn`). |
| O4 | 3 | Arenada grafik kademesi değişince eski kademenin gölge ayarları yenisine yazılıyor. Ultra'dan geçilen Medium, 20 m / 1 kademe yerine 150 m / 4 kademe gölge kullanıyor. `SceneShadowRange.cs:31` | Kademe değişmeden önce eski değerleri geri yükle, sonra yeniden uygula. | Koddan doğrulandı | fixed (awaiting approval) | 2026-12-23 overnight | Reproduced. See "Overnight session 2026-12-23". |
| O5 | 3 | Nehir testi suyun sınır kutusuna bakıyor. Kutu yaklaşık 98 × 122 m olduğu için alçak kuru zemin de suda sayılabiliyor. `TemariRiverStain.cs:107` | Nehri izleyen kutu hacimleri veya XZ doluluk ızgarası kullan. | Koddan doğrulandı | partially resolved | 2026-12-23 overnight | Reproduced. Fixed for the river (occupancy grid); the 4 pools and the lake still use bounds (static-batched, mesh not readable). |
| O6 | 4 | Menüden başlatılan arenada skor HUD'u görünmeyebilir; HUD, saydamlaşan geçiş ekranının canvas'ına kurulabiliyor. `ChallengeHUD.cs:37` | `SceneFader` canvas'ını dışla veya HUD canvas'ını Inspector'dan ata. | Unity'de doğrulanmalı | fixed (awaiting approval) | 2026-12-23 overnight | Nondeterministic canvas pick reproduced (HUD went to GameMenus, order 20). The fader itself was never picked in tests. |
| O7 | 4 | Mantar, top değmeden yaklaşık 0,9 m önce zehirliyor. `DokukinokoReactor.cs:78` | Zehri gerçek temas mesafesinde uygula; geniş küreyi yalnız eğilme için kullan. | Unity'de doğrulanmalı | fixed (awaiting approval) | 2026-12-23 overnight | Reproduced: poison at 1.76 m, contact is 1.00 m. |
| O8 | 4 | Medium ve altındaki kademelerde arenadaki yansımalar siyah kalabilir. `ArenaEnvironment.cs:49` | Bu kademelerde bake edilmiş bir cubemap kullan. | Unity'de doğrulanmalı | deferred | 2026-12-23 overnight | Confirmed at Medium: no probe texture, default reflection is a black cube. Deferred to the teammate (lighting and quality settings). |
| O9 | 3 | Oyuncuyu hiç görmemiş bir wasabi, çarpışmadan sonra dünya merkezine (0,0,0) yönelebiliyor. `WasabiBrain.cs:125` | `OnTemariHit` içinde `lastKnownPosition` değerini hedefin konumuna ata. | Unity'de doğrulanmalı | fixed (awaiting approval) | 2026-12-23 overnight | Reproduced at event level. |
| TD1 | – | Arena yol ağında 64 toplanabilir noktası delik. `ChallengeCollectible.BuildVisual` placeholder primitive'in collider'ını `Destroy` ile siliyor; silme kare sonunda olduğu için ağ ilk karede bu collider'ları engel sayıyor. Wasabi'ler toplanabilirlerin çevresinden dolaşıyor. `ChallengeCollectible.cs:62` | `DestroyImmediate` ya da collider'sız görsel, ardından rebake. Yol ağı değişir (Unity MCP: 36 rotanın 26'sı, en çok 6,8 m). Ayrı onay gerekir. | Unity'de doğrulandı | deferred | 2026-12-23 | P5 Fix C bunu bilerek korur (bake bugünkü ağın aynısı). Rapor: `D:\Temari_Builds\PerfBaseline_20261223\P5_OPTION3_INVESTIGATION.md`. |
| TD2 | – | `WasabiSpawn_00` tam olarak `SakuraPetal_Meadow_02`'nin altında. `ChallengeWasabiSpawn.GroundedPosition` ilk karede ışın atıyor ve en yüksek isabeti zemin sayıyor; aynı karede toplanabilirin geçici collider'ı da var. | Geçici collider'ı önle (TD1) ya da ışında `ChallengeCollectible` altındaki collider'ları yok say. | Unity'de doğrulandı | deferred (gizli risk) | 2026-12-23 | Bugün oluşmuyor: `autoSyncTransforms` kapalı ve geçici collider'ın fizik şekli henüz taşınmamış, ışın onu görmüyor. 14 yüklemede wasabi y 1,38'de, zeminde doğdu. İncelemede ölçülen 2,73 m, testin `Physics.SyncTransforms` çağrısından geliyordu. Fizik senkronu değişirse (ör. `autoSyncTransforms` açılırsa) wasabi petalin üstünde doğup ~1,35 m düşer. |
| TD3 | – | P5 kaynaklı, yalnız editör: arenada her Play Mode çıkışında "Removed 1 instance of leaked navmesh data" uyarısı. `LevelNavMesh` ağı `sceneUnloaded`'da kaldırıyor; editör Play Mode bitişinde bu olayı göndermiyor, kalıcı bake asset'i kayıtlı kalıyordu. `LevelNavMesh.cs:185` | `#if UNITY_EDITOR`: `playModeStateChanged` → `ExitingPlayMode`'da `Clear()`; abonelik `-=` sonra `+=`. | Unity'de doğrulandı | fixed (approved as tested) | 2026-12-23 | Yalnız `LevelNavMesh.cs` (+17 satır, build'e girmez). Unity MCP: derleme temiz; abonelik 1 (3 ek kurulum çağrısından sonra da 1); `Clear()` art arda 3 kez sorunsuz. Uyarı yok: 3 ardışık arena giriş/çıkışı, Retry, menü → arena → menü, zorla çalışma anı üretimi ve doğrulama aracının kendi çıkışı. Bake her girişte ve Retry'da kullanıldı (6391 üçgen); menüye dönüşte ağ temizlendi. Level01 aynı (çalışma anı, 349 üçgen, uyarı yok). Validate: EŞDEĞER, 18/18, 36 rotada 0 fark, parmak izi aynı. Bake asset'i, sahneler, ProjectSettings ve oynanış değişmedi. Build'de doğrulanmadı (kod build'e girmiyor). |

## Performans (performance)

| ID | Order | Sorun, etkisi ve yeri | Düzeltme | Kanıt | Status | Session | Notes |
|---|---|---|---|---|---|---|---|
| P1 | 6 | Oyun herkeste Ultra'da açılıyor: Level02'de 150 m / 4 kademeli gölge, 2x MSAA. Adventure ayarlarında grafik seçeneği yok. `QualitySettings.asset:314` | İlk açılışta GPU'ya göre kademe seç, Adventure ayarlarına grafik seçeneği ekle. | Koddan doğrulandı | in progress | 2026-12-23 | Approved subset implemented and accepted; manual playtest pending: shadow override High+ only, shared Graphics option in Adventure, saved quality applied at launch. Validated via Unity MCP (not manual play). Arena Medium GPU busy 17–18 → 13 ms. GPU auto-selection deferred. See below. |
| P2 | 8 | Level01, Level02 ve ana menüde çizimler birleştirilmiyor. Mutfakta yaklaşık 791 submesh ayrı çiziliyor. `Level01_Kitchen.unity:6869` | Hareketsiz objeleri static yap; hareketli prop'ları, yaprakları, kumaşları ve soya kâsesini hariç tut. | Unity'de doğrulandı | fixed for MainMenu and Level02 (approved and committed locally; manual keyboard playtest pending); Level01, SE417_MainMenu and the arena deliberately unchanged | 2026-12-24 | Build adımı: `StaticBatchBuildStep` (`IProcessSceneWithReport`, yalnız player build'i) + `Settings/AdventureStaticBatching.asset` (MainMenu ve Level02, kök `Level01_Map`, beklenen 492 renderer). Dışlama: Rigidbody/Animator/Animation/ParticleSystem/Cloth ya da (pasif olanlar dışında) proje bileşeni taşıyanlar ve altları; proje bileşenlerinin referans verdiği objeler; `GP_SoySauceBowl`/`ToppingAnchor`; `Temari/*` shader'ları; transparan ve eksik materyal. Aday sayısı birebir doğrulanır (tam 492; bir eksik ya da fazla olursa o sahnede hiçbir şey birleştirilmez, uyarı düşer); 4 hata durumu (Rigidbody, referans, transparan, kök yok) engellendi. Unity, build sırasında yazılan `BatchingStatic` bayrağını uygulamadı (clean build'de 0 renderer); bu yüzden adım doğrulanmış listeyi build kopyasında `StaticBatchingUtility.Combine` ile birleştirir (491/492; tek kalan `DC_Torii_Kasagi` grubunda yalnız). Kayıtlı sahneler, statik bayraklar, ProjectSettings/Quality, editör ve Play Mode değişmedi (sha256 ve Play Mode ile doğrulandı). Üçgen düşüşü (MainMenu 621k → 367k, yalnız editör): gölge pass'inde gölge mesafesi dışındaki caster'lar artık çizilmiyor (sonrası 28k = 20 m içindeki 91 renderer); görüntü 18 bakışta Medium ve Ultra'da piksel piksel aynı (MainMenu 0, Level02 Medium 1 piksel); build'de üçgen sayısı aynı. Clean Development build, Medium 1280×720, 3+3 dönüşümlü (ilk soğuk çalıştırma ayrı): MainMenu batch ~619 → 126, SetPass 97 → 100, sıcak ortalama ~6,2 → ~5,2 ms; Level02 batch ~883 → 330, SetPass 218 → 229, ~8,8 → ~8,5 ms (gürültü içinde, gerileme yok). Bellek: MainMenu Total 255 → 246 MB, mesh 14,6 → 6,4 MB; Level02 Total 302 → 293 MB, Gfx 155 → 153 MB, mesh 18,0 → 9,8 MB. Build 318,7 → 321,5 MB. Build görüntüsü: menüde 0,03–0,64 % pikselde tekil 1 piksellik fark (ortalama parlaklık değişimi 0; 2× yakınlaştırmada görünmüyor); Level02 farkı hareketli objelerin gürültüsünden küçük. Bot (elle değil): menü Settings aç/kapa ve Play → dünya haritası; Level01 → Level02 → Retry → menü, 0 hata; Level02'de top zeminde, 3 m düşüşte `PF_StartDeck_COL`'a iniyor, collider 16/17 aynı, Nori toplandı, tabak var. P9 aynı build'de çalıştı (Level01 legacyRoots 0, level1 dosyası aynı). SE417_MainMenu: harita örneği MainMenu ile birebir aynı (aynı FBX, 13 override, aynı renderer listesi); SE417 teslim build'ini etkilediği için onaya bırakıldı. Sınırlamalar: yalnız Clean Build güvenilir (clean olmayan build önbellekteki sahne verisini kullanabilir); bayrak yerine Combine kullanımı Unity 2022.3.49f1 davranışına dayanır, Unity sürümü değişince clean build'de yeniden doğrulanır. Bekliyor: elle klavye testi (ana menü görünümü, Settings, Play → dünya haritası; Level02 rotası: çarpışma, toplama, Wasabi, Retry; menü ↔ level geçişleri). Rapor `D:\Temari_Builds\PerfBaseline_20261223\P2_RESULTS.md`; yedek `../Blender/backups/Unity_before_p2_static_batching_20261224_000225/`. |
| P3 | 8 | Arenada occlusion culling verisi yok; engellerin arkasındaki objeler de çiziliyor. Doğuş noktasında yaklaşık 646 renderer ve 1,87 M üçgen görünür sayılıyor. `SE417_OpenArena.unity:12` | Occlusion Culling bake al, önce ve sonra ölç. | Unity'de doğrulanmalı | investigated; not worthwhile now (no bake) | 2026-12-24 | Salt okunur inceleme (bake yok, sahne değişmedi; Unity MCP, editör). 332 oyun kamerası bakışı (64 toplanabilir, 18 Wasabi spawn, oyuncu başlangıcı; 4 yön, kamera 8,6 m geride): kusursuz nesne başına ayıklama çizim öğelerinin %53'ünü, üçgenlerin %44'ünü gizlerdi; Umbra'nın kullanabileceği engellerle (Occluder Static, opak, ≥ 5 m, terrain) yalnız ~%11 çizim öğesi ve ~%6 üçgen (yükseltilmiş/skyblock bakışlarında da benzer). Arena Medium'da GPU'ya bağlı ve P6'nın batch düşüşü kare süresini değiştirmedi; occlusion gölge caster'larını da azaltmaz. Bake süresi ve veri boyutu ölçülmedi (statik hacim ~2 km). Risk: occlusion verisi sahneyle doğrulanmaz; Apply Blender Edits, hizalama, sınır ve instancing araçlarından sonra unutulan bir yeniden bake görünmeyen geometri olarak çıkar. Gerekirse daha iyi adaylar: küçük prop/bitki için cull mesafeleri ya da oyun kamerasından LOD eşikleri (uygulanmadı, onay ister). Rapor `D:\Temari_Builds\PerfBaseline_20261223\P3_INVESTIGATION.md`. |
| P4 | 8 | Pirinç topunun yaklaşık 15 bin vertex'i her karede ana thread'de hesaplanıyor. Editör ölçümü: çağrı başına 2,87 ms. `TemariSoftBodyLattice.cs:692` | Önce `ProfilerMarker` ekle, sonra hesabı `NativeArray` ve `IJobParallelFor` ile taşı. | Koddan doğrulandı | open | | |
| P5 | 7 | NavMesh her yüklemede ve her Retry'da baştan kuruluyor. Editör ölçümü: 199–635 ms. `LevelNavMesh.cs:79` | `NavMeshData`'yı önbelleğe al, sonra çevrimdışı bake'e geç. | Unity'de doğrulandı | fixed (approved as tested; manual playtest pending) | 2026-12-23 | Çevrimdışı bake + sıkı parmak izi + çalışma anı yedeği (`NavMeshBake`, **Temari > SE417 > Navigation**). Fix C: arenada yol ağı `ChallengeManager.Start` sonunda kurulur (`WasabiNavigator.EnsureNavMesh`), böylece her açılış aynı kaynakları görür. Unity MCP: bake = çalışma anı ağı (geometri aynı), 18/18 spawn, 36/36 rota, eski bake'te geri dönüş, Level01/02 aynı. Standalone: bake 48/48 yüklemede (menüden 12/12) kullanıldı; NavMesh 334–375 → 7–8 ms. Ayrı borç: TD1, TD2. Rapor: `D:\Temari_Builds\PerfBaseline_20261223\P5_RESULTS.md` |
| P6 | 7 | Static batching, tekrarlanan 38 mesh'i 1.135 kez kopyalıyor: 5,5 MB yerine 137 MB geometri. `SE417_OpenArena.unity:142` | Bu mesh'lerde yalnız `BatchingStatic`'i kaldır, GPU Instancing aç. | Unity'de doğrulandı | fixed (approved G1 + G3; G2 intentionally excluded; manual playtest and Blender sync sandbox test pending) | 2026-12-23 | Bulgu doğrulandı ve büyüktü: 172 tekrarlanan mesh, 103 birleşik mesh, 297 MB GPU geometrisi. Araç **Temari > SE417 > Rendering > Apply / Validate Repeated Mesh Instancing** (`ArenaInstancingSetup.asset`). G1 arena Tripo (33 mesh / 873 renderer, 19 arena materyalinde instancing) ve G3 Level01 materyalli bambu/sakura gövdesi (33 / 710; `*_ArenaInstanced` kopyaları, sınır bambu prefab'ları dahil) uygulandı; Level01 materyalleri değişmedi. G2 sakura kartları (9 / 207) bilerek hariç (başarısız uygulama değil; yaprak titreşimi ve Adventure ile paylaşılan shader korunur): `Temari/Foliage` kart titreşimini nesne uzayında ekliyor, instancing'de titreşim ağaç ölçeğiyle (0,21–1,37) küçülüyor. Unity MCP: grup görüntüleri birebir (G1 %0,015 piksel, en çok 20/255, görünmez; G3 0), P5 bake EŞDEĞER 18/18. Standalone (Medium, 3+3): Mesh Memory 351 → 234 MB, Gfx 587 → 484 MB, build 666 → 558 MB, batch −9…−23 %, SetPass −8…−21 %, kare süresi değişmedi. Rapor `D:\Temari_Builds\PerfBaseline_20261223\P6_RESULTS.md`. |
| P7 | 8 | Uzaktaki wasabi'ler de her fizik adımında sorgu yapıyor. 18 wasabi ile saniyede yaklaşık 2.700 sorgu; editör ölçümü +2,37 ms. `WasabiMotor.cs:106` | Uzaktakilerde sorguları seyrelt veya motoru uyut. | Koddan doğrulandı | open | | |
| P8 | 7 | Öğretici, ipuçları bittikten sonra da her karede yaklaşık 18 `PlayerPrefs` okuması ve string tahsisi yapıyor. `TutorialDirector.cs:178` | Tamamlananları `HashSet`'te tut, hepsi bitince bileşeni kapat. | Unity'de doğrulandı | fixed (approved and committed locally; manual keyboard playtest pending) | 2026-12-23 | Yalnız `TutorialDirector.cs`. Kalıcı ipucu durumu ve açık/kapalı tercihi örnek başına önbellekte (`persistedState`, `enabledCache`); `MarkDone` ve `TutorialProgress.Changed` (Enabled, ResetAll) önbelleği günceller. Bitmemiş yakınlık ipucu yoksa hedef taraması (5 × `FindObjectsOfType`) ve mesafe kontrolü atlanır. Bileşen kapatılmadı: hedef kartı, Yardım, giriş kartı ve deliver ipucu aynı `Update`'te. Unity MCP (arena, tamamlanmış profil): `Update` 0,193 → 0,005 ms/kare, en kötü 5,6 → 0,11 ms; kare başına PlayerPrefs okuması 18 → 0. İşlev: tamamlanmış profilde ipucu yok, hedef kartı ve F1 Yardım çalışıyor; ResetAll sonrası önbellek boşaldı, ipuçları sırayla (move → jump → boost → doubleJump → airDash) çıkıp kalıcı kaydedildi; yakınlık ipucu (treasure) çıktı, hepsi bitince taramalar durdu; Off/On; deliver (goalsMet) çıktı; Retry'da yeni yönetici kayıtları doğru okudu, giriş kartı sıfırlamadan sonra yeniden çıktı. Editör PlayerPrefs'i geri yüklendi (fark 0). Adventure'da öğretici yok. Testler yansıma ile çağrılan `Update`/`Notify` ile yapıldı, elle değil. Bekliyor: elle klavye testi (yeni profilde öğretici, F1 Yardım, deliver ipucu, Reset Tutorial). Yedek `../Blender/backups/Unity_before_p8_tutorial_cache_*`. Rapor `D:\Temari_Builds\PerfBaseline_20261223\P8_P9_RESULTS.md`. |
| P9 | 7 | Kapatılmış eski Momentum haritası Level01 ile birlikte yükleniyor; yükleme süresini ve belleği artırıyor. `KitchenSetupTool.cs:147` | Eski objeleri `EditorOnly` etiketle veya arşiv sahnesine taşı. | Unity'de doğrulandı | fixed (approved and committed locally; manual keyboard playtest pending) | 2026-12-23 | Sahne değişmeden build'de ayıklama: `LegacyBuildStrip` (`IProcessSceneWithReport`, yalnız player build'inde) + `Settings/Level01LegacyBuildStrip.asset`. Yalnız `Level01_Kitchen`'da, kökte tek, kapalı ve beklenen obje sayısında `Level01_Map` (562), `Level01_Hazards` (32), `Terrain_Ground` (1); kalan bileşenlerden referans varsa hiçbir şey çıkarılmaz. **Temari > Build > Validate Level01 Legacy Build Strip** salt okunur. Kayıtlı sahne (sha256 aynı), kaynak asset'ler, Play Mode ve Build Level değişmedi. Güvenlik testleri (bellekte): kök açık, içeri referans, obje sayısı farklı, çift ad → hepsi engellendi. Adventure Development build (MainMenu, Level01, Level02), 2+2 dönüşümlü: Level01 Total 451,8 → 370,4 MB, Gfx 272,6 → 222,4 MB, mesh 70,1 → 55,6 MB, doku 221,6 → 177,1 MB, yüklü mesh 1080 → 570, obje 1466 → 871. Build boyutu 304,2 → 303,9 MB (asset'ler MainMenu ve Level02 ile paylaşılıyor). Yükleme süreleri gürültü içinde; Level01 → Level02 geçişi biraz yavaşlayabilir (eski asset'ler artık Level01'de bellekte değil). Bot: menü → Level01 → Retry → Level02 → menü, 0 hata; top zeminde, kalp 5 → 5, Nori toplandı, tabak ve tarif var. Sınırlama: Clean olmayan build önbellekteki eski sahne verisini kullanıp ayıklamayı atlayabilir ("script only build"; ölçümde görüldü); ölçüm ve teslim build'leri Clean Build ile alınır. Bekliyor: elle klavye testi (build'de tam Level01 rotası, Level01 → Level02 geçişi). |

## Editör araçları ve temiz kod (editor tools and clean code)

The report states that all six were verified from code ("Bu altı bulgunun hepsi koddan doğrulandı").

| ID | Order | Sorun, etkisi ve yeri | Düzeltme | Kanıt | Status | Session | Notes |
|---|---|---|---|---|---|---|---|
| T1 | 2 | Setup Main Menu, `MainMenu.prefab`'ı onay sormadan yeniden yazıyor. `worldMap` ve `worldMapSkin` boş kalıyor, Play dünya haritasını açmıyor. `MainMenuSetupTool.cs:39` | İki referansı yeniden ata veya üzerine yazmadan önce onay iste. | Koddan doğrulandı | fixed (awaiting approval) | 2026-12-23 | Both: asks first, and carries the two references over on rebuild. |
| T2 | 10 | Nehir ve soya kaplaması yaklaşık 140 satır aynı kodu taşıyor; tane gruplama üç kopya ve kopyalar ayrışmış. `TemariRiverStain.cs:188` | Ortak `RiceCoating` tabanı ve tek `RiceGrainGroups` yardımcısı yaz. | Koddan doğrulandı | open | | |
| T3 | 9 | Geçici playtest kaydedicisi oyuncu build'inde de çalışıyor. `CLAUDE.md`, adında `Debug` geçen script'lerin nihai menülerle birlikte kaldırılmasını istiyor. `PlaytestDebugLogger.cs:38` | Dosyayı kaldır veya editör ve development build ile sınırla. | Koddan doğrulandı | open | | |
| T4 | 10 | `ApplyLattice` yaklaşık 328 satırlık tek metot; bir adımı değiştirmek diğerlerini bozabilir. `TemariSoftBodyLattice.cs:257` | Adımları adlandırılmış özel metotlara ayır. | Koddan doğrulandı | open | | |
| T5 | 9 | Projede test ve `.asmdef` yok; regresyonlar yalnız elle oynayarak yakalanıyor. `Packages/manifest.json:2` | Runtime ve editör derlemelerini ayır, skor ve bölüm kilidi için EditMode testleri ekle. | Koddan doğrulandı | open | | |
| T6 | 9 | `SetRef`, bulamadığı alanı sessizce geçiyor; referans boş kalıyor ve hata oyunda çıkıyor. `KitchenSetupTool.cs:945` | Alan bulunamazsa hedef tipini ve alan adını içeren bir hata yaz. | Koddan doğrulandı | open | | |

**Totals:** 24 findings: 9 gameplay (O), 9 performance (P), 6 editor and clean code (T). 18 verified from code, 6 need Unity verification.

## Session 2026-12-23 (O1, O2, O3, T1)

Scope: only O1, O2, O3 and T1. Nothing committed. Backup: `../Blender/backups/Unity_before_review_O1_O2_O3_T1_20261223_020545/` (`TemariController.cs`, `MainMenuSetupTool.cs`, `MainMenu.prefab` + sha256, HEAD and git status).

Changed files: `Assets/Scripts/Player/TemariController.cs`, `Assets/Scripts/UI/Editor/MainMenuSetupTool.cs`. No scene, prefab, asset, setting or art file was changed.

- **O1:** `Knockback(velocity, launch: true)` now also sets `groundIgnoreTimer` (0.15 s, the same value a normal jump uses), zeroes `coyoteTimer`, `jumpBufferTimer` and `fallSpeed`, and sets `IsGrounded = false`. The non-launch knockback (Wasabi, hazards) is unchanged.
- **O2:** `Update` ignores and clears buffered jump and dash while `Time.timeScale == 0` (pause, Ready, result screens, tutorial intro). It also skips the first unfrozen frame, so a key pressed on the resume frame cannot run regardless of script order.
- **O3:** new public `ResetMotionState()`, called from `Teleport`. It stops the ball and clears dash and dash exit, buffered input, coyote, ground ignore, knockback, slow (`ApplySlow`), landing and fall tracking, air abilities and air gravity blending, and smooth steering. It does not change stamina, the dash cooldown, `SetSpeedMultiplier` (rice aim) or `SetEffectScales` (GameplayEffectController). Callers: `TemariHealth.Respawn` (runtime) and `ArenaCameraTestPresets` (editor test tool); both expect a full stop.
- **T1:** if `MainMenu.prefab` exists, the tool asks first: Keep (default), Cancel, or Rebuild. Rebuild carries `worldMap` and `worldMapSkin` over to the new prefab. Batch mode always keeps the existing prefab.

Test results (Unity 2022.3.49f1 via Unity MCP; bot input through `TemariInput.Simulated`, not a real keyboard):
- Compile: clean; console had no errors and no new warnings. The two `GP_Mochi_01/02` convex-hull warnings on loading Level01 are pre-existing.
- O1, Level01 (no air abilities): 2.13 m (normal) and 2.92 m (held) on both mochis, whether Space is pressed before contact, spammed through the bounce frame, or not pressed. Emulated pre-fix state: 0.96 m with a ground jump overriding the launch, matching the report's ~1 m.
- O1, SE417 arena, all 17 mochis: 0 ground jumps after a launch. With no press, the peak is about 96–98 % of `mochiBounceHeight × HeightScale`.
- O2: control presses work (Jumped 1, Dashed 1). Presses every frame during pause, plus one on the resume frame: Jumped 0, Dashed 0, buffer stays 0 while paused. Same result for the Ready state (Level02) and for pause in all three levels.
- O3: arena, after Dokukinoko contact + `ApplySlow(0.5, 2)` + knockback + buffered jump/dash + a used air jump, then `Respawn()`: everything cleared, and no jump or dash within 1 s. Level01: real fall-out (hearts 5 → 4) clears the slow; max speed with slow and no respawn was 2.77 m/s, after respawn 5.66 m/s. Level02 real fall-out: slow cleared.
- Regression, arena: ground jump 1.96 m (asset 2), double jump +1.51 m, ground dash 7.8 m in 0.6 s, air dash 9.4 m in 0.5 s. Level01: jump 0.95 m (asset 1), dash works. Level02: jump 0.96 m, dash works.
- T1, on temporary copies in `Assets/__ReviewT1Test` (deleted afterwards): Keep left the file byte-identical; Rebuild kept the GUID plus `AdventureMap.asset` and `SakuraReverie.asset`; the old code path (no carry-over) gave NULL/NULL; Cancel returned null. The live `MainMenu.prefab` sha256 matches the backup.
- Not tested: real keyboard input, a full Skyblock route run (bot covered only mochi bounces), the Setup Main Menu dialog itself (needs a click), built players.

Open items from this session (all three became E1–E3 below):
- Pre-existing, not changed: a ball landing on the exact centre of the Skyblock mochi `TRV-MOCHI-M_B__Sky1` does not bounce. It rests at centre-Y 30.90, below the `bounds.max.y + 0.15` = 31.16 check in `MochiBounce`. Off-centre landings bounce normally (3.64 m).
- Arena only: a Space tap in the first frames after a mochi launch triggers the double jump. Because the key is released, `jumpReleaseGravityScale` applies and the peak drops (measured 2.12 → 1.66 m). This is not O1's ground-jump override; it is an air-jump and jump-release interaction. Needs a design decision.
- Dokukinoko poison continues after respawn: it is owned by GameplayEffectController, not by the motion state. Whether a respawn should clear it is a design decision.
- Rebuilding the main menu still discards the Sakura Reverie styling and breaks scene overrides, by design of the tool. The dialog warns about this.

## Additional Phase 1 edge cases (not in the professor's report)

These came out of testing the O1–O3 fixes and were requested by us on 2026-12-23. They are **not** part of the 24 original findings and have no report ID or evidence level.

| ID | Problem | Found by | Status | Session |
|---|---|---|---|---|
| E1 | Arena only: a Space press coinciding with mochi contact became a double jump during the fast launch rise. That used up the double jump and, with the key released, the jump-release gravity lowered the peak (e.g. 3.64 → 2.95 m). | O1 testing | fixed (awaiting approval) | 2026-12-23 |
| E2 | Dokukinoko poison kept running after the player respawned. | O3 testing | fixed (awaiting approval) | 2026-12-23 |
| E3 | `TRV-MOCHI-M_B__Sky1`: a ball landing in the middle did not bounce. | O1 sweep | fixed (awaiting approval) | 2026-12-23 |

Backup: `../Blender/backups/Unity_before_review_phase1_edgecases_20261223_024126/` (state after the O1–O3/T1 fixes, before E1–E3).

Changed files: `Assets/Scripts/Player/TemariController.cs`, `Assets/Scripts/Player/AerialAbilitySettings.cs`, `Assets/Scripts/Arena/Effects/GameplayEffectDefinition.cs`, `Assets/Scripts/Arena/Effects/GameplayEffectController.cs`, `Assets/Scripts/Props/MochiBounce.cs`, `Assets/Settings/Arena/Effects/Effect_DokukinokoPoison.asset` (one line: `clearOnRespawn: 1`). No scene, prefab, model, material, collider or meta file changed. `AerialAbilities_Arena.asset` is unchanged on disk; the new field uses its default (0.15).

- **E1, root cause:** after a mochi launch the jump buffer was clear (O1), but a press read in the same frame as the bounce, or just after it, was buffered again. `TryAirJump` then fired as soon as `airJumpMinDelay` passed. While the launch is still rising faster than an air jump would launch, the air jump adds no height. It only sets `ownJump`, so a released key brings in `jumpReleaseGravityScale`.
  **Fix:** new `AerialAbilitySettings.mochiJumpGrace` (default 0.15 s; 0 = old behaviour). After a mochi launch, jump presses are ignored for at least that time and for as long as the ball rises faster than `LaunchSpeedFor(airJumpHeight)`. After that, double jumps work normally. This applies only where aerial abilities are assigned (arena); Level01 and Level02 are unchanged. The held-bounce height still comes from `JumpHeld` at contact, as before.
- **E2, root cause:** the poison is a `GameplayEffectController` effect; respawn only reset the controller's own motion state.
  **Fix:** new opt-in flag `GameplayEffectDefinition.clearOnRespawn` (default off). The effect controller listens to `TemariHealth.Respawned` (the real respawn, not `Teleport`) and removes only the effects that have the flag. It is turned on only for `Effect_DokukinokoPoison`.
- **E3, root cause:** Sky1's visual is three separate small mochis (`Body`, `Body.001`, `Body.002`) with one non-convex collider and one `MochiBounce`. The collider has three unconnected pieces with tops at 31.01, 30.77 and 30.65. The "from above" check compared the ball with the highest piece (`bounds.max.y + 0.15` = 31.16). A ball landing in the crevice between the domes, around the middle of the cluster, rests at about 30.90, so it never bounced. The collider was not broken.
  **Fix:** at `Awake`, `MochiBounce` finds the unconnected pieces of a non-convex readable mesh collider. If there are two or more, the check uses the lowest top among the pieces the ball touches. With one piece it uses `bounds.max.y` exactly as before. Only Sky1 has more than one piece (checked for all 17 arena mochis and both Level01 mochis). Visuals, placement, collider, `HeightScale` and bounce strength are unchanged. A global contact-normal rule was measured and rejected: it would have added many shoulder bounces on KAGAMI, M_B, M_C, Tea4 and Zen2.

Test results (Unity MCP Play Mode, bot input):
- **Compile:** clean, no errors or warnings.
- **E1, arena small mochi:**

  | Space press | Double jump fired | Peak |
  |---|---|---|
  | Before contact or on the bounce frame | no | 2.11–2.12 m |
  | Taps processed at game +0.16, +0.18, +0.20 and +0.24 s | yes | 2.00, 2.11, 2.21, 2.41 m |
  | Intentional tap at +0.30 s | yes | 2.86 m |
  | Intentional tap at apex | yes | 3.22 m |
  | Held | no | 2.91 m |
  | Held, then apex double jump | yes | 4.47 m |

- **E1, all 17 arena mochis, Space spammed from 0.2 m before contact to +0.2 s:**
  - Height scale 1.7 and 2.1 mochis keep their full height (3.64 / 4.51 m) with no double jump.
  - Height scale 1.0 and 1.35 mochis: the press around +0.2 s is past the fast rise and becomes a tap double jump (2.00–2.31 m and 2.43–2.56 m).
  - Held: 2.91 / 3.94 / 4.98 / 6.17 m, unchanged. Apex tap: +1.1 m on every mochi.
- **E2:**
  - Real Dokukinoko contact: poison on, speed scale 0.52.
  - Plain `Teleport`: poison and the control effect both stay.
  - Real fall respawn: poison removed (speed scale 1); the control effect (in-memory, no flag) stays.
  - Touching a mushroom again: poison re-applied.
- **E3, Sky1:** these drops bounce at the configured 3.64 m:
  - the bounds centre (4/4 repeats),
  - the three pairwise crevices and the triple crevice,
  - each dome top,
  - the inner grid points.
  Second 25-point grid: every landing on the mochi bounced at 3.64 m. The non-bounces rest on the ceramic platform; one of them touches the mochi only from the side.
- **Regression:**
  - Arena: jump 1.96 m, double jump +1.51 m, ground dash 7.0 m in 0.5 s, air dash 9.7 m in 0.5 s. Pause buffer: nothing fires. Real fall respawn clears the slow.
  - Level01: jump 0.96 m, dash works, pause and respawn checks pass. Both mochis still use the old check (2.13 / 2.92 m, no extra jumps).
  - Level02: jump 0.96 m, dash works, pause and respawn checks pass.

Remaining risks and decisions:
- **E1 boundary:** a tap double jump processed right at the end of the protection window on the weakest mochis (from about +0.16 s) still peaks slightly below the plain bounce (2.00 vs 2.12 m). It's the normal tap/hold double-jump rule and a deliberate second press, but if you want, protection can extend until a tap double jump would raise the apex.
- **E3:** the first grid run (before the repeat runs) had 2 non-bounces resting on Sky1 and 3 low bounces (0.64–2.75 m). I could not reproduce them in 36 later drops; possibly harness timing.
- **Not tested:** real keyboard, a full Skyblock route run, built players.

## Overnight session 2026-12-23 (O4–O9, World Map click)

Nothing committed. Backups (SHA-256 verified):
- `../Blender/backups/Unity_before_review_phaseB_O4-O9_20261223_034008/` (11 files: the scripts below plus `ArenaEnvironment.cs`, `ProjectSettings/QualitySettings.asset` and this tracker; HEAD and git status).
- `../Blender/backups/Unity_before_review_phaseC_worldmap_20261223_040157/` (`WorldMapView.cs`).

Changed files: `Assets/Scripts/Game/GameSettings.cs`, `Assets/Scripts/Atmosphere/SceneShadowRange.cs`, `Assets/Scripts/Arena/TemariRiverStain.cs`, `Assets/Scripts/Arena/RiverStainSettings.cs`, `Assets/Scripts/Arena/Challenge/ChallengeHUD.cs`, `Assets/Scripts/Arena/Interactive/DokukinokoReactor.cs`, `Assets/Scripts/Arena/Interactive/ArenaInteractivePropSettings.cs`, `Assets/Scripts/Enemies/WasabiBrain.cs`, `Assets/Scripts/UI/WorldMap/WorldMapView.cs`. No scene, prefab, asset, setting, art, lighting or meta file changed. The two new SO fields use their code defaults; the assets on disk are unchanged.

- **O4 (fixed).** Reproduced in the arena: Ultra (scene override 60 m / 2 cascades) → Medium gave 20 m / 1, and disabling the component then wrote 150 m / 4 into Medium. Fix: `GameSettings` raises `QualityLevelChanging` / `QualityLevelChanged` around `SetQualityLevel`. `SceneShadowRange` restores the level's own values before the change and re-applies after, and restores them on disable. Verified: the scene keeps 60/2 through Medium, Very Low and Ultra; leaving the scene on Medium gives 20/1, returning gives 60/2; all six levels are unchanged with the scene off (15/1, 20/1, 20/1, 40/2, 70/2, 150/4). Note: the scene override applies 60/2 on low levels too (existing design, related to P1; not changed).
- **O5 (fixed for the river).** Reproduced: on 1 m samples, 390 dry points inside `Arena_River_Surface`'s bounds passed the old test. The pools gave 10, 2, 58 and 9. Fix: at `Bind`, an XZ occupancy grid with the surface height per cell is built from each readable water mesh (`RiverStainSettings.waterGridCell`, default 1 m). A point outside the mesh is dry. Unreadable meshes fall back to the old bounds test. Verified in Play Mode: 1840/1840 river samples recognised; 12/12 clearly dry points that the old test called river are now dry; 11/12 sampled river points set `InRiver` (the miss is a point where the ground raycast hit an object 2.5 m above the water). **Remaining:** the four pool/lake surfaces are static-batched at runtime (`Combined Mesh`, not readable), so they still use bounds. A fix needs either readable meshes or excluding them from static batching, which is a scene/import decision.
- **O6 (fixed).** The fader was never chosen in tests, but the canvas choice was nondeterministic: one menu launch put the HUD on `HUD` (order 10), another on `GameMenus` (order 20, the pause/results canvas). Fix: excludes `SceneFader` and picks the root screen canvas with the lowest `sortingOrder`. Verified after the fix: a menu launch puts it on `HUD`.
- **O7 (fixed).** Reproduced: an isolated cluster (foot 0.27 m, ball 0.73 m, contact at 1.00 m) poisoned at 1.76 m. The trigger sphere is 1.11 m with a raised centre. Fix: the trigger now only drives bending. Poison needs a real contact test (horizontal distance ≤ foot + ball + `poisonContactPadding` 0.05 m, and vertical overlap with the cluster height). Verified on 8 clusters with clear approach paths: poison applied at a 0.02–0.04 m gap in 8/8. Not tested: jumping over a cluster (the vertical check is meant to cover it).
- **O8 (confirmed, not fixed; report only).** Starting the arena at Medium: `realtimeReflectionProbes` is off, so `RuntimeSkyReflection` has no texture, and the default reflection is `UnityBlackCube`, i.e. black reflections. Options for the teammate or user: a baked or custom cubemap for low levels, or enable realtime probes on Medium. Both change lighting or quality settings, so no change was made.
- **O9 (fixed).** Reproduced at event level: a wasabi that never saw the player got hit (`TemariHit`), searched toward (0,0,0) and moved 24 m in about 5 s. Fix: `OnTemariHit` stores the target's position as the last known position. Verified: last known = hit position, Search then Wander, 2.2 m of movement.
- **World Map Play (Phase C, fixed).** Raycasts reach Play and nothing covers it. Cause found in code and reproduced with simulated pointer events: map nodes had select-on-hover, and selecting a node switches the chapter card. After clicking Level01 and passing the mouse over Level02, Play loaded **Level02**. With fresh progress (as in a new build) Level02 is locked, so the same hover made Play "Locked" and unclickable. Fix: removed select-on-hover from the nodes only; clicking and keyboard navigation still select. Verified: hover no longer changes the card, keyboard selection does, and Play loaded Level01. Not reproduced with a real mouse in the original build.

Committed by the user on 2026-12-23 (local, not pushed): `a974e8a` O4, `760cb58` O5, `0f865ec` O6, `a82d7d9` O7, `d266f10` O9, `b54b95b` World Map, `20feb44` docs. All of these fixes are bot-tested in Unity Play Mode; none is manually verified yet. Status corrections made after that commit: O5 is partially resolved (the pools and the lake still use the bounds test) and O8 is deferred to the teammate.

## P1 design decisions

- **2026-12-23, approved by the user:** the GDD settings scope expands to include a **Graphics Quality** option in Adventure mode.
  - Adventure and Challenge share **one persistent graphics quality preference** (today `GameSettings.QualityLevel`, PlayerPrefs `temari.quality`).
  - It reuses the existing settings system (`SettingsView`, `GameSettings`) and keeps the Sakura Reverie UI style.
  - The GDD text in `CLAUDE.md` ("Ayarlar menüsü yalnızca ses ve kamera hassasiyetini içerir") is updated during the approved P1 implementation phase, not during baseline measurement.
- All other P1 implementation decisions (first-launch GPU detection, tier mapping, shadow override per tier, preset changes) stay **pending** until the performance baseline is reviewed. Investigation: `D:\Temari_Builds\PerfBaseline_20261223\P1_INVESTIGATION.md`.
- **2026-12-23, approved subset implemented:**
  - `SceneShadowRange` applies only from `AmbienceSettings.minQualityLevel` (asset: 3 = High). Medium keeps its native 20 m / 1 cascade shadows; High, Very High and Ultra are unchanged.
  - `SettingsView.InstallGraphicsOption` provides one shared Graphics option. Adventure screens add it on first open; `SE417SettingsOptions` uses it in its original position.
  - `GameSettings.ApplySavedQuality` applies the saved `temari.quality` before the first scene, in builds only. It writes nothing if there is no saved value.
  - GDD rule in `CLAUDE.md` updated.
  - Deferred by the user: automatic GPU-based selection (and no classification of dedicated GPUs by VRAM alone). Unchanged: vSync, resolution, O8 reflections, NavMesh, physics.
  - Results: pre-optimization baseline `BASELINE_REPORT.md`; before/after `P1_RESULTS.md` (same folder).
    - Arena Medium: GPU busy −25 %, 56–60 FPS.
    - Level01 Medium: unchanged and CPU-side limited (hypothesis; profile under P4/P7).
  - Accepted by the user. Standalone startup verified (`verify_startup\verify.log`):
    - Saved Medium with build default Ultra: the P1 build runs at Medium (Unity's own quality pref becomes 2, shared GPU memory 330 MB). The pre-P1 build stays at Ultra (386 MB).
    - With nothing saved, no preference is created.
    - Player prefs were restored identically.
  - **Pending:** manual playtesting. **Deferred:** automatic GPU-based quality selection.
