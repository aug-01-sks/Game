using Rpg.Models;
using Rpg.Services;
using UnityEngine;

/// <summary>Application-scope owner for the session and shared platform services.</summary>
public sealed class ApplicationBootstrap : MonoBehaviour
{
    private static ApplicationBootstrap owner;

    public GameSessionModel Session { get; private set; }
    public GameSaveService SaveService { get; private set; }
    public SceneService SceneService { get; private set; }
    public TimeService TimeService { get; private set; }
    public CursorService CursorService { get; private set; }
    public ApplicationService ApplicationService { get; private set; }
    public RuntimeGateService RuntimeGate { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOwner()
    {
        if (owner != null)
        {
            owner.Session?.ResetRuntimeState();
        }

        owner = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void EnsureBeforeSceneLoad()
    {
        Ensure();
    }

    public static ApplicationBootstrap Ensure()
    {
        if (owner != null)
        {
            return owner;
        }

        owner = FindObjectOfType<ApplicationBootstrap>();
        if (owner != null)
        {
            owner.InitializeIfNeeded();
            return owner;
        }

        var root = new GameObject("ApplicationBootstrap");
        return root.AddComponent<ApplicationBootstrap>();
    }

    private void Awake()
    {
        if (owner != null && owner != this)
        {
            Destroy(gameObject);
            return;
        }

        owner = this;
        DontDestroyOnLoad(gameObject);
        InitializeIfNeeded();
    }

    private void InitializeIfNeeded()
    {
        if (Session != null)
        {
            return;
        }

        Session = new GameSessionModel();
        SaveService = new GameSaveService();
        SceneService = new SceneService();
        TimeService = new TimeService();
        CursorService = new CursorService();
        ApplicationService = new ApplicationService();
        RuntimeGate = new RuntimeGateService();
        RuntimeGate.Close();
    }

    private void OnDestroy()
    {
        if (owner == this)
        {
            owner = null;
        }
    }
}
