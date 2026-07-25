using System;
using UnityEngine;

[RequireComponent(typeof(Champion))]
public class ChampionDragHandler : MonoBehaviour
{
    /// <summary>Raised when any champion starts being dragged.</summary>
    public static event Action<Champion> OnDragBegan;

    /// <summary>Raised when any champion drag ends (placed, sold or reset).</summary>
    public static event Action<Champion> OnDragEnded;

    private Champion champion;

    private Camera cam;

    private bool isDragging = false;
    private Vector3 offset;
    private float dragPlaneZ;

    private IUnitHolder originHolder;

    // smoothing
    private Vector3 velocity = Vector3.zero;
    private float smoothTime = 0.02f;

    private int boardLayerMask;

    [SerializeField]
    private GridManager gridManager;

    [SerializeField]
    private PlayerEconomy playerEconomy;

    [Header("Debug")] // DEBUG: Allow to bypass the grid limit
    [SerializeField]
    private bool bypassBoardLimit = false;

    private void Awake()
    {
        champion = GetComponent<Champion>();
        boardLayerMask = LayerMask.GetMask("Board");
        MouseDetection.RegisterDragHandler(this);
    }

    private void OnDestroy()
    {
        MouseDetection.UnregisterDragHandler(this);
    }

    public void StartDrag(Camera camera, Vector2 mousePos)
    {
        cam = camera;
        if (cam == null)
        {
            cam = Camera.main;
            if (cam == null)
                return;
        }

        originHolder = champion.GetCurrentTile();
        isDragging = true;

        Debug.Log(originHolder.GetTransform().name);

        dragPlaneZ = transform.position.z;

        Vector3 world = ScreenToWorldOnPlane(mousePos);
        offset = transform.position - world;

        OnDragBegan?.Invoke(champion);
    }

    public void ForceStopDrag()
    {
        if (!isDragging)
            return;
        isDragging = false;
        TryPlace();
        OnDragEnded?.Invoke(champion);
    }

    private void Update()
    {
        if (!isDragging)
            return;
        if (MouseDetection.Instance == null || cam == null)
            return;

        Vector2 mousePos = MouseDetection.Instance.MousePosition;
        Vector3 target = ScreenToWorldOnPlane(mousePos) + offset;

        // smooth movement to avoid jitter
        transform.position = Vector3.SmoothDamp(transform.position, target, ref velocity, smoothTime);
        HighlightManager.UpdateSnapPreview(cam, boardLayerMask);
    }

    private int CountChampionsOnBoard()
    {
        int count = 0;
        // Count only board tiles (7x4), not bench
        for (int x = 0; x < 7; x++)
        {
            for (int y = 0; y < 4; y++)
            {
                BoardTile tile = gridManager.GetTileAt(x, y);
                if (tile != null && tile.IsOccupied())
                    count++;
            }
        }
        return count;
    }

    private Vector3 ScreenToWorldOnPlane(Vector2 mousePos)
    {
        Ray ray = cam.ScreenPointToRay(mousePos);
        Plane plane = new Plane(Vector3.forward, new Vector3(0, 0, dragPlaneZ));
        if (plane.Raycast(ray, out float distance))
        {
            return ray.GetPoint(distance);
        }
        return transform.position;
    }

    private bool CanPlaceChampion(IUnitHolder targetTile)
    {
        // Can't place on occupied tiles without swapping
        if (targetTile.IsOccupied())
            return true; // Swap is allowed

        // Count champions currently on the board (excluding bench)
        int championsOnBoard = CountChampionsOnBoard();

        if (championsOnBoard >= playerEconomy.Level)
        {
            Debug.LogWarning($"Cannot place champion. Max units allowed: {playerEconomy.Level}");
            return false;
        }

        return true;
    }

    void TryPlace()
    {
        if (MouseDetection.Instance == null || cam == null)
        {
            ResetPosition();
            return;
        }

        // Dropping over the shop sells the champion instead of placing it.
        Vector2 screenPos = MouseDetection.Instance.MousePosition;
        if (ShopUI.Instance != null && ShopUI.Instance.IsPointerOverSellZone(screenPos))
        {
            HighlightManager.ClearHighlight();
            if (ShopUI.Instance.SellChampion(champion))
                return; // champion sold & destroyed; nothing to place
            ResetPosition(); // sell failed - snap back to origin
            return;
        }

        Ray ray = cam.ScreenPointToRay(MouseDetection.Instance.MousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit, 100f, boardLayerMask))
        {
            IUnitHolder targetTile = hit.collider.GetComponent<IUnitHolder>();

            if (targetTile != null)
            {
                if (!targetTile.IsOccupied() && !CanPlaceChampion(targetTile) && !bypassBoardLimit)
                {
                    ResetPosition();
                    return;
                }
                if (!targetTile.IsOccupied())
                    MoveTo(targetTile);
                else
                    SwapChampions(targetTile);
            }
            HighlightManager.ClearHighlight();
            return;
        }

        ResetPosition();
    }

    void SwapChampions(IUnitHolder targetTile)
    {
        // Champion on the target tile
        Champion targetChamp = targetTile.GetChampion();
        // Origin tile/position of the dragged champion
        IUnitHolder origin = champion.GetCurrentTile();

        if (targetChamp == null)
            return;

        targetTile.Clear();
        origin.Clear();

        targetChamp.SetTile(origin);
        champion.SetTile(targetTile);
    }

    void MoveTo(IUnitHolder targetTile)
    {
        IUnitHolder currentTile = champion.GetCurrentTile();
        if (currentTile != null)
            currentTile.Clear();

        champion.SetTile(targetTile);
    }

    void ResetPosition()
    {
        if (originHolder == null)
            return;

        if (originHolder is IUnitHolder holder && holder.GetTransform() != null)
        {
            champion.SetTile(holder);
        }
        else
        {
            Debug.LogWarning("Origin holder is invalid or destroyed during reset.");
        }

        HighlightManager.ClearHighlight();
    }
}
