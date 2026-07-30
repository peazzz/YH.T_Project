using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class DropdownController : MonoBehaviour
{
    [SerializeField] private TMP_Dropdown _dropdown;
    [SerializeField] private DropdownOptionsData _optionsData;

    void Start()
    {
        InitializeDropdown();
        RegisterDropdownClickEvent();
    }

    // DropdownOptionsData¸ê®Æ¶×¤JTMP_Dropdown
    void InitializeDropdown()
    {
        if (_dropdown == null || _optionsData == null) return;

        _dropdown.ClearOptions();
        List<TMP_Dropdown.OptionData> newOptions = new List<TMP_Dropdown.OptionData>();

        foreach (var item in _optionsData.optionsList)
        {
            newOptions.Add(new TMP_Dropdown.OptionData(item.text, item.image));
        }

        _dropdown.AddOptions(newOptions);
        _dropdown.value = 0;
        _dropdown.RefreshShownValue();
    }

    // 
    void RegisterDropdownClickEvent()
    {
        if (_dropdown == null) return;

        EventTrigger trigger = _dropdown.gameObject.GetComponent<EventTrigger>();
        if (trigger == null) trigger = _dropdown.gameObject.AddComponent<EventTrigger>();

        EventTrigger.Entry entry = new EventTrigger.Entry();
        entry.eventID = EventTriggerType.PointerClick;
        entry.callback.AddListener((data) => { StartCoroutine(AddDragToSpawnToItems()); });
        trigger.triggers.Add(entry);
    }

    private IEnumerator AddDragToSpawnToItems()
    {
        yield return new WaitForEndOfFrame();

        if (_dropdown == null || _optionsData == null) yield break;

        Transform dropdownList = _dropdown.transform.Find("Dropdown List");
        if (dropdownList == null) yield break;

        Transform content = dropdownList.Find("Viewport/Content");
        if (content == null) yield break;

        int itemIndex = 0;

        for (int i = 0; i < content.childCount; i++)
        {
            Transform itemTrans = content.GetChild(i);

            if (!itemTrans.name.Contains("Item") || itemTrans.name == "Item")
            {
                continue;
            }

            UIDragToSpawn dragScript = itemTrans.GetComponent<UIDragToSpawn>();
            if (dragScript == null)
            {
                dragScript = itemTrans.gameObject.AddComponent<UIDragToSpawn>();
            }

            if (itemIndex < _optionsData.optionsList.Count)
            {
                GameObject correspondingPrefab = _optionsData.optionsList[itemIndex].prefab;
                dragScript.Setup(correspondingPrefab);
            }

            itemIndex++;
        }
    }
}