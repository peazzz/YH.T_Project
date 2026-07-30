using UnityEngine;

public class EditUIDisplay : MonoBehaviour
{
    public static EditUIDisplay Instance { get; private set; }

    [SerializeField] private RectTransform _uiOffsetRect;
    [Header("¦ì¸m°¾²¾")]
    [SerializeField] private Vector3 _worldOffset = Vector3.zero;

    private Transform _targetTransform;
    public Transform TargetTransform => _targetTransform;
    private Canvas _canvas;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        _canvas = GetComponent<Canvas>();

        if (_canvas != null)
        {
            _canvas.renderMode = RenderMode.ScreenSpaceCamera;

            if (_canvas.worldCamera == null)
            {
                _canvas.worldCamera = Camera.main;
            }
        }

        HideUI();
    }

    private void LateUpdate()
    {
        if (_targetTransform == null || _canvas.worldCamera == null || _uiOffsetRect == null) return;

        Vector3 targetWorldPos = _targetTransform.position + _worldOffset;
        Vector3 screenPoint = _canvas.worldCamera.WorldToScreenPoint(targetWorldPos);

        if (screenPoint.z < 0)
        {
            _uiOffsetRect.gameObject.SetActive(false);
            return;
        }
        else
        {
            if (!_uiOffsetRect.gameObject.activeSelf) _uiOffsetRect.gameObject.SetActive(true);
        }

        RectTransform canvasRect = _canvas.GetComponent<RectTransform>();

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            screenPoint,
            _canvas.worldCamera,
            out Vector2 localPoint))
        {
            _uiOffsetRect.anchoredPosition = localPoint;
        }
    }

    public void ShowUI(Transform target)
    {
        _targetTransform = target;
        if (_canvas != null) _canvas.enabled = true;
    }

    public void HideUI()
    {
        _targetTransform = null;
        if (_canvas != null) _canvas.enabled = false;
    }
}
