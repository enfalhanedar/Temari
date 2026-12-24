using NUnit.Framework;
using UnityEngine;

/// <summary>Seyrek kontrol noktası bağı (seçenek D): ağırlıklar, determinizm, kaynak mesh'in değişmemesi.</summary>
public class ToppingSparseBindingTests
{
    static Vector3[] Cloud(int n, int seed)
    {
        var r = new System.Random(seed);
        var v = new Vector3[n];
        for (int i = 0; i < n; i++) v[i] = new Vector3((float)r.NextDouble(), (float)r.NextDouble() * 0.3f, (float)r.NextDouble() * 2f);
        return v;
    }

    [Test]
    public void Weights_SumToOne_AndIndicesInRange()
    {
        var b = new ToppingSparseBinding(Cloud(500, 1), 32);
        Assert.AreEqual(32, b.ControlCount);
        for (int i = 0; i < 500; i++)
        {
            float sum = 0f;
            for (int k = 0; k < ToppingSparseBinding.Neighbours; k++)
            {
                int o = i * ToppingSparseBinding.Neighbours + k;
                Assert.That(b.idx[o], Is.InRange(0, b.ControlCount - 1));
                Assert.That(b.w[o], Is.GreaterThanOrEqualTo(0f));
                sum += b.w[o];
            }
            Assert.AreEqual(1f, sum, 1e-5f);
        }
    }

    [Test]
    public void Build_IsDeterministic()
    {
        var v = Cloud(800, 7);
        var a = new ToppingSparseBinding(v, 48);
        var b = new ToppingSparseBinding(v, 48);
        CollectionAssert.AreEqual(a.controls, b.controls);
        CollectionAssert.AreEqual(a.idx, b.idx);
        CollectionAssert.AreEqual(a.w, b.w);
    }

    [Test]
    public void Evaluate_ZeroOffsetsGiveRest_UniformOffsetTranslates()
    {
        var v = Cloud(300, 3);
        var b = new ToppingSparseBinding(v, 24);
        var ctrl = new Vector4[ToppingSparseBinding.MaxControls];
        var o = new Vector3[v.Length];
        b.Evaluate(ctrl, o);
        for (int i = 0; i < v.Length; i++) Assert.AreEqual(0f, (o[i] - v[i]).magnitude, 1e-6f);
        var d = new Vector3(0.1f, -0.2f, 0.05f);
        for (int c = 0; c < b.ControlCount; c++) ctrl[c] = d;
        b.Evaluate(ctrl, o);
        for (int i = 0; i < v.Length; i++) Assert.AreEqual(0f, (o[i] - (v[i] + d)).magnitude, 1e-5f);
    }

    [Test]
    public void ControlCount_IsClamped()
    {
        Assert.AreEqual(5, new ToppingSparseBinding(Cloud(5, 2), 32).ControlCount);
        Assert.AreEqual(ToppingSparseBinding.MaxControls, new ToppingSparseBinding(Cloud(400, 2), 500).ControlCount);
    }

    [Test]
    public void GpuMesh_AddsUvChannels_SourceUnchanged()
    {
        var src = new Mesh();
        var v = Cloud(60, 4);
        src.vertices = v;
        var tris = new int[60];
        for (int i = 0; i < 60; i++) tris[i] = i;
        src.triangles = tris;
        var b = new ToppingSparseBinding(src.vertices, 16);
        Mesh gpu = b.GpuMesh(src);
        try
        {
            Assert.AreNotSame(src, gpu);
            Assert.IsFalse(src.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord2));
            CollectionAssert.AreEqual(v, src.vertices);
            var uv2 = new System.Collections.Generic.List<Vector4>();
            var uv3 = new System.Collections.Generic.List<Vector4>();
            gpu.GetUVs(2, uv2);
            gpu.GetUVs(3, uv3);
            Assert.AreEqual(60, uv2.Count);
            for (int i = 0; i < 60; i++)
            {
                int o = i * 4;
                Assert.AreEqual(new Vector4(b.idx[o], b.idx[o + 1], b.idx[o + 2], b.idx[o + 3]), uv2[i]);
                Assert.AreEqual(1f, uv3[i].x + uv3[i].y + uv3[i].z + uv3[i].w, 1e-5f);
            }
            Assert.AreSame(gpu, b.GpuMesh(src));   // paylaşılır, bir kez kurulur
        }
        finally
        {
            b.Release();
            Object.DestroyImmediate(src);
        }
    }
}
