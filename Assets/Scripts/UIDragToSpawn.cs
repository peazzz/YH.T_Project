using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

#if UNITY_ANDROID
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
#endif

public class UIDragToSpawn : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private GameObject _itemPrefab; // 要生成的 3D 物件原始 Prefab
    private GameObject _preview;     // 拖拽過程中停留在滑鼠上的懸空預覽模型實例
    private LineRenderer _guideLine; // 當前生成在場景中的垂直投影指引線實例

    [Header("指引線視覺設定")]
    [SerializeField] private LineRenderer _linePrefab; // 指引線的 Prefab 資源

#if UNITY_ANDROID
    // ==========================================
    // Android AR 專用變數
    // ==========================================
    private ARRaycastManager _arRaycastManager;
    private ARAnchorManager _arAnchorManager;
    private static List<ARRaycastHit> s_Hits = new List<ARRaycastHit>();
    private bool _hasValidPlacement = false;
    private ARRaycastHit _lastPlaneHit;
#endif

    public void Setup(GameObject prefab)
    {
        _itemPrefab = prefab;
    }

    private void Start()
    {
        if (_linePrefab == null)
        {
            _linePrefab = Resources.Load<LineRenderer>("GuideLine");
            if (_linePrefab == null) Debug.LogError("GuideLine Gone");
        }

#if UNITY_ANDROID
        // Android 環境下自動尋找 AR 核心元件
        _arRaycastManager = FindFirstObjectByType<ARRaycastManager>();
        if (_arRaycastManager == null)
        {
            Debug.LogError("場景中找不到 ARRaycastManager！");
        }

        _arAnchorManager = FindFirstObjectByType<ARAnchorManager>();
        if (_arAnchorManager == null)
        {
            Debug.LogError("場景中找不到 ARAnchorManager！無法將物件附著到 AR 平面。");
        }
#endif
    }

    // ==========================================
    // UI 拖拽生命週期事件
    // ==========================================

    public void OnBeginDrag(PointerEventData eventData)
    {
#if !UNITY_ANDROID
        if (eventData.button != PointerEventData.InputButton.Left) return;
#endif
        if (_itemPrefab == null) return;

        _preview = Instantiate(_itemPrefab);
        InitPreviewComponent(_preview);

#if UNITY_ANDROID
        _preview.transform.localScale *= 0.2f;
#endif

#if !UNITY_ANDROID
        if (_linePrefab != null)
        {
            _guideLine = Instantiate(_linePrefab);
            _guideLine.positionCount = 2;
        }
#endif

        UpdatePosition(eventData.position);
    }

    public void OnDrag(PointerEventData eventData)
    {
#if !UNITY_ANDROID
        if (eventData.button != PointerEventData.InputButton.Left) return;
#endif
        if (_preview == null) return;

        UpdatePosition(eventData.position);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
#if !UNITY_ANDROID
        if (eventData.button != PointerEventData.InputButton.Left) return;
#endif
        if (_preview == null) return;

        bool canPlace = false;
        Vector3 spawnPosition = Vector3.zero;

#if UNITY_ANDROID
        // 放開手指時重新 Raycast，避免使用最後一次拖曳留下的舊命中位置。
        UpdatePosition(eventData.position);

        if (_hasValidPlacement)
        {
            ARPlane hitPlane = _lastPlaneHit.trackable as ARPlane;
            if (hitPlane != null && _arAnchorManager != null)
            {
                ARAnchor anchor = _arAnchorManager.AttachAnchor(hitPlane, _lastPlaneHit.pose);
                if (anchor != null)
                {
                    GameObject spawnedObject = Instantiate(
                        _itemPrefab,
                        _lastPlaneHit.pose.position,
                        _preview.transform.rotation,
                        anchor.transform);

                    spawnedObject.transform.localScale *= 0.2f;
                    spawnedObject.transform.position += Vector3.up * 0.2f;
                    spawnedObject.tag = "SpawnedObject";
                    spawnedObject.layer = LayerMask.NameToLayer("Interactable");

                    foreach (Collider collider in spawnedObject.GetComponentsInChildren<Collider>(true)) collider.enabled = true;
                    if (spawnedObject.TryGetComponent<Rigidbody>(out var rb))
                    {
                        rb.isKinematic = true;
                        rb.useGravity = false;
                    }
                }
                else
                {
                    Debug.LogWarning("無法建立 AR Anchor，物件未放置。");
                }
            }
            else
            {
                Debug.LogWarning("找不到命中的 ARPlane 或 ARAnchorManager，物件未放置。");
            }
        }
#else
        // PC 判定
        InputStateManager.MouseTargetState state = InputStateManager.Instance.CurrentState;
        canPlace = (state == InputStateManager.MouseTargetState.OverGround || state == InputStateManager.MouseTargetState.OverSpawnedObject);
        if (canPlace)
        {
            spawnPosition = InputStateManager.Instance.LastGroundHit.point;
        }
#endif

        if (canPlace)
        {
            GameObject parentObj = GameObject.Find("SpawnedObjects");
            Transform parentTransform = parentObj != null ? parentObj.transform : null;

            // 在計算好的位置生成
            GameObject spawnedObject = Instantiate(_itemPrefab, spawnPosition, _preview.transform.rotation, parentTransform);
            spawnedObject.tag = "SpawnedObject";
            spawnedObject.layer = LayerMask.NameToLayer("Interactable");

            if (spawnedObject.TryGetComponent<Collider>(out var col)) col.enabled = true;
            if (spawnedObject.TryGetComponent<Rigidbody>(out var rb))
            {
                rb.isKinematic = false;
                rb.useGravity = true;
            }
        }

        if (_preview != null) Destroy(_preview);
        if (_guideLine != null) Destroy(_guideLine.gameObject);

#if UNITY_ANDROID
        _hasValidPlacement = false;
#endif
    }

    // ==========================================
    // 內部座標更新運算邏輯
    // ==========================================

    private void UpdatePosition(Vector2 screenPosition)
    {
#if UNITY_ANDROID
        // ------------------------------------------
        // [Android 模式] AR 射線與平面偵測
        // ------------------------------------------
        s_Hits.Clear();
        if (_arRaycastManager != null && _arRaycastManager.Raycast(screenPosition, s_Hits, TrackableType.PlaneWithinPolygon))
        {
            _hasValidPlacement = true;
            _lastPlaneHit = s_Hits[0];

            if (!_preview.activeSelf) _preview.SetActive(true);

            // 預覽位置與最終放置位置一致：命中平面的世界 Y 軸 + 0.2。
            Vector3 airPosition = _lastPlaneHit.pose.position + Vector3.up * 0.2f;

            _preview.transform.position = airPosition;


        }
        else
        {
            _hasValidPlacement = false;
            if (_preview.activeSelf) _preview.SetActive(false);
        }
#else
        // ------------------------------------------
        // [PC / 編輯器 模式] 舊版滑鼠射線
        // ------------------------------------------
        InputStateManager.MouseTargetState state = InputStateManager.Instance.CurrentState;

        if (state == InputStateManager.MouseTargetState.OverGround || state == InputStateManager.MouseTargetState.OverSpawnedObject)
        {
            if (!_preview.activeSelf) _preview.SetActive(true);
            if (_guideLine != null && !_guideLine.gameObject.activeSelf) _guideLine.gameObject.SetActive(true);

            Vector3 groundPosition = InputStateManager.Instance.LastGroundHit.point;
            Vector3 airPosition = groundPosition;
            airPosition.y += 2f; // PC 舊版懸空高度 2m

            _preview.transform.position = airPosition;

            if (_guideLine != null)
            {
                _guideLine.SetPosition(0, airPosition);
                _guideLine.SetPosition(1, groundPosition);
            }
        }
        else
        {
            if (_preview.activeSelf) _preview.SetActive(false);
            if (_guideLine != null && _guideLine.gameObject.activeSelf) _guideLine.gameObject.SetActive(false);
        }
#endif
    }

    private void InitPreviewComponent(GameObject previewObj)
    {
        if (previewObj.TryGetComponent<Collider>(out var col)) col.enabled = false;
        if (previewObj.TryGetComponent<Rigidbody>(out var rb))
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }
    }
}