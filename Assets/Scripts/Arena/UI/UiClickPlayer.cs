using UnityEngine;

public class UiClickPlayer : MonoBehaviour
{
    static UiClickPlayer instance;

    [SerializeField] AudioClip click;
    [SerializeField] AudioClip hover;
    [SerializeField, Range(0f, 1f)] float clickVolume = 0.8f;
    [SerializeField, Range(0f, 1f)] float hoverVolume = 0.35f;

    AudioSource source;

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        source.ignoreListenerPause = true;
        DontDestroyOnLoad(gameObject);
    }

    public static void PlayClick()
    {
        if (instance == null || instance.source == null || instance.click == null) return;
        instance.source.PlayOneShot(instance.click, instance.clickVolume);
    }

    public static void PlayHover()
    {
        if (instance == null || instance.source == null || instance.hover == null) return;
        instance.source.PlayOneShot(instance.hover, instance.hoverVolume);
    }
}
