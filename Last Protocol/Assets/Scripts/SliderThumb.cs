using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class SliderThumb : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var rect = rectTransform.rect;
        mesh.AddVert(rect.center,color,Vector2.zero);
        const int sides = 32;
        for (int i=0;i<=sides;i++)
        {
            float angle = i*2*Mathf.PI/sides;
            var point = new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
            mesh.AddVert(rect.center+point*rect.width*.5f,color,Vector2.zero);
            if (i>0) mesh.AddTriangle(0,i+1,i);
        }
    }
}