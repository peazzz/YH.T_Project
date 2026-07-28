using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class DropdownController : MonoBehaviour
{
    [SerializeField] private TMP_Dropdown _dropdown;
    [SerializeField] private DropdownOptionsData _optionsData;

    void Start()
    {
        InitializeDropdown();
    }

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
}