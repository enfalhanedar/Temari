using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ArenaAmbienceSet'teki döngüleri oyun başında çalar (yalnız Play Mode'da). Arena_Art prefab'ının Audio alt objesinde durur.
/// </summary>
public class ArenaAmbience : MonoBehaviour
{
    public ArenaAmbienceSet set;

    readonly List<AudioSource> sources = new List<AudioSource>();
    readonly List<float> volumes = new List<float>();
    float appliedGain = 1f;

    void Start()
    {
        if (set == null) return;
        foreach (ArenaAmbienceSet.Loop l in set.loops)
        {
            if (l == null || l.clip == null) continue;
            var go = new GameObject("Ambience_" + (string.IsNullOrEmpty(l.label) ? l.clip.name : l.label));
            go.transform.SetParent(transform, false);
            if (l.spatial) go.transform.position = l.position;
            var src = go.AddComponent<AudioSource>();
            src.clip = l.clip;
            src.loop = true;
            src.volume = l.volume;
            src.spatialBlend = l.spatial ? 1f : 0f;
            src.minDistance = l.minDistance;
            src.maxDistance = Mathf.Max(l.minDistance + 0.1f, l.maxDistance);
            src.rolloffMode = AudioRolloffMode.Linear;
            src.playOnAwake = false;
            src.Play();
            sources.Add(src);
            volumes.Add(l.volume);
        }
    }

    /// <summary>Önemli bir ses (ör. malzeme toplama) çalarken ortam sesleri de kısılır.</summary>
    void Update()
    {
        float gain = FeedbackPlayer.DuckGain;
        if (gain == appliedGain) return;
        appliedGain = gain;
        for (int i = 0; i < sources.Count; i++) sources[i].volume = volumes[i] * gain;
    }
}
