using UnityEngine;
using UnityEngine.UI;

namespace SnowTrails
{
    // Exact left-to-right Figma readability scrim: .92 -> .5 at70% ->0.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SnowReadabilityGradient:MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;float radius=Mathf.Min(15,r.height/2);const int slices=40;
            for(int i=0;i<=slices;i++)
            {
                float t=i/(float)slices,x=t*r.width,edge=Mathf.Min(x,r.width-x),trim=0;
                if(edge<radius)trim=radius-Mathf.Sqrt(Mathf.Max(0,radius*radius-(radius-edge)*(radius-edge)));
                float a=t<=.7f?Mathf.Lerp(.92f,.5f,t/.7f):Mathf.Lerp(.5f,0,(t-.7f)/.3f);
                var c=new Color(1,1,1,a);
                vh.AddVert(new Vector2(r.xMin+x,r.yMin+trim),c,Vector2.zero);
                vh.AddVert(new Vector2(r.xMin+x,r.yMax-trim),c,Vector2.zero);
                if(i>0){int j=i*2;vh.AddTriangle(j-2,j-1,j+1);vh.AddTriangle(j-2,j+1,j);}
            }
        }
    }
}
