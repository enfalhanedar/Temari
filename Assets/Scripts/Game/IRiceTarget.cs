/// <summary>
/// Pirinç topağı isabet edince kendi tepkisini veren canlılar (karides yapışır; ileride Wasabi sersemler,
/// yengeç kabuğunu açar). Uygulamayan ama ISlowable olanlar yalnızca yavaşlatılır.
/// </summary>
public interface IRiceTarget
{
    void OnRiceHit(RiceSettings settings);
}
