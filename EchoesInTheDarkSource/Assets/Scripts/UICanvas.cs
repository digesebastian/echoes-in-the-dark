using System;
using Player;
using Unity.Behavior;
using UnityEngine;
using UnityEngine.InputSystem;

public class UICanvas : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private BehaviorGraphAgent[] guards;
    [SerializeField] private MovementController playerController;

    private void Update()
    {
        if (Keyboard.current.oKey.wasPressedThisFrame) panel.SetActive(!panel.activeSelf);
    }
    
    public void SetGuardPlayerDetection(bool value)
    {
        foreach (BehaviorGraphAgent guard in guards)
        {
            guard.SetVariableValue("PlayerDetectionEnabled", value);
        }
    }
    
    public void SetUseNoSprintControls(bool value)
    {
        if (!playerController) return;

        playerController.useNoSprintControls = value;
    }
}
