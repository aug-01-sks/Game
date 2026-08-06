using System;
using Rpg.Contracts;
using UnityEngine;

/// <summary>Owns legacy Input polling and publishes one semantic intent per Escape key-down.</summary>
public sealed class BattlePauseInputAdapter : MonoBehaviour, IBattlePauseInput
{
    public event Action TogglePauseRequested;

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            TogglePauseRequested?.Invoke();
        }
    }
}
