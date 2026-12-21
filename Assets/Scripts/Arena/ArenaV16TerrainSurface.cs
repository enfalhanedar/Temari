using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// V16 terrain yüzeyi: Blender'daki "V16 • pastel ground" materyalinin Unity karşılığı (yalnız SE417 arenası).
/// Blender'da elle boyanan V16_zemin renk katmanı (R toprak, G yosun, B patika, A yamaç) ve çimin büyük ölçekli
/// gürültü tonu splat ağırlıklarına çevrilir; dokular ve ölçekler Blender materyalinden gelir.
/// Uygulama: Temari > SE417 > Terrain > Apply V16 Surface. Yükseklik ve collider'a dokunulmaz.
/// </summary>
[CreateAssetMenu(fileName = "ArenaV16TerrainSurface", menuName = "Temari/SE417/V16 Terrain Surface")]
public class ArenaV16TerrainSurface : ScriptableObject
{
    [Serializable]
    public class Layer
    {
        [Tooltip("Splat kanalı adı; Blender bake'indeki sırayla aynı olmalı.")]
        public string name;
        [Tooltip("Kaynak klasördeki PNG (Blender bake çıktısı).")]
        public string textureFile;
        [Tooltip("Dokunun tekrar boyu (m). Blender Mapping ölçeğinin tersi.")]
        public float tileSize = 5f;
        [Range(0f, 1f)] public float smoothness = 0.05f;
        [Range(0f, 1f)] public float metallic = 0f;
    }

    [Tooltip("Blender bake klasörü (Unity proje klasörüne göre).")]
    public string sourceFolder = "../Blender/SE417_Arena/v16_terrain_surface";
    [Tooltip("Ağırlık dosyası: 1025 x 1025 x katman sayısı, float32, satır = Unity z, sütun = Unity x.")]
    public string weightsFile = "v16_zemin_weights_1025x1025x6_f32.raw";
    public int sourceResolution = 1025;
    [Tooltip("Splat haritası çözünürlüğü (2'nin kuvveti).")]
    public int alphamapResolution = 1024;
    [Tooltip("Dokuların en büyük boyu (Intel UHD için 1024).")]
    public int maxTextureSize = 1024;
    [Tooltip("Blender'da düz (FLAT) projeksiyon eksenleri Unity'de ters (x → -x, y → -z); dokular 180° döndürülmüş gelir, faz bu değerle hizalanır.")]
    public float blenderOriginOffset = 135f;
    public List<Layer> layers = new List<Layer>();
}
