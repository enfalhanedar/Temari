/// <summary>Pirinç atýþýyla yavaþlatýlabilen her þey bunu uygular.</summary>
public interface ISlowable
{
    /// <param name="multiplier">Hýz çarpaný (0.5 = yarý hýz).</param>
    void ApplySlow(float multiplier, float seconds);
}