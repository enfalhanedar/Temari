using UnityEngine;

/// <summary>
/// SE417 arenasına özel oturum ayarları (Assets/Settings/Arena/ArenaSession.asset). ArenaSession bileşeni okur.
/// Level01 ve Level02 bu asset'i kullanmaz.
/// </summary>
[CreateAssetMenu(fileName = "ArenaSession", menuName = "Temari/SE417/Arena Session")]
public class ArenaSessionSettings : ScriptableObject
{
    [Tooltip("Top bu yüksekliğin altına inerse düşmüş sayılır. Arena zemini 0 m, nehir yatağı ~-1.1 m: düşme yalnız " +
             "dünyanın dışına çıkınca olur.")]
    public float fallY = -6f;

    [Header("Free-roam test modu")]
    [Tooltip("Açıkken: hasar ve düşme kalp götürmez, süre akmaz, tarif gerekmez. Yalnız elle test içindir.")]
    public bool freeRoam = true;
    [Tooltip("Free-roam'da tabak baştan aktif olsun mu? Açıksa tabağa girmek kazanma ekranını açar (Enter: tekrar).")]
    public bool freeRoamOpenPlate;
    [Tooltip("Free-roam açıkken ekranın köşesinde küçük bir uyarı yazısı gösterilir.")]
    public bool showFreeRoamLabel = true;

    [Header("Editör")]
    [Tooltip("Yalnız editörde ve arena doğrudan açıldığında (bir menüden değil): pause ve sonuç ekranının 'Main Menu' " +
             "butonunun açacağı sahne. Boş = Level List'teki menü (SE417_MainMenu). Build'leri etkilemez: orada arena " +
             "hep bir menüden açılır ve o menüye döner.")]
    public string editorReturnMenuScene = "MainMenu";
}
