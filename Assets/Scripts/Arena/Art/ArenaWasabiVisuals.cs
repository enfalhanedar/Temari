using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Challenge wasabi varyantı → görsel profil listesi. Arena_Art prefab'ında durur (sanat tarafı).
/// ChallengeWasabiSpawn doğurduğu wasabi'ye buradaki profili uygular; liste boşsa ya da varyant yoksa varsayılan görünüm.
/// Oynanış asset'lerinde (WasabiVariant, WasabiSettings) görsel referansı yoktur.
/// </summary>
public class ArenaWasabiVisuals : MonoBehaviour
{
    [Serializable]
    public class Entry
    {
        [Tooltip("Oynanış varyantı (Assets/Data/Arena/Wasabi). Yalnız okunur; değiştirilmez.")]
        public WasabiVariant variant;
        public WasabiVisualProfile profile;
    }

    public List<Entry> entries = new List<Entry>();

    public static WasabiVisualProfile Find(WasabiVariant variant)
    {
        if (variant == null) return null;
        foreach (ArenaWasabiVisuals set in FindObjectsOfType<ArenaWasabiVisuals>())
            foreach (Entry e in set.entries)
                if (e != null && e.variant == variant && e.profile != null) return e.profile;
        return null;
    }
}
