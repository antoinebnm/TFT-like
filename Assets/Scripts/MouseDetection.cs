using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class MouseDetection : MonoBehaviour
{
    public static MouseDetection Instance;

    public Camera PrimaryCamera;
    public Vector2 MousePosition { get; private set; }

    private static readonly List<ChampionDragHandler> _dragHandlers = new List<ChampionDragHandler>();

    public static void RegisterDragHandler(ChampionDragHandler handler)
    {
        if (!_dragHandlers.Contains(handler))
            _dragHandlers.Add(handler);
    }

    public static void UnregisterDragHandler(ChampionDragHandler handler)
    {
        _dragHandlers.Remove(handler);
    }

    protected void Awake()
    {
        Instance = this;
        if (PrimaryCamera == null)
            PrimaryCamera = Camera.main;
    }

    void Update()
    {
        if (Mouse.current == null || PrimaryCamera == null)
            return;

        MousePosition = Mouse.current.position.ReadValue();

        // Start drag on press
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            Ray ray = PrimaryCamera.ScreenPointToRay(MousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                ChampionDragHandler drag = hit.collider.GetComponent<ChampionDragHandler>();
                if (drag != null)
                {
                    drag.StartDrag(PrimaryCamera, MousePosition);
                }
            }
        }

        // End drag on release (global safety — iterate cached list, no FindObjectsByType)
        if (Mouse.current.leftButton.wasReleasedThisFrame)
        {
            foreach (var d in _dragHandlers)
            {
                d.ForceStopDrag();
            }
        }
    }
}
