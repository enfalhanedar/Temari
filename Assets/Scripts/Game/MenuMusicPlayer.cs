using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(AudioSource))]
public class MenuMusicPlayer : MonoBehaviour
{
    static MenuMusicPlayer instance;
    AudioSource source;
    GameManager gameManager;

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.ignoreListenerPause = true;
    }

    void OnEnable()
    {
        SceneManager.activeSceneChanged += OnActiveSceneChanged;
    }

    void Start()
    {
        UpdateForScene(SceneManager.GetActiveScene());
    }

    void OnDisable()
    {
        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
        UnhookGameManager();
    }

    void OnActiveSceneChanged(Scene oldScene, Scene newScene)
    {
        UnhookGameManager();
        UpdateForScene(newScene);
    }

    void UpdateForScene(Scene scene)
    {
        if (scene.name == "MainMenu" || scene.name == "SE417_MainMenu")
        {
            Play();
        }
        else
        {
            Stop();
            HookGameManager();
        }
    }

    void HookGameManager()
    {
        gameManager = GameManager.Instance;
        if (gameManager != null)
            gameManager.PauseChanged += OnPauseChanged;
    }

    void UnhookGameManager()
    {
        if (gameManager != null)
            gameManager.PauseChanged -= OnPauseChanged;
        gameManager = null;
    }

    void OnPauseChanged(bool paused)
    {
        if (paused)
            Play();
        else
            Stop();
    }

    public void Play()
    {
        if (source == null) source = GetComponent<AudioSource>();
        if (!source.isPlaying) source.Play();
    }

    public void Stop()
    {
        if (source != null && source.isPlaying) source.Stop();
    }
}