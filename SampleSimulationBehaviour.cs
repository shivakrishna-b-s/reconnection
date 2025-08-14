using Fusion;
using Fusion.Sockets;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class SampleSimulationBehaviour : MonoBehaviour, INetworkRunnerCallbacks
{
    /// <summary>
    /// Is the How To Play Text Visible
    /// </summary>
    bool howToPlayTextVisible = true;
    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
    {
        if (reason == NetDisconnectReason.Timeout)
        {
            return;
        }

        var disconnectWindow = FindObjectOfType<DisconnectWindow>();
        if (disconnectWindow)
            disconnectWindow.OnDisconnect(reason);
        else
            Debug.LogError("No Disconnect Window Found");
        
        runner.Shutdown();
    }

   

    /// <summary>
    /// 
    /// </summary>
    /// <param name="runner"></param>
    /// <param name="shutdownReason"></param>
    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
    {
        if (shutdownReason == ShutdownReason.HostMigration)
        {
            Debug.LogWarning("Running host migration...");
            return;
        }

        var disconnectWindow = FindObjectOfType<DisconnectWindow>();
        if (disconnectWindow)
        {
            disconnectWindow.OnShutdown(shutdownReason);
        }
        else
        {
            Debug.LogError("No Disconnect Window Found");
        }
    }

    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason)
    {
        runner.Shutdown();
    }

    /// <summary>
    /// Basic coroutine that fades out the how to play text
    /// </summary>
    /// <param name="howToPlayText">The how to play text GameObject</param>
    /// <returns></returns>
    private IEnumerator FadeHowToPlayText(GameObject howToPlayText)
    {
        var text = howToPlayText.GetComponent<TextMeshProUGUI>();
        if (text == null)
        {
            howToPlayText.SetActive(false);
            yield break;
        }

        Color c = text.color;
        while (c.a > 0f)
        {
            c.a -= Time.deltaTime * 2f;
            text.color = c;
            yield return null;
        }
        howToPlayText.SetActive(false);
    }

    /// <summary>
    /// OnInput Call
    /// </summary>
    /// <param name="runner">The NetworkRunner</param>
    /// <param name="input">The NetworkInput that is being set.</param>
    public void OnInput(NetworkRunner runner, NetworkInput input)
    {
        if (PlayerNetworkBehaviour.LocalPlayer == null)
        {
            return;
        }

        var playerInput = new PlayerInput
        {
            isMouseDown = Input.GetMouseButton(0)
        };

        if (playerInput.isMouseDown)
        {
            var playerScreenPosition = Camera.main.WorldToScreenPoint(PlayerNetworkBehaviour.LocalPlayer.transform.position);
            var screenPosDiff = Input.mousePosition - playerScreenPosition;
            var normalized = new Vector2(screenPosDiff.x, screenPosDiff.y);
            normalized.Normalize();
            playerInput.normalizedDirection.x = normalized.x;
            playerInput.normalizedDirection.y = 0f;
            playerInput.normalizedDirection.z = normalized.y;
        }

        input.Set(playerInput);

        // Hides the how to play text
        if (howToPlayTextVisible && playerInput.isMouseDown)
        {
            GameObject howToPlayText = GameObject.FindWithTag("HowToPlayText");
            if (howToPlayText)
            {
                StartCoroutine(FadeHowToPlayText(howToPlayText));
                howToPlayTextVisible = false;
            }
        }
    }

    #region UNUSED CALLBACKS
    public void OnConnectedToServer(NetworkRunner runner)
    {
    }

    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token)
    {
    }

    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data)
    {
    }

    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input)
    {
    }

    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player)
    {
    }

    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player)
    {
    }

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
    }


    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
    {
    }

    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress)
    {
    }

    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data)
    {
    }

    public void OnSceneLoadDone(NetworkRunner runner)
    {
    }

    public void OnSceneLoadStart(NetworkRunner runner)
    {
    }

    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList)
    {
    }

    public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message)
    {
    }

    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken)
    {
    }
    #endregion
}