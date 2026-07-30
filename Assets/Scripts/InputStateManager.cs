using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class InputStateManager : MonoBehaviour
{
    // 定義滑鼠當前位置的枚舉狀態
    public enum MouseTargetState
    {
        OverUI,              // 在UI上
        OverSpawnedObject,   // 在已生成的物件（SpawnedObject）上
        OverGround,          // 在地圖（Ground 圖層）上
        OverNothing          // 在空中/虛空（其他圖層或沒打到東西）
    }

    // 單例模式實體
    public static InputStateManager Instance { get; private set; }

    [Header("狀態監控（唯讀）")]
    [SerializeField] private MouseTargetState _currentState = MouseTargetState.OverNothing;
    public MouseTargetState CurrentState => _currentState;
    public RaycastHit LastGroundHit { get; private set; }

    private int _groundLayerMask;
    private MyControls _inputActions;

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

        _groundLayerMask = (1 << LayerMask.NameToLayer("Ground")) | (1 << LayerMask.NameToLayer("Interactable"));
        _inputActions = new MyControls();
    }

    private void OnEnable()
    {
        _inputActions.Enable();
        _inputActions.SpawnedObject.Click.started += ctx => HandleMouseClick();
    }

    private void OnDisable()
    {
        _inputActions.Disable();
        _inputActions.SpawnedObject.Click.started -= ctx => HandleMouseClick();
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

                // 檢查打到的東西是不是已生成的物件
                if (hit.collider.CompareTag("SpawnedObject"))
                {
                    _currentState = MouseTargetState.OverSpawnedObject;
                    return;
                }

                // 檢查打到的東西是不是地圖地面
                if (hit.collider.gameObject.layer == LayerMask.NameToLayer("Ground"))
                {
                    _currentState = MouseTargetState.OverGround;
                    return;
                }
            }
        }

        // 在空物件
        _currentState = MouseTargetState.OverNothing;
    }

    private void HandleMouseClick()
    {
        if (EditUIFunction.Instance != null &&
           (EditUIFunction.Instance.IsPositionMode ||
            EditUIFunction.Instance.IsRotationMode ||
            EditUIFunction.Instance.IsScaleMode))
           return;
        // 如果滑鼠剛好指在已生成的物件上
        if (_currentState == MouseTargetState.OverSpawnedObject)
        {
            Transform clickedObject = LastGroundHit.transform;
            if (clickedObject != null)
            {
                EditUIDisplay.Instance.ShowUI(clickedObject);
            }
        }
        // 如果點擊了空白地面或虛空，則隱藏 UI
        else if (_currentState == MouseTargetState.OverGround || _currentState == MouseTargetState.OverNothing)
        {
            if (_currentState != MouseTargetState.OverUI)
            {
                EditUIDisplay.Instance.HideUI();
            }
        }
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