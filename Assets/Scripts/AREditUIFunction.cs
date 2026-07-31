using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

#if UNITY_ANDROID
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
#endif

/// <summary>
/// Android AR 專用的已生成物件編輯控制器。
/// 將此元件用於 AR 場景，並停用同一場景的 EditUIFunction。
/// </summary>
public class AREditUIFunction : MonoBehaviour
{
#if UNITY_ANDROID
    [Header("UI 按鈕")]
    [SerializeField] private Button _closeButton;
    [SerializeField] private Button _positionButton;
    [SerializeField] private Button _rotationButton;
    [SerializeField] private Button _scaleButton;
    [SerializeField] private Button _deleteButton;

    [Header("按鈕顏色")]
    [SerializeField] private Color _activeColor = Color.green;
    [SerializeField] private Color _normalColor = Color.white;

    [Header("AR 手勢設定")]
    [SerializeField] private float _rotationDegreesPerPixel = 0.2f;
    [SerializeField] private float _minScale = 0.02f;
    [SerializeField] private float _maxScale = 2f;
    [SerializeField] private float _verticalPlacementOffset = 0.2f;

    private ARRaycastManager _arRaycastManager;
    private ARAnchorManager _arAnchorManager;
    private static readonly List<ARRaycastHit> s_Hits = new List<ARRaycastHit>();

    private Image _positionButtonImage;
    private Image _rotationButtonImage;
    private Image _scaleButtonImage;

    private bool _isPositionMode;
    private bool _isRotationMode;
    private bool _isScaleMode;
    private bool _isPinching;
    private float _initialPinchDistance;
    private Vector3 _initialLocalScale;
    private bool _hasPlaneHit;
    private ARRaycastHit _lastPlaneHit;

    public bool IsPositionMode => _isPositionMode;
    public bool IsRotationMode => _isRotationMode;
    public bool IsScaleMode => _isScaleMode;

    private void Start()
    {
        _arRaycastManager = FindFirstObjectByType<ARRaycastManager>();
        _arAnchorManager = FindFirstObjectByType<ARAnchorManager>();

        if (_arRaycastManager == null) Debug.LogError("場景中找不到 ARRaycastManager！");
        if (_arAnchorManager == null) Debug.LogError("場景中找不到 ARAnchorManager！");
        if (_closeButton != null) _closeButton.onClick.AddListener(CloseEditUI);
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
        if (_deleteButton != null) _deleteButton.onClick.AddListener(DeleteSelectedObject);
    }

    private void Update()
    {
        if (Input.touchCount == 0)
        {
            _isPinching = false;
            return;
        }

        if (_isPositionMode || _isRotationMode || _isScaleMode)
        {
            HandleEditGesture();
        }
        else
        {
            HandleSelectionTap();
        }
    }

    private void OnDestroy()
    {
        if (_closeButton != null) _closeButton.onClick.RemoveListener(CloseEditUI);
        if (_positionButton != null) _positionButton.onClick.RemoveListener(TogglePositionMode);
        if (_rotationButton != null) _rotationButton.onClick.RemoveListener(ToggleRotationMode);
        if (_scaleButton != null) _scaleButton.onClick.RemoveListener(ToggleScaleMode);
        if (_deleteButton != null) _deleteButton.onClick.RemoveListener(DeleteSelectedObject);
    }

    private void HandleSelectionTap()
    {
        if (Input.touchCount != 1) return;

        Touch touch = Input.GetTouch(0);
        // 在觸控開始時立即選取，避免部分 Android 裝置在 Ended 階段
        // 已將觸控自 Input.touchCount 移除，導致選取流程沒有執行。
        if (touch.phase != TouchPhase.Began) return;
        if (IsTouchOverUI(touch))
        {
            return;
        }

        Camera mainCamera = Camera.main;
        if (mainCamera == null)
        {
            return;
        }

        Ray ray = mainCamera.ScreenPointToRay(touch.position);
        // ARPlane 通常也有 Collider；使用 RaycastAll 才不會因為平面的碰撞體
        // 比模型更靠近鏡頭，而錯過可編輯的已生成物件。
        RaycastHit[] hits = Physics.RaycastAll(ray);
        System.Array.Sort(hits, (first, second) => first.distance.CompareTo(second.distance));

        foreach (RaycastHit hit in hits)
        {
            Transform selected = FindSpawnedObjectRoot(hit.collider.transform);
            if (selected != null)
            {
                EditUIDisplay.Instance?.ShowUI(selected);
                return;
            }
        }

        EditUIDisplay.Instance?.HideUI();
    }

    private void HandleEditGesture()
    {
        Transform target = EditUIDisplay.Instance != null ? EditUIDisplay.Instance.TargetTransform : null;
        if (target == null)
        {
            ResetAllModes();
            return;
        }

        if (_isPositionMode)
        {
            HandlePositionGesture(target);
        }
        else if (_isRotationMode)
        {
            HandleRotationGesture(target);
        }
        else if (_isScaleMode)
        {
            HandleScaleGesture(target);
        }
    }

    private void HandlePositionGesture(Transform target)
    {
        if (Input.touchCount != 1) return;

        Touch touch = Input.GetTouch(0);
        if (IsTouchOverUI(touch)) return;

        if (touch.phase == TouchPhase.Began || touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary || touch.phase == TouchPhase.Ended)
        {
            if (TryGetPlaneHit(touch.position))
            {
                target.position = _lastPlaneHit.pose.position + Vector3.up * _verticalPlacementOffset;
            }
        }

        if (touch.phase == TouchPhase.Ended && _hasPlaneHit)
        {
            AttachTargetToLatestPlane(target);
            _hasPlaneHit = false;
        }
    }

    private void HandleRotationGesture(Transform target)
    {
        if (Input.touchCount != 1) return;

        Touch touch = Input.GetTouch(0);
        if (IsTouchOverUI(touch) || touch.phase != TouchPhase.Moved) return;

        target.Rotate(Vector3.up, -touch.deltaPosition.x * _rotationDegreesPerPixel, Space.World);
    }

    private void HandleScaleGesture(Transform target)
    {
        if (Input.touchCount < 2)
        {
            _isPinching = false;
            return;
        }

        Touch firstTouch = Input.GetTouch(0);
        Touch secondTouch = Input.GetTouch(1);
        if (IsTouchOverUI(firstTouch) || IsTouchOverUI(secondTouch)) return;

        float currentDistance = Vector2.Distance(firstTouch.position, secondTouch.position);
        if (!_isPinching)
        {
            _isPinching = true;
            _initialPinchDistance = currentDistance;
            _initialLocalScale = target.localScale;
            return;
        }

        if (_initialPinchDistance <= Mathf.Epsilon) return;

        float multiplier = currentDistance / _initialPinchDistance;
        Vector3 scale = _initialLocalScale * multiplier;
        scale.x = Mathf.Clamp(scale.x, _minScale, _maxScale);
        scale.y = Mathf.Clamp(scale.y, _minScale, _maxScale);
        scale.z = Mathf.Clamp(scale.z, _minScale, _maxScale);
        target.localScale = scale;
    }

    private bool TryGetPlaneHit(Vector2 screenPosition)
    {
        _hasPlaneHit = false;
        if (_arRaycastManager == null) return false;

        s_Hits.Clear();
        if (!_arRaycastManager.Raycast(screenPosition, s_Hits, TrackableType.PlaneWithinPolygon)) return false;

        _lastPlaneHit = s_Hits[0];
        _hasPlaneHit = true;
        return true;
    }

    private void AttachTargetToLatestPlane(Transform target)
    {
        if (_arAnchorManager == null) return;

        ARPlane plane = _lastPlaneHit.trackable as ARPlane;
        if (plane == null) return;

        ARAnchor oldAnchor = target.GetComponentInParent<ARAnchor>();
        ARAnchor newAnchor = _arAnchorManager.AttachAnchor(plane, _lastPlaneHit.pose);
        if (newAnchor == null)
        {
            Debug.LogWarning("無法建立新的 AR Anchor，物件會保留在原本位置。");
            return;
        }

        target.SetParent(newAnchor.transform, true);
        target.position = _lastPlaneHit.pose.position + Vector3.up * _verticalPlacementOffset;

        if (oldAnchor != null && oldAnchor != newAnchor && oldAnchor.transform.childCount == 0)
        {
            Destroy(oldAnchor.gameObject);
        }
    }

    private void DeleteSelectedObject()
    {
        Transform target = EditUIDisplay.Instance != null ? EditUIDisplay.Instance.TargetTransform : null;
        if (target == null) return;

        ARAnchor anchor = target.GetComponentInParent<ARAnchor>();
        EditUIDisplay.Instance.HideUI();
        ResetAllModes();

        if (anchor != null && anchor.transform.childCount <= 1)
        {
            Destroy(anchor.gameObject);
        }
        else
        {
            Destroy(target.gameObject);
        }
    }

    private void CloseEditUI()
    {
        EditUIDisplay.Instance?.HideUI();
        ResetAllModes();
    }

    public void ResetAllModes()
    {
        _isPositionMode = false;
        _isRotationMode = false;
        _isScaleMode = false;
        _isPinching = false;
        UpdateButtonColors();
    }

    private void TogglePositionMode()
    {
        _isPositionMode = !_isPositionMode;
        if (_isPositionMode)
        {
            _isRotationMode = false;
            _isScaleMode = false;
        }
        UpdateButtonColors();
    }

    private void ToggleRotationMode()
    {
        _isRotationMode = !_isRotationMode;
        if (_isRotationMode)
        {
            _isPositionMode = false;
            _isScaleMode = false;
        }
        UpdateButtonColors();
    }

    private void ToggleScaleMode()
    {
        _isScaleMode = !_isScaleMode;
        if (_isScaleMode)
        {
            _isPositionMode = false;
            _isRotationMode = false;
        }
        UpdateButtonColors();
    }

    private void UpdateButtonColors()
    {
        if (_positionButtonImage != null) _positionButtonImage.color = _isPositionMode ? _activeColor : _normalColor;
        if (_rotationButtonImage != null) _rotationButtonImage.color = _isRotationMode ? _activeColor : _normalColor;
        if (_scaleButtonImage != null) _scaleButtonImage.color = _isScaleMode ? _activeColor : _normalColor;
    }

    private static bool IsTouchOverUI(Touch touch)
    {
        if (EventSystem.current == null) return false;

        PointerEventData eventData = new PointerEventData(EventSystem.current)
        {
            position = touch.position
        };

        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);

        // 只攔截實際可互動的 UI。透明的全螢幕 Image 常會擋住整個畫面，
        // 不能因為它存在就禁止選取 AR 場景中的模型。
        foreach (RaycastResult result in results)
        {
            if (result.gameObject.GetComponentInParent<Button>() != null ||
                result.gameObject.GetComponentInParent<UIDragToSpawn>() != null)
            {
                return true;
            }
        }

        return false;
    }

    private static Transform FindSpawnedObjectRoot(Transform transform)
    {
        while (transform != null)
        {
            if (transform.CompareTag("SpawnedObject")) return transform;
            transform = transform.parent;
        }

        return null;
    }

#endif
}
