using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Dünya haritasındaki bir bölüm (Adventure leveli).</summary>
[Serializable]
public class AdventureChapter
{
    [Tooltip("Sahne adı (Build Settings'te olmalı).")]
    public string scene = "Level01_Kitchen";
    public string chapterLabel = "Chapter 1";
    public string title = "Japanese Kitchen";
    public string subtitle = "";
    [TextArea(2, 4)] public string description = "";
    [Tooltip("Düğümdeki ikon (geçici; illüstrasyon gelince değişir).")]
    public Sprite icon;
    [Tooltip("Haritadaki yeri, harita alanında 0..1 (sol alt 0,0).")]
    public Vector2 mapPosition = new Vector2(0.25f, 0.45f);
    [Tooltip("Bu bölümü açan bölümün sahnesi. Boşsa listedeki bir önceki bölüm; ilk bölüm hep açıktır.")]
    public string requires = "";
}

/// <summary>
/// Adventure dünya haritası (veri): bölümler, sırası ve harita yerleşimi. Yeni bölüm eklemek için listeye bir giriş eklenir;
/// kod değişmez. Otomatik level geçişi yine LevelList'ten okunur, bu asset onu değiştirmez.
/// Create > Temari > Adventure Map.
/// </summary>
[CreateAssetMenu(fileName = "AdventureMap", menuName = "Temari/Adventure Map")]
public class AdventureMap : ScriptableObject
{
    public string title = "Adventure";
    public string subtitle = "Choose a chapter";
    [Tooltip("Harita illüstrasyonu (isteğe bağlı). Boşken geçici kâğıt harita çizilir.")]
    public Sprite backdrop;
    public List<AdventureChapter> chapters = new List<AdventureChapter>();

    [Header("Yerleşim")]
    [Tooltip("Yol noktaları arası mesafe (piksel, 1920×1080 referans).")]
    [Min(8f)] public float pathDotSpacing = 26f;
    [Tooltip("Açık ama bitmemiş bölüm halkasının nabız hızı (Hz).")]
    [Min(0f)] public float pulseSpeed = 0.8f;
    [Min(0.05f)] public float fadeSeconds = 0.22f;

    public int IndexOf(string scene) => chapters.FindIndex(c => c.scene == scene);

    /// <summary>Bölüm açık mı: ilk bölüm hep açık; diğerleri gereken bölüm (yoksa bir öncesi) bitince açılır.</summary>
    public bool IsUnlocked(int index)
    {
        if (index <= 0) return index == 0;
        string req = chapters[index].requires;
        if (string.IsNullOrEmpty(req)) req = chapters[index - 1].scene;
        return AdventureProgress.IsCleared(req);
    }

    /// <summary>Kilidi açan bölümün başlığı (kilitli bölümün açıklaması için).</summary>
    public string RequirementTitle(int index)
    {
        if (index <= 0) return null;
        string req = chapters[index].requires;
        int r = string.IsNullOrEmpty(req) ? index - 1 : IndexOf(req);
        return r >= 0 ? chapters[r].title : req;
    }
}
