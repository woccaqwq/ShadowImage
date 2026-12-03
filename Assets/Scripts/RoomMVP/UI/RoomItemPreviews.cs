using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class RoomItemPreviews : MonoBehaviour
{
    public Camera previewCamera;
    public Transform pivot;
    public Material whiteMaterial;
    readonly Dictionary<MemoryItemConfig, RenderTexture> images = new Dictionary<MemoryItemConfig, RenderTexture>();

    public Texture Get(MemoryItemConfig item)
    {
        if (images.TryGetValue(item, out var image)) return image;
        var piece = item.Spawn(pivot);
        RoomVisuals.SetLayer(piece.transform, previewCamera.gameObject.layer);
        var renderers = RoomVisuals.ColorGeometry(piece.transform, whiteMaterial);
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers)
        {
            bounds.Encapsulate(renderer.bounds);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
        float size = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        piece.transform.localRotation = Quaternion.Euler(14, -27, -12);
        previewCamera.orthographicSize = size * .85f;
        previewCamera.transform.position = pivot.position + Vector3.back * 5;
        image = new RenderTexture(256, 256, 16, RenderTextureFormat.ARGB32)
        {
            name = item.title + " · 3D 预览",
            antiAliasing = 4
        };
        previewCamera.targetTexture = image;
        previewCamera.Render();
        previewCamera.targetTexture = null;
        images.Add(item, image);
        piece.gameObject.SetActive(false);
        Destroy(piece.gameObject);
        return image;
    }

    void OnDestroy()
    {
        foreach (var image in images.Values)
        {
            image.Release();
            Destroy(image);
        }
    }
}
