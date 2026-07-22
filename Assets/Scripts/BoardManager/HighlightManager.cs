using UnityEngine;

public static class HighlightManager
{
    private static IUnitHolder previewTile;
    private static Renderer previewRenderer;
    private static readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();

    public static void UpdateSnapPreview(Camera cam, LayerMask layerMask)
    {
        Ray ray = cam.ScreenPointToRay(MouseDetection.Instance.MousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit, 100f, layerMask))
        {
            IUnitHolder tile = hit.collider.GetComponent<IUnitHolder>();
            if (tile != previewTile)
            {
                ClearHighlight();
                previewTile = tile;
                Highlight(tile);
            }
        }
        else
        {
            ClearHighlight();
            previewTile = null;
        }
    }

    public static void Highlight(IUnitHolder tile)
    {
        if (tile == null)
            return;

        Renderer rend = tile.GetTransform().GetComponentInChildren<Renderer>();
        if (rend != null)
        {
            previewRenderer = rend;
            // Set both property names: _BaseColor (URP) and _Color (Standard/Legacy)
            _block.SetColor("_BaseColor", Color.green);
            _block.SetColor("_Color", Color.green);
            rend.SetPropertyBlock(_block);
        }
    }

    public static void ClearHighlight()
    {
        if (previewTile == null)
            return;

        if (previewRenderer != null)
        {
            previewRenderer.SetPropertyBlock(null);
            previewRenderer = null;
        }

        previewTile = null;
    }
}
