using System;
using _Project.Scripts.Shared.Models;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class PlayerInput : MonoBehaviour
{
    public event Action<MoveDirection> MoveRequested;

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame)
        {
            MoveRequested?.Invoke(MoveDirection.Left);
        }
        else if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame)
        {
            MoveRequested?.Invoke(MoveDirection.Forward);
        }
        else if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame)
        {
            MoveRequested?.Invoke(MoveDirection.Right);
        }
    }
}
