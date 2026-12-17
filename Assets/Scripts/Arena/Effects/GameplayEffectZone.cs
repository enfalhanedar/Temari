using UnityEngine;

/// <summary>
/// Çevresel efekt kaynağı (Challenge Mode): Temari bu trigger'a girince efekt uygulanır.
/// - WhileInside: çıkınca kalkar (tanımın duration'ı 0 önerilir; sıfır değilse süre dolunca da biter).
/// - OnEnter: girişte uygulanır, süresi kendi işler; çıkmak etkilemez.
/// Bölge kapanınca ya da silinince bu bölgeden gelen efektler kaldırılır. Bir trigger collider gerekir.
/// Bu sürümde sahnede hiçbir bölge yoktur.
/// </summary>
[RequireComponent(typeof(Collider))]
public class GameplayEffectZone : MonoBehaviour
{
    public enum Mode { WhileInside, OnEnter }

    [SerializeField] GameplayEffectDefinition effect;
    [SerializeField] Mode mode = Mode.WhileInside;
    [Tooltip("< 0: tanımın büyüklüğü.")]
    [SerializeField] float magnitude = -1f;

    GameplayEffectController inside;

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void OnTriggerEnter(Collider other)
    {
        GameplayEffectController target = other.GetComponentInParent<GameplayEffectController>();
        if (target == null || effect == null) return;
        target.Apply(effect, mode == Mode.WhileInside ? this : null, magnitude);
        if (mode == Mode.WhileInside) inside = target;
    }

    void OnTriggerExit(Collider other)
    {
        if (mode != Mode.WhileInside) return;
        GameplayEffectController target = other.GetComponentInParent<GameplayEffectController>();
        if (target != null && target == inside) { target.RemoveFrom(this); inside = null; }
    }

    void OnDisable()
    {
        if (inside != null) inside.RemoveFrom(this);
        inside = null;
    }
}
