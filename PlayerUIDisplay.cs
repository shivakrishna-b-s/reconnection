using Fusion;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

[Tooltip("Behaviour that displays the player UI information.")]
public class PlayerUIDisplay : MonoBehaviour
{
    /// <summary>
    /// Singleton reference to the PlayerUIDisplay.
    /// </summary>
    public static PlayerUIDisplay Instance { get; private set; }

    /// <summary>
    /// A list of the PlayerUI objects
    /// </summary>
    public List<PlayerUI> playerUI;

    [Tooltip("Text that displays which game mode we are in.")]
    public TextMeshProUGUI modeText;

    private void OnValidate()
    {
        playerUI = new List<PlayerUI>(GetComponentsInChildren<PlayerUI>(true));
    }

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        Instance = null;
    }

    /// <summary>
    /// Called when a player is added to the scene, assigning them to one of the UI displays
    /// </summary>
    /// <param name="newPlayer"></param>
    public static void AddPlayer(PlayerNetworkBehaviour newPlayer)
    {
        if (Instance == null)
            return;

        // Tries to find an unoccupied player UI.
        var unassignedUI = Instance.playerUI.Find(x => x.player == null);
        if (unassignedUI == null)
            return;

        // Assigns the player to the unassigned ui.
        unassignedUI.AssignPlayer(newPlayer);

        
    }

    private IEnumerator Start()
    {
        while (NetworkRunner.Instances.Count == 0)
            yield return null;

        if (NetworkRunner.Instances[0].GameMode == GameMode.Shared)
            modeText.text = $"GAME MODE: SHARED\nREGION: {NetworkRunner.Instances[0].SessionInfo.Region}";
        else
            modeText.text = $"GAME MODE: CLIENT HOST\nREGION: {NetworkRunner.Instances[0].SessionInfo.Region}";
    }

    /// <summary>
    /// Updates the player UI
    /// </summary>
    /// <param name="player">The player whose UI will be updated</param>
    internal static void UpdatePlayer(PlayerNetworkBehaviour player)
    {
        // Searches for the player UI that contains this player, returning if one cannot be found.
        var playerUI = Instance.playerUI.Find(x => x.player == player);
        if (playerUI == null)
            return;

        // Updates the player UI.
        playerUI.UpdatePlayerDisplay();
    }

    /// <summary>
    /// Called when a player leaves.
    /// </summary>
    /// <param name="player"></param>
    public static void OnPlayerLeave(PlayerNetworkBehaviour player)
    {
        if (Instance == null)
            return;

        for (int i = 0; i < Instance.playerUI.Count; i++)
        {
            if (Instance.playerUI[i].player == player)
            {
                Instance.playerUI[i].player = null;
            }

            if (Instance.playerUI[i].player == null)
                Instance.playerUI[i].gameObject.SetActive(false);
        }
    }

    public void LeaveGame()
    {
        while (NetworkRunner.Instances.Count > 0)
        {
            NetworkRunner.Instances[0].Shutdown();
        }
    }
}