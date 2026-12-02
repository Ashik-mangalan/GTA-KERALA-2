using UnityEngine;

public class GtaKeralaFollowCamera : MonoBehaviour
{
    public Transform target;
    [SerializeField] Vector3 offset = new Vector3(0f, 3f, -5f);
    [SerializeField] float followSmooth = 10f;
    [SerializeField] float lookSensitivity = 0.12f;
    [SerializeField] float minPitch = -25f;
    [SerializeField] float maxPitch = 65f;
    float yaw;
    float pitch = 12f;

    public void SetLookSensitivity(float value) => lookSensitivity = Mathf.Clamp(value, 0.04f, 0.3f);

    void LateUpdate()
    {
        if (!target) return;
        yaw += lookSensitivity * lookDelta.x;
        pitch = Mathf.Clamp(pitch - lookSensitivity * lookDelta.y, minPitch, maxPitch);
        lookDelta = Vector2.zero;
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 desired = target.position + rotation * offset;
        transform.position = Vector3.Lerp(transform.position, desired, followSmooth * Time.deltaTime);
        transform.rotation = Quaternion.LookRotation(target.position + Vector3.up * 1.4f - transform.position);
    }

    Vector2 lookDelta;
    public void AddLookInput(Vector2 delta) => lookDelta += delta;
}
