using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace Axis75
{
    public sealed partial class Groom
    {
        readonly List<OutfitBinding> clothing=new List<OutfitBinding>();
        internal void Attach(OutfitBinding fit){
            if(!clothing.Contains(fit))clothing.Add(fit);
        }
        internal void Detach(OutfitBinding fit)=>clothing.Remove(fit);

        // A shared posterior height field in bind-pose chest space. Include
        // all visible layers, even if an outfit lives outside the rig tree.
        const int Columns=17,Rows=20;
        const float Pitch=.03f,BaseY=1.08f;
        readonly float[] depth=new float[Columns*Rows],surface=new float[Columns*Rows];
        readonly List<Vector3> garmentPoints=new List<Vector3>();
        Mesh garmentPose;
        bool ReadClothing(Matrix4x4 torso){
            if(clothing.Count==0)return false;
            System.Array.Clear(depth,0,depth.Length);
            bool active=false;
            for(int j=clothing.Count-1;j>=0;j--){
                var fit=clothing[j];
                if(!fit){clothing.RemoveAt(j);continue;}
                var sk=fit.outfit;
                if(!fit.isActiveAndEnabled||!fit.hairContact||fit.wearer!=wearer||
                    !sk||!sk.enabled||!sk.gameObject.activeInHierarchy||!sk.sharedMesh||sk==wearer.Skin)continue;
                if(!garmentPose)garmentPose=new Mesh{hideFlags=HideFlags.HideAndDontSave};
                sk.BakeMesh(garmentPose);
                garmentPose.GetVertices(garmentPoints);
                var t=sk.transform;
                var scale=t.lossyScale;
                if(Abs(scale.x*scale.y*scale.z)<1e-10f)continue;
                var toChest=torso*t.localToWorldMatrix*Matrix4x4.Scale(new Vector3(1/scale.x,1/scale.y,1/scale.z));
                float pad=Clamp(fit.hairPadding,0,.06f);
                foreach(int index in fit.SurfaceIndices(garmentPose)){
                    var p=toChest.MultiplyPoint3x4(garmentPoints[index]);
                    if(p.y<BaseY||p.y>1.61f||p.z>0||p.z<-.38f||Abs(p.x)>.255f)continue;
                    int x=Clamp(RoundToInt(p.x/Pitch)+Columns/2,0,Columns-1);
                    int y=RoundToInt((p.y-BaseY)/Pitch);
                    int k=y*Columns+x;
                    depth[k]=Max(depth[k],pad-p.z);active=true;
                }
            }
            if(!active)return false;
            // Span lock width and sparse garment triangles. Roll the field
            // off above the collar so the attachment at the scalp stays fixed.
            for(int y=0;y<Rows;y++)for(int x=0;x<Columns;x++){
                float back=0;
                for(int v=Max(0,y-2);v<=Min(Rows-1,y+1);v++){
                    for(int u=Max(0,x-1);u<=Min(Columns-1,x+1);u++){
                        back=Max(back,depth[v*Columns+u]-(y-v==2?.028f:0));
                    }
                }
                surface[y*Columns+x]=back;
            }
            return true;
        }
        float ClothLimit(Vector3 point,float bare){
            if(point.y>=1.68f||point.y<BaseY-.06f||Abs(point.x)>.28f)return bare;
            float x=Clamp(point.x/Pitch+Columns/2,0,Columns-1);
            float y=Clamp((point.y-BaseY)/Pitch,0,Rows-1);
            int i=Min(Columns-2,(int)x),j=Min(Rows-2,(int)y);
            int k=j*Columns+i;
            float back=Lerp(Lerp(surface[k],surface[k+1],x-i),
                Lerp(surface[k+Columns],surface[k+Columns+1],x-i),y-j);
            float fall=SmoothStep(0,1,InverseLerp(1.655f,1.572f,point.y));
            return Min(bare,Lerp(.09f,-back-.035f,fall));
        }
    }
}
