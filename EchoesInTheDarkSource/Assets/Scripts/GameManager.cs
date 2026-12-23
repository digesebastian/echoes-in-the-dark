using System;
using Checkpoints;
using Player;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static event Action ShowDeathScreen;
    public static event Action ShowLevelClearScreen;

    [SerializeField] private PlayerMovementController playerMovementScript;
    [SerializeField] private Thrower playerThrowerScript;
    
    private bool _isGameOver = false;

    private void OnEnable()
    {
        LaserEmitter.OnGameOver += HandleGameOver;
        MonitorPlayerCollisionAction.OnGameOver += HandleGameOver;
        PlayerMovementController.OnLevelClear += HandleLevelClear;
    }

    private void OnDisable()
    {
        LaserEmitter.OnGameOver -= HandleGameOver;
        MonitorPlayerCollisionAction.OnGameOver -= HandleGameOver;
        PlayerMovementController.OnLevelClear -= HandleLevelClear;
    }

    private void HandleGameOver()
    {
        if (_isGameOver) return;
        _isGameOver = true;

        // Pause gameplay and lock player input
        Time.timeScale = 0f;
        if (playerMovementScript) playerMovementScript.enabled = false;
        if (playerThrowerScript) playerThrowerScript.enabled = false;

        // Show the death Screen
        ShowDeathScreen?.Invoke();
    }

    private void HandleLevelClear()
    {
        if (_isGameOver) return;
        _isGameOver = true;
        
        // Clear checkpoints so replaying starts from the beginning
        CheckpointState.Clear();

        // Pause gameplay and lock player input
        Time.timeScale = 0f;
        if (playerMovementScript) playerMovementScript.enabled = false;
        if (playerThrowerScript) playerThrowerScript.enabled = false;
        
        ShowLevelClearScreen?.Invoke();
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}