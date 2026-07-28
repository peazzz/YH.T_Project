using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class DropdownItemData
{
    public string text;       // 選項文字
    public Sprite image;      // 選項圖片
    public GameObject prefab; // 選項模型
}

[CreateAssetMenu(fileName = "NewDropdownOptions", menuName = "UI/Dropdown Options Data")]
public class DropdownOptionsData : ScriptableObject
{
    public List<DropdownItemData> optionsList = new List<DropdownItemData>();
}
