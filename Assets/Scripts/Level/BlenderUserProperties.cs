using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Blender'da objeye eklenen özel sayısal özellikler (Custom Properties), FBX import'unda buraya yazılır
/// (BlenderModelPostprocessor, yalnızca mutfak FBX'leri). Ör. chopstick kökündeki "speedMultiplier".
/// Kurulum araçları bu değerleri okuyup gameplay bileşenlerine aktarır. Oyunda başka bir işlevi yoktur.
/// </summary>
public class BlenderUserProperties : MonoBehaviour
{
    [Serializable]
    public struct Entry
    {
        public string name;
        public float value;
    }

    public List<Entry> values = new List<Entry>();

    public bool TryGet(string key, out float value)
    {
        foreach (Entry e in values)
            if (e.name == key) { value = e.value; return true; }
        value = 0f;
        return false;
    }
}
