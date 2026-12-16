using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Blender materyal adı → Unity materyali eşlemesi (Assets/Art/Arena/ArtKit/ArenaMaterialMap.asset).
/// Sahibi sanat tarafıdır (takım arkadaşı). Eşleme iki yolla uygulanır:
/// - Apply Blender Edits: senkronun dokunduğu objelere.
/// - Temari > SE417 > Art > Apply Material Map To Arena (seviye sahibi): sahnedeki tüm uygun arena objelerine.
/// Elle atanmış materyaller korunur: kaynak materyal (adı bir Blender adına eşit), köprünün yer tutucusu ya da eşlemenin
/// hedeflerinden biri olmayan her materyal elle yapılmış bir seçim sayılır ve değiştirilmez. Tek bir objeye özel
/// görünüm için eşlemede hedef olarak kullanılmayan bir materyal ata.
/// </summary>
[CreateAssetMenu(fileName = "ArenaMaterialMap", menuName = "Temari/SE417/Art/Material Map")]
public class ArenaMaterialMap : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        [Tooltip("Blender'daki materyal adı (ör. AM_Roof_Kawara). Büyük/küçük harf önemsiz.")]
        public string blenderMaterial;
        [Tooltip("Bu Blender materyali yerine kullanılacak Unity materyali.")]
        public Material material;
    }

    public List<Entry> entries = new List<Entry>();

    /// <summary>Adlardan birine eşlenmiş materyal; yoksa null.</summary>
    public Material Find(params string[] names)
    {
        foreach (string n in names)
        {
            if (string.IsNullOrEmpty(n)) continue;
            foreach (Entry e in entries)
                if (e != null && e.material != null && string.Equals(e.blenderMaterial, n, StringComparison.OrdinalIgnoreCase))
                    return e.material;
        }
        return null;
    }

    /// <summary>Materyal bu eşlemenin hedeflerinden biri mi (daha önce eşlemeyle atanmış).</summary>
    public bool IsTarget(Material m)
    {
        if (m == null) return false;
        foreach (Entry e in entries)
            if (e != null && e.material == m) return true;
        return false;
    }
}
