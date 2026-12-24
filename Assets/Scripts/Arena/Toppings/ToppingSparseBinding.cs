using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Seyrek kontrol noktası bağı (seçenek D; saf veri, sahneye dokunmaz). Bir kaynak mesh için mesh uzayında:
/// - en fazla MaxControls kontrol noktası, en uzak nokta örneklemesiyle (deterministik: ilk nokta ağırlık merkezine en uzak köşe),
/// - her köşe için en yakın Neighbours kontrol noktası ve Gauss ağırlıkları (toplamı 1).
/// Köşe kayması = Σ ağırlık · kontrol kayması. Kaynak geometri değişmez; GPU yolu için UV2/UV3'lü bir kopya üretilir.
/// </summary>
public sealed class ToppingSparseBinding
{
    public const int MaxControls = 64;
    public const int Neighbours = 4;

    public readonly Vector3[] rest;       // kaynak köşeler (mesh uzayı)
    public readonly Vector3[] controls;   // kontrol noktaları (mesh uzayı; her biri bir köşe)
    public readonly int[] idx;            // köşe başına Neighbours kontrol indeksi
    public readonly float[] w;            // köşe başına Neighbours ağırlık
    Mesh gpuMesh;

    public int ControlCount => controls.Length;

    public ToppingSparseBinding(Vector3[] vertices, int controlCount)
    {
        rest = vertices;
        int n = vertices.Length;
        int m = Mathf.Clamp(controlCount, 1, Mathf.Min(MaxControls, Mathf.Max(1, n)));
        controls = new Vector3[m];
        idx = new int[n * Neighbours];
        w = new float[n * Neighbours];
        if (n == 0) return;

        // En uzak nokta örneklemesi.
        Vector3 c = Vector3.zero;
        for (int i = 0; i < n; i++) c += vertices[i];
        c /= n;
        int first = 0;
        float best = -1f;
        for (int i = 0; i < n; i++) { float d = (vertices[i] - c).sqrMagnitude; if (d > best) { best = d; first = i; } }
        var minD = new float[n];
        for (int i = 0; i < n; i++) minD[i] = float.MaxValue;
        int pick = first;
        for (int k = 0; k < m; k++)
        {
            controls[k] = vertices[pick];
            int next = 0;
            float far = -1f;
            for (int i = 0; i < n; i++)
            {
                float d = (vertices[i] - controls[k]).sqrMagnitude;
                if (d < minD[i]) minD[i] = d;
                if (minD[i] > far) { far = minD[i]; next = i; }
            }
            pick = next;
        }

        // Köşe başına en yakın Neighbours kontrol ve Gauss ağırlığı (σ = en uzak komşu mesafesinin yarısı).
        var nd = new float[Neighbours];
        var ni = new int[Neighbours];
        int kk = Mathf.Min(Neighbours, m);
        for (int i = 0; i < n; i++)
        {
            for (int k = 0; k < Neighbours; k++) { nd[k] = float.MaxValue; ni[k] = 0; }
            Vector3 v = vertices[i];
            for (int j = 0; j < m; j++)
            {
                float d = (v - controls[j]).sqrMagnitude;
                if (d >= nd[kk - 1]) continue;
                int s = kk - 1;
                while (s > 0 && nd[s - 1] > d) { nd[s] = nd[s - 1]; ni[s] = ni[s - 1]; s--; }
                nd[s] = d; ni[s] = j;
            }
            float sigma2 = Mathf.Max(1e-12f, nd[kk - 1] * 0.25f);   // (0.5 · d_k)²
            float sum = 0f;
            int o = i * Neighbours;
            for (int k = 0; k < Neighbours; k++)
            {
                float wk = k < kk ? Mathf.Exp(-nd[k] / (2f * sigma2)) : 0f;
                idx[o + k] = k < kk ? ni[k] : ni[0];
                w[o + k] = wk;
                sum += wk;
            }
            for (int k = 0; k < Neighbours; k++) w[o + k] /= sum;
        }
    }

    /// <summary>Kontrol kaymalarından (mesh uzayı) köşeleri yazar: rest + Σ w · d.</summary>
    public void Evaluate(Vector4[] controlOffsets, Vector3[] into)
    {
        for (int i = 0; i < rest.Length; i++)
        {
            int o = i * Neighbours;
            Vector4 a = controlOffsets[idx[o]], b = controlOffsets[idx[o + 1]], c = controlOffsets[idx[o + 2]], d = controlOffsets[idx[o + 3]];
            float wa = w[o], wb = w[o + 1], wc = w[o + 2], wd = w[o + 3];
            Vector3 r = rest[i];
            into[i] = new Vector3(r.x + a.x * wa + b.x * wb + c.x * wc + d.x * wd,
                                  r.y + a.y * wa + b.y * wb + c.y * wc + d.y * wd,
                                  r.z + a.z * wa + b.z * wb + c.z * wc + d.z * wd);
        }
    }

    /// <summary>GPU yolu: kaynak mesh'in UV2 (indeksler) ve UV3 (ağırlıklar) eklenmiş kopyası. Bir kez kurulur, paylaşılır.</summary>
    public Mesh GpuMesh(Mesh source)
    {
        if (gpuMesh != null) return gpuMesh;
        gpuMesh = Object.Instantiate(source);
        gpuMesh.name = source.name + " (Sparse)";
        int n = rest.Length;
        var ci = new List<Vector4>(n);
        var cw = new List<Vector4>(n);
        for (int i = 0; i < n; i++)
        {
            int o = i * Neighbours;
            ci.Add(new Vector4(idx[o], idx[o + 1], idx[o + 2], idx[o + 3]));
            cw.Add(new Vector4(w[o], w[o + 1], w[o + 2], w[o + 3]));
        }
        gpuMesh.SetUVs(2, ci);
        gpuMesh.SetUVs(3, cw);
        Bounds b = source.bounds;
        b.Expand(b.size.magnitude * 0.35f);   // kayma shader'da: sınırlar bir kez genişletilir
        gpuMesh.bounds = b;
        return gpuMesh;
    }

    public void Release()
    {
        if (gpuMesh == null) return;
        if (Application.isPlaying) Object.Destroy(gpuMesh); else Object.DestroyImmediate(gpuMesh);
        gpuMesh = null;
    }
}
