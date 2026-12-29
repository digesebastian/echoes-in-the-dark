using UnityEngine;
using UnityEngine.SceneManagement;

namespace Checkpoints
{
    public static class CheckpointState
    {
        private static int _savedSceneIndex = -1;
        private static Vector2 _savedPosition;
        private static bool _hasCheckpoint;

        private static bool _savedTreasureCollected;
        private static bool _currentTreasureCollected;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Clear();
        }

        public static void SetCheckpoint(Vector2 position)
        {
            int currentScene = SceneManager.GetActiveScene().buildIndex;
            if (_savedSceneIndex != currentScene)
            {
                _savedTreasureCollected = false;
                _currentTreasureCollected = false;
            }

            _savedSceneIndex = currentScene;
            _savedPosition = position;
            _hasCheckpoint = true;
            _savedTreasureCollected = _currentTreasureCollected;
        }

        public static void MarkTreasureCollected()
        {
            int currentScene = SceneManager.GetActiveScene().buildIndex;
            if (_savedSceneIndex != currentScene)
            {
                _savedSceneIndex = currentScene;
                _hasCheckpoint = false;
                _savedTreasureCollected = false;
            }

            _currentTreasureCollected = true;
        }

        public static bool IsTreasureSaved()
        {
            return _savedSceneIndex == SceneManager.GetActiveScene().buildIndex
                && _savedTreasureCollected;
        }

        public static void RevertUnsavedProgress()
        {
            if (_savedSceneIndex == SceneManager.GetActiveScene().buildIndex)
            {
                _currentTreasureCollected = _savedTreasureCollected;
            }
            else
            {
                _savedTreasureCollected = false;
                _currentTreasureCollected = false;
            }
        }

        public static bool TryGetPosition(out Vector2 position)
        {
            if (_hasCheckpoint && _savedSceneIndex == SceneManager.GetActiveScene().buildIndex)
            {
                position = _savedPosition;
                return true;
            }

            position = Vector2.zero;
            return false;
        }

        public static void Clear()
        {
            _savedSceneIndex = -1;
            _savedPosition = Vector2.zero;
            _hasCheckpoint = false;
            _savedTreasureCollected = false;
            _currentTreasureCollected = false;
        }
    }
}