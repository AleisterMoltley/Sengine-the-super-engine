using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Axis75.Editor
{
    // Solve once in posed space. The player only evaluates the resulting sparse shapes.
    public static class JointCorrections
    {
        static float E(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
        struct Edge { public int a,b;public float target; }
        static Matrix4x4 Map(BoneWeight w,Matrix4x4[] m){
            var a=m[w.boneIndex0];var b=m[w.boneIndex1];var c=m[w.boneIndex2];var d=m[w.boneIndex3];
            var r=Matrix4x4.identity;
            for(int i=0;i<3;i++)for(int j=0;j<4;j++)r[i,j]=a[i,j]*w.weight0+b[i,j]*w.weight1+c[i,j]*w.weight2+d[i,j]*w.weight3;
            return r;
        }
        public static void Build(Mesh mesh,AxisRig rig){
            var bind=mesh.bindposes;var weights=mesh.boneWeights;var v=mesh.vertices;var normal=mesh.normals;var tri=mesh.triangles;
            var transforms=new Matrix4x4[bind.Length];
            var graph=new List<Edge>();var visited=new HashSet<long>();int count=v.Length;
            for(int j=0;j<tri.Length;j+=3)for(int k=0;k<3;k++){
                int a=tri[j+k],b=tri[j+(k+1)%3];if(a>b)(a,b)=(b,a);
                if(visited.Add(((long)a<<32)+b))graph.Add(new Edge{a=a,b=b,target=(v[b]-v[a]).magnitude});
            }
            for(int mode=0;mode<3;mode++){
                rig.Sample(.05f,0,0,mode==2?1:0);
                if(mode==1)for(int side=0;side<2;side++){
                    int s=side==0?-1:1,idx=9+side*34;
                    rig.Joint(idx).localRotation=Quaternion.Euler(0,-s*8,30*s);
                    rig.Joint(idx+1).rotation=rig.transform.rotation*Quaternion.FromToRotation(Vector3.right*s,new Vector3(.239f*s,.971f,.034f))*Quaternion.Euler(-s*38,0,0);
                }
                for(int i=0;i<bind.Length;i++)transforms[i]=rig.transform.worldToLocalMatrix*rig.Joint(i).localToWorldMatrix*bind[i];
                var posed=new Vector3[count];var inv=new Matrix4x4[count];var mobility=new float[count];var work=new Vector3[count];
                for(int i=0;i<count;i++){
                    var mat=Map(weights[i],transforms);posed[i]=work[i]=mat.MultiplyPoint3x4(v[i]);inv[i]=mat.inverse;
                    float x=Abs(v[i].x),y=v[i].y;
                    mobility[i]=mode==2?E(.627f,.783f,y)*E(1.132f,1.005f,y)*E(0,.045f,x):
                        E(.026f,.113f,x)*E(.421f,.294f,x)*E(1.149f,1.308f,y);
                }
                var edges=graph.FindAll(l=>mobility[l.a]+mobility[l.b]>.0001f).ToArray();
                var sum=new Vector3[count];var num=new int[count];
                foreach(var e in edges){num[e.a]++;num[e.b]++;}
                var region=new List<int>();for(int i=0;i<count;i++)if(mobility[i]>.00001f)region.Add(i);
                for(int pass=0;pass<225;pass++){
                    for(int e=0;e<edges.Length;e++){
                        var link=edges[(pass&1)==0?e:edges.Length-1-e];int a=link.a,b=link.b;
                        Vector3 diff=work[b]-work[a];float d=Max(.000001f,diff.magnitude);
                        var correction=diff*(.29f*(1-link.target/d));
                        work[a]+=mobility[a]*correction;work[b]-=mobility[b]*correction;
                    }
                    foreach(int i in region)sum[i]=Vector3.zero;
                    foreach(var e in edges){
                        sum[e.a]+=work[e.b];sum[e.b]+=work[e.a];
                    }
                    foreach(int i in region){
                        float m=mobility[i];
                        Vector3 next=Vector3.Lerp(work[i],sum[i]/num[i],.22f*m);
                        next=Vector3.Lerp(next,posed[i],.001f+.030f*(1-m));
                        work[i]=posed[i]+Vector3.ClampMagnitude(next-posed[i],(mode==2?.046f:.045f)*m);
                    }
                }
                for(int side=0;side<2;side++){
                    var delta=new Vector3[count];var blend=(Vector3[])v.Clone();
                    foreach(int i in region){
                        if((v[i].x>0)!=(side==1))continue;
                        delta[i]=Vector3.ClampMagnitude(inv[i].MultiplyVector(work[i]-posed[i]),.060f*mobility[i]);
                        blend[i]+=delta[i];
                    }
                    // Low-pass the *correction*, preserving fine detail of the underlying body.
                    for(int pass=0;pass<(mode==2?23:14);pass++){
                        foreach(int i in region)sum[i]=Vector3.zero;
                        foreach(var e in edges){sum[e.a]+=delta[e.b];sum[e.b]+=delta[e.a];}
                        foreach(int i in region){
                            if((v[i].x>0)!=(side==1))continue;
                            delta[i]=Vector3.Lerp(delta[i],sum[i]/num[i],.66f);
                            blend[i]=v[i]+delta[i];
                        }
                    }
                    mesh.vertices=blend;mesh.RecalculateNormals();var dn=mesh.normals;
                    for(int j=0;j<count;j++)dn[j]-=normal[j];
                    mesh.vertices=v;mesh.normals=normal;
                    mesh.AddBlendShapeFrame((mode==0?"ArmLow":mode==1?"ArmHigh":"ThighFold")+(side==0?"L":"R"),100,delta,dn,null);
                }
            }
            mesh.RecalculateBounds();rig.ResetPose();
        }
    }
}
