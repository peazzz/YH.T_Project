using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewResolutionData", menuName = "Custom/Resolution Data")]
public class ResolutionData : ScriptableObject
{
    [System.Serializable]
    public struct ResolutionItem
    {
        public int width;
        public int height;
        public string label;
        public bool isFullScreen;
    }

    [SerializeField] private List<ResolutionItem> _resolutions = new List<ResolutionItem>();

    // 提供唯讀屬性給外部 Manager 讀取
    public List<ResolutionItem> Resolutions => _resolutions;
}