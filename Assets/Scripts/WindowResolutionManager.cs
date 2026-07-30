using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class WindowResolutionManager : MonoBehaviour
{
    // 使用條件編譯：限制以下所有解析度控制邏輯僅在 Windows 獨立執行檔 (Standalone Windows) 平台下編譯與生效
#if UNITY_STANDALONE_WIN
    [Header("解析度資料資產")]
    [SerializeField] private ResolutionData _resolutionData; // 儲存各項解析度配置 (寬、高、是否全螢幕) 的 ScriptableObject 資料資產

    [Header("UI 元件")]
    [SerializeField] private TMP_Dropdown _resolutionDropdown; // 用來顯示與切換解析度的 TMP 下拉選單組件

    private void Start()
    {
        // 欄位安全性防呆檢查
        if (_resolutionDropdown == null)
        {
            Debug.LogError("未綁定 TMP_Dropdown 元件！");
            return;
        }

        if (_resolutionData == null || _resolutionData.Resolutions == null || _resolutionData.Resolutions.Count == 0)
        {
            Debug.LogError("未綁定 ResolutionData 或資料清單為空！");
            return;
        }

        // 初始化下拉選單內容
        InitializeDropdown();
    }

    /// <summary>
    /// 初始化 TMP_Dropdown，讀取資料清單並自動比對當前系統的解析度狀態
    /// </summary>
    private void InitializeDropdown()
    {
        // 清除 Dropdown 內建的預設文字選項
        _resolutionDropdown.ClearOptions();

        List<string> options = new List<string>();
        int currentResolutionIndex = 0; // 用來記錄哪一個選項符合當前玩家的螢幕解析度

        // 獲取目前遊戲視窗的實際寬度、高度與全螢幕狀態
        int currentW = Screen.width;
        int currentH = Screen.height;
        bool currentFS = Screen.fullScreen;

        var resList = _resolutionData.Resolutions;

        // 遍歷 ScriptableObject 中的解析度清單
        for (int i = 0; i < resList.Count; i++)
        {
            // 將解析度的顯示標籤 (例如 "1920 x 1080 (視窗)") 加入下拉選單字串清單中
            options.Add(resList[i].label);

            // 【核心比對】如果資料清單中的寬、高、全螢幕設定與當前系統環境完全相符，
            // 則將其標記為預選索引 (Index)，讓 UI 打開時能正確顯示目前的解析度選項
            if (resList[i].width == currentW && 
                resList[i].height == currentH && 
                resList[i].isFullScreen == currentFS)
            {
                currentResolutionIndex = i;
            }
        }

        // 將文字清單填入 UI 中，並將選單指針移至當前解析度，最後刷新介面顯示
        _resolutionDropdown.AddOptions(options);
        _resolutionDropdown.value = currentResolutionIndex;
        _resolutionDropdown.RefreshShownValue();

        // 【事件監聽】當玩家點擊下拉選單切換選項時，觸發 OnResolutionChanged 方法
        _resolutionDropdown.onValueChanged.AddListener(OnResolutionChanged);
    }

    /// <summary>
    /// 當玩家切換下拉選單時觸發，即時變更遊戲視窗解析度與螢幕模式
    /// </summary>
    /// <param name="index">玩家選擇的選單索引值</param>
    private void OnResolutionChanged(int index)
    {
        var resList = _resolutionData.Resolutions;
        if (index < 0 || index >= resList.Count) return; // 陣列邊界防呆

        var targetRes = resList[index];

        // 根據資料設定判定要走「獨佔全螢幕 (ExclusiveFullScreen)」還是「視窗化 (Windowed)」模式
        FullScreenMode mode = targetRes.isFullScreen ? FullScreenMode.ExclusiveFullScreen : FullScreenMode.Windowed;     
        
        // 呼叫 Unity 核心 API 變更視窗解析度
        Screen.SetResolution(targetRes.width, targetRes.height, mode);
        
        Debug.Log($"[Windows 專專] 透過 SO 設定解析度為: {targetRes.width} x {targetRes.height}");
    }

    private void OnDestroy()
    {
        // 監聽優化：當物件被銷毀時，務必移除對應的事件監聽，防止引發記憶體洩漏 (Memory Leak)
        if (_resolutionDropdown != null)
        {
            _resolutionDropdown.onValueChanged.RemoveListener(OnResolutionChanged);
        }
    }
#else
    // 非 Windows 平台 (如 Android, iOS, Meta Quest MR/AR 專案等)：
    // 由於這些平台通常由系統強制鎖定解析度或滿版顯示，不需要視窗調整功能，
    // 因此在遊戲啟動的第一幀立即自我銷毀此腳本組件，優化執行時期效能。
    private void Start()
    {
        Destroy(this);
    }
#endif
}