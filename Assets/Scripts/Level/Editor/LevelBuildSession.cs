using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Kurulum araçlarının sahneyi baştan kurmadan, yalnızca gerekeni güncellemesi için ortak kurallar (LevelBuildLedger ile):
/// - GetOrCreate: obje varsa onu verir (ayarları güncellenir, konumuna dokunulmaz); yoksa kurar. Unity'de silinmişse
///   (kaydı var, kendisi yok) null döner ve yeniden kurulmaz.
/// - Place: obje en son araç nereye koyduysa oradaysa Blender'daki yeni hedefe taşınır; Unity'de taşınmışsa bırakılır.
/// - Sweep: bu çalıştırmada üretilmeyen (Blender'da işareti kalkmış) objeler, Unity'de dokunulmamışsa kaldırılır.
/// Bütün değişiklikler Undo'ludur.
/// </summary>
public sealed class LevelBuildSession
{
    const float PositionTolerance = 0.002f;
    const float AngleTolerance = 0.05f;
    const float ScaleTolerance = 0.0005f;

    readonly LevelBuildLedger ledger;
    readonly string undoName;
    readonly HashSet<string> produced = new HashSet<string>();
    readonly HashSet<string> adopted = new HashSet<string>();

    public int Created { get; private set; }
    public int Kept { get; private set; }
    public int Moved { get; private set; }
    public int SkippedDeleted { get; private set; }
    public readonly List<string> KeptNames = new List<string>();
    public readonly List<string> DeletedNames = new List<string>();

    public LevelBuildLedger Ledger => ledger;

    public LevelBuildSession(LevelBuildLedger ledger, string undoName)
    {
        this.ledger = ledger;
        this.undoName = undoName;
        Undo.RecordObject(ledger, undoName);
    }

    /// <summary>Kayıt defterini verilen kökte bulur ya da ekler.</summary>
    public static LevelBuildLedger EnsureLedger(GameObject host, string undoName)
    {
        var l = host.GetComponent<LevelBuildLedger>();
        return l != null ? l : Undo.AddComponent<LevelBuildLedger>(host);
    }

    /// <summary>Sahnede adıyla bir kök: varsa o, yoksa yeni (kök objeler kayıt gerektirmez, silinmez).</summary>
    public static Transform EnsureRoot(Scene scene, string name, string undoName)
    {
        foreach (GameObject g in scene.GetRootGameObjects())
            if (g.name == name) return g.transform;
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, undoName);
        return go.transform;
    }

    public bool WasDeleted(string key) => ledger.Get(key) != null;

    /// <summary>
    /// parent altında adı 'name' olan obje. Yoksa ve daha önce kurulmamışsa yeni bir obje kurulur (created = true).
    /// Daha önce kurulup Unity'de silinmişse (ya da başka bir köke taşınmışsa) null döner.
    /// </summary>
    public GameObject GetOrCreate(Transform parent, string name, out bool created, string key = null)
    {
        key = key ?? name;
        created = false;
        produced.Add(key);
        // Yalnızca kendi kökünde aranır: başka bir yere taşınan obje kullanıcınındır (kurulmaz, dokunulmaz).
        Transform found = parent != null ? parent.Find(name) : null;
        if (found != null)
        {
            if (ledger.Get(key) == null) adopted.Add(key);
            return found.gameObject;
        }
        if (ledger.Get(key) != null)
        {
            SkippedDeleted++;
            DeletedNames.Add(name);
            return null;
        }
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, undoName);
        if (parent != null) go.transform.SetParent(parent, false);
        created = true;
        Created++;
        return go;
    }

    /// <summary>Var olan bir objeyi (ör. prefab örneği) bu çalıştırmada üretilmiş sayar; kayıtsızsa sahiplenir.</summary>
    public void Claim(string key)
    {
        produced.Add(key);
        if (ledger.Get(key) == null) adopted.Add(key);
    }

    /// <summary>Yeni kurulan objeyi kayda geçirir (GetOrCreate dışında kurulanlar için, ör. prefab örnekleri).</summary>
    public void RegisterCreated(string key)
    {
        produced.Add(key);
        Created++;
    }

    /// <summary>
    /// Objeyi hedefe koyar, Unity'de elle değiştirilmediyse. Karar: kayıttaki son yerleşimle aynıysa (dokunulmamış) ya da
    /// kaydı yoksa yeni hedef uygulanır. Kayıt yokken bulunan (eski sahneden sahiplenilen) obje, hedeften farklıysa
    /// elle taşınmış sayılır ve bırakılır. Konum/dönüş dünya uzayında, ölçek yerel.
    /// </summary>
    public bool Place(Transform t, string key, Vector3 position, Quaternion rotation, Vector3 scale) =>
        Place(t, key, position, rotation, scale, true);

    /// <summary>Ölçek kararı dışında (ölçeği bir ayar asset'i belirleyen objeler için).</summary>
    public bool Place(Transform t, string key, Vector3 position, Quaternion rotation) =>
        t != null && Place(t, key, position, rotation, t.localScale, false);

    bool Place(Transform t, string key, Vector3 position, Quaternion rotation, Vector3 scale, bool checkScale)
    {
        if (t == null) return false;
        LevelBuildLedger.Entry e = ledger.Get(key);
        if (e == null && adopted.Contains(key))
            e = ledger.Record(key, position, rotation, scale);   // önceki kurulum hedefe koymuştu varsayılır
        if (e != null && !checkScale) e.scale = t.localScale;

        bool untouched = e == null || Matches(t, e.position, e.rotation, e.scale);
        bool atTarget = Matches(t, position, rotation, scale);
        if (untouched && !atTarget)
        {
            Undo.RecordObject(t, undoName);
            t.SetPositionAndRotation(position, rotation);
            if (checkScale) t.localScale = scale;
            Moved++;
        }
        else if (!untouched && !atTarget)
        {
            Kept++;
            KeptNames.Add(t.name);
            return false;     // elle düzenlenmiş: kayıt da değişmez, ikisi farklı kaldıkça korunur
        }
        ledger.Record(key, position, rotation, scale);
        return true;
    }

    /// <summary>
    /// Başka bir objeye bağlı yardımcıyı (ör. mochinin un bulutu) her zaman hedefe koyar: kendi başına anlamı olmayan,
    /// izlediği obje taşındıysa onunla gitmesi gereken objeler için.
    /// </summary>
    public void Follow(Transform t, string key, Vector3 position, Quaternion rotation)
    {
        if (t == null) return;
        produced.Add(key);
        if ((t.position - position).sqrMagnitude > PositionTolerance * PositionTolerance || Quaternion.Angle(t.rotation, rotation) > AngleTolerance)
        {
            Undo.RecordObject(t, undoName);
            t.SetPositionAndRotation(position, rotation);
            Moved++;
        }
        ledger.Record(key, position, rotation, t.localScale);
    }

    /// <summary>Elle düzenlenmemiş mi (kayıttaki son yerleşimde mi)? Kaydı yoksa true.</summary>
    public bool Untouched(Transform t, string key)
    {
        LevelBuildLedger.Entry e = ledger.Get(key);
        return e == null || Matches(t, e.position, e.rotation, e.scale);
    }

    /// <summary>
    /// parent'ın doğrudan çocuklarından, kaydı olan ama bu çalıştırmada üretilmeyenleri kaldırır (yalnızca dokunulmamışsa).
    /// keyOf: çocuk adından kayıt anahtarı.
    /// </summary>
    public int Sweep(Transform parent, System.Func<string, string> keyOf = null)
    {
        if (parent == null) return 0;
        int removed = 0;
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform c = parent.GetChild(i);
            string key = keyOf != null ? keyOf(c.name) : c.name;
            if (produced.Contains(key)) continue;
            LevelBuildLedger.Entry e = ledger.Get(key);
            if (e == null) continue;                                    // kullanıcının eklediği obje: dokunulmaz
            if (!Matches(c, e.position, e.rotation, e.scale)) { Kept++; KeptNames.Add(c.name + " (Blender'da kaldırıldı, Unity'de düzenlendiği için bırakıldı)"); continue; }
            Undo.DestroyObjectImmediate(c.gameObject);
            ledger.Forget(key);
            removed++;
        }
        return removed;
    }

    public string Summary() =>
        $"{Created} yeni, {Moved} Blender'a göre taşındı, {Kept} elle düzenlendiği için korundu, {SkippedDeleted} Unity'de silindiği için kurulmadı";

    public static bool Matches(Transform t, Vector3 position, Quaternion rotation, Vector3 scale) =>
        (t.position - position).sqrMagnitude <= PositionTolerance * PositionTolerance &&
        Quaternion.Angle(t.rotation, rotation) <= AngleTolerance &&
        (t.localScale - scale).sqrMagnitude <= ScaleTolerance * ScaleTolerance;
}
