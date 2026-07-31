using UnityEngine;

public class EditUIDisplay : MonoBehaviour
{
    // 單例模式 (Singleton)，方便其他腳本直接存取此 UI 顯示控制器
    public static EditUIDisplay Instance { get; private set; }

    [Header("UI 元件設定")]
    [SerializeField] private RectTransform _uiOffsetRect; // 實際要移動位置的 UI 容器面板

    [Header("位置偏移")]
    [SerializeField] private Vector3 _worldOffset = Vector3.zero; // 相對於 3D 物件世界座標的偏移量 (例如往上移 2 單位避免擋住模型)

#if UNITY_ANDROID
    [Header("AR UI 位置")]
    [SerializeField] private float _arUIVerticalOffset = 0.05f;
#endif

    private Transform _targetTransform; // 當前正在追蹤的 3D 物件目標
    public Transform TargetTransform => _targetTransform; // 對外開放的唯讀屬性
    private Canvas _canvas; // 此物件身上的 Canvas 元件

    private void Awake()
    {
        // 單例模式防呆：確保場景中只存在一個 EditUIDisplay 實例
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        _canvas = GetComponent<Canvas>();

        if (_canvas != null)
        {
            // 強制將 Canvas 設為 ScreenSpaceCamera，因為此模式最適合用來做世界座標轉 UI 座標的計算
            _canvas.renderMode = RenderMode.ScreenSpaceCamera;

            // 若未指定渲染相機，預設自動綁定場景中的主相機 (Main Camera)
            if (_canvas.worldCamera == null)
            {
                _canvas.worldCamera = Camera.main;
            }
        }

        // 初始化時預設先隱藏 UI
        HideUI();
    }

    // 使用 LateUpdate 進行座標更新
    // 這樣可以確保在所有 3D 物件的物理或位移 (Update) 計算完成後，UI 才跟進更新位置，防止 UI 產生抖動 (Jittering)
    private void LateUpdate()
    {
        // 確保有追蹤目標、相機以及對應的 UI 面板，否則跳出不執行
        if (_targetTransform == null || _canvas.worldCamera == null || _uiOffsetRect == null) return;

        // 計算目標物件在 3D 世界中的實際目標位置 (包含偏移量)
        #if UNITY_ANDROID
        Vector3 targetWorldPos = GetARUIWorldPosition(_targetTransform);
#else
        Vector3 targetWorldPos = _targetTransform.position + _worldOffset;
#endif

        // 將 3D 世界座標轉換為 2D 螢幕像素座標 (Screen Point)
        Vector3 screenPoint = _canvas.worldCamera.WorldToScreenPoint(targetWorldPos);

        // 如果 z < 0，代表目標物件此時在相機的「正後方」（背對鏡頭），必須立即隱藏 UI 防止畫面穿幫或反向渲染
        if (screenPoint.z < 0)
        {
            _uiOffsetRect.gameObject.SetActive(false);
            return;
        }
        else
        {
            // 若物件在相機前方，且 UI 當前被隱藏了，就重新開啟顯示
            if (!_uiOffsetRect.gameObject.activeSelf) _uiOffsetRect.gameObject.SetActive(true);
        }

        RectTransform canvasRect = _canvas.GetComponent<RectTransform>();

        // 這樣可以完美適應不同解析度與 UI 縮放比例 (Canvas Scaler)
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            screenPoint,
            _canvas.worldCamera,
            out Vector2 localPoint))
        {
            // 將計算完的本地座標賦予 UI 容器，完成追蹤效果
            _uiOffsetRect.anchoredPosition = localPoint;
        }
    }

#if UNITY_ANDROID
    private Vector3 GetARUIWorldPosition(Transform target)
    {
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return target.position + _worldOffset;

        Bounds combinedBounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            combinedBounds.Encapsulate(renderers[i].bounds);
        }

        return new Vector3(
            combinedBounds.center.x,
            combinedBounds.max.y + _arUIVerticalOffset,
            combinedBounds.center.z);
    }
#endif
    /// <summary>
    /// 開啟 UI 顯示並指定要追蹤的 3D 目標物件
    /// </summary>
    /// <param name="target">要綁定 UI 的 3D 物件 Transform</param>
    public void ShowUI(Transform target)
    {
        _targetTransform = target;
        // 直接開啟整個 Canvas 元件的渲染，比 SetActive(true) 效能更好，能避免引發 UI 網格的大幅重新構建 (Rebuild)
        if (_canvas != null) _canvas.enabled = true;
    }

    /// <summary>
    /// 關閉 UI 顯示並清除追蹤目標
    /// </summary>
    public void HideUI()
    {
        _targetTransform = null;
        // 關閉 Canvas 渲染以隱藏 UI
        if (_canvas != null) _canvas.enabled = false;
    }
}