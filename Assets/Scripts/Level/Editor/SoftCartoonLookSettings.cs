using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Soft Cartoon görünümünün tek sayı kaynağı (yalnız editör). SoftCartoonSetupTool bu değerleri materyallere yazar;
/// oyun yalnız materyalleri okur. Kaynak materyaller (Standard) değişmez, menü onları kullanmaya devam eder.
/// </summary>
[CreateAssetMenu(menuName = "Temari/Art/Soft Cartoon Look", fileName = "SoftCartoonLook")]
public class SoftCartoonLookSettings : ScriptableObject
{
    public enum Kind { Default, Rice, Wasabi }

    [System.Serializable]
    public class Pair
    {
        [Tooltip("Değişmeyen kaynak materyal.")] public Material source;
        [Tooltip("Oyunda kullanılan Soft Cartoon kopyası; her uygulamada kaynaktan yenilenir.")] public Material copy;
        public Kind kind;
    }

    [Header("Görünüm")]
    [Tooltip("Gölge tarafının dolgu rengi; A = miktar.")]
    public Color shadeTint = new Color(0.9408f, 0.8624f, 0.8848f, 0.24f);
    [Range(0f, 1f)] public float rampCenter = 0.56f;
    [Range(0.12f, 0.6f)] public float rampSoftness = 0.34f;
    [Range(0f, 1f)] public float sheen = 0.10f;
    [Range(0f, 1f)] public float rim = 0.26f;
    [Range(0f, 1f)] public float split = 0.45f;
    [Range(0f, 1f)] public float scatter = 0.10f;
    [Range(-1f, 1f)] public float richness = 0.10f;
    [Range(0.5f, 1.2f)] public float brightness = 0.94f;
    [Range(0f, 4f)] public float mipBias = 2.2f;
    [Tooltip("Normal haritasının kalan payı (materyalin _BumpScale değeriyle çarpılır).")]
    [Range(0f, 1f)] public float relief = 0.15f;

    [Header("Pirinç (beyaza yakın olduğu için ışığı daha az alır)")]
    [Range(0f, 1f)] public float riceRampCenter = 0.66f;
    [Range(0.5f, 1.2f)] public float riceBrightness = 0.80f;

    [Header("Ayrı kopyayla çalışan prefab'lar")]
    public GameObject[] prefabs = new GameObject[0];
    [Header("Fırlatılan pirinç (atış, yapışan kütle ve taneler)")]
    [Tooltip("riceMaterial alanı Soft Cartoon kopyasına bağlanır; kaynak materyal değişmez.")]
    public RiceSettings thrownRice;
    [Header("Yerinde çevrilen materyaller (yalnız onaylı objeler kullanır)")]
    public Material[] inPlace = new Material[0];
    [Header("Kaynak → kopya (araç doldurur)")]
    public List<Pair> pairs = new List<Pair>();
}
