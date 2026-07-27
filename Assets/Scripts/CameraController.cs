using UnityEngine;
using UnityEngine.InputSystem;

public class CameraController : MonoBehaviour
{
    [SerializeField] private PlayerInput _playerInput;
    [SerializeField] private CameraRange _cameraRange;

    [Header("²¾°Ê³t«×")]
    [SerializeField] private float _dragSpeed = 0.02f;
    [SerializeField] private float _scrollSpeed = 1f;

    private Camera _mainCamera;
    private InputAction _dragAction;
    private InputAction _moveDeltaAction;
    private InputAction _zoomAction;
    private Vector3 _cameraPosition;

    void Awake()
    {
        _mainCamera = Camera.main;
        _dragAction = _playerInput.actions["CameraDrag"];
        _moveDeltaAction = _playerInput.actions["CameraMoveDelta"];
        _zoomAction = _playerInput.actions["CameraZoom"];
    }

    void Start()
    {
        _cameraPosition = _mainCamera.transform.position;
    }

    void Update()
    {
        HandleMovement();
        HandleZoom();
    }

    void LateUpdate()
    {
        Vector3 clampedPos = _cameraRange.ClampPosition(_cameraPosition);
        _mainCamera.transform.position = clampedPos;
        _cameraPosition = clampedPos;
    }

    void HandleMovement()
    {
        if (_dragAction.IsPressed())
        {
            Vector2 delta = _moveDeltaAction.ReadValue<Vector2>();
            _cameraPosition.x -= delta.x * _dragSpeed;
            _cameraPosition.z -= delta.y * _dragSpeed;
        }
    }

    void HandleZoom()
    {
        Vector2 scrollDelta = _zoomAction.ReadValue<Vector2>();

        if (scrollDelta.y != 0)
        {
            _cameraPosition.y -= scrollDelta.y * _scrollSpeed * Time.deltaTime;
        }
    }
}
