using System;
using UnityEngine;

/// <summary>
/// Checkpoint: Temari bölgesine (aynı objedeki LevelZone) girince düşüşlerde buraya döner (TemariHealth.SetRespawnPoint).
/// Dönüş noktası objenin konumudur; Build Level onu zemine, topun merkez yüksekliğine oturtur.
/// En son girilen checkpoint geçerlidir. Kitchen'da Blender'daki SPAWN_Checkpoint_NN işaretlerinden kurulur.
/// UI ve ses Activated olayını dinler.
/// </summary>
[RequireComponent(typeof(LevelZone))]
public class Checkpoint : MonoBehaviour
{
    [Tooltip("Boş bırakılırsa sahnedeki Temari bulunur.")]
    [SerializeField] TemariHealth temari;

    /// <summary>Bir checkpoint etkinleşince çağrılır.</summary>
    public static event Action<Checkpoint> Activated;

    public bool IsCurrent => temari != null && temari.RespawnPoint == transform;

    LevelZone zone;

    void Start()
    {
        zone = GetComponent<LevelZone>();
        if (temari == null) temari = FindObjectOfType<TemariHealth>();
    }

    void Update()
    {
        if (temari == null || temari.IsDead || IsCurrent) return;
        if (!zone.Contains(temari.transform.position)) return;
        temari.SetRespawnPoint(transform);
        Activated?.Invoke(this);
    }
}
