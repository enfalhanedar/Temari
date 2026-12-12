using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Temari/Liquid kullanan yüzey (soya sosu, havuz, su teknesi).
/// - Kameranın derinlik dokusunu açar (shader kenar ve derinlik rengini buradan hesaplar).
/// - Temari yüzeyin üstündeyse shader'a temas konumunu verir: çevresinde halkalar yayılır, top çıkınca söner.
/// Collider gerektirmez; yüzeyin sınırları renderer'dan alınır. Yalnızca görseldir (ıslanma etkisi sonra eklenecek).
/// </summary>
[RequireComponent(typeof(Renderer))]
public class LiquidSurface : MonoBehaviour
{
    static readonly int ContactId = Shader.PropertyToID("_TemariContact");
    static readonly List<LiquidSurface> active = new List<LiquidSurface>();
    static float strength;
    static Vector3 lastPos;
    static TemariController temari;     // sahne değişince Unity null'lar, yeniden bulunur

    [SerializeField] AmbienceSettings settings;

    Renderer rend;

    void Awake() => rend = GetComponent<Renderer>();

    void OnEnable()
    {
        active.Add(this);
        Camera cam = Camera.main;
        if (cam != null) cam.depthTextureMode |= DepthTextureMode.Depth;
    }

    void OnDisable() => active.Remove(this);

    void LateUpdate()
    {
        // Bütün yüzeyler için tek hesap: listenin ilk elemanı yapar.
        if (active.Count == 0 || active[0] != this) return;
        if (temari == null) temari = FindObjectOfType<TemariController>();
        bool touching = false;
        Vector3 pos = lastPos;
        if (temari != null)
        {
            pos = temari.transform.position;
            float height = settings != null ? settings.contactHeight : 0.7f;
            foreach (LiquidSurface s in active)
            {
                Bounds b = s.rend.bounds;
                if (pos.x < b.min.x || pos.x > b.max.x || pos.z < b.min.z || pos.z > b.max.z) continue;
                if (Mathf.Abs(pos.y - b.center.y) <= height) { touching = true; break; }
            }
        }
        float fade = settings != null ? settings.contactFade : 2.5f;
        strength = Mathf.MoveTowards(strength, touching ? 1f : 0f, Time.deltaTime * fade);
        if (touching) lastPos = pos;
        Shader.SetGlobalVector(ContactId, new Vector4(lastPos.x, lastPos.y, lastPos.z, strength));
    }
}
