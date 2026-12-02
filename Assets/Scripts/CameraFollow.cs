using UnityEngine;

// Follows the bowling ball down the lane, then stops so the pins stay in view.
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0f, 3.5f, -5f);
    public float maxZ = 12.5f;          // camera never goes further down the lane than this
    public float xFollowAmount = 0.5f;  // how much the camera follows the ball sideways
    public float smooth = 6f;

    void Start()
    {
        if (target == null)
        {
            BallController ball = FindFirstObjectByType<BallController>();
            if (ball != null) target = ball.transform;
        }
        if (target != null) transform.position = Desired();
    }

    Vector3 Desired()
    {
        return new Vector3(
            target.position.x * xFollowAmount + offset.x,
            offset.y,
            Mathf.Min(target.position.z + offset.z, maxZ));
    }

    void LateUpdate()
    {
        if (target == null) return;
        transform.position = Vector3.Lerp(transform.position, Desired(), 1f - Mathf.Exp(-smooth * Time.deltaTime));
    }
}
