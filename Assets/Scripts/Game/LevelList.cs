using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Level'lerin oynanış sırası. GameManager kazanınca sıradakini buradan bulur:
/// - Sıradaki sahne Build Settings'te varsa birkaç saniye sonra ona geçilir.
/// - Listede var ama sahnesi henüz yoksa geçici "yakında" kazanma ekranı çıkar.
/// - Son level'den sonra "Demo Completed" ekranı çıkar; Enter ilk level'den başlatır.
/// Oluşturmak için: Project'te sağ tık > Create > Temari > Level List
/// </summary>
[CreateAssetMenu(fileName = "LevelList", menuName = "Temari/Level List")]
public class LevelList : ScriptableObject
{
    [Tooltip("Sahne adları, oynanış sırasıyla. Ad sahne dosyasının adıyla aynı olmalı; sahne Build Settings'e eklenmeli.")]
    public List<string> scenes = new List<string>();
    [Tooltip("Kazandıktan kaç saniye sonra sıradaki level yüklenir.")]
    [Min(0f)] public float nextLevelDelay = 2.5f;
    [Tooltip("Ana menü sahnesinin adı. Sahne Build Settings'te yoksa menülerdeki 'Main Menu' butonu gizlenir.")]
    public string mainMenuScene = "MainMenu";

    /// <summary>İlk level'in adı; liste boşsa null.</summary>
    public string First => scenes.Count > 0 ? scenes[0] : null;

    /// <summary>Verilen sahneden sonraki level'in adı. Son level'se ya da sahne listede yoksa null.</summary>
    public string NextAfter(string scene)
    {
        int index = scenes.IndexOf(scene);
        return index >= 0 && index + 1 < scenes.Count ? scenes[index + 1] : null;
    }

    /// <summary>Sahne listede mi?</summary>
    public bool Contains(string scene) => scenes.Contains(scene);
}
