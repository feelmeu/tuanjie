using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] Transform target;

    [Header("Follow")]
    [SerializeField] Vector3 offset = new Vector3(0f, 12f, -6f);
    [SerializeField] float smoothSpeed = 8f;

    [Header("View Angle")]
    [SerializeField] Vector3 eulerAngles = new Vector3(60f, 0f, 0f);

    void Start()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                target = player.transform;
        }

        transform.rotation = Quaternion.Euler(eulerAngles);
    }

    void LateUpdate()
    {
        if (target == null)
            return;

        Vector3 desiredPosition = target.position + offset;
        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
        transform.rotation = Quaternion.Euler(eulerAngles);
    }
}
