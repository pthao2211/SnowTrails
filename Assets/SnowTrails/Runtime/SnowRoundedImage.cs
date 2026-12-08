using UnityEngine;
using UnityEngine.UI;

namespace SnowTrails
{
    // Keeps editable image content and the authored Figma corner radius in one Graphic.
    public sealed class SnowRoundedImage:Image
    {
        public float cornerRadius=17;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            if(!sprite){base.OnPopulateMesh(vh);return;}
            vh.Clear();var r=GetPixelAdjustedRect();var uv=UnityEngine.Sprites.DataUtility.GetOuterUV(sprite);
            float radius=Mathf.Clamp(cornerRadius,0,Mathf.Min(r.width,r.height)/2);const int steps=12,n=steps*4;
            vh.AddVert(r.center,color,new Vector2((uv.x+uv.z)/2,(uv.y+uv.w)/2));
            for(int i=0;i<=n;i++)
            {
                int index=i%n,corner=index/steps;float a=(corner*90+(index%steps)*90f/(steps-1))*Mathf.Deg2Rad;
                var centre=new Vector2(corner==0||corner==3?r.xMax-radius:r.xMin+radius,corner<2?r.yMax-radius:r.yMin+radius);
                var p=centre+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius;
                var tex=new Vector2(Mathf.Lerp(uv.x,uv.z,Mathf.InverseLerp(r.xMin,r.xMax,p.x)),Mathf.Lerp(uv.y,uv.w,Mathf.InverseLerp(r.yMin,r.yMax,p.y)));
                vh.AddVert(p,color,tex);if(i>0)vh.AddTriangle(0,i,i+1);
            }
        }
    }
}
