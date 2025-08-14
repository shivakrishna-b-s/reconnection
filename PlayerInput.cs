using Fusion;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Simple player input struct for the game
/// </summary>
public struct PlayerInput : INetworkInput
{
    /// <summary>
    /// Is the mouse currently down?
    /// </summary>
    public NetworkBool isMouseDown;

    /// <summary>
    /// The normalize direction that the character will travel based on the mouse pointer location in regards to where the player is.
    /// </summary>
    public Vector3 normalizedDirection;
}
