using UnityEngine;
using UnityEngine.EventSystems;

public class UIDragToSpawn : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private GameObject _itemPrefab; // 要生成的 3D 物件原始 Prefab

    // 預覽與輔助元件
    private GameObject _preview;     // 拖拽過程中停留在滑鼠上的懸空預覽模型實例
    private LineRenderer _guideLine; // 當前生成在場景中的垂直投影指引線實例

    [Header("指引線視覺設定")]
    [SerializeField] private LineRenderer _linePrefab; // 指引線的 Prefab 資源

    /// <summary>
    /// 初始化方法：由外部（如選單 Item）傳入該按鈕對應要生成的 3D 物件 Prefab
    /// </summary>
    public void Setup(GameObject prefab)
    {
        _itemPrefab = prefab;
    }

    private void Start()
    {
        // 由預設的 Resources 資料夾中動態載入名為 "GuideLine" 的 LineRenderer 資源，
        if (_linePrefab == null)
        {
            _linePrefab = Resources.Load<LineRenderer>("GuideLine");

            if (_linePrefab == null)
            {
                Debug.LogError("GuideLine Gone");
            }
        }
    }

    // ==========================================
    // UI 拖拽生命週期事件
    // ==========================================

    /// <summary>
    /// 事件：當滑鼠/手指開始拖拽該 UI 元素時觸發
    /// </summary>
    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        if (_itemPrefab == null) return;

        _preview = Instantiate(_itemPrefab);
        InitPreviewComponent(_preview);

        if (_linePrefab != null)
        {
            _guideLine = Instantiate(_linePrefab);
            _guideLine.positionCount = 2; // 確保端點數量正確（0:空中端點, 1:地面端點）
        }

        // 立即更新一次位置，防止生成的第一幀出現在原點
        UpdatePreviewPosition();
    }

    /// <summary>
    /// 事件：當滑鼠/手指持續拖拽移動時每幀觸發
    /// </summary>
    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        if (_preview == null) return;

        // 拖拽期間持續更新預覽模型與指引線的位置
        UpdatePreviewPosition();
    }

    /// <summary>
    /// 事件：當滑鼠放開、結束拖拽時觸發（判斷是否成功放置物件
    /// </summary>
    public void OnEndDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        if (_preview == null) return;

        InputStateManager.MouseTargetState state = InputStateManager.Instance.CurrentState;

        // 只有當滑鼠停留在地面（Ground）或是其他已生成的物件上方時，才允許放置
        if (state == InputStateManager.MouseTargetState.OverGround ||
            state == InputStateManager.MouseTargetState.OverSpawnedObject)
        {
            GameObject parentObj = GameObject.Find("SpawnedObjects");
            Transform parentTransform = parentObj != null ? parentObj.transform : null;

            GameObject spawnedObject = Instantiate(_itemPrefab, _preview.transform.position, _preview.transform.rotation, parentTransform); //[cite: 5]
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
    }

    // ==========================================
    // 內部輔助與更新運算邏輯
    // ==========================================

    /// <summary>
    /// 更新預覽物件與指引線的 3D 世界座標
    /// </summary>
    private void UpdatePreviewPosition()
    {
        InputStateManager.MouseTargetState state = InputStateManager.Instance.CurrentState;

        // 若滑鼠停留在合法放置區域
        if (state == InputStateManager.MouseTargetState.OverGround ||
            state == InputStateManager.MouseTargetState.OverSpawnedObject)
        {
            // 確保物件處於顯示狀態
            if (!_preview.activeSelf) _preview.SetActive(true);
            if (_guideLine != null && !_guideLine.gameObject.activeSelf) _guideLine.gameObject.SetActive(true);

            // 獲取滑鼠射線打到地面的 3D 碰撞點座標
            Vector3 groundPosition = InputStateManager.Instance.LastGroundHit.point;

            Vector3 airPosition = groundPosition;
            airPosition.y += 2f; // 懸空高度設定

            // 讓預覽模型保持在空中懸浮拖動
            _preview.transform.position = airPosition;

            // 設定 LineRenderer 的兩個端點，連成一條垂直地面的指引線
            if (_guideLine != null)
            {
                _guideLine.SetPosition(0, airPosition);    // 起點設在空中預覽物中心
                _guideLine.SetPosition(1, groundPosition); // 終點設在正下方的地面點
            }
        }
        else
        {
            if (_preview.activeSelf) _preview.SetActive(false);
            if (_guideLine != null && _guideLine.gameObject.activeSelf) _guideLine.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// 初始化預覽物件的組件狀態：將其物理組件關閉，防止拖拽時受重力掉落或撞飛場景物件
    /// </summary>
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