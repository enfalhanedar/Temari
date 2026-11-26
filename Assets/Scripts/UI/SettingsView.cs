using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Ayarlar (GDD: yalnızca ses ve kamera hassasiyeti). Değerler GameSettings'e anında uygulanır,
/// Back ile kapanınca diske yazılır. Pause menüsünden (ileride ana menüden de) açılır.
/// </summary>
public class SettingsView : MonoBehaviour
{
    [SerializeField] MenuPanel panel;
    [SerializeField] Slider volume;
    [SerializeField] TMP_Text volumeValue;
    [SerializeField] Slider sensitivity;
    [SerializeField] TMP_Text sensitivityValue;
    [SerializeField] InkButton back;

    Action onClosed;

    void Awake()
    {
        volume.minValue = 0f; volume.maxValue = 1f;
        sensitivity.minValue = GameSettings.MinSensitivity; sensitivity.maxValue = GameSettings.MaxSensitivity;
        volume.onValueChanged.AddListener(v => { GameSettings.Volume = v; Refresh(); });
        sensitivity.onValueChanged.AddListener(v => { GameSettings.CameraSensitivity = v; Refresh(); });
        back.Button.onClick.AddListener(Close);
    }

    /// <summary>Ayarları açar; kapanınca onClosed çağrılır (çağıran menü geri gelir).</summary>
    public void Open(Action onClosed)
    {
        this.onClosed = onClosed;
        volume.SetValueWithoutNotify(GameSettings.Volume);
        sensitivity.SetValueWithoutNotify(GameSettings.CameraSensitivity);
        Refresh();
        panel.Show();
    }

    public void Close()
    {
        if (!panel.IsOpen) return;
        GameSettings.Save();
        panel.Hide();
        Action callback = onClosed;
        onClosed = null;
        callback?.Invoke();
    }

    void Refresh()
    {
        volumeValue.text = $"{Mathf.RoundToInt(volume.value * 100f)}%";
        // Arayüz İngilizce: ondalık ayırıcı sistem diline göre değişmesin (1.00, 1,00 değil).
        sensitivityValue.text = sensitivity.value.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "×";
    }
}
