using Fusion;
using Fusion.Sockets;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

[Tooltip("Singleton that helps maintain NetworkRunners, Player Prefabs, and the Token System.")]
public class GameController : MonoBehaviour, INetworkRunnerCallbacks
{
    public static GameController Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<GameController>();
            }

            return _instance;
        }
    }

    /// <summary>
    /// Singleton reference to the GameController
    /// </summary>
    private static GameController _instance;

    [SerializeField, Tooltip("Reference to the NetworkRunner Prefab.")]
    private NetworkRunner networkRunnerPrefab;

    [SerializeField, Tooltip("Reference to the Player Prefab.")]
    private NetworkObject playerPrefab;

    /// <summary>
    /// The current NetworkRunner that was instantiated.
    /// </summary>
    private NetworkRunner _instanceRunner;

    /// <summary>
    /// A dictionary that makes Token IDs and recreated players.
    /// </summary>
    private Dictionary<long, NetworkObject> _playersMap;

    /// <summary>
    /// The current game mode, used for reconnects
    /// </summary>
    public GameMode gameMode { get; private set; }

    void Awake()
    {
        // Sets the frame rate to 60.
        Application.targetFrameRate = 60;

        // Use the Cloud Connection Lost event to handle the reconnection process
        NetworkRunner.CloudConnectionLost = OnCloudConnectionLost;

        // Sets up the GameController singleton
        if (_instance == null)
        {
            _instance             = this;
            _instance._playersMap = new Dictionary<long, NetworkObject>();
        }

        if (_instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            DontDestroyOnLoad(gameObject);
        }
    }

    private void OnCloudConnectionLost(NetworkRunner runner, ShutdownReason reason, bool reconnecting)
    {
        Debug.Log($"Cloud Connection Lost: {reason} (Reconnecting: {reconnecting})");

        if (!reconnecting)
        {
            // If we are not reconnecting, we show the disconnect window
            var disconnectWindow = FindObjectOfType<DisconnectWindow>();
            if (disconnectWindow)
            {
                disconnectWindow.OnShutdown(reason);
            }
        }
        else
        {
            StartCoroutine(WaitForReconnection(runner));
        }
    }

    private IEnumerator WaitForReconnection(NetworkRunner runner)
    {
        yield return new WaitUntil(() => runner.IsInSession);
        Debug.Log("Reconnected to the Cloud!");
    }

    /// <summary>
    /// Starts the game
    /// </summary>
    /// <param name="gameMode">The game mode we are starting in</param>
    /// <returns></returns>
    public async Task<bool> StartGame(GameMode gameMode)
    {
        // Sets up the scene in that will load the first scene additively.
        NetworkSceneInfo networkSceneInfo = default;
        networkSceneInfo.AddSceneRef(SceneRef.FromIndex(1), LoadSceneMode.Additive, activeOnLoad: true);

        this.gameMode = gameMode;

        var startGameArgs = new StartGameArgs()
        {
            GameMode        = gameMode,
            PlayerCount     = 8,
            Scene           = networkSceneInfo,
            ConnectionToken = SessionID.ByteID
        };

        _instanceRunner = InstantiateRunner("GameRunner");

        var result = await _instanceRunner.StartGame(startGameArgs);

        if (!result.Ok)
        {
            _instanceRunner = null;
        }

        return result.Ok;
    }

    /// <summary>
    /// Create a new NetworkRunner instance
    /// </summary>
    /// <param name="runnerId">Runner Name</param>
    /// <returns>A reference to a new NetworkRunner</returns>
    private NetworkRunner InstantiateRunner(string runnerId)
    {
        var runner = Instantiate(networkRunnerPrefab);
        runner.name         = runnerId;
        runner.ProvideInput = true;
        runner.AddCallbacks(this);

        return runner;
    }

    public async void ReturnToMainMenu()
    {
        var completedLoad = new TaskCompletionSource<bool>();
        var scene         = SceneManager.GetSceneByName("GameScene");
        if (!scene.IsValid())
            return;

        // Unload the game scene
        var unloadScene                                = SceneManager.UnloadSceneAsync(scene);
        if (unloadScene != null) unloadScene.completed += (finishOp) => completedLoad.SetResult(true);

        // Wait for the unload scene to finish.
        await completedLoad.Task;

        // If no main menu can be found, then the main menu scene is not present, so it is loaded; otherwise, the main menu canvas is enabled.
        var mainMenu = FindAnyObjectByType<MainMenuBehaviour>();
        if (mainMenu == null)
        {
            // If the main menu can't be found, it probably isn't loaded, so we load the initial scene.
            SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Single);
        }
        else
        {
            // Turns on the main menu.
            mainMenu.mainCanvas.enabled = true;
            mainMenu.buttonCanvasGroup.interactable = true;
        }
    }

    private static async void PushNewSnapshot(NetworkRunner runner)
    {
        try
        {
            Log.Debug($"Pushing new Snapshot");
            var result = await runner.PushHostMigrationSnapshot();
            Log.Debug($"New Snapshot: {result}");
        }
        catch (Exception e)
        {
            Log.Error($"Error Pushing New Snapshot: {e}");
        }
    }

    // Network Runner Callbacks
    void INetworkRunnerCallbacks.OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        if (runner.GameMode == GameMode.Shared)
        {
            if (runner.LocalPlayer == player)
            {
                runner.Spawn(playerPrefab, Vector3.zero, Quaternion.identity, player);
            }
        }
        else
        {
            if (runner.CanSpawn)
            {
                var playerToken = runner.GetPlayerConnectionToken(player);
                var playerID    = SessionID.ConvertID(playerToken);

                if (_playersMap.TryGetValue(playerID, out var playerObject) == false || playerObject == null)
                {
                    playerObject = runner.Spawn(playerPrefab, Vector3.zero, Quaternion.identity, player, onBeforeSpawned: (networkRunner, no) =>
                    {
                        no.GetBehaviour<PlayerNetworkBehaviour>().Token = SessionID.ConvertID(playerToken);
                        Log.Debug($"Spawn PlayerBehaviour: {no.GetBehaviour<PlayerNetworkBehaviour>().Token}");
                    });
                }

                _playersMap[playerID] = playerObject;
                playerObject.AssignInputAuthority(player);
                playerObject.GetBehaviour<PlayerNetworkBehaviour>().CheckLocalPlayer();
                playerObject.GetBehaviour<PlayerNetworkBehaviour>().OnMasterClientOrHostChange();

                PushNewSnapshot(runner);
            }
        }
    }

    void INetworkRunnerCallbacks.OnPlayerLeft(NetworkRunner runner, PlayerRef player)
    {
        if (runner.GameMode == GameMode.Shared)
        {
            if (PlayerNetworkBehaviour.LocalPlayer == null)
                return;

            if (runner.IsSharedModeMasterClient)
            {
                PlayerNetworkBehaviour.LocalPlayer.IsSharedMasterClient = true;
            }
        }
    }

    /// <summary>
    /// Callback triggered when the NetworkRunner shuts down.
    /// </summary>
    void INetworkRunnerCallbacks.OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
    {
        // Unless we are performing a host migration, we return to the main menu.
        if (Application.isPlaying && shutdownReason != ShutdownReason.HostMigration)
        {
            ReturnToMainMenu();
        }
    }

    async void INetworkRunnerCallbacks.OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken)
    {
        // Shutdown old Runner
        await runner.Shutdown(shutdownReason: ShutdownReason.HostMigration);

        // Unload the current game scene.  If one is not found, we return to the main menu.
        var completedLoad = new TaskCompletionSource<bool>();
        var scene         = SceneManager.GetSceneByName("GameScene");
        if (!scene.IsValid())
        {
            ReturnToMainMenu();
            return;
        }

        // We onload the game scene.
        var unloadScene                                = SceneManager.UnloadSceneAsync(scene);
        if (unloadScene != null) unloadScene.completed += (finishOp) => completedLoad.SetResult(true);

        // A new runner is created
        NetworkSceneInfo networkSceneInfo = default;
        networkSceneInfo.AddSceneRef(SceneRef.FromIndex(1), LoadSceneMode.Additive, activeOnLoad: true);

        // The host migration token will help resume the game and the host migration resume method is called once the host migration is ready
        var startGameArgs = new StartGameArgs()
        {
            GameMode            = hostMigrationToken.GameMode,
            HostMigrationToken  = hostMigrationToken,
            HostMigrationResume = HostMigrationResume,
            ConnectionToken     = SessionID.ByteID,
            Scene               = networkSceneInfo,
        };

        // Create a new NetworkRunner
        _instanceRunner = InstantiateRunner("GameRunner");

        var result = await _instanceRunner.StartGame(startGameArgs);

        if (result.Ok == false)
        {
            _instanceRunner = null;
        }
        else
        {
            var pushResult = await _instanceRunner.PushHostMigrationSnapshot();
        }
    }

    /// <summary>
    /// Method called that transfer data from the last received snapshot to complete host migration
    /// </summary>
    /// <param name="runnerMigration"></param>
    private void HostMigrationResume(NetworkRunner runnerMigration)
    {
        // Get a temporary reference for each NO from the old Host
        foreach (var resumeNO in runnerMigration.GetResumeSnapshotNetworkObjects())
        {
            var hasTRSP  = resumeNO.TryGetBehaviour<NetworkTRSP>(out var trsp);
            var position = hasTRSP ? trsp.Data.Position : Vector3.zero;
            var rotation = hasTRSP ? trsp.Data.Rotation : Quaternion.identity;

            // Spawn a new object based on the previous objects
            runnerMigration.Spawn(resumeNO, position: position, rotation: rotation, onBeforeSpawned: (networkRunner, newNO) =>
            {
                newNO.CopyStateFrom(resumeNO);

                if (newNO.TryGetBehaviour<PlayerNetworkBehaviour>(out var playerBehaviour))
                {
                    newNO.AssignInputAuthority(PlayerRef.None);

                    // Store mapping between Token and NetworkObject
                    _playersMap[playerBehaviour.Token] = newNO;
                }
            });
        }

        // Updates the state information of the scene objects loaded
        foreach (var sceneObject in runnerMigration.GetResumeSnapshotNetworkSceneObjects())
        {
            sceneObject.Item1.CopyStateFrom(sceneObject.Item2);

            if (sceneObject.Item1.TryGetBehaviour(out CollectableBehaviour sceneCollectable))
                sceneCollectable.ForcePositionSync();
        }
    }

    #region UNUSED CALLBACKS

    void INetworkRunnerCallbacks.OnInput(NetworkRunner runner, NetworkInput input)
    {
    }

    void INetworkRunnerCallbacks.OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
    {
    }

    void INetworkRunnerCallbacks.OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason)
    {
    }

    void INetworkRunnerCallbacks.OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token)
    {
    }

    void INetworkRunnerCallbacks.OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message)
    {
    }

    void INetworkRunnerCallbacks.OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data)
    {
    }

    void INetworkRunnerCallbacks.OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress)
    {
    }

    void INetworkRunnerCallbacks.OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input)
    {
    }

    void INetworkRunnerCallbacks.OnConnectedToServer(NetworkRunner runner)
    {
    }

    void INetworkRunnerCallbacks.OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList)
    {
    }

    void INetworkRunnerCallbacks.OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data)
    {
    }

    void INetworkRunnerCallbacks.OnSceneLoadDone(NetworkRunner runner)
    {
    }

    void INetworkRunnerCallbacks.OnSceneLoadStart(NetworkRunner runner)
    {
    }

    void INetworkRunnerCallbacks.OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player)
    {
    }

    void INetworkRunnerCallbacks.OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player)
    {
    }
    #endregion
}