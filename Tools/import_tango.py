"""Convert two locally supplied VISGRAF-layout ZXY BVH files to optional Sengine tracks."""
from pathlib import Path
import numpy as np,sys,io,re
from scipy.spatial.transform import Rotation as R

def load(file):
    header,motion=Path(file).read_text().split('MOTION')
    n=int(re.search(r'Frames:\s*(\d+)',motion)[1])
    if not np.isclose(float(re.search(r'Frame Time:\s*([\d.]+)',motion)[1]),.01):raise ValueError('100 Hz required')
    stack=[];nodes={}
    for line in header.splitlines():
        w=line.split()
        if not w:continue
        if w[0] in ('ROOT','JOINT','End'):stack.append(w[1])
        if w[0]=='CHANNELS' and w[-3:]!=['Zrotation','Xrotation','Yrotation']:raise ValueError('Expected ZXY')
        if w[0]=='OFFSET' and stack[-1]!='Site':nodes[stack[-1]]=(stack[-2] if len(stack)>1 else None,np.array(w[1:],float))
        if w[0]=='}':stack.pop()
    data=np.loadtxt(io.StringIO(motion.strip()),skiprows=2,max_rows=n)
    if len(data)!=n or not np.isfinite(data).all():raise ValueError('Invalid motion')
    p={};r={};mirror=np.diag([-1,1,1])
    for i,(name,(parent,off)) in enumerate(nodes.items()):
        j=3+3*i
        q=R.from_euler('ZXY',data[:,j:j+3],degrees=True)
        r[name]=r[parent]*q if parent else q
        p[name]=p[parent]+r[parent].apply(off) if parent else data[:,:3]
    return {k:v@mirror for k,v in p.items()},{k:R.from_matrix(mirror@v.as_matrix()@mirror) for k,v in r.items()}

def build(files,dest):
    pair=[load(f) for f in files]
    if len(pair[0][0]['Hips'])!=len(pair[1][0]['Hips']):raise ValueError('Pair lengths differ')
    origin=np.mean([p['Hips'][0] for p,r in pair],0)
    for j,(p,r) in enumerate(pair):
        root=(p['Hips']-origin)*.01/.93
        root[:,1]=.99+(p['Hips'][:,1]-np.median(p['Hips'][:,1]))*.009
        q=[r['Hips'],r['Hips'],r['Chest'],r['Chest'],r['Neck'],r['Head']]
        for side in ['Left','Right']:
            q.extend([r[side+'Shoulder'],r[side+'Elbow'],r[side+'Wrist'],r[side+'Hip']*R.from_euler('x',.0372),r[side+'Knee']*R.from_euler('x',-.038),r[side+'Ankle']])
        # Hip-centred end effectors in leg lengths, independent of the performer scale.
        length=sum(np.linalg.norm(p[a][0]-p[b][0]) for a,b in [('LeftHip','LeftKnee'),('LeftKnee','LeftAnkle')])
        if length<1e-5:raise ValueError('Invalid leg length')
        centre=(p['LeftHip']+p['RightHip'])/2
        goals=[(p[side+joint]-centre)/length for side in ['Left','Right'] for joint in ['Shoulder','Elbow','Wrist']]
        data=np.column_stack([root,*[v.as_quat() for v in q],*goals])
        file=Path(dest)/('Tango'+str(j)+'.bytes')
        file.parent.mkdir(parents=True,exist_ok=True)
        file.write_bytes(b'STG2'+data.astype('<f4').tobytes())
        print(file,len(root))

if __name__=='__main__':build(sys.argv[1:3],sys.argv[3])
