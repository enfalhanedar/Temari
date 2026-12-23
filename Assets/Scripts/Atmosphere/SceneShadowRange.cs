using UnityEngine;

/// <summary>
/// Güneş gölgesinin menzilini (mesafe ve kademe) yalnızca bu sahne açıkken değiştirir. Gölge menzili proje
/// genelindeki Quality ayarıdır; bileşen açılırken eski değerleri saklar, kapanırken (sahne değişince, Play Mode
/// bitince) geri yükler. Böylece Momentum Arena ve menü kendi değerleriyle çalışır.
/// Grafik kademesi oyun sırasında değişirse (GameSettings.QualityLevel) önce eski kademenin değerleri geri yüklenir,
/// sonra yeni kademenin değerleri saklanıp sahne değerleri yeniden uygulanır; bir kademenin değeri diğerine yazılmaz.
/// AmbienceSettings.minQualityLevel altındaki kademelerde uygulanmaz (P1: yalnız High ve üstü); 0 iken her kademede uygulanır.
/// Kitchen'da güneş objesine eklenir (Temari > Kitchen > Build Level). Değerler AmbienceSettings'tedir.
/// </summary>
public class SceneShadowRange : MonoBehaviour
{
    [SerializeField] AmbienceSettings settings;

    float previousDistance;
    int previousCascades;
    bool applied;

    void OnEnable()
    {
        GameSettings.QualityLevelChanging += Restore;
        GameSettings.QualityLevelChanged += Apply;
        Apply();
    }

    void OnDisable()
    {
        GameSettings.QualityLevelChanging -= Restore;
        GameSettings.QualityLevelChanged -= Apply;
        Restore();
    }

    void Apply()
    {
        // Düşük kademeler (minQualityLevel altı) kendi Quality gölge ayarlarıyla kalır; bu kademede hiçbir şey yazılmaz.
        if (settings == null || applied || QualitySettings.GetQualityLevel() < settings.minQualityLevel) return;
        previousDistance = QualitySettings.shadowDistance;
        previousCascades = QualitySettings.shadowCascades;
        QualitySettings.shadowDistance = settings.shadowDistance;
        // Unity yalnızca 1, 2 ve 4 kademeyi destekler.
        QualitySettings.shadowCascades = settings.shadowCascades >= 4 ? 4 : settings.shadowCascades >= 2 ? 2 : 1;
        applied = true;
    }

    void Restore()
    {
        if (!applied) return;
        QualitySettings.shadowDistance = previousDistance;
        QualitySettings.shadowCascades = previousCascades;
        applied = false;
    }
}
