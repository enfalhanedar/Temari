using UnityEngine;

/// <summary>
/// SE417 arenası: Temari'nin boyutunu, yemek modelinin collider'a hizasını ve kamera mesafesini ArenaPlayerSettings'ten uygular.
/// Yalnız SE417_OpenArena sahnesindeki Temari objesine eklenir; diğer levellerde yoktur.
/// - Awake (TemariController'dan önce): ölçek ballRadius'a göre ayarlanır; controller yarıçapı buradan okur.
/// - İlk Update (TemariToppings.Start'tan sonra, yumuşak gövde kurulmadan önce): yemek modeli, pirinç yüzeyi collider'a oturacak
///   şekilde ölçeklenir. Malzeme parçaları modelin çocuğu olduğu için birlikte ölçeklenir; yumuşak gövde, pirinç
///   taneleri ve kir parçaları yarıçapı ölçeklenmiş modelden ya da collider'dan okur.
/// </summary>
[DefaultExecutionOrder(-200)]
public class ArenaPlayer : MonoBehaviour
{
    [SerializeField] ArenaPlayerSettings settings;
    [Tooltip("Boşsa sahnedeki TemariCamera kullanılır.")]
    [SerializeField] TemariCamera playerCamera;

    /// <summary>
    /// Yalnız editörde, geçici top çapı testi (Temari > SE417 > Player Scale Test). Asset'e yazılmaz;
    /// editör oturumu boyunca SessionState'te tutulur, 0 = ayardaki ballRadius. Build'de her zaman ayar kullanılır.
    /// </summary>
    public const string EditorBallRadiusOverrideKey = "SE417.PlayerScaleTest.BallRadius";

    float BallRadius
    {
        get
        {
#if UNITY_EDITOR
            float o = UnityEditor.SessionState.GetFloat(EditorBallRadiusOverrideKey, 0f);
            if (o > 0f) return o;
#endif
            return settings.ballRadius;
        }
    }

    void Awake()
    {
        if (settings == null) { Debug.LogError("ArenaPlayer: Settings alanı boş.", this); return; }
        if (TryGetComponent(out SphereCollider col) && col.radius > 0f)
        {
            float s = BallRadius / col.radius;
            transform.localScale = new Vector3(s, s, s);
        }
        if (playerCamera == null) playerCamera = FindObjectOfType<TemariCamera>();
        if (playerCamera != null)
        {
            playerCamera.Configure(settings.cameraDistance, settings.cameraPivotHeight);
            playerCamera.ConfigureFollow(settings.cameraVerticalSmoothTime, settings.cameraMaxVerticalLag, settings.cameraSpeedPullback,
                                         settings.cameraPullbackSpeedRange.x, settings.cameraPullbackSpeedRange.y);
            playerCamera.ConfigureVerticalFollow(settings.cameraFallSmoothTime, settings.cameraSoftVerticalLimit);
            if (settings.cameraOrbitEnabled) playerCamera.ConfigureOrbit(settings.cameraOrbit);
        }
        GameSettings.ApplyDisplay();
        if (settings.gameplayEffects != null && !TryGetComponent(out GameplayEffectController _))
            gameObject.AddComponent<GameplayEffectController>().Bind(settings.gameplayEffects);
        if (settings.playerVfx != null && !TryGetComponent(out ArenaPlayerVfx _))
            gameObject.AddComponent<ArenaPlayerVfx>().Bind(settings.playerVfx);
    }

    void Start()
    {
        // DefaultExecutionOrder Start'ı da öne alır; yemek modeli TemariToppings.Start'ta eklenir. Hiza ilk Update'te,
        // yumuşak gövdenin kurulduğu ilk LateUpdate'ten önce yapılır.
        fitPending = settings != null && settings.fitDishToCollider;
        // Respawn'da kamera yumuşatmadan hedefin arkasına yerleşir (eski konumdan süzülmez).
        if (playerCamera != null && TryGetComponent(out TemariHealth health)) health.Respawned += playerCamera.Snap;
        if (settings != null && settings.riverStain != null && settings.riverStain.stainEnabled)
        {
            if (!TryGetComponent(out TemariRiverStain stain)) stain = gameObject.AddComponent<TemariRiverStain>();
            stain.Bind(settings.riverStain);
        }
    }

    bool fitPending;

    void Update()
    {
        if (!fitPending) return;
        fitPending = false;
        FitDish();
    }

    void FitDish()
    {
        Transform anchor = transform.Find("ToppingAnchor");
        if (anchor == null || anchor.childCount == 0) return;   // yer tutucular zaten collider yarıçapını kullanır
        Transform dish = anchor.GetChild(0);

        // En çok köşeli mesh pirinçtir; ortalama yarıçapı (dünya metresi) ölçülür.
        MeshFilter rice = null;
        foreach (MeshFilter mf in dish.GetComponentsInChildren<MeshFilter>(true))
            if (mf.sharedMesh != null && mf.sharedMesh.isReadable && (rice == null || mf.sharedMesh.vertexCount > rice.sharedMesh.vertexCount))
                rice = mf;
        if (rice == null) { Debug.LogWarning("ArenaPlayer: yemek modelinde okunabilir pirinç mesh'i yok; hiza yapılmadı.", this); return; }

        Vector3[] v = rice.sharedMesh.vertices;
        Matrix4x4 m = rice.transform.localToWorldMatrix;
        Vector3 c = transform.position;
        float sum = 0f;
        foreach (Vector3 p in v) sum += (m.MultiplyPoint3x4(p) - c).magnitude;
        float avg = sum / Mathf.Max(1, v.Length);
        if (avg < 0.01f) return;

        float radius = GetComponent<SphereCollider>().radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.y, transform.lossyScale.z);
        dish.localScale *= radius * settings.dishRadiusRatio / avg;
    }
}
