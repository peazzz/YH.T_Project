using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class InputStateManager : MonoBehaviour
{
    // 定義滑鼠當前位置的枚舉狀態
    public enum MouseTargetState
    {
        OverUI,      // 在UI上
        OverGround,  // 在地圖（Ground 圖層）上
        OverNothing  // 在空中/虛空（其他圖層或沒打到東西）
    }

    // 單例模式實體
    public static InputStateManager Instance { get; private set; }

    [Header("狀態監控（唯讀）")]
    [SerializeField] private MouseTargetState _currentState = MouseTargetState.OverNothing;

    public MouseTargetState CurrentState => _currentState;
    public RaycastHit LastGroundHit { get; private set; }

    private int _groundLayerMask;

    private void Awake()
    {
        // 初始化單例
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject); // 可選：跨場景不銷毀

        // 預先取得 Ground 圖層遮罩
        _groundLayerMask = 1 << LayerMask.NameToLayer("Ground");
    }

    private void Update()
    {
        UpdateMouseState();
    }

    private void UpdateMouseState()
    {
        // 檢查是否在 UI 圖層上
        if (CheckIsOverUILayer())
        {
            _currentState = MouseTargetState.OverUI;
            return;
        }

        // 檢查地圖
        if (Camera.main != null)
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);

            if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, _groundLayerMask))
            {
                LastGroundHit = hit; // 紀錄碰撞資訊
                _currentState = MouseTargetState.OverGround;
                return;
            }
        }

        // 在空物件
        _currentState = MouseTargetState.OverNothing;
    }

    private bool CheckIsOverUILayer()
    {
        if (EventSystem.current == null) return false;

        PointerEventData eventData = new PointerEventData(EventSystem.current)
        {
            position = Input.mousePosition
        };

        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);

        foreach (var hit in results)
        {
            if (hit.gameObject.layer == LayerMask.NameToLayer("UI"))
            {
                return true;
            }
        }
        return false;
    }
}