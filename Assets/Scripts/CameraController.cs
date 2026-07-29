using UnityEngine;
using UnityEngine.InputSystem;

public class CameraController : MonoBehaviour
{
    [SerializeField] private PlayerInput _playerInput;
    [SerializeField] private CameraRange _cameraRange;

    [Header("移動速度")]
    [SerializeField] private float _dragSpeed = 0.02f;
    [SerializeField] private float _rotateSpeed = 0.1f;
    [SerializeField] private float _scrollSpeed = 1f;

    private Camera _mainCamera;
    private InputAction _moveDragAction;
    private InputAction _angleDragAction;
    private InputAction _zoomAction;
    private InputAction _pointerDeltaAction;

    private Vector2 _camRot;
    private Vector3 _camPos;

    void Awake()
    {
        _mainCamera = Camera.main;
        _moveDragAction = _playerInput.actions["CameraMoveDrag"];
        _angleDragAction = _playerInput.actions["CameraAngleDrag"];
        _zoomAction = _playerInput.actions["CameraZoom"];
        _pointerDeltaAction = _playerInput.actions["CameraPointerDelta"];  
    }

    void Start()
    {
        _camPos = _mainCamera.transform.position;

        Vector3 currentEuler = _mainCamera.transform.eulerAngles;
        _camRot.x = currentEuler.x; // Pitch(上下)
        _camRot.y = currentEuler.y; // Yaw(左右)
    }

    void Update()
    {
        HandleMovement();
        HandleRotation();
        HandleZoom();
    }

    void LateUpdate()
    {
        ApplyCameraTransform();
    }
   
    void HandleMovement()
    {
        // 滑鼠中鍵按住時
        if (_moveDragAction.IsPressed())
        {
            Vector2 delta = _pointerDeltaAction.ReadValue<Vector2>();
            Vector3 camRight = _mainCamera.transform.right;
            Vector3 camForward = _mainCamera.transform.forward;

            // y=0不影響相機高度(HandleZoom)
            camRight.y = 0f;
            camForward.y = 0f;
            // 因y=0會減少向量，Normalize能固定向量
            camRight.Normalize();
            camForward.Normalize();

            // 根據鼠標(delta)移動之向量
            Vector3 movement = (camRight * delta.x + camForward * delta.y) * _dragSpeed;
            // "往右拖曳 = 往左移動"概念
            _camPos -= movement;
        }
    }

    void HandleRotation()
    {
        // 滑鼠右鍵按住時
        if (_angleDragAction.IsPressed())
        {
            if (InputStateManager.Instance.CurrentState == InputStateManager.MouseTargetState.OverUI)
                return;
            // 滑鼠x, y二維向量移動
            Vector2 delta = _pointerDeltaAction.ReadValue<Vector2>();

            // Pitch, Yaw根據滑鼠移動向量增減
            _camRot.y += delta.x * _rotateSpeed;
            _camRot.x -= delta.y * _rotateSpeed;
        }
    }

    void HandleZoom()
    {
        // 滑鼠滾輪滾動量
        Vector2 scrollDelta = _zoomAction.ReadValue<Vector2>();

        if (scrollDelta.y != 0)
        {
            if (InputStateManager.Instance.CurrentState == InputStateManager.MouseTargetState.OverUI)
                return;
            // 往上滾(y>0)=相機下降 ; 往下滾(y<0)=相機上升
            _camPos.y -= scrollDelta.y * _scrollSpeed * Time.deltaTime;
        }
    }

    void ApplyCameraTransform()
    {
        // _cameraRange(CameraRange.cs)限制clampedPos的範圍
        Vector3 clampedPos = _cameraRange.ClampPosition(_camPos);
        _mainCamera.transform.position = clampedPos;

        // _camPos超出的部分會被clampedPos限制(避免拉不回來)
        _camPos = clampedPos;

        _mainCamera.transform.rotation = Quaternion.Euler(_camRot.x, _camRot.y, 0f);
    }
}
