using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class DropdownController : MonoBehaviour
{
    [Header("UI 元件引用")]
    [SerializeField] private TMP_Dropdown _dropdown;

    [Header("下拉選單資料來源")]
    [SerializeField] private DropdownOptionsData _optionsData;

    void Start()
    {
        InitializeDropdown();
        RegisterDropdownClickEvent();
    }

    /// <summary>
    /// 將自訂的 DropdownOptionsData 資料匯入到 TMP_Dropdown 中並初始化
    /// </summary>
    void InitializeDropdown()
    {
        if (_dropdown == null || _optionsData == null) return;

        // 清除內建的預設選項
        _dropdown.ClearOptions();
        List<TMP_Dropdown.OptionData> newOptions = new List<TMP_Dropdown.OptionData>();

        // 將 scriptable object / 資料清單中的文字與圖片轉化為 TMP 的選項資料
        foreach (var item in _optionsData.optionsList)
        {
            newOptions.Add(new TMP_Dropdown.OptionData(item.text, item.image));
        }

        // 重新填入選項、預設選取第一個(0)，並刷新介面顯示
        _dropdown.AddOptions(newOptions);
        _dropdown.value = 0;
        _dropdown.RefreshShownValue();
    }

    /// <summary>
    /// 註冊點擊下拉選單的事件，以便在展開時動態注入拖拽功能
    /// </summary>
    void RegisterDropdownClickEvent()
    {
        if (_dropdown == null) return;

        // 確保 Dropdown 物件上有 EventTrigger 組件，若無則動態添加
        EventTrigger trigger = _dropdown.gameObject.GetComponent<EventTrigger>();
        if (trigger == null) trigger = _dropdown.gameObject.AddComponent<EventTrigger>();

        // 建立「點擊事件 (PointerClick)」的觸發入口
        EventTrigger.Entry entry = new EventTrigger.Entry();
        entry.eventID = EventTriggerType.PointerClick;

        // 當使用者點擊選單時，開啟協程去等待選單 UI 生成完畢後注入拖拽腳本
        entry.callback.AddListener((data) => { StartCoroutine(AddDragToSpawnToItems()); });
        trigger.triggers.Add(entry);
    }

    /// <summary>
    /// 協程：等待選單生成完畢後，動態為每個選單子項目 (Item) 加上 UIDragToSpawn 腳本
    /// </summary>
    private IEnumerator AddDragToSpawnToItems()
    {
        // 【關鍵步驟】等待當前幀的所有渲染與 UI 生成結束
        // 因為 TMP_Dropdown 在被點擊後，才會動態生成名為 "Dropdown List" 的物件
        yield return new WaitForEndOfFrame();

        if (_dropdown == null || _optionsData == null) yield break;

        // 尋找動態生成的下拉清單根物件
        Transform dropdownList = _dropdown.transform.Find("Dropdown List");
        if (dropdownList == null) yield break;

        // 尋找實際存放各個選項的 UI 容器 (Scroll View 的 Content)
        Transform content = dropdownList.Find("Viewport/Content");
        if (content == null) yield break;

        int itemIndex = 0;

        // 遍歷 Content 下的所有子物件
        for (int i = 0; i < content.childCount; i++)
        {
            Transform itemTrans = content.GetChild(i);

            // 過濾非選項物件。TMP 內部預設會包含一個做為模板的 "Item" 物件，
            // 實際生成的選項名稱通常會是 "Item 0: 項目名稱" 格式，因此排除剛好等於 "Item" 的物件
            if (!itemTrans.name.Contains("Item") || itemTrans.name == "Item")
            {
                continue;
            }

            // 確保物件上有 UIDragToSpawn 元件，避免重複添加
            UIDragToSpawn dragScript = itemTrans.GetComponent<UIDragToSpawn>();
            if (dragScript == null)
            {
                dragScript = itemTrans.gameObject.AddComponent<UIDragToSpawn>();
            }

            // 對應資料庫索引，將該選項對應的 3D 物件 Prefab 傳遞給拖拽腳本做初始化
            if (itemIndex < _optionsData.optionsList.Count)
            {
                GameObject correspondingPrefab = _optionsData.optionsList[itemIndex].prefab;
                dragScript.Setup(correspondingPrefab);
            }

            // 移動到下一個資料清單索引
            itemIndex++;
        }
    }
}