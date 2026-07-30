using UnityEngine;
using UnityEngine.UI;

public class EditUIFunction : MonoBehaviour
{
    // 單例模式 (Singleton)，便於外部（如 UI 點擊或狀態管理器）直接調用功能
    public static EditUIFunction Instance { get; private set; }

    [Header("UI 按鈕元件")]
    [SerializeField] private Button _closeButton;
    [SerializeField] private Button _positionButton;
    [SerializeField] private Button _rotationButton;
    [SerializeField] private Button _scaleButton;
    [SerializeField] private Button _deleteButton;

    [Header("按鈕顏色設定")]
    [SerializeField] private Color _activeColor = Color.green; // 功能啟用時的按鈕顏色
    [SerializeField] private Color _normalColor = Color.white; // 預設的按鈕顏色

    [Header("功能參數調整")]
    [SerializeField] private float _rotationSpeed = 10f; // 旋轉靈敏度
    [SerializeField] private float _scaleSpeed = 0.5f;   // 縮放靈敏度
    [SerializeField] private float _minScale = 0.1f;    // 最小縮放限制
    [SerializeField] private float _maxScale = 10f;     // 最大縮放限制

    // 當前編輯模式狀態記錄（唯讀屬性對外開放）
    private bool _isPositionMode = false;
    public bool IsPositionMode => _isPositionMode;

    private bool _isRotationMode = false;
    public bool IsRotationMode => _isRotationMode;

    private bool _isScaleMode = false;
    public bool IsScaleMode => _isScaleMode;

    // 快取按鈕的 Image 元件以利於動態修改顏色
    private Image _positionButtonImage;
    private Image _rotationButtonImage;
    private Image _scaleButtonImage;

    // 新版 Input System 控制組件
    private MyControls _inputActions;
    private bool _isDragging = false; // 目前滑鼠是否正在按住拖拽物件

    // 物理暫存參數：用來記錄物件操作前的物理狀態，操作結束後還原
    private bool _wasKinematic;
    private bool _wasUsingGravity;

    // 縮放專用暫存變數：記錄開始縮放那一刻的初始數值
    private Vector3 _initialLocalScale;
    private float _initialMouseCenterDist;

    private void Awake()
    {
        // 單例模式防呆
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // 實例化 Input Action 資源檔
        _inputActions = new MyControls();
    }

    private void Start()
    {
        // 綁定 UI 按鈕事件與獲取 Image 元件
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
        // 啟用輸入動作並訂閱滑鼠「按下」與「放開」的事件
        _inputActions.Enable();
        _inputActions.SpawnedObject.Click.started += ctx => OnMouseClickStart();
        _inputActions.SpawnedObject.Click.canceled += ctx => OnMouseClickEnd();
    }

    private void OnDisable()
    {
        // 停用輸入動作並解除訂閱，避免記憶體洩漏 (Memory Leak)
        _inputActions.Disable();
        _inputActions.SpawnedObject.Click.started -= ctx => OnMouseClickStart();
        _inputActions.SpawnedObject.Click.canceled -= ctx => OnMouseClickEnd();
    }

    private void Update()
    {
        // 如果滑鼠沒有按住拖拽，則不執行任何位移/旋轉/縮放邏輯
        if (!_isDragging) return;

        // 依據當前開啟的模式，在 Update 中持續更新物件狀態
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
        // 腳本銷毀時，務必移除所有點擊事件的監聽
        if (_closeButton != null) _closeButton.onClick.RemoveListener(OnCloseButtonClick);
        if (_positionButton != null) _positionButton.onClick.RemoveListener(TogglePositionMode);
        if (_rotationButton != null) _rotationButton.onClick.RemoveListener(ToggleRotationMode);
        if (_scaleButton != null) _scaleButton.onClick.RemoveListener(ToggleScaleMode);
        if (_deleteButton != null) _deleteButton.onClick.RemoveListener(OnDeleteButtonClick);
    }

    /// <summary>
    /// 點擊關閉按鈕：關閉 UI 介面並重置所有模式
    /// </summary>
    private void OnCloseButtonClick()
    {
        if (EditUIDisplay.Instance != null)
        {
            EditUIDisplay.Instance.HideUI();
            ResetAllModes();
        }
    }

    /// <summary>
    /// 點擊刪除按鈕：刪除當前被選中的 3D 目標物件
    /// </summary>
    private void OnDeleteButtonClick()
    {
        if (EditUIDisplay.Instance == null) return;

        Transform targetObj = EditUIDisplay.Instance.TargetTransform;

        if (targetObj != null)
        {
            Destroy(targetObj.gameObject); // 刪除物件
        }
        EditUIDisplay.Instance.HideUI(); // 隱藏 UI 顯示
        ResetAllModes(); // 重置編輯狀態
    }

    // ==========================================
    // 編輯模式狀態切換 (互斥邏輯，一次只能開一種)
    // ==========================================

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
        if (!_isPositionMode && _isDragging) OnMouseClickEnd(); // 若中途關閉模式且正在拖拽，強制結束拖拽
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

    /// <summary>
    /// 重置所有編輯狀態並將按鈕顏色還原為預設白
    /// </summary>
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

    // ==========================================
    // 滑鼠點擊與拖拽事件核心處理
    // ==========================================

    /// <summary>
    /// 當滑鼠點擊開始：判斷是否需要進入操作物件狀態
    /// </summary>
    private void OnMouseClickStart()
    {
        // 如果沒開任何模式，或者狀態管理器不存在，直接跳出
        if ((!_isPositionMode && !_isRotationMode && !_isScaleMode) || InputStateManager.Instance == null) return;

        // 確保點擊的位置不在 UI 上（防止點擊功能按鈕時，錯誤觸發 3D 世界的操作）
        if (InputStateManager.Instance.CurrentState != InputStateManager.MouseTargetState.OverUI)
        {
            Transform targetObj = EditUIDisplay.Instance.TargetTransform;
            if (targetObj == null) return;

            _isDragging = true; // 進入拖拽狀態

            // 如果是縮放模式，記錄初始數據：當前物件的 LocalScale，以及滑鼠距離螢幕中心的初始距離
            if (_isScaleMode)
            {
                _initialLocalScale = targetObj.localScale;
                Vector2 screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
                _initialMouseCenterDist = Vector2.Distance(Input.mousePosition, screenCenter);
            }

            // 【物理優化/防呆】暫時關閉碰撞體，避免在移動過程中物件去撞擊場景中其他東西引發靈異物理彈跳
            if (targetObj.TryGetComponent<Collider>(out var col)) col.enabled = false;

            // 【物理優化/防呆】暫時紀錄原有的剛體運算設定，操作期間強制設為 Kinematic (不受重力與物理力干擾)
            if (targetObj.TryGetComponent<Rigidbody>(out var rb))
            {
                _wasKinematic = rb.isKinematic;
                _wasUsingGravity = rb.useGravity;
                rb.isKinematic = true;
                rb.useGravity = false;
            }
        }
    }

    /// <summary>
    /// 當滑鼠放開點擊：結束拖拽操作並還原物件物理組件狀態
    /// </summary>
    private void OnMouseClickEnd()
    {
        if (!_isDragging) return;
        _isDragging = false; // 關閉拖拽狀態

        Transform targetObj = EditUIDisplay.Instance.TargetTransform;
        if (targetObj == null) return;

        // 還原碰撞體開啟
        if (targetObj.TryGetComponent<Collider>(out var col)) col.enabled = true;

        // 還原剛體原有的物理狀態（重新接受重力或模擬）
        if (targetObj.TryGetComponent<Rigidbody>(out var rb))
        {
            rb.isKinematic = _wasKinematic;
            rb.useGravity = _wasUsingGravity;
        }
    }

    // ==========================================
    // 物件位移、旋轉、縮放具體數值更新
    // ==========================================

    /// <summary>
    /// 更新位置模式：將物件對齊到滑鼠所指的地面射線碰撞點
    /// </summary>
    private void UpdateDraggedObjectPosition()
    {
        if (EditUIDisplay.Instance == null || EditUIDisplay.Instance.TargetTransform == null || InputStateManager.Instance == null) return;
        InputStateManager.MouseTargetState state = InputStateManager.Instance.CurrentState;

        // 必須在滑鼠懸停於地面或已生成的物件上方時，才允許變更位置
        if (state == InputStateManager.MouseTargetState.OverGround || state == InputStateManager.MouseTargetState.OverSpawnedObject)
        {
            Transform targetObj = EditUIDisplay.Instance.TargetTransform;
            Vector3 groundPosition = InputStateManager.Instance.LastGroundHit.point;

            // 讓物件在離地 +1 的高度懸空拖動（可依據需求調整）
            groundPosition.y += 1f;
            targetObj.position = groundPosition;
        }
    }

    /// <summary>
    /// 更新旋轉模式：利用滑鼠拖曳的 X/Y Delta 位移量，繞著物件中心點進行 3D 旋轉
    /// </summary>
    private void UpdateDraggedObjectRotation()
    {
        if (EditUIDisplay.Instance == null || EditUIDisplay.Instance.TargetTransform == null) return;
        Transform targetObj = EditUIDisplay.Instance.TargetTransform;

        // 尋找旋轉中心點：優先使用網格(Mesh)的物理中心，其次選用碰撞體(Collider)的中心，最後才是 Transform 原點
        Vector3 centerPoint = targetObj.position;
        if (targetObj.TryGetComponent<MeshRenderer>(out var renderer)) centerPoint = renderer.bounds.center;
        else if (targetObj.TryGetComponent<Collider>(out var collider)) centerPoint = collider.bounds.center;

        // 取得滑鼠在水平 (X) 與垂直 (Y) 軸上的移動增量
        float mouseX = Input.GetAxis("Mouse X");
        float mouseY = Input.GetAxis("Mouse Y");

        // 計算旋轉角度
        float rotX = mouseY * _rotationSpeed;
        float rotY = -mouseX * _rotationSpeed;

        // 圍繞中心點進行軸向旋轉
        targetObj.RotateAround(centerPoint, Vector3.up, rotY);     // 繞世界 Y 軸水平左右旋轉
        targetObj.RotateAround(centerPoint, Vector3.right, rotX);  // 繞世界 X 軸上下仰俯旋轉
    }

    /// <summary>
    /// 更新縮放模式：依據滑鼠「遠離」或「靠近」螢幕中心的距離，進行等比例縮放
    /// </summary>
    private void UpdateDraggedObjectScale()
    {
        if (EditUIDisplay.Instance == null || EditUIDisplay.Instance.TargetTransform == null) return;
        Transform targetObj = EditUIDisplay.Instance.TargetTransform;

        // 計算當前滑鼠位置與螢幕正中央的距離
        Vector2 screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        float currentMouseCenterDist = Vector2.Distance(Input.mousePosition, screenCenter);

        if (_initialMouseCenterDist <= 0.001f) return; // 防呆避免除以零

        // 計算滑鼠移動的距離差，並乘上縮放靈敏度係數
        float deltaDist = (currentMouseCenterDist - _initialMouseCenterDist) * _scaleSpeed / 100f;
        float scaleMultiplier = 1f + deltaDist; // 算出縮放倍率
        Vector3 newScale = _initialLocalScale * scaleMultiplier; // 計算新尺寸

        // 嚴格限制 X、Y、Z 軸的縮放大小在限制範圍內，防止物件被縮小到不見或過大撐爆場景
        newScale.x = Mathf.Clamp(newScale.x, _minScale, _maxScale);
        newScale.y = Mathf.Clamp(newScale.y, _minScale, _maxScale);
        newScale.z = Mathf.Clamp(newScale.z, _minScale, _maxScale);

        targetObj.localScale = newScale;
    }
}