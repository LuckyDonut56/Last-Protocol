using UnityEngine;
using UnityEngine.Rendering;

// Mark the visible silhouette first, then draw shifted copies outside it.
public sealed class InteractionOutline
{
    readonly Material[] passes = new Material[9];
    MeshFilter[] meshes;

    public InteractionOutline()
    {
        var shader = Resources.Load<Shader>("Deck/Focus");
        passes[0] = new Material(shader);
        for (int i = 1; i < passes.Length; i++)
        {
            float angle = i * Mathf.PI / 4;
            var edge = new Material(shader) { renderQueue = 2981 };
            edge.SetColor("_Tint",UITheme.Main.mint);
            edge.SetVector("_Offset", new Vector4(Mathf.Cos(angle), Mathf.Sin(angle), 0, 0) * 2);
            edge.SetInt("_Compare", (int)CompareFunction.NotEqual);
            edge.SetInt("_Pass", (int)StencilOp.Keep);
            edge.SetInt("_Write", (int)ColorWriteMask.All);
            passes[i] = edge;
        }
    }

    public void SetTarget(Component target)
    {
        meshes = target.GetComponentsInChildren<MeshFilter>();
    }

    public void Draw(Camera camera)
    {
        foreach (var filter in meshes)
        {
            if (!filter || !filter.sharedMesh || !filter.gameObject.activeInHierarchy) continue;
            var renderer = filter.GetComponent<MeshRenderer>();
            if (!renderer || !renderer.enabled) continue;
            foreach (var material in passes)
            {
                var settings = new RenderParams(material)
                {
                    camera = camera, layer = filter.gameObject.layer,
                    worldBounds = renderer.bounds, shadowCastingMode = ShadowCastingMode.Off
                };
                for (int i = 0; i < filter.sharedMesh.subMeshCount; i++)
                    Graphics.RenderMesh(settings, filter.sharedMesh, i, filter.transform.localToWorldMatrix);
            }
        }
    }

    public void Dispose()
    {
        foreach (var material in passes) Object.Destroy(material);
    }
}
