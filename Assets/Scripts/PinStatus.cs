using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PinStatus : MonoBehaviour
{
    public float maxTiltAngle = 25f;
    public float dropThreshold = 0.3f;

    private Vector3 startPosition;
    private Quaternion startRotation;
    private Rigidbody rb;
    private bool isDown = false;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        startPosition = transform.position;
        startRotation = transform.rotation;
    }

    // True while the pin is still moving noticeably.
    public bool IsMoving
    {
        get
        {
            return rb.linearVelocity.magnitude > 0.05f || rb.angularVelocity.magnitude > 0.1f;
        }
    }

    // A pin counts as down once it tilted too far or dropped below the lane. It stays down.
    public bool CheckPin()
    {
        float angle = Vector3.Angle(transform.up, Vector3.up);

        if (angle > maxTiltAngle || transform.position.y < startPosition.y - dropThreshold)
        {
            isDown = true;
        }

        return isDown;
    }

    // Puts the pin back in its starting spot, standing up.
    public void ResetPin()
    {
        gameObject.SetActive(true);
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        transform.SetPositionAndRotation(startPosition, startRotation);
        rb.position = startPosition;
        rb.rotation = startRotation;
        isDown = false;
    }
}
