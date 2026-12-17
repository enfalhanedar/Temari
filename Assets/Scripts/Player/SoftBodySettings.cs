using UnityEngine;

/// <summary>
/// Pirinç topunun görsel yumuşaklık ayarları (TemariSoftBody).
/// Yalnızca görüntüyü etkiler; fizik, collider ve hareket değişmez.
/// Oluşturmak için: Project penceresinde sağ tık > Create > Temari > Soft Body Settings
/// </summary>
[CreateAssetMenu(fileName = "SoftBodySettings", menuName = "Temari/Soft Body Settings")]
public class SoftBodySettings : ScriptableObject
{
    [Header("Temas yassılması (yerel)")]
    [Tooltip("Yere değerken alt yüzeyin ne kadar yassılacağı (yarıçapa oranla).")]
    [Range(0f, 0.2f)] public float contactFlatten = 0.05f;
    [Tooltip("Yassılmanın kenarlara yumuşak geçiş genişliği (yarıçapa oranla). Büyüdükçe daha yuvarlak kenar.")]
    [Range(0.01f, 0.5f)] public float contactSoftness = 0.12f;
    [Tooltip("Yassılan hacmin yanlara taşma oranı (hacim kaybını önler).")]
    [Range(0f, 1f)] public float contactBulge = 0.6f;
    [Tooltip("Hız arttıkça temas yassılmasının azalma oranı (m/s başına). Hızlı yuvarlanırken daha az yassı.")]
    [Range(0f, 0.2f)] public float flattenSpeedFalloff = 0.04f;
    [Tooltip("Yerden ayrılınca yassılmanın bırakılma süresi (s). Hafif yapışkanlık hissi verir.")]
    [Range(0.01f, 0.5f)] public float releaseTime = 0.09f;

    [Header("Hıza bağlı uzama")]
    [Tooltip("Yerde, yatay hızın m/s başına uzama oranı.")]
    [Range(0f, 0.05f)] public float rollStretch = 0.008f;
    [Tooltip("Havada, dikey hızın m/s başına uzama oranı (zıplama ve düşüş).")]
    [Range(0f, 0.05f)] public float airStretch = 0.014f;
    [Tooltip("Dash sırasında hareket yönüne ek uzama.")]
    [Range(0f, 0.4f)] public float dashStretch = 0.12f;
    [Tooltip("Toplam uzamanın üst sınırı.")]
    [Range(0f, 0.5f)] public float maxStretch = 0.16f;
    [Tooltip("Uzamanın hedefe yaklaşma sertliği. Büyüdükçe daha çabuk tepki.")]
    [Min(1f)] public float stretchStiffness = 120f;
    [Tooltip("Uzama sönümü (1 = salınımsız, küçükse hafif sekme).")]
    [Range(0.3f, 1.5f)] public float stretchDamping = 0.9f;

    [Header("Çarpma ezilmesi")]
    [Tooltip("Bu hızın (m/s) altındaki temaslar ezilme yaratmaz.")]
    [Min(0f)] public float impactThreshold = 1.5f;
    [Tooltip("Eşiğin üstündeki her m/s için verilen ezilme itkisi.")]
    [Range(0f, 0.5f)] public float impactSquash = 0.07f;
    [Tooltip("Duvar çarpmalarının yer çarpmalarına göre oranı.")]
    [Range(0f, 2f)] public float wallSquashScale = 0.8f;
    [Tooltip("En fazla ezilme (eksen boyunca kısalma oranı).")]
    [Range(0f, 0.5f)] public float maxSquash = 0.22f;
    [Tooltip("Ezilmenin geri dönüş sertliği.")]
    [Min(1f)] public float squashStiffness = 260f;
    [Tooltip("Ezilme sönümü (1 = salınımsız). Pirinç hissi için 0.8–1.")]
    [Range(0.3f, 1.5f)] public float squashDamping = 0.85f;

    [Header("Normaller")]
    [Tooltip("Yassılan bölgenin normalinin temas normaline yaklaşma oranı (ışıkta yassılığı gösterir).")]
    [Range(0f, 1f)] public float flattenNormalBlend = 0.5f;

    [Header("Pirinç kütlesi (kapalıysa orijinal davranış)")]
    [Tooltip("Açıkken tek parça elipsoid ezilmesi yerine temas noktasında yerel, tane tane deformasyon kullanılır. Yalnız görseldir.")]
    public bool riceMass = false;
    [Tooltip("Yerde dururken ve yuvarlanırken hızdan bağımsız kalıcı alt sıkışma (yarıçapa oranla).")]
    [Range(0f, 0.15f)] public float restCompression = 0.03f;
    [Tooltip("Yerel sıkışmanın temas noktasından ne kadar yukarı uzandığı (0.5 = ekvatora kadar). Küçükse üst siluet daha yuvarlak kalır.")]
    [Range(0.15f, 0.8f)] public float compressionReach = 0.45f;
    [Tooltip("Sıkışmanın temas noktasına doğru yoğunlaşması (üs). Büyüdükçe daha yerel.")]
    [Range(1f, 4f)] public float compressionFalloff = 1.6f;
    [Tooltip("Sıkışan kütlenin yüzey boyunca yanlara yayılma oranı (hacmi korur).")]
    [Range(0f, 1.5f)] public float localSpread = 0.6f;
    [Tooltip("Çarpma ezilmesinin ekseni temas normalinden çarpma yönüne ne kadar döner.")]
    [Range(0f, 1f)] public float impactDirectionBlend = 0.3f;
    [Tooltip("Çarpma ezilmesinin tepe değerine ulaşma süresi (s).")]
    [Range(0.005f, 0.1f)] public float impactAttackTime = 0.03f;
    [Tooltip("Çarpma ezilmesinin geri dönüş süresi (s). Salınım yoktur; yavaşsa daha yapışkan.")]
    [Range(0.03f, 0.6f)] public float impactRecoveryTime = 0.16f;

    [Header("Pirinç taneleri (pirinç kütlesi açıkken)")]
    [Tooltip("Sıkışma bölgesindeki tanelerin temas normali boyunca yassılması.")]
    [Range(0f, 0.8f)] public float grainSquash = 0.4f;
    [Tooltip("Sıkışma bölgesindeki tanelerin yüzey boyunca yayılması.")]
    [Range(0f, 0.8f)] public float grainSpread = 0.25f;
    [Tooltip("Sıkışma miktarının tane tepkisine çevrilme oranı. Büyüdükçe taneler daha az sıkışmayla tam yassılır.")]
    [Range(1f, 40f)] public float grainResponse = 8f;
    [Tooltip("Tanelerin eski şekline dönme süresi (s). Top döndükçe ezilen taneler yukarı taşınıp yavaşça toparlanır.")]
    [Range(0.02f, 1f)] public float grainRecoveryTime = 0.22f;
    [Tooltip("Taneler arasında toparlanma süresi farkı (0 = hepsi aynı anda).")]
    [Range(0f, 1.5f)] public float grainRecoveryJitter = 0.7f;

    [Header("Organik uzama (pirinç kütlesi açıkken)")]
    [Tooltip("Uzamanın yüzey boyunca düzensizliği (topaklı, eşit olmayan uzama).")]
    [Range(0f, 1f)] public float organicStretch = 0.35f;
    [Tooltip("Ön tarafın arka taraftan fazla uzaması (damla biçimi).")]
    [Range(0f, 0.8f)] public float stretchAsymmetry = 0.25f;

    [Header("Pirinç kafesi v2 (pirinç kütlesi açıkken; kapalıysa v1 kullanılır)")]
    [Tooltip("Açıkken topa bağlı hacimsel bir kafes (162 düğüm) kullanılır: hafızalı, yapışkan, yerel deformasyon. Elipsoid ölçekleme yoktur. Kapalıysa önceki pirinç kütlesi (v1) çalışır.")]
    public bool riceLattice = false;
    [Tooltip("Düğümlerin hedef şekle dönme sertliği (1/s²). Büyüdükçe daha sıkı pirinç.")]
    [Range(40f, 1200f)] public float latticeStiffness = 260f;
    [Tooltip("Sönüm oranı. 1 ve üstü salınımsızdır (jöle etkisi olmaz).")]
    [Range(0.8f, 3f)] public float latticeDamping = 1.25f;
    [Tooltip("Hız değişiminde (iniş, zıplama, dash, çarpma) kütlenin geride kalma oranı.")]
    [Range(0f, 1.5f)] public float inertia = 0.55f;
    [Tooltip("Kendi itişiyle hızlanmada (zıplama, dash, boost) arka tarafın geride kalıp uzama oranı. Çarpmalarda 'inertia' kullanılır.")]
    [Range(0f, 1.5f)] public float launchInertia = 0.35f;
    [Tooltip("Yerdeyken hacim düzeltmesinin alt yanlarda toplanma oranı (taşan kütle yanlara yayılır; üst siluet yuvarlak kalır).")]
    [Range(0f, 1f)] public float lowerSpreadBias = 0.8f;
    [Tooltip("Yerde kütlenin kendi ağırlığıyla çökmesi (yarıçapa oranla). Alt taraf sıkışır, üst taraf bütün halinde iner.")]
    [Range(0f, 0.2f)] public float restSag = 0.07f;
    [Tooltip("Çökmenin alt taraftan ne kadar yukarı yayıldığı (0..1, 0.5 = ekvator). Üstü bütün halinde iner.")]
    [Range(0.2f, 1f)] public float sagReach = 0.55f;
    [Tooltip("Sıkışan hacmin yanlara yeniden dağılma gücü (yaklaşık hacim korunur).")]
    [Range(0f, 1f)] public float volumeStiffness = 0.55f;
    [Tooltip("Komşu düğümlerin birbirini izlemesi (kohezyon). Büyüdükçe daha bütünlüklü, daha az yerel.")]
    [Range(0f, 0.6f)] public float cohesion = 0.2f;
    [Tooltip("Deformasyonun hafızaya geçen oranı: şekil hemen tam toparlanmaz, kısa süre iz kalır.")]
    [Range(0f, 0.8f)] public float residualAmount = 0.4f;
    [Tooltip("Deformasyonun hafızaya geçme süresi (s).")]
    [Range(0.02f, 0.6f)] public float residualAttackTime = 0.12f;
    [Tooltip("Hafızadaki izin silinme süresi (s). Uzunsa daha yapışkan, kalıcı iz.")]
    [Range(0.1f, 3f)] public float residualRecoveryTime = 0.9f;
    [Tooltip("Yerden kalkarken alt yüzeyin yere yapışık kalma süresi (s).")]
    [Range(0f, 0.4f)] public float adhesionTime = 0.12f;
    [Tooltip("Yapışmanın kopmadan önce en fazla uzayabileceği mesafe (yarıçapa oranla).")]
    [Range(0f, 0.4f)] public float adhesionReach = 0.14f;
    [Tooltip("Yapışma çekişinin gücü (kare başına).")]
    [Range(0f, 1f)] public float adhesionStrength = 0.45f;
    [Tooltip("Havada arka tarafın hız başına (m/s) geride uzaması (yarıçapa oranla). Ön taraf yuvarlak kalır.")]
    [Range(0f, 0.05f)] public float airTail = 0.014f;
    [Tooltip("Yerde yuvarlanırken arka tarafın hız başına uzaması.")]
    [Range(0f, 0.03f)] public float rollTail = 0.004f;
    [Tooltip("Dash sırasında ek arka uzama (yarıçapa oranla).")]
    [Range(0f, 0.4f)] public float dashTail = 0.16f;
    [Tooltip("Arka uzamanın üst sınırı (yarıçapa oranla).")]
    [Range(0f, 0.5f)] public float maxTail = 0.24f;
    [Tooltip("Bir düğümün en fazla kayması (yarıçapa oranla).")]
    [Range(0.05f, 0.5f)] public float maxOffset = 0.3f;
    [Tooltip("Tanelerin deforme yüzeyle birlikte eğilme oranı.")]
    [Range(0f, 1.5f)] public float grainTilt = 1f;
    [Tooltip("Tanelerin sıkışınca kendi ekseni etrafında hafifçe dönmesi (radyan).")]
    [Range(0f, 0.6f)] public float grainTwist = 0.2f;
    [Tooltip("Bu kadar içe kayma (yarıçapa oranla) bir taneyi tam sıkıştırır.")]
    [Range(0.02f, 0.3f)] public float grainCompressionRef = 0.08f;

    // Kafes v2'nin yalnız iniş ve kalkış tepkisi. Varsayılanlar (0 / 1) onaylı v2 davranışıdır; dinlenme, yuvarlanma
    // ve hareket fiziği bu alanlardan etkilenmez (yalnız havadan inişte ve zıplama kalkışında çalışır).

    [Header("Kafes iniş (0 / 1 = onaylı v2)")]
    [Tooltip("İnişte bütün kütleye verilen ortak aşağı hız (Δv oranı). Kütle temas anında bütün halinde çöker, taban yayılır, yanlar şişer. 0 = yalnız üst taraf.")]
    [Range(0f, 1.5f)] public float landingMassCarry = 0f;
    [Tooltip("İnişte alt yanlara verilen dışa doğru hız (Δv oranı): kütle yana taşar. 0 = yalnız hacim düzeltmesi.")]
    [Range(0f, 1f)] public float landingBulge = 0f;
    [Tooltip("Üst taraf tekmesinin gecikmeli verilen payı: üst taneler alttan biraz sonra çöker (tane ataleti).")]
    [Range(0f, 1f)] public float landingUpperShare = 0f;
    [Tooltip("Gecikmeli payın yayıldığı süre (s). 0 = gecikme yok.")]
    [Range(0f, 0.2f)] public float landingUpperDelay = 0f;
    [Tooltip("İnişten sonra kafesin yumuşadığı süre (s); değer bu sürede onaylı değere döner. 0 = kapalı.")]
    [Range(0f, 1f)] public float landingSoftTime = 0f;
    [Tooltip("Yumuşama başında kafes sertliği çarpanı (daha derin, daha yavaş çökme).")]
    [Range(0.2f, 1f)] public float landingStiffnessScale = 1f;
    [Tooltip("Yumuşama başında sönüm çarpanı (geri dönüş viskoz olur, jöle salınımı olmaz).")]
    [Range(1f, 3f)] public float landingDampingScale = 1f;
    [Tooltip("Yumuşama başında hafıza oluşma süresi çarpanı (küçük = iniş izi daha çabuk kalıcılaşır; tekrar zıplamada hafıza).")]
    [Range(0.2f, 1f)] public float landingMemoryAttackScale = 1f;
    [Tooltip("Bu hızdan (m/s) küçük inişler bu ayarları tetiklemez (tümsekler, yuvarlanma).")]
    [Range(0.5f, 6f)] public float landingMinSpeed = 1.5f;

    [Header("Kafes kalkış (0 / 1 = onaylı v2)")]
    [Tooltip("Zıplama kalkışında arka (alt) tarafın geride kalma kazancı. 0 = launchInertia.")]
    [Range(0f, 1.5f)] public float takeoffInertia = 0f;
    [Tooltip("Kalkışta alt kütlenin yere tutunduğu en uzun süre (s). 0 = kapalı (onaylı yapışma).")]
    [Range(0f, 0.4f)] public float takeoffClingTime = 0f;
    [Tooltip("Kalkış süresince yapışma çekişi çarpanı (hızla zayıflamaz).")]
    [Range(1f, 3f)] public float takeoffAdhesionScale = 1f;
    [Tooltip("Kalkış süresince yapışmanın kopma mesafesi çarpanı.")]
    [Range(1f, 3f)] public float takeoffReachScale = 1f;
    [Tooltip("Kopma mesafesine yaklaşırken çekiş yumuşakça azalır (lastik gibi geri fırlamaz). 0 = sert kopma.")]
    [Range(0f, 1f)] public float takeoffSoftRelease = 0f;
    [Tooltip("Bu yukarı hız değişiminden (m/s) küçük itişler kalkış sayılmaz (dash, boost, yuvarlanma).")]
    [Range(0.5f, 6f)] public float takeoffMinSpeed = 2f;

    [Header("Kafes temas yayılması (0 = onaylı)")]
    [Tooltip("Temas yamasındaki sıkışan pirincin yüzey boyunca yana taşması (yarıçap oranı). Zeminde yatay, duvarda duvar düzleminde.")]
    [Range(0f, 0.3f)] public float contactSpread = 0f;
    [Tooltip("Yüzeye yakın düğümlerin yüzeye uyma oranı: temas yaması genişler. Yalnız yerel; genel ezilmeyi artırmaz.")]
    [Range(0f, 0.8f)] public float contactConformity = 0f;
    [Tooltip("Yayılma ve uyumun etkilediği yüzeye yakın bant kalınlığı (yarıçap oranı).")]
    [Range(0.05f, 0.5f)] public float contactReach = 0.25f;
    [Tooltip("Temas anında hemen gelen pay; geri kalanı süren temasla contactConformTime içinde büyür.")]
    [Range(0f, 1f)] public float contactInstant = 0.5f;
    [Tooltip("Süren temasta uyum ve yapışmanın tam değere ulaşma süresi (s).")]
    [Range(0.05f, 3f)] public float contactConformTime = 0.6f;
    [Tooltip("Temas bitince yerel izin silinme (soyulma) süresi (s).")]
    [Range(0.05f, 2f)] public float contactPeelTime = 0.35f;
    [Tooltip("Yüzey boyunca bu hızın (m/s) üstünde etki söner: yuvarlanma görünümü korunur.")]
    [Range(0.5f, 10f)] public float contactRollSpeed = 2f;
    [Tooltip("Süren zemin temasıyla yapışma çekişi çarpanı artışı. 0 = onaylı yapışma.")]
    [Range(0f, 2f)] public float contactAdhesionGain = 0f;
    [Tooltip("Duvar temasında yapışma (zemin yapışmasına oran). 0 = duvara yapışmaz.")]
    [Range(0f, 1f)] public float contactWallAdhesion = 0f;
    [Tooltip("Temas bitince yapışma kopma mesafesine yaklaşırken yumuşakça söner. 0 = onaylı.")]
    [Range(0f, 1f)] public float contactSoftRelease = 0f;

    [Header("Durdurulmuş oyunda dinlenme (ör. öğretici giriş kartı)")]
    [Tooltip("SettleToRest çağrılınca, yerdeki top bu kadar saniyelik hareketsiz dinlenmeyle şekillenir. Oyun sırasındaki davranışı etkilemez.")]
    [Range(0f, 2f)] public float settleSeconds = 0.6f;
}
