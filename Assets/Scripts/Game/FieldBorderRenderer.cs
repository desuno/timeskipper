using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class FieldBorderRenderer : MonoBehaviour
{
    [Header("Border Settings")]
    [SerializeField] private Vector2 fieldSize = new Vector2(20, 20);
    [SerializeField] private Color borderColor = Color.white;
    [SerializeField] private float borderWidth = 0.1f;

    private LineRenderer lineRenderer;

    private void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();
        SetupLineRenderer();
        DrawBorder();
    }

    private void SetupLineRenderer()
    {
        lineRenderer.startWidth = borderWidth;
        lineRenderer.endWidth = borderWidth;
        lineRenderer.loop = true;
        lineRenderer.useWorldSpace = true;
        lineRenderer.material = new Material(Shader.Find("Sprites/Default"));
        lineRenderer.startColor = borderColor;
        lineRenderer.endColor = borderColor;
        lineRenderer.sortingOrder = 5; // Ensure visible
    }

    private void DrawBorder()
    {
        // Create rectangle border
        Vector3[] positions = new Vector3[4];
        
        // Top-right
        positions[0] = new Vector3(fieldSize.x, fieldSize.y, 0);
        // Top-left
        positions[1] = new Vector3(-fieldSize.x, fieldSize.y, 0);
        // Bottom-left
        positions[2] = new Vector3(-fieldSize.x, -fieldSize.y, 0);
        // Bottom-right
        positions[3] = new Vector3(fieldSize.x, -fieldSize.y, 0);

        lineRenderer.positionCount = 4;
        lineRenderer.SetPositions(positions);
    }

    // Allow runtime updates if needed
    public void UpdateFieldSize(Vector2 newSize)
    {
        fieldSize = newSize;
        DrawBorder();
    }

    private void OnValidate()
    {
        // Update in editor when values change
        if (lineRenderer != null)
        {
            SetupLineRenderer();
            DrawBorder();
        }
    }
}
