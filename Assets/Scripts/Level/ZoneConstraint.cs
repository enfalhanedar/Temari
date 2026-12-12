using UnityEngine;

/// <summary>
/// Bir düşmanın gidebileceği yer: izinli bölge (boşsa her yer) ve yasak bölgeler.
/// Yalnızca soruyu cevaplar; hareket eden script'ler sorar (FleeingShrimp zıplamadan, WasabiMotor adım atmadan,
/// WasabiBrain hedef seçerken). Bileşen yoksa ya da alanlar boşsa davranış eskisi gibidir (Momentum Arena).
/// Kitchen'da Build Level ekler ve bağlar.
/// </summary>
public class ZoneConstraint : MonoBehaviour
{
    [Tooltip("Düşman bu bölgenin dışına çıkmaz. Boş = sınır yok.")]
    [SerializeField] LevelZone allowedZone;
    [Tooltip("Düşman bu bölgelere girmez (ör. tabak kaidesi).")]
    [SerializeField] LevelZone[] forbiddenZones = new LevelZone[0];

    /// <summary>Nokta izinli bölgede ve hiçbir yasak bölgede değil mi?</summary>
    public bool Allows(Vector3 point)
    {
        if (allowedZone != null && !allowedZone.Contains(point)) return false;
        foreach (LevelZone zone in forbiddenZones)
            if (zone != null && zone.Contains(point)) return false;
        return true;
    }
}
