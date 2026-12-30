using System;
using Checkpoints;
using Player;
using Unity.Behavior;
using UnityEngine;
using UnityEngine.InputSystem;

public class UICanvas : MonoBehaviour
{
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject deathScreenPanel;
    [SerializeField] private GameObject levelClearScreenPanel;
    [SerializeField] private BehaviorGraphAgent[] guards;
    [SerializeField] private LaserEmitter[] lasers;
    [SerializeField] private PlayerMovementController playerController;
    [SerializeField] private GameManager gameManager;

    private void OnEnable()
    {
        GameManager.ShowDeathScreen += ShowDeathScreen;
        GameManager.ShowLevelClearScreen += ShowLevelClearScreen;
    }

    private void OnDisable()
    {
        GameManager.ShowDeathScreen -= ShowDeathScreen;
        GameManager.ShowLevelClearScreen -= ShowLevelClearScreen;
    }
    
    private void Update()
    {
        #if UNITY_EDITOR
        if (Keyboard.current.oKey.wasPressedThisFrame) settingsPanel.SetActive(!settingsPanel.activeSelf);
        #endif
    }
    
    public void SetGuardPlayerDetection(bool value)
    {
        foreach (BehaviorGraphAgent guard in guards)
        {
            guard.SetVariableValue("PlayerDetectionEnabled", value);
        }
    }
    
    public void SetLaserPlayerDetection(bool value)
    {
        foreach (LaserEmitter laser in lasers)
        {
            if (!laser) continue;
            laser.enablePlayerDetection = value;
        }
    }
    
    public void SetUseNoSprintControls(bool value)
    {
        if (!playerController) return;

        playerController.useNoSprintControls = value;
    }

    private void ShowDeathScreen()
    {
        deathScreenPanel.SetActive(true);
    }

    private void ShowLevelClearScreen()
    {
        levelClearScreenPanel.SetActive(true);
    }

    public void RestartLevel()
    {
        gameManager.RestartLevel();
    }
    
    public void RestartFromBeginning()
    {
        CheckpointState.Clear();
        RestartLevel();
    }
}
