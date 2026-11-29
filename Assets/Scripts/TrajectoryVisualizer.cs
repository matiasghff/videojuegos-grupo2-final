using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class TrajectoryVisualizer : MonoBehaviour
{
    private LineRenderer lr;

    void Awake()
    {
        lr = GetComponent<LineRenderer>();
        if (lr != null)
        {
            lr.enabled = false;
        }
    }

    public void DrawLine(Vector2 start, Vector2 end)
    {
        // Si por alguna razón es nulo, lo buscamos de emergencia
        if (lr == null) lr = GetComponent<LineRenderer>();
        if (lr == null) return;

        lr.enabled = true;
        lr.SetPosition(0, start);
        lr.SetPosition(1, end);
    }

    public void HideLine()
    {
        // Blindaje contra el NullReferenceException
        if (lr == null) lr = GetComponent<LineRenderer>();
        
        if (lr != null)
        {
            lr.enabled = false;
        }
    }
}