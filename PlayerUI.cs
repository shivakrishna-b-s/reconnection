using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerUI : MonoBehaviour
{
    [Tooltip("The player assigned to this UI element.")]
    public PlayerNetworkBehaviour player;

    [Tooltip("The text that displays the players id/token.")]
    public TextMeshProUGUI idText;

    [Tooltip("The text that displays the \"You\" text for the local player.")]
    public TextMeshProUGUI youText;
    
    [Tooltip("The text that displays the score / number of collectables picked up.")]
    public TextMeshProUGUI scoreText;

    [Tooltip("The backdrop image that is colored to match the player's hat/crown.")]
    public Image backdropImage;

    /// <summary>
    /// Assigns a player to the UI element.
    /// </summary>
    /// <param name="newPlayer">The player assigned to this UI element.  If null, the player reference will be removed and the UI element hidden.</param>
    internal void AssignPlayer(PlayerNetworkBehaviour newPlayer)
    {
        player = newPlayer;
        gameObject.SetActive(player != null);
        UpdatePlayerDisplay();
    }

    /// <summary>
    /// Called when something about the associated player is updated.
    /// </summary>
    internal void UpdatePlayerDisplay()
    {
        // If no player is assigned, the object is deactivated just in case it is still active.
        if (player == null)
        {
            gameObject.SetActive(false);
            return;
        }

        gameObject.SetActive(true);

        // Sets the score and ID text
        scoreText.text = player.Score.ToString().PadLeft(4, '0');
        idText.text = player.Token.ToString();

        // Updates if the "YOU" text should be displayed.
        if (player.Runner.GameMode == GameMode.Shared)
        {
            youText.text = player.HasStateAuthority ? "YOU" : string.Empty;
        }
        else
        {
            youText.text = player.Runner.LocalPlayer == player.Object.InputAuthority ? "YOU" : string.Empty;
        }

        // Updates the backdrop color for the player
        if (player.IsHostClient || player.IsSharedMasterClient)
            backdropImage.color = Color.yellow;
        else
            backdropImage.color = player.capGradient.Evaluate(player.PlayerColorValue);
    }
}