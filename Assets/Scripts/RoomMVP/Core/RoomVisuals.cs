using UnityEngine;
using UnityEngine.Rendering;

public static class RoomVisuals
{
    public static void SetLayer(Transform root, int layer)
    {
        root.gameObject.layer = layer;
        foreach (Transform child in root) SetLayer(child, layer);
    }

    public static Renderer[] ColorGeometry(Transform root, Material material)
    {
        var renderers = root.GetComponentsInChildren<MeshRenderer>();
        foreach (var renderer in renderers) renderer.sharedMaterial = material;
        return renderers;
    }

    public static Renderer[] Outline(Transform root, Material material)
    {
        var filters = root.GetComponentsInChildren<MeshFilter>();
        var outlines = new Renderer[filters.Length];
        for (int i = 0; i < filters.Length; i++)
        {
            var source = filters[i];
            var shell = new GameObject("轮廓", typeof(MeshFilter), typeof(MeshRenderer));
            shell.layer = source.gameObject.layer;
            shell.transform.SetParent(source.transform, false);
            shell.transform.localScale *= 1.065f;
            shell.GetComponent<MeshFilter>().sharedMesh = source.sharedMesh;
            var renderer = shell.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            outlines[i] = renderer;
        }
        return outlines;
    }

    public static void SetEnabled(Renderer[] renderers, bool visible)
    {
        foreach (var renderer in renderers) renderer.enabled = visible;
    }
}
