using UnityEngine;

/// <summary>
/// Güneş gölgesinin menzilini (mesafe ve kademe) yalnızca bu sahne açıkken değiştirir. Gölge menzili proje
/// genelindeki Quality ayarıdır; bileşen açılırken eski değerleri saklar, kapanırken (sahne değişince, Play Mode
/// bitince) geri yükler. Böylece Momentum Arena ve menü kendi değerleriyle çalışır.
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
        if (settings == null) return;
        previousDistance = QualitySettings.shadowDistance;
        previousCascades = QualitySettings.shadowCascades;
        QualitySettings.shadowDistance = settings.shadowDistance;
        // Unity yalnızca 1, 2 ve 4 kademeyi destekler.
        QualitySettings.shadowCascades = settings.shadowCascades >= 4 ? 4 : settings.shadowCascades >= 2 ? 2 : 1;
        applied = true;
    }

    void OnDisable()
    {
        if (!applied) return;
        QualitySettings.shadowDistance = previousDistance;
        QualitySettings.shadowCascades = previousCascades;
        applied = false;
    }
}
