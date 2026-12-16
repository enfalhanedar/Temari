using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Paylaşılan dinamik TMP font asset'leri (Assets/Art/UI/Fonts) Play Mode'da eksik bir karakter görünce atlas'a glif ekler
/// ve asset kirlenir; bu değişiklik iki kişide de Git'e düşer. Bu araç oyunun kullandığı karakterleri bir kez önceden
/// ekler: ASCII, sahne ve prefab'lardaki tüm TMP metinleri ve script'lerdeki string'lerde geçen ASCII dışı karakterler.
/// Font'lar dinamik kalır (yeni bir karakter yine çizilir); yalnız gereksiz değişiklik kesilir.
/// Play Mode'dan çıkınca bir font yine kirlendiyse Console'da hangi karakterlerin eklendiği yazılır.
/// Editör aracıdır; oyun davranışını değiştirmez.
/// </summary>
[InitializeOnLoad]
public static class FontAtlasPrewarm
{
    const string FontFolder = "Assets/Art/UI/Fonts";
    static readonly Dictionary<string, int> glyphCountBeforePlay = new Dictionary<string, int>();

    static FontAtlasPrewarm()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.ExitingEditMode)
            {
                glyphCountBeforePlay.Clear();
                foreach (TMP_FontAsset f in SharedDynamicFonts())
                    glyphCountBeforePlay[AssetDatabase.GetAssetPath(f)] = f.characterTable.Count;
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                foreach (TMP_FontAsset f in SharedDynamicFonts())
                {
                    string p = AssetDatabase.GetAssetPath(f);
                    if (glyphCountBeforePlay.TryGetValue(p, out int before) && f.characterTable.Count > before)
                    {
                        string added = new string(f.characterTable.Skip(before).Select(c => (char)c.unicode).ToArray());
                        Debug.LogWarning($"Font atlas grew in Play Mode: {f.name} +{f.characterTable.Count - before} glyph(s) \"{added}\". " +
                                         "Run Temari > Fonts > Prewarm Shared Font Atlases once and commit the font assets, " +
                                         "or discard these font changes in GitHub Desktop.");
                    }
                }
            }
        };
    }

    static IEnumerable<TMP_FontAsset> SharedDynamicFonts() =>
        AssetDatabase.FindAssets("t:TMP_FontAsset", new[] { FontFolder })
            .Select(g => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(f => f != null && f.atlasPopulationMode == AtlasPopulationMode.Dynamic);

    [MenuItem("Temari/Fonts/Prewarm Shared Font Atlases")]
    static void PrewarmMenu() => Debug.Log(Prewarm());

    public static string Prewarm()
    {
        var chars = new HashSet<char>();
        for (char c = ' '; c <= '~'; c++) chars.Add(c);
        foreach (char c in "—–…·•×★☆←→↑↓°%’‘“”") chars.Add(c);

        // Sahne ve prefab'lardaki TMP metinleri (YAML'dan okunur; sahneler açılmaz).
        var textFiles = AssetDatabase.FindAssets("t:Scene t:Prefab", new[] { "Assets" })
            .Select(AssetDatabase.GUIDToAssetPath).Where(p => p.StartsWith("Assets/") && !p.StartsWith("Assets/TextMesh Pro"));
        var textRx = new Regex(@"^\s*m_text: (.*)$", RegexOptions.Multiline);
        foreach (string p in textFiles)
            foreach (Match m in textRx.Matches(File.ReadAllText(p)))
                foreach (char c in Unescape(m.Groups[1].Value)) chars.Add(c);

        // Script string'lerindeki ASCII dışı karakterler (ör. ×, —, ★). Yorumlar taranmaz.
        var strRx = new Regex("\"([^\"\\\\\\r\\n]|\\\\.)*\"");
        foreach (string p in Directory.GetFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories))
            foreach (string line in File.ReadAllLines(p))
            {
                string code = line.TrimStart();
                if (code.StartsWith("//") || code.StartsWith("///")) continue;
                foreach (Match m in strRx.Matches(line))
                    foreach (char c in m.Value) if (c > '~' && !char.IsSurrogate(c) && !char.IsControl(c)) chars.Add(c);
            }

        string all = new string(chars.Where(c => !char.IsControl(c)).OrderBy(c => c).ToArray());
        var sb = new StringBuilder();
        foreach (TMP_FontAsset f in SharedDynamicFonts())
        {
            int before = f.characterTable.Count;
            f.TryAddCharacters(all, out string missing);
            int added = f.characterTable.Count - before;
            if (added > 0) EditorUtility.SetDirty(f);
            sb.AppendLine($"{f.name}: +{added} glyph(s), {f.characterTable.Count} total" +
                          (string.IsNullOrEmpty(missing) ? "" : $" (not in the font: {missing.Length})"));
        }
        AssetDatabase.SaveAssets();
        return $"Font atlases prewarmed with {all.Length} characters.\n{sb}";
    }

    static string Unescape(string yaml)
    {
        string v = yaml.Trim();
        if (v.Length >= 2 && v[0] == '"' && v[v.Length - 1] == '"')
        {
            v = v.Substring(1, v.Length - 2);
            v = Regex.Replace(v, @"\\u([0-9A-Fa-f]{4})", m => ((char)System.Convert.ToInt32(m.Groups[1].Value, 16)).ToString());
            v = Regex.Replace(v, @"\\x([0-9A-Fa-f]{2})", m => ((char)System.Convert.ToInt32(m.Groups[1].Value, 16)).ToString());
            v = v.Replace("\\n", "\n").Replace("\\\"", "\"").Replace("\\\\", "\\");
        }
        else if (v.Length >= 2 && v[0] == '\'' && v[v.Length - 1] == '\'')
            v = v.Substring(1, v.Length - 2).Replace("''", "'");
        return v;
    }
}
