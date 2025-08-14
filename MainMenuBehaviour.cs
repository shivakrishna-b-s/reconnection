using Fusion;
using System;
using UnityEngine;

[Tooltip("Behaviour for the main menu.")]
public class MainMenuBehaviour : MonoBehaviour
{
    [Tooltip("Reference to the main menu's Canvas.")]
    public Canvas mainCanvas;

    [Tooltip("Reference to the CanvasGroup that the main menu's buttons belong to.")]
    public CanvasGroup buttonCanvasGroup;

    /// <summary>
    /// An attempt to start a host client game.
    /// </summary>
    public async void OnStartHostClientGame()
    {
        try
        {
            // We disable the buttons to prevent double-clicks.
            buttonCanvasGroup.interactable = false;

            var result = await GameController.Instance.StartGame(GameMode.AutoHostOrClient);

            // If the game was loaded properly, we disable the canvas
            if (result)
            {
                mainCanvas.enabled = false;
            }
            else
            {
                buttonCanvasGroup.interactable = true;
            }
        }
        catch (Exception e)
        {
            Debug.LogError(e);
        }
    }

    /// <summary>
    /// An attempt to start a shared mode game.
    /// </summary>
    public async void OnStartSharedGame()
    {
        try
        {
            // Clears the local player info as it should only be applied when reconnecting for HostClient sessions.
            PlayerInfo.LocalPlayerInfo = null;

            buttonCanvasGroup.interactable = false;

            var result = await GameController.Instance.StartGame(GameMode.Shared);

            if (result)
            {
                mainCanvas.enabled = false;
            }
            else
            {
                // Show fail window
                buttonCanvasGroup.interactable = true;
            }
        }
        catch (Exception e)
        {
            Debug.LogError(e);
        }
    }
}