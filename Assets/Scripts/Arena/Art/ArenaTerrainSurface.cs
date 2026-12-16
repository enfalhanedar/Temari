using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Arena terrain'inin yüzey görünümü (Assets/Art/Arena/ArtKit/Terrain/ArenaTerrainSurface.asset). Sahibi sanat tarafıdır.
/// Terrain'in şekli (yükseklikler) Blender'dan gelir ve seviye tasarımcısınındır; boyama kuralları ise bu asset'te durur.
/// Temari > SE417 > Art > Apply Terrain Surface kuralları TerrainData'ya yazar. Apply Blender Edits yükseklikleri
/// değiştirdiğinde, applyAfterBlenderImport açıksa yüzey otomatik yeniden boyanır.
/// Katmanlar sırayla uygulanır: ilk katman tabandır, listede aşağıdaki katman üsttekileri örter.
/// </summary>
[CreateAssetMenu(fileName = "ArenaTerrainSurface", menuName = "Temari/SE417/Art/Terrain Surface")]
public class ArenaTerrainSurface : ScriptableObject
{
    [Serializable]
    public class Layer
    {
        public TerrainLayer layer;
        [Tooltip("Dünya yüksekliği aralığı (m). Terrain tabanı -8 m, arena zemini ~0 m.")]
        public Vector2 height = new Vector2(-100f, 100f);
        [Tooltip("Eğim aralığı (derece).")]
        public Vector2 slope = new Vector2(0f, 90f);
        [Tooltip("Aralık kenarındaki geçiş genişliği (yükseklikte m, eğimde derece).")]
        [Min(0.01f)] public float blend = 2f;
        [Range(0f, 1f)] public float strength = 1f;
        [Tooltip("Kenarları doğal göstermek için Perlin gürültüsü ölçeği (m). 0: kapalı.")]
        [Min(0f)] public float noiseScale = 0f;
        [Range(0f, 1f)] public float noiseAmount = 0f;
    }

    public List<Layer> layers = new List<Layer>();
    [Tooltip("Boş bırakılırsa terrain'in mevcut materyali kalır.")]
    public Material terrainMaterial;
    [Tooltip("Splat haritası çözünürlüğü (2'nin kuvveti).")]
    public int alphamapResolution = 512;
    [Tooltip("Blender'dan yükseklik geldiğinde yüzey kendiliğinden yeniden boyanır.")]
    public bool applyAfterBlenderImport = true;
}
