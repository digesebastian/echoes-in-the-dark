using Player;
using UnityEngine;
using UnityEngine.Tilemaps;

public class Treasure : MonoBehaviour
{
    [SerializeField] private PlayerState _playerState;
    [SerializeField] private Transform[] _exitDoorPositions;
    [SerializeField] private Door2D[] treasureDoors;
    [SerializeField] private Tilemap _tileMap;
    [SerializeField] private TileBase _openDoorTile;
    [SerializeField] private TreasurePointerArrow _pointerArrow;


    private Animator _animator;
    private bool _isOpened;

    private void Awake()
    {
        _animator = GetComponent<Animator>();

        if (_pointerArrow == null)
            _pointerArrow = FindFirstObjectByType<TreasurePointerArrow>();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!_isOpened && other.gameObject.CompareTag("Player"))
        {
            _isOpened = true;
            _playerState.HasClaimedTreasure = true;
            foreach (Transform exitDoorPos in _exitDoorPositions)
            {
                if (exitDoorPos)
                {
                    Vector3Int doorCell = _tileMap.WorldToCell(exitDoorPos.position);
                    _tileMap.SetTile(doorCell, _openDoorTile);
                }
            }

            foreach (Door2D door in treasureDoors)
            {
                if (!door) continue;
                
                door.UnlockFromTreasure();
            }

            if (_pointerArrow != null)
            {
                if (_exitDoorPositions != null && _exitDoorPositions.Length > 0)
                    _pointerArrow.SetExitDoorTarget(_exitDoorPositions[0]);

                _pointerArrow.OnTreasureCollected();
            }

            _animator.SetTrigger("Open");
        }
    }
}