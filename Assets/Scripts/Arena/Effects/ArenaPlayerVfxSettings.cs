using UnityEngine;

/// <summary>
/// SE417 arenası: topun görsel efektleri (ArenaPlayerVfx). Yalnız görünüm; oynanışı, hareketi ya da puanı değiştirmez.
/// ArenaPlayerSettings.playerVfx boşsa hiçbiri çalışmaz. Değerler geçicidir.
/// </summary>
[CreateAssetMenu(menuName = "Temari/SE417/Arena Player VFX", fileName = "ArenaPlayerVfx")]
public class ArenaPlayerVfxSettings : ScriptableObject
{
    [Header("Yere çarpma: saçılan pirinç taneleri")]
    public Material grainMaterial;
    [Tooltip("Bu düşüş hızından (m/s) yavaş inişlerde tane saçılmaz.")]
    [Min(0f)] public float grainMinFallSpeed = 3.5f;
    [Tooltip("Tane sayısının en yüksek olduğu düşüş hızı (m/s).")]
    [Min(0.1f)] public float grainFullFallSpeed = 13f;
    [Tooltip("Tane sayısı: en hafif ve en sert inişte.")]
    public Vector2 grainCount = new Vector2(10f, 34f);
    [Tooltip("Tane boyu (m): en az, en çok.")]
    public Vector2 grainLength = new Vector2(0.13f, 0.2f);
    [Tooltip("Tanenin eninin boyuna oranı.")]
    [Range(0.2f, 1f)] public float grainThickness = 0.42f;
    [Tooltip("Yana saçılma hızı (m/s): en hafif ve en sert inişte.")]
    public Vector2 grainOutSpeed = new Vector2(2.2f, 5f);
    [Tooltip("Yukarı sıçrama hızı (m/s): en hafif ve en sert inişte.")]
    public Vector2 grainUpSpeed = new Vector2(2.2f, 4.6f);
    [Tooltip("Tanelerin kalma süresi (s): en az, en çok.")]
    public Vector2 grainLifetime = new Vector2(0.8f, 1.3f);

    [Header("Mantar zehri: mor kurukafa ve duman")]
    [Tooltip("Bu efekt topta etkinken kurukafa ve duman çıkar.")]
    public GameplayEffectDefinition poisonEffect;
    public Material skullMaterial;
    public Material smokeMaterial;
    [Tooltip("Saniyede çıkan kurukafa.")]
    [Min(0f)] public float skullRate = 3f;
    [Tooltip("Zehirlenme anında hemen çıkan kurukafa.")]
    [Min(0)] public int skullBurst = 3;
    public Vector2 skullSize = new Vector2(0.6f, 0.9f);
    [Min(0f)] public float smokeRate = 14f;
    [Min(0)] public int smokeBurst = 8;
    public Vector2 smokeSize = new Vector2(0.5f, 0.95f);
    public Color smokeColor = new Color(0.62f, 0.36f, 0.86f, 0.75f);
    [Tooltip("Yükselme hızı (m/s): en az, en çok.")]
    public Vector2 poisonRise = new Vector2(1.1f, 1.9f);
    [Tooltip("Kurukafa ve dumanın topun hızına uyma oranı (1: topla birlikte gider).")]
    [Range(0f, 1f)] public float poisonFollow = 0.75f;
    public Color poisonColor = new Color(0.56f, 0.22f, 0.86f, 1f);
    [Tooltip("Zehir sürdükçe topun morarma gücü (0: yok, 1: tamamen mor).")]
    [Range(0f, 1f)] public float poisonTint = 0.3f;
    [Tooltip("Morarma ve eski renge dönme süresi (s).")]
    public Vector2 poisonTintFade = new Vector2(0.4f, 0.8f);

    [Header("Hasar: kızarma ve kızgınlık işareti (düşmede çıkmaz)")]
    public Material angerMaterial;
    public Color damageColor = new Color(0.95f, 0.12f, 0.08f, 1f);
    [Tooltip("Kızarmanın gücü (0: yok, 1: tamamen kırmızı).")]
    [Range(0f, 1f)] public float damageTint = 0.5f;
    [Tooltip("Tam kızarık kalma ve sönme süresi (s).")]
    public Vector2 damageTintTiming = new Vector2(0.35f, 0.9f);
    [Tooltip("İşaretin boyutu (m).")]
    [Min(0.1f)] public float angerSize = 1.05f;
    [Tooltip("İşaretin yeri: kameraya göre sağa ve yukarıya, top yarıçapının katı.")]
    public Vector2 angerOffset = new Vector2(1f, 1.3f);
    [Tooltip("İşaretin ekranda kalma süresi (s).")]
    [Min(0.2f)] public float angerSeconds = 1.3f;

    [Header("Malzeme toplama")]
    public Material starMaterial;
    [Tooltip("Malzemelerin nadirlik renkleri buradan okunur.")]
    public ChallengeIngredientScores rarityColors;
    [Tooltip("Listede olmayan toplanabilirlerin rengi.")]
    public Color collectColor = new Color(1f, 0.78f, 0.3f, 1f);
    [Tooltip("Nadirlik renginin doygunluk alt sınırı (soluk renkler açık zeminde de okunsun).")]
    [Range(0f, 1f)] public float collectMinSaturation = 0.5f;
    [Min(0)] public int starCount = 10;
    public Vector2 starSize = new Vector2(0.28f, 0.48f);
    public Vector2 starSpeed = new Vector2(2.2f, 4f);
}
