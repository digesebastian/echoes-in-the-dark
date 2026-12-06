using Player;
using UnityEngine;
using UnityEngine.Tilemaps;

public class Treasure : MonoBehaviour
{
    [SerializeField] private PlayerState _playerState;
    [SerializeField] private Transform[] _exitDoorPositions;
    [SerializeField] private Tilemap _tileMap;
    [SerializeField] private TileBase _openDoorTile;

    private Animator _animator;
    private bool _isOpened;

    private void Awake()
    {
        _animator = GetComponent<Animator>();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!_isOpened && other.gameObject.CompareTag("Player"))
        {
            _isOpened = true;
            _playerState.HasClaimedTreasure = true;
            foreach (Transform exitDoorPos in _exitDoorPositions)
            {
                Vector3Int doorCell = _tileMap.WorldToCell(exitDoorPos.position);
                _tileMap.SetTile(doorCell, _openDoorTile);
            }
            _animator.SetTrigger("Open");
        }
    }
}