using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Arena ortam sesleri (rüzgâr, şelale, kuşlar, müzik): Assets/Art/Arena/ArtKit/Audio/. Sahibi sanat/ses tarafıdır.
/// ArenaAmbience oyunda her kayıt için bir AudioSource açar. Genel ses düzeyi Settings menüsündeki Volume'dur
/// (AudioListener.volume); burada ayrıca karıştırma gerekmez.
/// </summary>
[CreateAssetMenu(fileName = "ArenaAmbience", menuName = "Temari/SE417/Art/Ambience Set")]
public class ArenaAmbienceSet : ScriptableObject
{
    [Serializable]
    public class Loop
    {
        public string label;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 0.5f;
        [Tooltip("Kapalı: her yerde aynı duyulur (müzik, genel rüzgâr). Açık: position çevresinde 3D.")]
        public bool spatial;
        [Tooltip("Dünya konumu (spatial açıkken).")]
        public Vector3 position;
        [Min(0.1f)] public float minDistance = 5f;
        [Min(0.2f)] public float maxDistance = 60f;
    }

    public List<Loop> loops = new List<Loop>();
}
