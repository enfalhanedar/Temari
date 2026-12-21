using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// SE417 geçici kamera testi (yalnız editör, yalnız Play Mode): üç kamera ön ayarını aynı oyuncu konumundan karşılaştırmak için.
/// Hiçbir asset'e ya da sahneye yazmaz; değerler yalnız çalışan oyunda değişir ve Play Mode'dan çıkınca kendiliğinden geri döner.
/// Yükseklik (pivot), açı, yumuşatma ve takip davranışı ArenaPlayer.asset'teki değerlerde kalır; yalnız mesafe ve FOV değişir.
/// Kısayollar: F6/F7/F8 = A/B/C, Shift+F6/F7/F8 = spawn/saray/köy bakış noktası.
/// Son seçim yapılınca bu dosya silinir ve seçilen değerler ArenaPlayer ayarlarına işlenir.
/// </summary>
public class ArenaCameraTestPresets : EditorWindow
{
    struct Preset { public string id, label; public float distance, fov; }
    static readonly Preset[] Presets =
    {
        new Preset { id = "A", label = "A  Current", distance = 8.6f, fov = 60f },
        new Preset { id = "B", label = "B  Far", distance = 10.5f, fov = 60f },
        new Preset { id = "C", label = "C  Far + wide", distance = 10.5f, fov = 65f },
    };

    struct View { public string label; public Vector3 ground; public Vector3 lookAt; }
    // Zemin noktaları boş; 10.5 m'lik kamera hattı (yapraklar dahil) açık ve 4 m içinde toplanabilir yok (2026-12-21 ölçüldü).
    // Kamera her seferinde aynı yöne ve başlangıç eğimine döner.
    static readonly View[] Views =
    {
        new View { label = "Spawn (facing torii and gate)", ground = new Vector3(8f, 0f, 62f), lookAt = new Vector3(14f, 0f, 30f) },
        new View { label = "Palace (east side, facing the keep)", ground = new Vector3(38f, 0f, -4f), lookAt = new Vector3(3f, 0f, 0f) },
        new View { label = "Village (facing machiya and inn)", ground = new Vector3(-28f, 0f, 30f), lookAt = new Vector3(-36f, 0f, 52f) },
    };

    static string active = "A (default)";

    [MenuItem("Temari/SE417/Camera Test/Open Window", false, 440)]
    static void Open() => GetWindow<ArenaCameraTestPresets>("SE417 Camera Test");

    [MenuItem("Temari/SE417/Camera Test/A  8.6 m, FOV 60 _F6", false, 451)] static void A() => Apply(0);
    [MenuItem("Temari/SE417/Camera Test/B  10.5 m, FOV 60 _F7", false, 452)] static void B() => Apply(1);
    [MenuItem("Temari/SE417/Camera Test/C  10.5 m, FOV 65 _F8", false, 453)] static void C() => Apply(2);
    [MenuItem("Temari/SE417/Camera Test/View Spawn #F6", false, 470)] static void V0() => GoTo(0);
    [MenuItem("Temari/SE417/Camera Test/View Palace #F7", false, 471)] static void V1() => GoTo(1);
    [MenuItem("Temari/SE417/Camera Test/View Village #F8", false, 472)] static void V2() => GoTo(2);

    [MenuItem("Temari/SE417/Camera Test/A  8.6 m, FOV 60 _F6", true)]
    [MenuItem("Temari/SE417/Camera Test/B  10.5 m, FOV 60 _F7", true)]
    [MenuItem("Temari/SE417/Camera Test/C  10.5 m, FOV 65 _F8", true)]
    [MenuItem("Temari/SE417/Camera Test/View Spawn #F6", true)]
    [MenuItem("Temari/SE417/Camera Test/View Palace #F7", true)]
    [MenuItem("Temari/SE417/Camera Test/View Village #F8", true)]
    static bool InPlay() => EditorApplication.isPlaying && ArenaCamera() != null;

    static TemariCamera ArenaCamera()
    {
        if (FindObjectOfType<ArenaPlayer>() == null) return null;   // yalnız SE417 arenası
        return FindObjectOfType<TemariCamera>();
    }

    public static string Apply(int i)
    {
        var cam = ArenaCamera();
        if (!EditorApplication.isPlaying || cam == null) return "Camera test: works only in Play Mode in SE417_OpenArena.";
        var p = Presets[i];
        var s = AssetDatabase.LoadAssetAtPath<ArenaPlayerSettings>("Assets/Settings/Arena/ArenaPlayer.asset");
        float pivot = s != null ? s.cameraPivotHeight : 1.45f;
        cam.Configure(p.distance, pivot);
        var c = cam.GetComponent<Camera>();
        if (c != null) c.fieldOfView = p.fov;
        active = $"{p.id}  {p.distance:0.0} m · FOV {p.fov:0}";
        Notify("Camera " + active);
        foreach (var w in Resources.FindObjectsOfTypeAll<ArenaCameraTestPresets>()) w.Repaint();
        return "Camera test: " + active;
    }

    public static string GoTo(int i)
    {
        var cam = ArenaCamera();
        var player = FindObjectOfType<ArenaPlayer>();
        if (!EditorApplication.isPlaying || cam == null || player == null) return "Camera test: works only in Play Mode in SE417_OpenArena.";
        var v = Views[i];
        float r = player.TryGetComponent(out SphereCollider col) ? col.radius * player.transform.lossyScale.x : 0.73f;
        Vector3 pos = v.ground + Vector3.up * 20f;
        if (Physics.Raycast(new Vector3(v.ground.x, 18f, v.ground.z), Vector3.down, out RaycastHit h, 40f, ~0, QueryTriggerInteraction.Ignore))
            pos = h.point + Vector3.up * (r + 0.05f);
        if (player.TryGetComponent(out TemariController ctrl)) ctrl.Teleport(pos);
        else player.transform.position = pos;
        if (player.TryGetComponent(out Rigidbody rb)) { rb.velocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
        // Kamera her seferinde aynı yöne ve başlangıç eğimine döner; değerler private olduğu için reflection (yalnız editör testi).
        Vector3 d = v.lookAt - v.ground; d.y = 0f;
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        typeof(TemariCamera).GetField("yaw", flags)?.SetValue(cam, Quaternion.LookRotation(d).eulerAngles.y);
        var startPitch = typeof(TemariCamera).GetField("startPitch", flags);
        if (startPitch != null) typeof(TemariCamera).GetField("pitch", flags)?.SetValue(cam, startPitch.GetValue(cam));
        cam.Snap();
        Notify(v.label + "   ·   " + active);
        return "Camera test view: " + v.label;
    }

    static void Notify(string text)
    {
        var gameViewType = typeof(Editor).Assembly.GetType("UnityEditor.GameView");
        if (gameViewType == null) return;
        foreach (var w in Resources.FindObjectsOfTypeAll(gameViewType))
            ((EditorWindow)w).ShowNotification(new GUIContent(text), 1.5f);
    }

    void OnGUI()
    {
        EditorGUILayout.HelpBox("Play Mode only. Changes distance and FOV in the running game; nothing is saved. " +
                                "Height, angle, damping and tracking stay as in ArenaPlayer.asset.", MessageType.Info);
        EditorGUILayout.LabelField("Active", EditorApplication.isPlaying ? active : "—");
        using (new EditorGUI.DisabledScope(!InPlay()))
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Camera (F6 / F7 / F8)", EditorStyles.boldLabel);
            for (int i = 0; i < Presets.Length; i++)
                if (GUILayout.Button($"{Presets[i].label}   {Presets[i].distance:0.0} m · FOV {Presets[i].fov:0}", GUILayout.Height(26))) Apply(i);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Same position (Shift + F6 / F7 / F8)", EditorStyles.boldLabel);
            for (int i = 0; i < Views.Length; i++)
                if (GUILayout.Button(Views[i].label, GUILayout.Height(22))) GoTo(i);
        }
    }

    void OnEnable() => EditorApplication.playModeStateChanged += OnPlayMode;
    void OnDisable() => EditorApplication.playModeStateChanged -= OnPlayMode;
    void OnPlayMode(PlayModeStateChange s) { if (s == PlayModeStateChange.EnteredPlayMode || s == PlayModeStateChange.EnteredEditMode) { active = "A (default)"; Repaint(); } }
}
