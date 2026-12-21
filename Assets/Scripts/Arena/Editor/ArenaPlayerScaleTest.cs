using UnityEditor;
using UnityEngine;

/// <summary>
/// SE417 geçici oyuncu boyutu testi (yalnız editör). Asset ya da sahne yazmaz.
/// Seçilen çap SessionState'e yazılır; ArenaPlayer.Awake bunu ballRadius yerine kullanır. Boyut, collider,
/// yemek modeli hizası, yumuşak gövde ve zemin algısı Awake'te bir kez kurulduğu için Play açıksa yeniden başlatılır.
/// A = ayardaki değer (geçersiz kılma silinir). Editör kapanınca da geçersiz kılma silinir.
/// Hareket, zıplama, kamera ve MochiBounce değerleri değişmez. Kullanıcı seçince karar ArenaPlayer.asset'e işlenir ve araç silinir.
/// </summary>
public static class ArenaPlayerScaleTest
{
    const string Menu = "Temari/SE417/Player Scale Test/";

    [MenuItem(Menu + "A  1.46 m (current asset)", false, 0)] static void A() => Set(0f, "A  1.46 m (asset)");
    [MenuItem(Menu + "B  1.33 m", false, 1)] static void B() => Set(1.33f / 2f, "B  1.33 m");
    [MenuItem(Menu + "C  1.20 m (Level01 size)", false, 2)] static void C() => Set(1.20f / 2f, "C  1.20 m");

    [MenuItem(Menu + "A  1.46 m (current asset)", true)]
    [MenuItem(Menu + "B  1.33 m", true)]
    [MenuItem(Menu + "C  1.20 m (Level01 size)", true)]
    static bool Valid() => UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().name == "SE417_OpenArena";

    /// <summary>Etkin geçersiz kılma (m yarıçap); 0 = asset.</summary>
    public static float Current => SessionState.GetFloat(ArenaPlayer.EditorBallRadiusOverrideKey, 0f);

    public static void Set(float radius, string label)
    {
        SessionState.SetFloat(ArenaPlayer.EditorBallRadiusOverrideKey, radius);
        SessionState.SetString(ArenaPlayer.EditorBallRadiusOverrideKey + ".Label", label);
        Debug.Log("Player scale test: " + label + (EditorApplication.isPlaying ? " (Play yeniden başlatılıyor)" : " (sonraki Play'de)"));
        if (!EditorApplication.isPlaying) return;
        SessionState.SetBool(ArenaPlayer.EditorBallRadiusOverrideKey + ".Restart", true);
        EditorApplication.isPlaying = false;
    }

    [InitializeOnLoadMethod]
    static void Hook()
    {
        EditorApplication.playModeStateChanged += s =>
        {
            string key = ArenaPlayer.EditorBallRadiusOverrideKey;
            if (s == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(key + ".Restart", false))
            {
                SessionState.SetBool(key + ".Restart", false);
                // Editör Edit Mode'a tam yerleşince (birkaç kare) Play'i yeniden aç.
                int wait = 10;
                EditorApplication.CallbackFunction restart = null;
                restart = () =>
                {
                    if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || --wait > 0) return;
                    EditorApplication.update -= restart;
                    EditorApplication.EnterPlaymode();
                };
                EditorApplication.update += restart;
            }
            else if (s == PlayModeStateChange.EnteredPlayMode && Object.FindObjectOfType<ArenaPlayer>() != null)
            {
                string label = Current > 0f ? SessionState.GetString(key + ".Label", "") : "A  1.46 m (asset)";
                foreach (var w in Resources.FindObjectsOfTypeAll<EditorWindow>())
                    if (w.GetType().Name == "GameView") w.ShowNotification(new GUIContent("Player diameter: " + label), 2.5f);
            }
        };
    }
}
