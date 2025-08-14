using Fusion;
using UnityEngine;

/// <summary>
/// Simple character for the sample that uses the Network Character Controller
/// </summary>
public class PlayerNetworkBehaviour : NetworkBehaviour
{
    /// <summary>
    /// Static reference to the local player
    /// </summary>
    public static PlayerNetworkBehaviour LocalPlayer { get; private set; }

    #region NETWORKED PROPERTIES

    [Networked, OnChangedRender(nameof(OnMasterClientOrHostChange)), Tooltip("Is this player the shared mode master client?")]
    public NetworkBool IsSharedMasterClient { get; set; }

    [Networked, OnChangedRender(nameof(OnMasterClientOrHostChange)), Tooltip("Is this player Player Host?")]
    public NetworkBool IsHostClient { get; set; }

    [Networked, Tooltip("The Remote Client's Connection Token Hash.")]
    public long Token { get; set; }

    [Networked, OnChangedRender(nameof(OnScoreChange)), Tooltip("The number of collectables picked up.")]
    public int Score { get; set; }

    [Networked, OnChangedRender(nameof(OnPlayerColorChanged)), Tooltip("A random value between 0 and 1 that determines the color of the player's cap.")]
    public float PlayerColorValue { get; set; } = 0;

    #endregion
    [SerializeField, Tooltip("The rate at which the player can move.")]
    private float speed;
    
    [Tooltip("Reference to the Network Character Controller.")]
    public NetworkCharacterController ncc;

    [Tooltip("Reference to the material that colors the player's cap.")]
    public Renderer capRenderer;

    /// <summary>
    /// The instantiated material for the cap that is recolored.
    /// </summary>
    Material capMaterial;

    [Tooltip("Reference to the renderer for the crown mesh.")]
    public Renderer crownRenderer;

    [Tooltip("The gradient used to color the cap.")]
    public Gradient capGradient;

    [Tooltip("The amount of time, in seconds, a player with no input authority will be despawned in host mode.")]
    public float hostModeRemoveLimit = 10f;
    
    /// <summary>
    /// How much of the delete time has elasped.
    /// </summary>
    private float _deleteTime;

    public override void Spawned()
    {
        CheckLocalPlayer();

        // Gets the player ref based on input or state authority depending on mode.
        PlayerRef playerRef = Runner.GameMode == GameMode.Shared ? Object.StateAuthority : Object.InputAuthority;

        // If we have start authority and are NOT part of a resume
        if (HasStateAuthority && !Object.IsResume)
        {
            if (!SharedModeReconnectSetup())
            {
                // Searches for the Start Positions Game Object
                Transform startPositions = GameObject.Find("Start Positions")?.transform;

                int spawnIndex = (playerRef.AsIndex - 1) % Runner.SessionInfo.MaxPlayers;

                // Teleports the player to the spawn index position
                ncc.Teleport(startPositions.GetChild(spawnIndex).position + Vector3.up * 2);

                PlayerColorValue = UnityEngine.Random.value;
            }
        }

        capMaterial = capRenderer.material;
        capMaterial.color = capGradient.Evaluate(PlayerColorValue);

        OnMasterClientOrHostChange();

        PlayerUIDisplay.AddPlayer(this);
    }

    private bool SharedModeReconnectSetup()
    {
        if (Runner.GameMode != GameMode.Shared || !PlayerInfo.LocalPlayerInfo.HasValue)
            return false;

        PlayerInfo reconnectInfo = PlayerInfo.LocalPlayerInfo.Value;
        ncc.Teleport(reconnectInfo.position);
        Score = reconnectInfo.score;
        PlayerColorValue = reconnectInfo.color;

        Token = SessionID.ID;

        return true;
    }

    public void CheckLocalPlayer()
    {
        if (Runner.GameMode == GameMode.Shared)
        {
            if (HasStateAuthority)
            {
                LocalPlayer = this;
                IsSharedMasterClient = Runner.IsSharedModeMasterClient;
            }
        }
        else
        {
            if (HasInputAuthority)
            {
                LocalPlayer = this;
                IsHostClient = Runner.IsServer;
            }
        }
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        if (hasState)
            PlayerUIDisplay.OnPlayerLeave(this);
        else
            PlayerUIDisplay.OnPlayerLeave(null);
    }

    public override void FixedUpdateNetwork()
    {
        if (GetInput(out PlayerInput playerInput))
        {
            if (playerInput.isMouseDown)
            {
                Vector3 direction = new Vector3(playerInput.normalizedDirection.x, 0f, playerInput.normalizedDirection.y);
                ncc.Move(playerInput.normalizedDirection * speed);
            }
            else
            {
                ncc.Move(Vector3.zero);
            }
        }

        // We store the local player info in shared mode only for their reconnects.
        if (Runner.GameMode == GameMode.Shared)
        {
            PlayerInfo.LocalPlayerInfo = new PlayerInfo()
            {
                color = PlayerColorValue,
                position = ncc.Data.Position,
                score = Score
            };
            return;
        }

        // This is only done in Client Host Mode, but gives players an period of time to try and reconnect before being despawned.
        if (Runner.IsPlayerValid(Object.InputAuthority))
            return;

        _deleteTime += Runner.DeltaTime;
        if (_deleteTime >= hostModeRemoveLimit)
            Runner.Despawn(Object);
    }


    void OnScoreChange()
    {
        PlayerUIDisplay.UpdatePlayer(this);
    }

    void OnPlayerColorChanged()
    {
        PlayerUIDisplay.UpdatePlayer(this);
        capMaterial.color = capGradient.Evaluate(PlayerColorValue);
    }
    private void OnDestroy()
    {
        if (capMaterial != null)
        {
            Destroy(capMaterial);
            capMaterial = null;
        }
    }

    public void OnMasterClientOrHostChange()
    {
        bool isSMCOrHost = IsSharedMasterClient || IsHostClient;
        crownRenderer.gameObject.SetActive(isSMCOrHost);
        capRenderer.gameObject.SetActive(!isSMCOrHost);
    }

    private void OnTriggerEnter(Collider other)
    {
        CollectableBehaviour collectable = other.GetComponentInParent<CollectableBehaviour>();
        if (!collectable || !collectable.canCollect)
            return;

        if (collectable.HasStateAuthority)
        {
            collectable.Collect();

            if (HasStateAuthority)
                Score += 1;
            else
                RPC_ConfirmCollection();
        }
        else
        {
            collectable.LocalCollect();
        }
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority, Channel = RpcChannel.Reliable)]
    public void RPC_ConfirmCollection()
    {
        Score++;
    }
}