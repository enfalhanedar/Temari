using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// GDD slayt 3'teki "Input Manager" modülü: tüm tuş ve fare okumaları burada.
/// Diğer script'ler tuş adı bilmez, sadece TemariInput.Move, TemariInput.JumpPressed vb. sorar.
/// Projede yeni Input System de eski Input Manager da açık olsa çalışır.
/// </summary>
public static class TemariInput
{
    // Yeni Input System fare hareketini piksel olarak verir; eski sistemle aynı hisse getirmek için ölçek.
    const float MouseDeltaScale = 0.1f;

#if ENABLE_INPUT_SYSTEM

    /// <summary>W A S D: x = sağ/sol, y = ileri/geri.</summary>
    public static Vector2 Move
    {
        get
        {
            Keyboard k = Keyboard.current;
            if (k == null) return Vector2.zero;
            float x = (k.dKey.isPressed ? 1f : 0f) - (k.aKey.isPressed ? 1f : 0f);
            float y = (k.wKey.isPressed ? 1f : 0f) - (k.sKey.isPressed ? 1f : 0f);
            return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
        }
    }

    /// <summary>Fare hareketi (kamera için).</summary>
    public static Vector2 Look
    {
        get
        {
            Mouse m = Mouse.current;
            return m == null ? Vector2.zero : m.delta.ReadValue() * MouseDeltaScale;
        }
    }

    public static bool JumpPressed => Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;

    /// <summary>Space basılı tutuluyor mu (ör. mochi'de daha yükseğe sekmek için).</summary>
    public static bool JumpHeld => Keyboard.current != null && Keyboard.current.spaceKey.isPressed;

    public static bool BoostHeld => Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;

    public static bool DashPressed =>
        (Keyboard.current != null && Keyboard.current.leftCtrlKey.wasPressedThisFrame) ||
        (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame);

    public static bool ThrowPressed => !UiCursor && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

    /// <summary>Atış tuşu basılı mı (nişan için).</summary>
    public static bool ThrowHeld => !UiCursor && Mouse.current != null && Mouse.current.leftButton.isPressed;

    /// <summary>F1: Yardım paneli.</summary>
    public static bool HelpPressed => Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame;

    /// <summary>Sol Alt basılı: imleç geçici serbest (yalnız TemariCamera.AllowCursorHold açıkken).</summary>
    public static bool CursorHeld => Keyboard.current != null && Keyboard.current.leftAltKey.isPressed;

    public static bool PausePressed => Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;

    public static bool ConfirmPressed => Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame;

#else

    /// <summary>W A S D: x = sağ/sol, y = ileri/geri.</summary>
    public static Vector2 Move
    {
        get
        {
#if UNITY_EDITOR
            if (Simulated != null) return Vector2.ClampMagnitude(Simulated.move, 1f);
#endif
            float x = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
            float y = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
            return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
        }
    }

    /// <summary>Fare hareketi (kamera için).</summary>
    public static Vector2 Look => new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));

    public static bool JumpPressed => SimPressed(SimKey.Jump) ?? Input.GetKeyDown(KeyCode.Space);

    /// <summary>Space basılı tutuluyor mu (ör. mochi'de daha yükseğe sekmek için).</summary>
    public static bool JumpHeld => SimHeld(SimKey.Jump) ?? Input.GetKey(KeyCode.Space);

    public static bool BoostHeld => SimHeld(SimKey.Boost) ?? Input.GetKey(KeyCode.LeftShift);

    public static bool DashPressed => SimPressed(SimKey.Dash) ?? (Input.GetKeyDown(KeyCode.LeftControl) || Input.GetMouseButtonDown(1));

    public static bool ThrowPressed => !UiCursor && Input.GetMouseButtonDown(0);

    /// <summary>Atış tuşu basılı mı (nişan için).</summary>
    public static bool ThrowHeld => !UiCursor && Input.GetMouseButton(0);

    /// <summary>F1: Yardım paneli.</summary>
    public static bool HelpPressed => Input.GetKeyDown(KeyCode.F1);

    /// <summary>Sol Alt basılı: imleç geçici serbest (yalnız TemariCamera.AllowCursorHold açıkken).</summary>
    public static bool CursorHeld => Input.GetKey(KeyCode.LeftAlt);

    public static bool PausePressed => Input.GetKeyDown(KeyCode.Escape);

    public static bool ConfirmPressed => Input.GetKeyDown(KeyCode.Return);

#endif

    /// <summary>
    /// Arayüz imleci serbestken (ör. Alt ile Yardım butonuna tıklanırken) true: sol tık pirinç atışı sayılmaz.
    /// TemariCamera yazar; kimse yazmazsa hep false (davranış aynı).
    /// </summary>
    public static bool UiCursor { get; set; }

    // ------------------------------------------------------------------ otomatik test (yalnız editör)

    enum SimKey { Jump, Boost, Dash }

#if UNITY_EDITOR
    /// <summary>
    /// Yalnız editörde: otomatik oynanış testleri (Unity MCP botu) tuşları bununla taklit eder.
    /// null iken gerçek girdi okunur. Build'e girmez.
    /// </summary>
    public class SimulatedInput
    {
        public Vector2 move;
        public bool jumpHeld, boostHeld;
        /// <summary>Basış, bu kare numarasında bir kez okunur (Time.frameCount).</summary>
        public int jumpPressedFrame = -1, dashPressedFrame = -1;
    }

    public static SimulatedInput Simulated;

    static bool? SimHeld(SimKey k) =>
        Simulated == null ? (bool?)null : k == SimKey.Jump ? Simulated.jumpHeld : k == SimKey.Boost && Simulated.boostHeld;

    static bool? SimPressed(SimKey k) =>
        Simulated == null ? (bool?)null
        : (k == SimKey.Jump ? Simulated.jumpPressedFrame : Simulated.dashPressedFrame) == Time.frameCount;
#else
    static bool? SimHeld(SimKey k) => null;
    static bool? SimPressed(SimKey k) => null;
#endif
}
