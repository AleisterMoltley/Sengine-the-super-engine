using UnityEngine;
using static UnityEngine.Mathf;

namespace Axis75.Gameplay {
    // All five surfaces use the same geometry for rendering and physics.
    public static class TerrainCourse {
        public const float Tread=.42f,Rise=.137f,Grade=.235f;
        public static readonly string[] Names={"Uneven ground","Uphill","Downhill","Stairs up","Stairs down"};
        const int Density=7;
        static float Hill(float x,float z)=>.103f*Sin(z*2.7f+x*1.7f)+.036f*Sin(5.1f*x-3.8f*z)+.045f*Sin(1.7f*z);
        // Triangle interpolation is also an independent oracle for mesh clearance tests.
        public static float Height(int type,float x,float z){
            if(type>=3)return (type==3?1:-1)*Rise*Floor(z/Tread+.5f);
            if(type!=0)return (type==1?1:-1)*Grade*z;
            float a=Floor(x*Density)/Density,b=Floor(z*Density)/Density;
            float u=(x-a)*Density,v=(z-b)*Density,d=1f/Density;
            float p=Hill(a+d,b),q=Hill(a,b+d);
            if(u+v<=1)return Hill(a,b)*(1-u-v)+p*u+q*v;
            return Hill(a+d,b+d)*(u+v-1)+p*(1-v)+q*(1-u);
        }
        public static GameObject Create(int type,Material surface,PhysicsMaterial grip){
            var root=new GameObject(Names[type]);
            void Box(float z,float height,float length,float slope){
                var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
                obj.transform.SetParent(root.transform,false);
                var rotation=Quaternion.Euler(-Atan(slope)*Rad2Deg,0,0);
                obj.transform.SetPositionAndRotation(new Vector3(0,height,z)-rotation*Vector3.up,rotation);
                obj.transform.localScale=new Vector3(9,2,length);
                if(surface)obj.GetComponent<Renderer>().sharedMaterial=surface;
                obj.GetComponent<BoxCollider>().sharedMaterial=grip;
            }
            if(type>=3){
                for(int i=-18;i<52;i++)Box(i*Tread,i*Rise*(type==3?1:-1),Tread,0);
            }else if(type!=0)Box(0,0,50,type==1?Grade:-Grade);
            else{
                int nx=8*Density+1,nz=27*Density+1;
                var verts=new Vector3[nx*nz];var triangles=new int[(nx-1)*(nz-1)*6];
                for(int j=0,k=0;j<nz;j++)for(int i=0;i<nx;i++){
                    int m=j*nx+i;float x=(i-4*Density)/(float)Density,z=(j-6*Density)/(float)Density;
                    verts[m]=new Vector3(x,Hill(x,z),z);
                    if(i==nx-1||j==nz-1)continue;
                    triangles[k++]=m;triangles[k++]=m+nx;triangles[k++]=m+1;
                    triangles[k++]=m+1;triangles[k++]=m+nx;triangles[k++]=m+nx+1;
                }
                var mesh=new Mesh{name="Rolling track",vertices=verts,triangles=triangles};
                mesh.RecalculateNormals();mesh.RecalculateBounds();
                root.AddComponent<MeshFilter>().sharedMesh=mesh;
                root.AddComponent<MeshRenderer>().sharedMaterial=surface;
                var c=root.AddComponent<MeshCollider>();c.sharedMesh=mesh;c.sharedMaterial=grip;
            }
            return root;
        }
        public static PhysicsMaterial Traction()=>new PhysicsMaterial("Track"){
            dynamicFriction=.83f,staticFriction=.96f,frictionCombine=PhysicsMaterialCombine.Maximum,bounciness=0
        };
    }
}
