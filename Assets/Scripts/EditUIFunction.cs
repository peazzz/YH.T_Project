using UnityEngine;
using UnityEngine.UI;

public class EditUIFunction : MonoBehaviour
{
    public static EditUIFunction Instance { get; private set; }

    [Header("UI 按鈕元件")]
    [SerializeField] private Button _closeButton;
    [SerializeField] private Button _positionButton;
    [SerializeField] private Button _rotationButton;
    [SerializeField] private Button _scaleButton;
    [SerializeField] private Button _deleteButton;

    [Header("按鈕顏色設定")]
    [SerializeField] private Color _activeColor = Color.green;
    [SerializeField] private Color _normalColor = Color.white;

    [Header("功能參數調整")]
    [SerializeField] private float _rotationSpeed = 10f;
    [SerializeField] private float _scaleSpeed = 0.5f;
    [SerializeField] private float _minScale = 0.1f;
    [SerializeField] private float _maxScale = 10f;

    // 狀態記錄
    private bool _isPositionMode = false;
    public bool IsPositionMode => _isPositionMode;

    private bool _isRotationMode = false;
    public bool IsRotationMode => _isRotationMode;

    private bool _isScaleMode = false;
    public bool IsScaleMode => _isScaleMode;

    private Image _positionButtonImage;
    private Image _rotationButtonImage;
    private Image _scaleButtonImage;

    private MyControls _inputActions;
    private bool _isDragging = false;

    // 物理暫存參數
    private bool _wasKinematic;
    private bool _wasUsingGravity;

    // 縮放專用暫存變數
    private Vector3 _initialLocalScale;
    private float _initialMouseCenterDist;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        _inputActions = new MyControls();
    }

    private void Start()
    {
        if (_closeButton != null) _closeButton.onClick.AddListener(OnCloseButtonClick);

        if (_positionButton != null)
        {
            _positionButton.onClick.AddListener(TogglePositionMode);
            _positionButtonImage = _positionButton.GetComponent<Image>();
        }

        if (_rotationButton != null)
        {
            _rotationButton.onClick.AddListener(ToggleRotationMode);
            _rotationButtonImage = _rotationButton.GetComponent<Image>();
        }

        if (_scaleButton != null)
        {
            _scaleButton.onClick.AddListener(ToggleScaleMode);
            _scaleButtonImage = _scaleButton.GetComponent<Image>();
        }

        if (_deleteButton != null)
        {
            _deleteButton.onClick.AddListener(OnDeleteButtonClick);
        }
    }

    private void OnEnable()
    {
        _inputActions.Enable();
        _inputActions.SpawnedObject.Click.started += ctx => OnMouseClickStart();
        _inputActions.SpawnedObject.Click.canceled += ctx => OnMouseClickEnd();
    }

    private void OnDisable()
    {
        _inputActions.Disable();
        _inputActions.SpawnedObject.Click.started -= ctx => OnMouseClickStart();
        _inputActions.SpawnedObject.Click.canceled -= ctx => OnMouseClickEnd();
    }

    private void Update()
    {
        if (!_isDragging) return;

        if (_isPositionMode)
        {
            UpdateDraggedObjectPosition();
        }
        else if (_isRotationMode)
        {
            UpdateDraggedObjectRotation();
        }
        else if (_isScaleMode)
        {
            UpdateDraggedObjectScale();
        }
    }

    private void OnDestroy()
    {
        if (_closeButton != null) _closeButton.onClick.RemoveListener(OnCloseButtonClick);
        if (_positionButton != null) _positionButton.onClick.RemoveListener(TogglePositionMode);
        if (_rotationButton != null) _rotationButton.onClick.RemoveListener(ToggleRotationMode);
        if (_scaleButton != null) _scaleButton.onClick.RemoveListener(ToggleScaleMode);
        if (_deleteButton != null) _deleteButton.onClick.RemoveListener(OnDeleteButtonClick); // 【新增】
    }

    private void OnCloseButtonClick()
    {
        if (EditUIDisplay.Instance != null)
        {
            EditUIDisplay.Instance.HideUI();
            ResetAllModes();
        }
    }

    private void OnDeleteButtonClick()
    {
        if (EditUIDisplay.Instance == null) return;

        Transform targetObj = EditUIDisplay.Instance.TargetTransform;

        if (targetObj != null)
        {
            Destroy(targetObj.gameObject);
        }
        EditUIDisplay.Instance.HideUI();
        ResetAllModes();
    }

    private void TogglePositionMode()
    {
        _isPositionMode = !_isPositionMode;
        if (_isPositionMode)
        {
            _isRotationMode = false;
            _isScaleMode = false;
            if (_rotationButtonImage != null) _rotationButtonImage.color = _normalColor;
            if (_scaleButtonImage != null) _scaleButtonImage.color = _normalColor;
        }
        if (_positionButtonImage != null) _positionButtonImage.color = _isPositionMode ? _activeColor : _normalColor;
        if (!_isPositionMode && _isDragging) OnMouseClickEnd();
    }

    private void ToggleRotationMode()
    {
        _isRotationMode = !_isRotationMode;
        if (_isRotationMode)
        {
            _isPositionMode = false;
            _isScaleMode = false;
            if (_positionButtonImage != null) _positionButtonImage.color = _normalColor;
            if (_scaleButtonImage != null) _scaleButtonImage.color = _normalColor;
        }
        if (_rotationButtonImage != null) _rotationButtonImage.color = _isRotationMode ? _activeColor : _normalColor;
        if (!_isRotationMode && _isDragging) OnMouseClickEnd();
    }

    private void ToggleScaleMode()
    {
        _isScaleMode = !_isScaleMode;
        if (_isScaleMode)
        {
            _isPositionMode = false;
            _isRotationMode = false;
            if (_positionButtonImage != null) _positionButtonImage.color = _normalColor;
            if (_rotationButtonImage != null) _rotationButtonImage.color = _normalColor;
        }
        if (_scaleButtonImage != null) _scaleButtonImage.color = _isScaleMode ? _activeColor : _normalColor;
        if (!_isScaleMode && _isDragging) OnMouseClickEnd();
    }

    public void ResetAllModes()
    {
        if (_isDragging) OnMouseClickEnd();

        _isPositionMode = false;
        _isRotationMode = false;
        _isScaleMode = false;

        if (_positionButtonImage != null) _positionButtonImage.color = _normalColor;
        if (_rotationButtonImage != null) _rotationButtonImage.color = _normalColor;
        if (_scaleButtonImage != null) _scaleButtonImage.color = _normalColor;
    }

    private void OnMouseClickStart()
    {
        if ((!_isPositionMode && !_isRotationMode && !_isScaleMode) || InputStateManager.Instance == null) return;

        if (InputStateManager.Instance.CurrentState != InputStateManager.MouseTargetState.OverUI)
        {
            Transform targetObj = EditUIDisplay.Instance.TargetTransform;
            if (targetObj == null) return;

            _isDragging = true;

            if (_isScaleMode)
            {
                _initialLocalScale = targetObj.localScale;
                Vector2 screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
                _initialMouseCenterDist = Vector2.Distance(Input.mousePosition, screenCenter);
            }

            if (targetObj.TryGetComponent<Collider>(out var col)) col.enabled = false;

            if (targetObj.TryGetComponent<Rigidbody>(out var rb))
            {
                _wasKinematic = rb.isKinematic;
                _wasUsingGravity = rb.useGravity;
                rb.isKinematic = true;
                rb.useGravity = false;
            }
        }
    }

    private void OnMouseClickEnd()
    {
        if (!_isDragging) return;
        _isDragging = false;

        Transform targetObj = EditUIDisplay.Instance.TargetTransform;
        if (targetObj == null) return;

        if (targetObj.TryGetComponent<Collider>(out var col)) col.enabled = true;

        if (targetObj.TryGetComponent<Rigidbody>(out var rb))
        {
            rb.isKinematic = _wasKinematic;
            rb.useGravity = _wasUsingGravity;
        }
    }

    private void UpdateDraggedObjectPosition()
    {
        if (EditUIDisplay.Instance == null || EditUIDisplay.Instance.TargetTransform == null || InputStateManager.Instance == null) return;
        InputStateManager.MouseTargetState state = InputStateManager.Instance.CurrentState;

        if (state == InputStateManager.MouseTargetState.OverGround || state == InputStateManager.MouseTargetState.OverSpawnedObject)
        {
            Transform targetObj = EditUIDisplay.Instance.TargetTransform;
            Vector3 groundPosition = InputStateManager.Instance.LastGroundHit.point;
            groundPosition.y += 1f;
            targetObj.position = groundPosition;
        }
    }

    private void UpdateDraggedObjectRotation()
    {
        if (EditUIDisplay.Instance == null || EditUIDisplay.Instance.TargetTransform == null) return;
        Transform targetObj = EditUIDisplay.Instance.TargetTransform;

        Vector3 centerPoint = targetObj.position;
        if (targetObj.TryGetComponent<MeshRenderer>(out var renderer)) centerPoint = renderer.bounds.center;
        else if (targetObj.TryGetComponent<Collider>(out var collider)) centerPoint = collider.bounds.center;

        float mouseX = Input.GetAxis("Mouse X");
        float mouseY = Input.GetAxis("Mouse Y");

        float rotX = mouseY * _rotationSpeed;
        float rotY = -mouseX * _rotationSpeed;

        targetObj.RotateAround(centerPoint, Vector3.up, rotY);
        targetObj.RotateAround(centerPoint, Vector3.right, rotX);
    }

    private void UpdateDraggedObjectScale()
    {
        if (EditUIDisplay.Instance == null || EditUIDisplay.Instance.TargetTransform == null) return;
        Transform targetObj = EditUIDisplay.Instance.TargetTransform;

        Vector2 screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        float currentMouseCenterDist = Vector2.Distance(Input.mousePosition, screenCenter);

        if (_initialMouseCenterDist <= 0.001f) return;

        float deltaDist = (currentMouseCenterDist - _initialMouseCenterDist) * _scaleSpeed / 100f;
        float scaleMultiplier = 1f + deltaDist;
        Vector3 newScale = _initialLocalScale * scaleMultiplier;

        newScale.x = Mathf.Clamp(newScale.x, _minScale, _maxScale);
        newScale.y = Mathf.Clamp(newScale.y, _minScale, _maxScale);
        newScale.z = Mathf.Clamp(newScale.z, _minScale, _maxScale);

        targetObj.localScale = newScale;
    }
}