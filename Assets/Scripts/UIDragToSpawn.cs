using UnityEngine;
using UnityEngine.EventSystems;

public class UIDragToSpawn : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private GameObject _preview;
    private GameObject _itemPrefab;

    public void Setup(GameObject prefab)
    {
        _itemPrefab = prefab;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        if (_itemPrefab == null) return;

        _preview = Instantiate(_itemPrefab);

        // 關閉預覽物件的碰撞體，避免它干擾射線檢測
        if (_preview.TryGetComponent<Collider>(out var col))
        {
            col.enabled = false;
        }

        if (_preview.TryGetComponent<Rigidbody>(out var rb))
        {
            rb.isKinematic = true;      // 開啟運動學，使其不受重力和外力影響
            rb.useGravity = false;      // 關閉重力
        }

        UpdatePreviewPosition();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        if (_preview == null) return;

        // 拖拽過程中，持續更新位置與顯示狀態
        UpdatePreviewPosition();
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        if (_preview == null) return;

        // 獲取當前放開滑鼠時的狀態
        InputStateManager.MouseTargetState state = InputStateManager.Instance.CurrentState;

        if (state == InputStateManager.MouseTargetState.OverGround ||
            state == InputStateManager.MouseTargetState.OverSpawnedObject)
        {
            GameObject parentObj = GameObject.Find("SpawnedObjects");
            Transform parentTransform = parentObj != null ? parentObj.transform : null;
            GameObject spawnedObject = Instantiate(_itemPrefab, _preview.transform.position, _preview.transform.rotation, parentTransform);
            spawnedObject.tag = "SpawnedObject";
            spawnedObject.layer = LayerMask.NameToLayer("Interactable");

            // 開啟碰撞體
            if (spawnedObject.TryGetComponent<Collider>(out var col))
            {
                col.enabled = true;
            }

            if (spawnedObject.TryGetComponent<Rigidbody>(out var rb))
            {
                rb.isKinematic = false;
                rb.useGravity = true;
            }
        }

        Destroy(_preview);
    }

    private void UpdatePreviewPosition()
    {
        // 向InputStateManager獲取當前滑鼠底下的狀態
        InputStateManager.MouseTargetState state = InputStateManager.Instance.CurrentState;

        // 只有在Ground Layer上才顯示
        if (state == InputStateManager.MouseTargetState.OverGround ||
            state == InputStateManager.MouseTargetState.OverSpawnedObject)
        {
            if (!_preview.activeSelf) _preview.SetActive(true);

            Vector3 groundPosition = InputStateManager.Instance.LastGroundHit.point;
            groundPosition.y += 1f;
            _preview.transform.position = groundPosition;
        }
        else
        {
            // 在UI上或是空物件上，隱藏預覽物件
            if (_preview.activeSelf) _preview.SetActive(false);
        }
    }
}