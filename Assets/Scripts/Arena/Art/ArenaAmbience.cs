using UnityEngine;

/// <summary>
/// ArenaAmbienceSet'teki döngüleri oyun başında çalar (yalnız Play Mode'da). Arena_Art prefab'ının Audio alt objesinde durur.
/// </summary>
public class ArenaAmbience : MonoBehaviour
{
    public ArenaAmbienceSet set;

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
        }
    }
}
