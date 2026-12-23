using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Ayarlar (GDD: ses, kamera hassasiyeti ve grafik kalitesi; grafik seçeneği ilk açılışta eklenir). Değerler GameSettings'e anında uygulanır,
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
        InstallGraphicsOption(aboveOtherOptions: true);   // Adventure'da da (SE417 menüsü kendi sırasında zaten ekledi)
        Refresh();
        panel.Show();
    }

    InkButton graphicsOption;

    /// <summary>
    /// Grafik kalitesi seçeneği (GameSettings.QualityLevel; Adventure ve Challenge aynı kalıcı tercihi paylaşır). Bir kez
    /// eklenir. aboveOtherOptions: diğer ek seçeneklerin üstüne konur (ilk açılışta otomatik eklenince).
    /// </summary>
    public InkButton InstallGraphicsOption(bool aboveOtherOptions = false)
    {
        if (graphicsOption != null) return graphicsOption;
        int firstIndex = aboveOtherOptions && options.Count > 0 && options[0].button != null
            ? options[0].button.transform.GetSiblingIndex() : -1;
        graphicsOption = AddOption(() => "Graphics: " + QualitySettings.names[GameSettings.QualityLevel],
                                   () => GameSettings.QualityLevel = (GameSettings.QualityLevel + 1) % QualitySettings.names.Length);
        if (firstIndex >= 0) graphicsOption.transform.SetSiblingIndex(firstIndex);
        return graphicsOption;
    }

    // ---- Ek seçenekler (SE417 menüsü: Invert Y, grafik, çözünürlük, tam ekran). Eklenmezse ekran orijinaldir. ----
    readonly System.Collections.Generic.List<(InkButton button, Func<string> label)> options =
        new System.Collections.Generic.List<(InkButton, Func<string>)>();

    /// <summary>Back butonunun bir kopyasını Back'in üstüne ekler: tıklayınca onClick çalışır, yazısı label()'dan gelir.</summary>
    public InkButton AddOption(Func<string> label, Action onClick)
    {
        InkButton b = Instantiate(back, back.transform.parent);
        b.name = "OptionButton";
        b.transform.SetSiblingIndex(back.transform.GetSiblingIndex());
        b.Button.onClick.RemoveAllListeners();
        b.Button.onClick.AddListener(() => { onClick(); RefreshOptions(); });
        options.Add((b, label));
        RefreshOptions();
        return b;
    }

    void RefreshOptions()
    {
        foreach (var o in options) if (o.button != null) o.button.Label.text = o.label();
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
        RefreshOptions();
        volumeValue.text = $"{Mathf.RoundToInt(volume.value * 100f)}%";
        // Arayüz İngilizce: ondalık ayırıcı sistem diline göre değişmesin (1.00, 1,00 değil).
        sensitivityValue.text = sensitivity.value.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "×";
    }
}
