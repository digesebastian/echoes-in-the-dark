using UnityEngine;
using UnityEngine.SceneManagement;

namespace Checkpoints
{
    public static class CheckpointState
    {
        private static int _savedSceneIndex = -1;
        private static Vector2 _savedPosition;
        private static bool _hasCheckpoint;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Clear();
        }

        public static void SetCheckpoint(Vector2 position)
        {
            _savedSceneIndex = SceneManager.GetActiveScene().buildIndex;
            _savedPosition = position;
            _hasCheckpoint = true;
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
        }
    }
}