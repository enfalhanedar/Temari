using UnityEngine;

/// <summary>
/// Tasarımcının yerleştirdiği bağlamsal ipucu tetikleyicisi: oyuncu trigger collider'a girince
/// TutorialDirector.Notify(eventKey) çağrılır. İçerikte trigger = Event ve triggerKey = eventKey olan ipucu gösterilir.
/// İleride zehirli bitki, Sakura nehrinde arınma ve özel malzemeler için (ör. "poisonNear", "cleanse", "specialNear").
/// Öğretici yoksa hiçbir şey yapmaz.
/// </summary>
[RequireComponent(typeof(Collider))]
public class TutorialHintZone : MonoBehaviour
{
    [SerializeField] string eventKey = "hintZone";

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void OnTriggerEnter(Collider other)
    {
        if (other.attachedRigidbody != null && other.attachedRigidbody.GetComponent<TemariController>() != null)
            TutorialDirector.Notify(eventKey);
    }
}
