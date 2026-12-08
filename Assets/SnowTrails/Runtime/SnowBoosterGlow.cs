using UnityEngine;
using UnityEngine.UI;

namespace SnowTrails
{
    // Native UI mesh: a soft halo and four small glints, with no raster backdrop.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SnowBoosterGlow:MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();var r=rectTransform.rect;Vector2 centre=r.center;float radius=Mathf.Min(r.width,r.height)*.5f;
            Color inner=color;inner.a=.26f;Color outer=color;outer.a=0;
            mesh.AddVert(centre,inner,Vector2.zero);
            const int segments=64;
            for(int i=0;i<=segments;i++){float angle=i*Mathf.PI*2/segments;mesh.AddVert(centre+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius,outer,Vector2.zero);}
            for(int i=0;i<segments;i++)mesh.AddTriangle(0,i+1,i+2);
            Glint(mesh,centre+new Vector2(-59,16),6);Glint(mesh,centre+new Vector2(56,-12),5);Glint(mesh,centre+new Vector2(40,49),4);Glint(mesh,centre+new Vector2(-36,-48),3);
        }
        void Glint(VertexHelper mesh,Vector2 p,float size)
        {
            int i=mesh.currentVertCount;Color c=color;c.a=.72f;
            mesh.AddVert(p+new Vector2(0,size),c,Vector2.zero);mesh.AddVert(p+new Vector2(size*.5f,0),c,Vector2.zero);mesh.AddVert(p+new Vector2(0,-size),c,Vector2.zero);mesh.AddVert(p+new Vector2(-size*.5f,0),c,Vector2.zero);mesh.AddTriangle(i,i+1,i+2);mesh.AddTriangle(i,i+2,i+3);
        }
    }
}
