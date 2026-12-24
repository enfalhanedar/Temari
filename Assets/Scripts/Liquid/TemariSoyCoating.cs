using UnityEngine;

/// <summary>
/// Pirinç tanelerinin soya sosuyla kaplanması ve damlama (yalnızca görsel).
/// - Pirinç mesh'indeki her tane (bağlı köşe adası) ayrı takip edilir. Tane yalnız sos yüzeyinin altına girdiğinde boyanır;
///   her dalışta ve sosun içinde kaldıkça kahverengi boya birikir (tekrar tekrar yuvarlandıkça kaplama artar).
/// - Kaplama geçicidir: sostan çıkınca her tane kendi gecikmesiyle solar (önce ıslak parlaklık, sonra boya) ve
///   coatingSeconds içinde pirinç ilk haline döner. Yeniden dalış kaplamayı tazeler.
/// - Değerler köşe renklerine yazılır (R = 1 - boya, G = 1 - ıslaklık, B = tane başına rastgelelik). Köşe renkleri
///   mesh'in kendisinde olduğu için top döndükçe ve TemariSoftBody deforme ettikçe kaplama yerinde kalır.
/// - Kaseden çıktıktan sonra ıslak, aşağıda kalan tanelerden küçük damlalar düşer.
/// Malzeme parçalarına ve TemariDirt kırıntılarına dokunulmaz; topun fiziği değişmez.
/// SoySauceSurface tarafından top üzerine eklenir; ilk temasta kurulur (o ana kadar hiçbir şey değişmez).
/// Tane kaplaması RiceCoatingLayer'dadır (TemariRiverStain ile ortak); burada sos teması, damlama ve zamanlama kalır.
/// </summary>
public class TemariSoyCoating : MonoBehaviour
{
    SoySauceSurface surface;
    SoySauceSettings settings;
    TemariSoftBody softBody;
    Rigidbody body;

    RiceCoatingLayer coat;
    bool initialized, failed;
    float colorTimer, drip, dripAccumulator;

    /// <summary>Ortalama kaplama (0..1).</summary>
    public float Coverage => coat != null ? coat.Coverage : 0f;

    public void Bind(SoySauceSurface s, SoySauceSettings soy)
    {
        surface = s;
        settings = soy;
    }

    void Awake()
    {
        softBody = GetComponent<TemariSoftBody>();
        body = GetComponent<Rigidbody>();
    }

    void LateUpdate()
    {
        if (surface == null || settings == null || failed) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        bool inLiquid = surface.ImmersionDepth > 0f;
        if (!initialized)
        {
            if (!inLiquid) return;
            // Yumuşak gövde kendi mesh kopyasını kurmuş olmalı: kaplama o kopyanın köşe renklerine yazılır.
            if (softBody != null && softBody.enabled && softBody.VisualRadius <= 0f) return;
            Initialize();
            if (!initialized) return;
        }

        if (inLiquid) Contact(dt);
        else coat.ClearSubmerged();   // top sostan çıktı: son karede sosta kalan taneler de kurumaya başlar
        Dry(dt);
        Drip(dt, inLiquid);

        colorTimer -= dt;
        if (coat.dirty && colorTimer <= 0f)
        {
            coat.WriteColors();
            colorTimer = 1f / Mathf.Max(1f, settings.coatUpdateHz);
        }
    }

    // ------------------------------------------------------------------ kurulum

    void Initialize()
    {
        Transform anchor = transform.Find("ToppingAnchor");
        if (anchor == null) { failed = true; return; }
        MeshFilter rice = RiceCoatingLayer.FindRice(anchor);
        if (rice == null || !rice.sharedMesh.isReadable || settings.coatingShader == null)
        {
            Debug.LogWarning("TemariSoyCoating: Pirinç mesh'i okunamıyor ya da kaplama shader'ı atanmamış; kaplama kapalı.", this);
            failed = true;
            return;
        }

        coat = new RiceCoatingLayer(rice, softBody, 4711);

        // Taneler kaplama shader'ına geçer; orijinal renk ve parlaklık korunur.
        foreach (Material m in coat.CloneMaterials(settings.coatingShader, " (Soy)"))
        {
            if (m == null) continue;
            m.SetColor("_SoyColor", settings.stainColor);
            m.SetFloat("_StainStrength", settings.stainStrength);
            m.SetFloat("_WetDarken", settings.wetDarken);
            m.SetFloat("_WetGloss", settings.wetGloss);
            m.SetFloat("_StainGloss", settings.stainGloss);
        }
        initialized = true;
    }

    // ------------------------------------------------------------------ kaplama

    void Contact(float dt)
    {
        Transform rt = coat.rice.transform;
        Matrix4x4 l2w = rt.localToWorldMatrix;
        float scale = rt.lossyScale.x;
        float top = surface.RestHeight + settings.maxHeight;
        float dip = settings.stainPerDip, perSecond = settings.stainPerSecond * dt;
        Vector3[] center = coat.groupCenter;
        float[] reach = coat.groupReach;
        for (int g = 0; g < center.Length; g++)
        {
            Vector3 w = l2w.MultiplyPoint3x4(center[g]);
            float low = w.y - reach[g] * scale;
            coat.Dip(g, low < top && low < surface.HeightAt(w), dip, perSecond);
        }
    }

    /// <summary>Kaplama geçicidir: her tane coatingSeconds içinde pirincin ilk haline döner (RiceCoatingLayer.Dry).</summary>
    void Dry(float dt)
    {
        coat.Dry(dt,
            Mathf.Max(0.1f, settings.coatingSeconds),
            Mathf.Clamp(settings.coatingFadeVariation, 0f, 0.8f),
            Mathf.Clamp(settings.wetFadeFraction, 0.1f, 1f));
    }

    // ------------------------------------------------------------------ damlama

    /// <summary>
    /// Kaseden çıkınca damlama başlar ve dripSeconds ile azalır. Damla, ıslak tanelerden en aşağıdakinden kopar
    /// (rastgele birkaç aday arasından), topun hızının bir kısmını alır.
    /// </summary>
    void Drip(float dt, bool inLiquid)
    {
        if (inLiquid) { drip = 1f; dripAccumulator = 0f; return; }
        if (drip <= 0.02f) return;
        drip *= Mathf.Exp(-dt / Mathf.Max(0.1f, settings.dripSeconds));
        dripAccumulator += settings.dripRate * drip * dt;
        if (dripAccumulator < 1f) return;
        dripAccumulator -= 1f;

        Transform rt = coat.rice.transform;
        Matrix4x4 l2w = rt.localToWorldMatrix;
        Vector3[] center = coat.groupCenter;
        float[] wet = coat.wet;
        int best = -1;
        float bestY = float.MaxValue;
        for (int attempt = 0; attempt < 24; attempt++)
        {
            int g = Random.Range(0, center.Length);
            if (wet[g] < 0.4f) continue;
            float y = l2w.MultiplyPoint3x4(center[g]).y;
            if (y < bestY) { bestY = y; best = g; }
        }
        if (best < 0) return;
        Vector3 at = l2w.MultiplyPoint3x4(center[best]) + Vector3.down * coat.groupReach[best] * rt.lossyScale.x;
        Vector3 v = (body != null ? body.velocity * 0.7f : Vector3.zero) + Random.insideUnitSphere * 0.05f;
        surface.Droplets.Spawn(at, v, Random.Range(settings.dripSize.x, settings.dripSize.y));
    }
}
