using UnityEngine;

// Flat arrow drawn on the lane that shows where the ball will go. Built at runtime.
public class AimArrow : MonoBehaviour
{
    public float lineWidth = 0.12f;
    public float headSize = 0.45f;

    private LineRenderer line;

    public static AimArrow Create()
    {
        GameObject go = new GameObject("AimArrow");
        AimArrow arrow = go.AddComponent<AimArrow>();
        arrow.Build();
        arrow.Hide();
        return arrow;
    }

    private void Build()
    {
        line = gameObject.AddComponent<LineRenderer>();

        Shader sh = Shader.Find("Sprites/Default");
        if (sh == null) sh = Shader.Find("UI/Default");
        line.material = new Material(sh);

        line.useWorldSpace = true;
        line.alignment = LineAlignment.TransformZ;      // ribbon faces the transform's Z axis...
        transform.rotation = Quaternion.Euler(90f, 0f, 0f);   // ...which points down, so it lies flat on the lane
        line.widthMultiplier = lineWidth;
        line.numCornerVertices = 2;
        line.numCapVertices = 2;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.positionCount = 5;
    }

    public void Hide()
    {
        if (line != null) line.enabled = false;
    }

    // Draws a curved path (list of points on the lane) with an arrow head at the end.
    public void ShowPath(System.Collections.Generic.List<Vector3> pts, Color color)
    {
        if (line == null || pts == null || pts.Count < 2) return;

        Vector3 tip = pts[pts.Count - 1];
        Vector3 dir = tip - pts[pts.Count - 2];
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.000001f) return;
        dir.Normalize();

        Vector3 side = Vector3.Cross(Vector3.up, dir);
        Vector3 back = tip - dir * headSize;

        line.positionCount = pts.Count + 3;
        for (int i = 0; i < pts.Count; i++) line.SetPosition(i, pts[i]);
        line.SetPosition(pts.Count, back - side * (headSize * 0.6f));
        line.SetPosition(pts.Count + 1, tip);
        line.SetPosition(pts.Count + 2, back + side * (headSize * 0.6f));

        line.startColor = color;
        line.endColor = color;
        line.enabled = true;
    }

    // start: where the arrow begins (on the lane), dir: horizontal direction, length in world units.
    public void Show(Vector3 start, Vector3 dir, float length, Color color)
    {
        if (line == null) return;

        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;
        dir.Normalize();

        Vector3 tip = start + dir * length;
        Vector3 side = Vector3.Cross(Vector3.up, dir);
        Vector3 back = tip - dir * headSize;

        // start -> tip -> left wing -> tip -> right wing
        line.SetPosition(0, start);
        line.SetPosition(1, tip);
        line.SetPosition(2, back - side * (headSize * 0.6f));
        line.SetPosition(3, tip);
        line.SetPosition(4, back + side * (headSize * 0.6f));

        line.startColor = color;
        line.endColor = color;
        line.enabled = true;
    }
}
