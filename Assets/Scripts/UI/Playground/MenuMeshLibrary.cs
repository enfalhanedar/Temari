using UnityEngine;

/// <summary>
/// Menü ortamının birleştirilmiş mesh'lerini tutan ikili (binary) asset. Mesh'ler bu asset'in alt objeleridir;
/// ikili kayıt, metin biçimine göre çok daha küçüktür. Çalışma anında kod gerektirmez.
/// </summary>
[PreferBinarySerialization]
public class MenuMeshLibrary : ScriptableObject
{
    [TextArea] public string note;
}
