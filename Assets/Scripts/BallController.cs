using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class BallController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 0.5f;          // distance moved per call of MoveLeft / MoveRight
    public float minX = -1.6f;
    public float maxX = 1.6f;

    [Header("Mouse Control")]
    public bool useMouseControl = true;     // hold ball: drag sideways = move, pull back = power, sideways again = aim
    public Camera aimCamera;                // leave empty to use Camera.main
    public float grabRadiusPixels = 80f;    // how close to the ball (on screen) a click must be to grab it
    public float minThrowPullFraction = 0.08f;  // min pull-back (fraction of screen height) for a throw
    public float fullPowerPullFraction = 0.35f; // pull-back (fraction of screen height) that gives full speed
    public float pullBackDistance = 0.5f;   // how far the ball moves back while pulling (world units)

    [Header("Aim")]
    public float maxAimAngle = 12f;         // max sideways angle in degrees
    public float aimFullAngleFraction = 0.15f;  // sideways drag (fraction of screen width) that gives the max angle
    public bool invertAim = true;           // true = slingshot style (drag left -> ball goes right)
    public bool showAimArrow = true;
    public float arcMinLength = 6f;         // length of the preview arc (m) at zero power
    public float arcMaxLength = 14f;        // length of the preview arc (m) at full power
    public float hookAcceleration = 7f;     // sideways curve strength at the max aim angle; the ball curves back toward the centre. 0 = no curve

    [Header("Throw speed (m/s, independent of ball mass)")]
    public float minThrowSpeed = 10f;       // speed for the shortest valid pull-back
    public float maxThrowSpeed = 28f;       // speed for a full pull-back / Space key

    [Header("Roll")]
    public float maxRollTime = 12f;         // safety timeout for a roll
    public float fallY = -3f;               // ball below this height counts as finished
    public float pitZ = 20.3f;              // ball past this z is in the pit behind the pins

    public GameManager gameManager;

    private Rigidbody rb;
    private PowerBar powerBar;
    private AimArrow aimArrow;
    private float arrowY = 0.05f;
    private float launchHookAccel = 0f;     // sideways acceleration applied to the ball during the current throw
    private float hookEndZ = 14f;           // the curve stops here (just before the pins)
    private const float PreviewStep = 0.02f;
    private bool hasThrown = false;
    private bool isDragging = false;        // true while the ball is held with the mouse
    private bool aiming = false;            // true while pulled back far enough to aim (ball x is locked)
    private float aimAngle = 0f;            // current aim in degrees (0 = straight, + = right)
    private float aimOriginX;               // mouse x when aiming started
    private Vector2 holdStart;
    private float holdBallX;                // ball x used as the base for sideways movement
    private float worldPerPixel;            // lane units per screen pixel (sideways) at grab time
    private Vector3 startPosition;
    private Quaternion startRotation;
    private Coroutine rollRoutine;

    public bool HasThrown { get { return hasThrown; } }
    public bool IsDragging { get { return isDragging; } }

    // 0..1 throw power while pulling back.
    public float DragPower { get; private set; }

    private bool CanThrow
    {
        get { return !hasThrown && (gameManager == null || !gameManager.IsGameOver); }
    }

    private float MinPullPx { get { return Screen.height * minThrowPullFraction; } }
    private float FullPullPx { get { return Mathf.Max(MinPullPx + 1f, Screen.height * fullPowerPullFraction); } }

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        startPosition = transform.position;
        startRotation = transform.rotation;

        if (gameManager == null)
        {
            gameManager = FindFirstObjectByType<GameManager>();
        }

        // Keep the camera centered so sideways dragging maps cleanly onto the lane.
        if (useMouseControl)
        {
            CameraFollow cf = FindFirstObjectByType<CameraFollow>();
            if (cf != null) cf.xFollowAmount = 0f;
        }

        if (useMouseControl)
        {
            powerBar = PowerBar.Create();
            if (showAimArrow) aimArrow = AimArrow.Create();
        }
    }

    void Start()
    {
        PinStatus[] pinList = FindObjectsByType<PinStatus>(FindObjectsSortMode.None);
        if (pinList.Length > 0)
        {
            float minZ = float.MaxValue;
            foreach (PinStatus p in pinList) minZ = Mathf.Min(minZ, p.transform.position.z);
            hookEndZ = minZ - 1.5f;
        }

        // Find the lane surface under the ball so the arrow lies on it.
        RaycastHit hit;
        if (Physics.Raycast(transform.position, Vector3.down, out hit, 5f, ~0, QueryTriggerInteraction.Ignore))
        {
            arrowY = hit.point.y + 0.03f;
        }
    }

    void FixedUpdate()
    {
        // Curve the ball while it rolls down the lane (same maths as the preview arc).
        if (!hasThrown || launchHookAccel == 0f) return;
        if (rb.position.z >= hookEndZ) return;
        rb.AddForce(Vector3.right * launchHookAccel, ForceMode.Acceleration);
    }

    void OnDestroy()
    {
        if (powerBar != null) Destroy(powerBar.gameObject);
        if (aimArrow != null) Destroy(aimArrow.gameObject);
    }

    void Update()
    {
        if (!CanThrow)
        {
            isDragging = false;
            aiming = false;
            aimAngle = 0f;
            DragPower = 0f;
            if (powerBar != null) powerBar.SetVisible(false);
            if (aimArrow != null) aimArrow.Hide();
            return;
        }

        HandleMouse();

        UpdateIndicators();
    }

    void UpdateIndicators()
    {
        if (powerBar != null)
        {
            powerBar.SetVisible(true);
            powerBar.SetValue(DragPower);
        }

        if (aimArrow != null)
        {
            Vector3 dir = Quaternion.Euler(0f, aimAngle, 0f) * Vector3.forward;
            float len = Mathf.Lerp(arcMinLength, arcMaxLength, DragPower);
            float speed = Mathf.Lerp(minThrowSpeed, maxThrowSpeed, DragPower);
            // The arc starts at the throw line (where the ball is released), just in front of the ball.
            Vector3 start = new Vector3(transform.position.x, arrowY, startPosition.z) + dir * 0.4f;
            var path = BuildPreviewPath(start, dir, speed, HookAccelFor(aimAngle, speed), len);
            aimArrow.ShowPath(path, Color.Lerp(Color.green, Color.red, DragPower));
        }
    }

    // Sideways acceleration for a throw: aim wide and the ball curves back toward the centre.
    // Scaled with speed^2 so the curve covers the same distance on a slow or a fast throw.
    float HookAccelFor(float angle, float speed)
    {
        if (maxAimAngle <= 0f) return 0f;
        float s = speed / Mathf.Max(0.01f, maxThrowSpeed);
        return -(angle / maxAimAngle) * hookAcceleration * s * s;
    }

    // Simulates the same curve the ball will follow so the preview arc matches the throw.
    System.Collections.Generic.List<Vector3> BuildPreviewPath(Vector3 start, Vector3 dir, float speed, float ax, float length)
    {
        var pts = new System.Collections.Generic.List<Vector3>(64);
        Vector3 pos = start;
        Vector3 vel = dir.normalized * speed;
        pts.Add(pos);
        float travelled = 0f, sinceSample = 0f;
        for (int i = 0; i < 600 && travelled < length; i++)
        {
            if (pos.z < hookEndZ) vel.x += ax * PreviewStep;
            Vector3 step = vel * PreviewStep;
            pos += step;
            float d = step.magnitude;
            travelled += d;
            sinceSample += d;
            if (sinceSample >= 0.3f) { pts.Add(pos); sinceSample = 0f; }
        }
        if ((pts[pts.Count - 1] - pos).sqrMagnitude > 0.0001f) pts.Add(pos);
        return pts;
    }

    void HandleMouse()
    {
        Mouse mouse = Mouse.current;
        if (!useMouseControl || mouse == null) return;

        Vector2 pos = mouse.position.ReadValue();

        if (!isDragging)
        {
            // Only a click on the ball grabs it. Moving the mouse alone does nothing.
            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (mouse.leftButton.wasPressedThisFrame && !overUI && IsOverBall(pos))
            {
                BeginHold(pos);
            }
        }
        else
        {
            UpdateHold(pos);

            if (mouse.rightButton.wasPressedThisFrame)
            {
                CancelHold();
            }
            else if (mouse.leftButton.wasReleasedThisFrame)
            {
                EndHold(pos);
            }
        }
    }

    // ---------- hold: drag sideways = move, pull back = power, sideways while pulled = aim ----------

    void BeginHold(Vector2 pos)
    {
        isDragging = true;
        aiming = false;
        aimAngle = 0f;
        holdStart = pos;
        holdBallX = transform.position.x;
        worldPerPixel = ComputeWorldPerPixel(pos);
    }

    void UpdateHold(Vector2 pos)
    {
        float pull = holdStart.y - pos.y;           // positive = mouse moved down (pulling back)
        bool pulledEnough = pull >= MinPullPx;

        if (pulledEnough && !aiming)
        {
            // Pulled back far enough: lock the ball's position and start aiming from here.
            aiming = true;
            aimOriginX = pos.x;
        }
        else if (!pulledEnough && aiming)
        {
            // Came back up: go back to moving the ball, continuing from where it is.
            aiming = false;
            aimAngle = 0f;
            holdBallX = transform.position.x;
            holdStart.x = pos.x;
        }

        if (!aiming)
        {
            // Sideways drag moves the ball left/right.
            SetX(holdBallX + (pos.x - holdStart.x) * worldPerPixel);
        }
        else
        {
            // Sideways drag while pulled back steers the aim.
            float t = Mathf.Clamp((pos.x - aimOriginX) / Mathf.Max(1f, Screen.width * aimFullAngleFraction), -1f, 1f);
            aimAngle = t * maxAimAngle * (invertAim ? -1f : 1f);
        }

        DragPower = aiming ? Mathf.Clamp01(Mathf.InverseLerp(MinPullPx, FullPullPx, pull)) : 0f;
        SetPullZ(pull);
    }

    void CancelHold()
    {
        isDragging = false;
        aiming = false;
        aimAngle = 0f;
        DragPower = 0f;
        SetPullZ(0f);
    }

    void EndHold(Vector2 pos)
    {
        float power = DragPower;
        bool throwIt = aiming;
        float releaseAngle = aimAngle;
        Vector3 dir = Quaternion.Euler(0f, aimAngle, 0f) * Vector3.forward;

        isDragging = false;
        aiming = false;
        aimAngle = 0f;
        DragPower = 0f;
        SetPullZ(0f);

        // Not pulled back far enough = the ball was only repositioned, no throw.
        if (!throwIt) return;

        // The further the ball is pulled back, the faster it is thrown.
        float speed = Mathf.Lerp(minThrowSpeed, maxThrowSpeed, power);
        Launch(dir, speed, HookAccelFor(releaseAngle, speed));
    }

    // Moves the ball back while the mouse is pulled down (visual feedback).
    void SetPullZ(float pullPixels)
    {
        float t = Mathf.Clamp01(pullPixels / FullPullPx);
        Vector3 p = transform.position;
        p.z = startPosition.z - t * pullBackDistance;
        rb.position = p;
        transform.position = p;
    }

    // ---------- helpers ----------

    bool IsOverBall(Vector2 screenPos)
    {
        Camera cam = aimCamera != null ? aimCamera : Camera.main;
        if (cam == null) return false;

        Vector3 ballScreen = cam.WorldToScreenPoint(transform.position);
        if (ballScreen.z <= 0f) return false;
        return Vector2.Distance(screenPos, new Vector2(ballScreen.x, ballScreen.y)) <= grabRadiusPixels;
    }

    // How many lane units one sideways screen pixel is worth at the ball's depth.
    float ComputeWorldPerPixel(Vector2 screenPos)
    {
        Camera cam = aimCamera != null ? aimCamera : Camera.main;
        if (cam == null) return 0.01f;

        Plane plane = new Plane(Vector3.up, new Vector3(0f, startPosition.y, 0f));
        Ray a = cam.ScreenPointToRay(screenPos);
        Ray b = cam.ScreenPointToRay(screenPos + new Vector2(100f, 0f));
        float da, db;
        if (plane.Raycast(a, out da) && plane.Raycast(b, out db))
        {
            return (b.GetPoint(db).x - a.GetPoint(da).x) / 100f;
        }
        return 0.01f;
    }

    public void MoveLeft()  { Move(-moveSpeed); }
    public void MoveRight() { Move(moveSpeed); }

    private void Move(float dx)
    {
        if (!CanThrow) return;
        SetX(transform.position.x + dx);
    }

    private void SetX(float x)
    {
        if (!CanThrow) return;

        Vector3 p = transform.position;
        p.x = Mathf.Clamp(x, minX, maxX);
        rb.position = p;
        transform.position = p;
        rb.angularVelocity = Vector3.zero;
    }

    // Straight, full-speed throw (Space key).
    public void ThrowBall()
    {
        Launch(Vector3.forward, maxThrowSpeed, 0f);
    }

    private void Launch(Vector3 direction, float speed, float hookAccel)
    {
        if (!CanThrow) return;

        hasThrown = true;
        launchHookAccel = hookAccel;

        // VelocityChange sets the speed directly (m/s), so the ball's mass does not matter.
        rb.AddForce(direction.normalized * speed, ForceMode.VelocityChange);
        rollRoutine = StartCoroutine(WaitForBall());
    }

    IEnumerator WaitForBall()
    {
        // Give the ball a moment to get moving before checking for rest.
        yield return new WaitForSeconds(0.5f);
        float elapsed = 0.5f;

        while (elapsed < maxRollTime)
        {
            if (transform.position.y < fallY) break;           // fell out of the world
            if (transform.position.z > pitZ) break;            // reached the pit behind the pins
            if (rb.linearVelocity.magnitude < 0.1f) break;     // came to rest
            elapsed += Time.deltaTime;
            yield return null;
        }

        yield return new WaitForSeconds(0.5f);

        rollRoutine = null;
        if (gameManager != null)
        {
            gameManager.OnBallSettled();
        }
        else
        {
            Debug.LogError("BallController: no GameManager found, cannot score this throw.", this);
        }
    }

    // Puts the ball back at the start line, ready for the next throw.
    public void ResetBall()
    {
        if (rollRoutine != null)
        {
            StopCoroutine(rollRoutine);
            rollRoutine = null;
        }

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        transform.SetPositionAndRotation(startPosition, startRotation);
        rb.position = startPosition;
        rb.rotation = startRotation;
        hasThrown = false;
        launchHookAccel = 0f;
        isDragging = false;
        aiming = false;
        aimAngle = 0f;
        DragPower = 0f;
    }
}
