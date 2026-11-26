using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Menü: Temari > Test Wasabi Navigation
/// Play'e basmadan, açık sahnede wasabi'nin yol ağını üretir ve sınar:
/// - Yol ağının kapsadığı yükseklikleri (katları) ve içine giren eğimleri raporlar.
/// - Sahnedeki her wasabi'den her malzemeye, tabağa ve Temari'ye rota hesaplar: ulaşılabilir mi,
///   rota kaç metre, kaç metre tırmanıyor. Rotaları 20 sn boyunca Scene görünümünde çizer
///   (yeşil = ulaşılabilir, kırmızı = ulaşılamaz).
/// Sahneye bir şey eklemez; yol ağı yalnızca bellekte durur (Temari > Clear Wasabi Navigation Test).
/// </summary>
public static class WasabiNavigationTest
{
    const string SettingsPath = "Assets/Settings/WasabiSettings.asset";

    [MenuItem("Temari/Test Wasabi Navigation")]
    static void Run()
    {
        var settings = AssetDatabase.LoadAssetAtPath<WasabiSettings>(SettingsPath);
        if (settings == null) { Debug.LogError($"Bulunamadı: {SettingsPath}. Önce Temari > Setup Wasabi AI çalıştır."); return; }
        var wasabis = Object.FindObjectsOfType<WasabiBrain>();
        float radius = wasabis.Length > 0 ? wasabis[0].GetComponent<Collider>().bounds.extents.x : 0.45f;

        Physics.SyncTransforms();
        if (!LevelNavMesh.Build(WasabiNavigator.Profile(settings, radius)))
        {
            Debug.LogError("Yol ağı üretilemedi: sahnede zemin collider'ı yok.");
            return;
        }

        var log = new StringBuilder("WASABİ YOL TESTİ\n");
        ReportCoverage(log, settings);
        if (wasabis.Length == 0) log.AppendLine("Sahnede WasabiBrain yok; rota testi atlandı.");

        // Hedefler: oyunun farklı yüksekliklerdeki gerçek noktaları (haritaya özel isim kullanılmaz).
        var targets = new List<(string name, Vector3 pos)>();
        foreach (var p in Object.FindObjectsOfType<IngredientPickup>()) targets.Add((p.name, p.transform.position));
        foreach (var p in Object.FindObjectsOfType<ServingPlate>()) targets.Add((p.name, p.transform.position));
        foreach (var t in Object.FindObjectsOfType<TemariController>()) targets.Add((t.name, t.transform.position));

        int ok = 0, total = 0;
        var path = new NavMeshPath();
        foreach (WasabiBrain w in wasabis)
        {
            log.AppendLine($"\n{w.name} (y = {w.transform.position.y:0.0} m):");
            if (!NavMesh.SamplePosition(w.transform.position, out NavMeshHit start, 1.5f, NavMesh.AllAreas))
            {
                log.AppendLine("  ! wasabi yol ağının üstünde değil (çok dik ya da dar bir yerde duruyor olabilir).");
                continue;
            }
            foreach (var (name, pos) in targets)
            {
                total++;
                bool sampled = NavMesh.SamplePosition(pos, out NavMeshHit end, 4f, NavMesh.AllAreas);
                bool found = sampled && NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path);
                bool complete = found && path.status == NavMeshPathStatus.PathComplete;
                if (complete) ok++;
                float length = 0f, climb = 0f;
                if (found)
                    for (int i = 1; i < path.corners.Length; i++)
                    {
                        length += Vector3.Distance(path.corners[i - 1], path.corners[i]);
                        Debug.DrawLine(path.corners[i - 1] + Vector3.up * 0.2f, path.corners[i] + Vector3.up * 0.2f,
                                       complete ? Color.green : Color.red, 20f);
                    }
                if (found) climb = path.corners.Max(c => c.y) - start.position.y;
                string status = !sampled ? "hedef yol ağına uzak" : complete ? "ulaşılabilir" : "ULAŞILAMAZ";
                log.AppendLine($"  {(complete ? "✓" : "✗")} {name,-18} y={pos.y,5:0.0}  {status}" +
                               (found ? $", rota {length:0.0} m, tırmanış {climb:0.0} m" : ""));
            }
        }
        log.AppendLine($"\nSonuç: {ok}/{total} rota tamam. Rotalar 20 sn Scene görünümünde çizili.");
        Debug.Log(log.ToString());
        SceneView.RepaintAll();
    }

    [MenuItem("Temari/Clear Wasabi Navigation Test")]
    static void Clear() => LevelNavMesh.Clear();

    /// <summary>Yol ağının kapladığı katlar ve içine giren eğimler.</summary>
    static void ReportCoverage(StringBuilder log, WasabiSettings settings)
    {
        NavMeshTriangulation tri = NavMesh.CalculateTriangulation();
        var levels = new SortedDictionary<float, float>();      // yükseklik (0.5 m adım) → alan (m²)
        float steepest = 0f, rampArea = 0f;
        for (int i = 0; i < tri.indices.Length; i += 3)
        {
            Vector3 a = tri.vertices[tri.indices[i]], b = tri.vertices[tri.indices[i + 1]], c = tri.vertices[tri.indices[i + 2]];
            Vector3 n = Vector3.Cross(b - a, c - a);
            float area = n.magnitude * 0.5f;
            float slope = Vector3.Angle(n.normalized * Mathf.Sign(n.y == 0 ? 1 : n.y), Vector3.up);
            steepest = Mathf.Max(steepest, slope);
            if (slope > 10f) { rampArea += area; continue; }
            float level = Mathf.Round((a.y + b.y + c.y) / 3f * 2f) / 2f;
            levels[level] = (levels.TryGetValue(level, out float s) ? s : 0f) + area;
        }
        log.AppendLine($"Yol ağı: {tri.indices.Length / 3} üçgen. En dik eğim {steepest:0.0}° (sınır {settings.maxSlope}°), " +
                       $"rampa alanı {rampArea:0} m².");
        log.Append("Düz katlar (y: alan): ");
        log.AppendLine(string.Join(", ", levels.Where(l => l.Value > 4f).Select(l => $"{l.Key:0.0} m: {l.Value:0} m²")));
    }
}
