using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// P6: arenada çok kez tekrarlanan mesh'ler static batching yerine GPU instancing ile çizilir.
/// Static batching her kopya için geometriyi yeniden yazar (tekrarlanan 75 mesh için ~186 MB);
/// instancing tek mesh'i paylaşır. Bu asset hangi mesh'lerin bu yola alınacağını ve Level01 ile
/// paylaşılan materyallerin arenaya özel kopyalarını tutar. Uygulayan araç:
/// Temari > SE417 > Rendering > Apply / Validate Repeated Mesh Instancing.
/// </summary>
public class ArenaInstancingSetup : ScriptableObject
{
    [System.Serializable]
    public class MeshGroup
    {
        public string name;
        [Tooltip("Kapalı grup uygulanmaz ve doğrulamada yalnız 'bilerek hariç' diye raporlanır.")]
        public bool enabled = true;
        [Tooltip("Grubun neden kapalı olduğu (ör. görünüm farkı).")]
        public string note;
        [Tooltip("Açıkken bu gruptaki renderer'larda Material Copies listesindeki kaynak materyaller arena kopyasıyla değiştirilir.")]
        public bool useArenaCopies;
        public List<Mesh> meshes = new List<Mesh>();
    }

    [System.Serializable]
    public class MaterialCopy
    {
        [Tooltip("Level01 ile paylaşılan, değiştirilmeyen kaynak materyal.")]
        public Material source;
        [Tooltip("Arenaya özel, instancing açık birebir kopya. Boşsa Apply oluşturur.")]
        public Material arenaCopy;
    }

    [Tooltip("Validate, bu sayıdan çok kullanılan ve hâlâ static batch'lenen listede olmayan mesh'leri raporlar.")]
    [Min(2)] public int minInstances = 5;
    public List<MeshGroup> groups = new List<MeshGroup>();
    public List<MaterialCopy> materialCopies = new List<MaterialCopy>();
    [Tooltip("Arena kopyalarının oluşturulacağı klasör.")]
    public string copyFolder = "Assets/Art/Arena/Materials/Instanced";
    [Tooltip("Instancing'i yalnız bu klasörlerdeki materyallerde açar; dışarıdakiler (Level01, ArtKit) yalnız raporlanır.")]
    public List<string> instancingFolders = new List<string> { "Assets/Art/Arena/BlenderEdits/Materials", "Assets/Art/Arena/Materials/Instanced" };
    [Tooltip("Sahnedeki kopyaları prefab'dan gelen mesh'ler (ör. sınır bambuları). Değişiklik prefab'a yazılır, örnekler oradan alır.")]
    public List<GameObject> prefabs = new List<GameObject>();
}
