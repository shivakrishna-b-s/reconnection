using Fusion;
using Fusion.Sockets;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

[Tooltip("Window that will pop up when a NetworkRunner is shutdown.")]
public class DisconnectWindow : MonoBehaviour
{
    [Tooltip("Reference to the canvas of the Disconnect Window.")]
    public Canvas canvas;

    [Tooltip("Displays the header text on disconnect.")]
    public TextMeshProUGUI messagePopupHeader;

    [Tooltip("Displays the body text on disconnect.")]
    public TextMeshProUGUI messagePopupBody;

    public void OnDisconnect(NetDisconnectReason disconnectReason)
    {
        messagePopupHeader.text = "Disconnected";
        // Displays the connection reason in a more readable format
        messagePopupBody.text = Regex.Replace(disconnectReason.ToString(), "([a-z])([A-Z])", "$1 $2");

        canvas.enabled = true;
    }

    public void OnShutdown(ShutdownReason shutdownReason)
    {
        messagePopupHeader.text = "Shutdown";

        if (shutdownReason != ShutdownReason.Ok)
        {
            // Displays the connection reason in a more readable format
            messagePopupBody.text = Regex.Replace(shutdownReason.ToString(), "([a-z])([A-Z])", "$1 $2");
        }
        else
            messagePopupBody.text = "OK\nExpected shutdown from user.";

        canvas.enabled = true;
    }

    public void ReturnToMainMenu()
    {
        // We attempt to unload the game scene.
        var scene = SceneManager.GetSceneByName("GameScene");
        if (!scene.IsValid())
        {
            OnUnloadComplete(null);
            return;
        }

        var unloadScene = SceneManager.UnloadSceneAsync(scene);
        unloadScene.completed += OnUnloadComplete;
    }

    /// <summary>
    /// We attempt to reconnect
    /// </summary>
    public async void AttemptToReconnect()
    {
        if (GameController.Instance == null)
            return;

        // We start the game based on the mode we were previosly in.
        await GameController.Instance.StartGame(GameController.Instance.gameMode);

        // If the main menu is present, we disable it.
        var mainMenu = FindAnyObjectByType<MainMenuBehaviour>();
        if (mainMenu != null)
        {
            // Turns on the main menu.
            mainMenu.buttonCanvasGroup.interactable = false;
            mainMenu.GetComponent<Canvas>().enabled = false;
        }

        // Disable the disconnect window's canvas.
        GetComponent<Canvas>().enabled = false;
    }

    /// <summary>
    /// Called when the game scene has been unloaded
    /// </summary>
    /// <param name="obj">The async operations for unloaded; currently unused.</param>
    private void OnUnloadComplete(AsyncOperation obj)
    {
        // Looks for the main menu object.  If one does not exist, the main menu scene is loaded.
        var mainMenu = FindAnyObjectByType<MainMenuBehaviour>();

        if (mainMenu == null)
        {
            // If the main menu can't be found, it probably isn't loaded, so we load the initial scene.
            SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Single);
        }
        else
        {
            // Turns on the main menu.
            mainMenu.GetComponent<Canvas>().enabled = true;
            mainMenu.buttonCanvasGroup.interactable = true;

            // Disable this object's canvas
            GetComponent<Canvas>().enabled = false;
        }
    }
}