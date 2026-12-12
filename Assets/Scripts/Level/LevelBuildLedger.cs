using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Kurulum araçlarının (Temari > Kitchen > Build Level, Temari > Setup Leaves) sahneye bıraktığı not defteri.
/// Aracın kurduğu ya da yerleştirdiği her obje için en son nereye koyduğunu saklar. Böylece araç tekrar çalışınca:
/// - Unity'de taşınan, döndürülen ya da ölçeklenen obje (şu anki hali kayıttan farklı) olduğu yerde bırakılır;
/// - Unity'de silinen obje (kaydı var, kendisi yok) yeniden kurulmaz;
/// - dokunulmamış obje Blender'daki yeni konumuna taşınır.
/// Oyunda hiçbir işlevi yoktur. Silinirse araçlar sahnedeki objeleri sahiplenip yeni bir kayıt başlatır.
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("")]
public class LevelBuildLedger : MonoBehaviour
{
    [Serializable]
    public class Entry
    {
        public string key;
        public Vector3 position;
        public Quaternion rotation = Quaternion.identity;
        public Vector3 scale = Vector3.one;
    }

    [SerializeField] List<Entry> entries = new List<Entry>();

    public IReadOnlyList<Entry> Entries => entries;

    public Entry Get(string key) => entries.Find(e => e.key == key);

    public Entry Record(string key, Vector3 position, Quaternion rotation, Vector3 scale)
    {
        Entry e = Get(key);
        if (e == null) { e = new Entry { key = key }; entries.Add(e); }
        e.position = position;
        e.rotation = rotation;
        e.scale = scale;
        return e;
    }

    public bool Forget(string key) => entries.RemoveAll(e => e.key == key) > 0;

    public void ForgetAll() => entries.Clear();
}
