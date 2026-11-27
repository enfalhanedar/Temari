using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Nişan alırken görünen yörünge (pirinç tanelerinden noktalı çizgi) ve düşüş noktasındaki ensō halkası.
/// Yol, topağın uçuşuyla aynı hesapla çizilir (RiceTrajectory.Simulate). Nişan bir hedefe kilitlendiğinde
/// ya da yol bir hedefe çarpacaksa renk değişir. TemariRiceThrower sahnenin kökünde oluşturur
/// (Temari'nin altında olsaydı topla birlikte dönerdi).
/// </summary>
public class RiceAimView : MonoBehaviour
{
    RiceSettings settings;
    LineRenderer line;
    Transform ring;
    MaterialPropertyBlock block;
    Renderer ringRenderer;
    readonly List<Vector3> points = new List<Vector3>();
    float shownTime;

    public static RiceAimView Create(RiceSettings settings)
    {
        var go = new GameObject("RiceAim");
        var view = go.AddComponent<RiceAimView>();
        view.Build(settings);
        return view;
    }

    void Build(RiceSettings s)
    {
        settings = s;
        block = new MaterialPropertyBlock();

        line = gameObject.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.sharedMaterial = s.aimLineMaterial;
        line.textureMode = LineTextureMode.Tile;
        line.widthMultiplier = s.aimLineWidth;
        line.numCapVertices = 0;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.alignment = LineAlignment.View;

        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "Ring";
        Destroy(quad.GetComponent<Collider>());
        ring = quad.transform;
        ring.SetParent(transform, false);
        ringRenderer = quad.GetComponent<Renderer>();
        ringRenderer.sharedMaterial = s.aimRingMaterial;
        ringRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ringRenderer.receiveShadows = false;

        SetVisible(false);
    }

    public void SetVisible(bool visible)
    {
        if (gameObject.activeSelf == visible) return;
        gameObject.SetActive(visible);
        shownTime = 0f;
    }

    public void Show(Vector3 origin, Vector3 velocity, Transform ignore, bool locked)
    {
        bool hit = RiceTrajectory.Simulate(origin, velocity, settings, ignore, points, out RaycastHit h);
        bool onTarget = locked || (hit && h.collider.GetComponentInParent<ISlowable>() != null);
        Color color = onTarget ? settings.aimTargetColor : settings.aimColor;

        // Çizgi: topağın hemen önünden başlar, sona doğru incelir.
        line.positionCount = points.Count;
        for (int i = 0; i < points.Count; i++) line.SetPosition(i, points[i]);
        line.startColor = color;
        line.endColor = new Color(color.r, color.g, color.b, color.a * 0.6f);
        if (line.sharedMaterial != null)
        {
            // Dokunun bir tekrarı bir nokta: tekrar sayısı dünya boyuna göre ayarlanır.
            line.GetPropertyBlock(block);
            block.SetVector("_MainTex_ST", new Vector4(1f / Mathf.Max(0.05f, settings.aimDotSpacing), 1f, 0f, 0f));
            line.SetPropertyBlock(block);
        }

        // Halka: düşüş noktasında yüzeye yatık; açılırken büyür, sonra hafifçe nefes alır.
        ring.gameObject.SetActive(hit);
        if (hit)
        {
            Vector3 normal = h.normal.sqrMagnitude > 0.5f ? h.normal : Vector3.up;
            ring.position = h.point + normal * 0.04f;
            ring.rotation = Quaternion.LookRotation(-normal) * Quaternion.Euler(0f, 0f, Time.time * 40f);
            shownTime += Time.deltaTime;
            float open = Mathf.SmoothStep(0.4f, 1f, Mathf.Clamp01(shownTime / 0.15f));
            float breathe = 1f + Mathf.Sin(Time.time * 6f) * 0.05f;
            ring.localScale = Vector3.one * settings.aimRingSize * open * breathe;

            ringRenderer.GetPropertyBlock(block);
            // Legacy parçacık shader'ı rengi 2 ile çarpar: yarısı verilir.
            block.SetColor("_TintColor", color * 0.5f);
            block.SetColor("_Color", color);
            block.SetColor("_BaseColor", color);
            ringRenderer.SetPropertyBlock(block);
        }
    }
}
