using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Zemin türlerinin Temari'nin hareketine etkisi. Yüzey, altındaki collider'ın fizik materyalinden tanınır
/// (ör. terrain'in "Soil" materyali). Listede olmayan yüzeyler (ahşap platformlar, rampalar) normal davranır.
/// TemariSettings'teki "surfaces" alanına bağlanır (Temari > Setup Surfaces).
/// </summary>
[CreateAssetMenu(fileName = "SurfaceSettings", menuName = "Temari/Surface Settings")]
public class SurfaceSettings : ScriptableObject
{
    [Serializable]
    public class Surface
    {
        [Tooltip("Görünen ad (kayıt ve hata ayıklama için).")]
        public string name = "Soil";
        [Tooltip("Bu yüzeyi tanıtan fizik materyali (collider'daki).")]
        public PhysicMaterial material;
        [Tooltip("İvme çarpanı: 0.7 = hızlanmak %30 daha zor.")]
        [Range(0.1f, 1.5f)] public float accelerationMultiplier = 0.7f;
        [Tooltip("En yüksek hız çarpanı (boost dahil).")]
        [Range(0.1f, 1.5f)] public float maxSpeedMultiplier = 0.85f;
        [Tooltip("Yuvarlanma direnci (m/s²): yerdeyken hızı her zaman biraz azaltır. Yokuş aşağı kazanılan momentum da daha çabuk söner.")]
        [Min(0f)] public float rollingResistance = 1.2f;
        [Tooltip("Sınırın üstündeki hızın sönme hızı çarpanı (iniş ve savrulma sonrası).")]
        [Range(0.5f, 5f)] public float overSpeedBrakingMultiplier = 2f;
        [Tooltip("Kirlenme (yalnızca görsel): bu yüzeyde yuvarlandıkça Temari kirlenir mi?")]
        public bool dirties = true;
    }

    public List<Surface> surfaces = new List<Surface> { new Surface() };

    /// <summary>Fizik materyaline karşılık gelen yüzey; yoksa null (normal zemin).</summary>
    public Surface Find(PhysicMaterial material)
    {
        if (material == null) return null;
        foreach (Surface s in surfaces)
            if (s.material == material) return s;
        // Unity çalışırken collider materyalinin kopyasını verebilir ("Soil (Instance)"): adla da eşleştirilir.
        string name = material.name.Replace(" (Instance)", "");
        foreach (Surface s in surfaces)
            if (s.material != null && s.material.name == name) return s;
        return null;
    }
}
