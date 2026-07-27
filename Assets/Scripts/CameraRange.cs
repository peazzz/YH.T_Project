using UnityEngine;

public class CameraRange : MonoBehaviour
{
    [Header("X¶b½d³ò")]
    [SerializeField] private float _minX = 0f;
    [SerializeField] private float _maxX = 17f;

    [Header("Y¶b½d³ò")]
    [SerializeField] private float _minY = 3f;
    [SerializeField] private float _maxY = 15f;

    [Header("Z¶b½d³ò")]
    [SerializeField] private float _minZ = -20f;
    [SerializeField] private float _maxZ = 0f;

    // °ßÅª
    public float MinX => _minX;
    public float MaxX => _maxX;
    public float MinY => _minY;
    public float MaxY => _maxY;
    public float MinZ => _minZ;
    public float MaxZ => _maxZ;

    // «Ê¸Ë
    public Vector3 ClampPosition(Vector3 targetPosition)
    {
        float x = Mathf.Clamp(targetPosition.x, _minX, _maxX);
        float y = Mathf.Clamp(targetPosition.y, _minY, _maxY);
        float z = Mathf.Clamp(targetPosition.z, _minZ, _maxZ);
        return new Vector3(x, y, z);
    }
}
