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

    public static bool ThrowPressed => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

    /// <summary>Atış tuşu basılı mı (nişan için).</summary>
    public static bool ThrowHeld => Mouse.current != null && Mouse.current.leftButton.isPressed;

    public static bool PausePressed => Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;

    public static bool ConfirmPressed => Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame;

#else

    /// <summary>W A S D: x = sağ/sol, y = ileri/geri.</summary>
    public static Vector2 Move
    {
        get
        {
            float x = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
            float y = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
            return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
        }
    }

    /// <summary>Fare hareketi (kamera için).</summary>
    public static Vector2 Look => new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));

    public static bool JumpPressed => Input.GetKeyDown(KeyCode.Space);

    /// <summary>Space basılı tutuluyor mu (ör. mochi'de daha yükseğe sekmek için).</summary>
    public static bool JumpHeld => Input.GetKey(KeyCode.Space);

    public static bool BoostHeld => Input.GetKey(KeyCode.LeftShift);

    public static bool DashPressed => Input.GetKeyDown(KeyCode.LeftControl) || Input.GetMouseButtonDown(1);

    public static bool ThrowPressed => Input.GetMouseButtonDown(0);

    /// <summary>Atış tuşu basılı mı (nişan için).</summary>
    public static bool ThrowHeld => Input.GetMouseButton(0);

    public static bool PausePressed => Input.GetKeyDown(KeyCode.Escape);

    public static bool ConfirmPressed => Input.GetKeyDown(KeyCode.Return);

#endif
}
