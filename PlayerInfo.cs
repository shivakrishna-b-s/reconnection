using UnityEngine;

/// <summary>
/// Simple character for the sample that uses the Network Character Controller
/// </summary>
public struct PlayerInfo
{
    /// <summary>
    /// The stored local player info.
    /// </summary>
    public static PlayerInfo? LocalPlayerInfo;

    /// <summary>
    /// The position of the player
    /// </summary>
    public Vector3 position;

    /// <summary>
    /// The player's current score
    /// </summary>
    public int score;

    /// <summary>
    /// The color range of the player.
    /// </summary>
    public float color;
}