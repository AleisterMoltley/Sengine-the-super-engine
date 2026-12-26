using UnityEngine;
using UnityEditor;
using Axis75.Animals;
using System.IO;
using System.Linq;

namespace Axis75.Editor
{
    public static class CharacterAssets
    {
        public static string Folder(string parent,string name){
            string folder=AssetDatabase.GenerateUniqueAssetPath(parent+"/"+name);
            return AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder(parent,Path.GetFileName(folder)));
        }
        public static string NewFolder(string name){
            if(!AssetDatabase.IsValidFolder("Assets/AxisCharacters"))AssetDatabase.CreateFolder("Assets","AxisCharacters");
            return Folder("Assets/AxisCharacters",name);
        }
        public static void Store(GameObject go,string folder){
            void Keep(Object asset,string filename){
                if(!asset||EditorUtility.IsPersistent(asset))return;
                AssetDatabase.CreateAsset(asset,AssetDatabase.GenerateUniqueAssetPath(folder+"/"+filename));
            }
            var hair=go.GetComponent<Groom>();
            if(hair){
                Keep(hair.NearMesh,"Near.asset");Keep(hair.MidMesh,"Mid.asset");
                hair.RetainAssets();
            }
            foreach(var renderer in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
                Keep(renderer.sharedMesh,renderer.name+".asset");
                foreach(var mat in renderer.sharedMaterials){
                    if(!mat||EditorUtility.IsPersistent(mat))continue;
                    Keep(mat.mainTexture,renderer.name+" Palette.asset");
                    Keep(mat,renderer.name+".mat");
                }
            }
            go.GetComponent<AnimalRig>()?.RetainAssets();
            AssetDatabase.SaveAssets();
        }
        public static GameObject Save(GameObject go,string folder){
            Store(go,folder);
            var prefab=PrefabUtility.SaveAsPrefabAsset(go,folder+"/"+go.name+".prefab");
            if(!prefab)throw new IOException("AXIS 75 – could not save "+folder);
            return prefab;
        }
    }

    public sealed class CharacterStudio:EditorWindow
    {
        [SerializeField] AnimalShape shape;
        [SerializeField] Species species;
        [SerializeField] bool lite;
        [SerializeField] int first,second=1;
        [SerializeField] float mix;
        [SerializeField] Material material;
        [SerializeField] float coatLength;
        Vector2 scroll;
        [MenuItem("Tools/Axis 75/Charakterstudio",false,1)]
        public static void ShowWindow()=>GetWindow<CharacterStudio>("AXIS 75");
        static GameObject Find(string prefab){
            string path=AssetDatabase.FindAssets(prefab+" t:Prefab").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p=>p.EndsWith("/"+prefab+".prefab"));
            return string.IsNullOrEmpty(path)?null:AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }
        void Preset(){
            var names=AnimalBreeds.Names(species);
            shape=AnimalShape.Blend(AnimalBreeds.Get(names[first]),AnimalBreeds.Get(names[second]),mix);
            coatLength=shape.fluff<=0?0:.4f+8.8f*shape.fluff;
        }
        void Place(GameObject prefab){
            if(!prefab){Debug.LogError("AXIS 75 – Basisprefab fehlt.");return;}
            var loaded=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(loaded,"AXIS 75");
            Selection.activeGameObject=loaded;
            if(SceneView.lastActiveSceneView)SceneView.lastActiveSceneView.FrameSelected();
        }
        void OnGUI(){
            if(shape==null)Preset();
            scroll=EditorGUILayout.BeginScrollView(scroll);
            GUILayout.Label("Mensch   /   Basiskörper",EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if(GUILayout.Button("Weiblich"))Place(Find("Axis_Female_Base"));
            if(GUILayout.Button("Männlich"))Place(Find("Axis_Male_Base"));
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.HelpBox("Größe, Gewicht und Form im Body Profile anpassen. Haare und Fell im Groom bearbeiten.",MessageType.Info);
            EditorGUILayout.Space(9);GUILayout.Label("Hund und Katze   /   Zuchtprofile",EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            var next=(Species)GUILayout.Toolbar((int)species,new[]{"Hund","Katze"});
            if(next!=species){species=next;first=0;second=1;mix=0;}
            var names=AnimalBreeds.Names(species);
            first=EditorGUILayout.Popup("Profil A",first,names);
            second=EditorGUILayout.Popup("Profil B",second,names);
            mix=EditorGUILayout.Slider("Mischung",mix,0,1);
            if(EditorGUI.EndChangeCheck())Preset();
            if(GUILayout.Button("Profilwerte neu laden"))Preset();
            lite=EditorGUILayout.Toggle("Leichte Variante",lite);
            material=(Material)EditorGUILayout.ObjectField("Lit-Vorlage",material,typeof(Material),false);
            coatLength=EditorGUILayout.Slider("Felllänge in cm",coatLength,0,14);
            if(GUILayout.Button("Prefab speichern und in Szene setzen",GUILayout.Height(32))){
                var template=material;var exemplar=Find("Axis_Dog");
                if(!template&&exemplar)template=exemplar.GetComponent<AnimalRig>().Body.sharedMaterial;
                var rig=AnimalRig.Create(shape,template,lite);
                try{
                    rig.name="Axis_"+names[first]+(mix>0?"_"+names[second]:"");
                    var groom=rig.GetComponent<Groom>();
                    if(!Mathf.Approximately(groom.lengthCm,coatLength))groom.SetLength(coatLength);
                    Place(CharacterAssets.Save(rig.gameObject,CharacterAssets.NewFolder(rig.name)));
                }finally{DestroyImmediate(rig.gameObject);}
            }
            EditorGUILayout.Space(8);GUILayout.Label("Proportionen und Zeichnung",EditorStyles.boldLabel);
            var so=new SerializedObject(this);so.Update();var field=so.FindProperty("shape");var last=field.GetEndProperty();
            if(field.NextVisible(true))do{
                if(SerializedProperty.EqualContents(field,last))break;
                if(field.name!="species")EditorGUILayout.PropertyField(field,true);
            }while(field.NextVisible(false));
            so.ApplyModifiedProperties();EditorGUILayout.EndScrollView();
        }
    }
    [CustomEditor(typeof(BodyProfile))]
    public sealed class BodyInspector:UnityEditor.Editor
    {
        public override void OnInspectorGUI(){
            if(!DrawDefaultInspector())return;
            var profile=(BodyProfile)target;
            if(Application.isPlaying||!profile.Skin)return;
            Undo.RecordObjects(new Object[]{profile.Skin,profile.transform,profile.Marker(false),profile.Marker(true)},"AXIS 75");
            profile.ResetDynamics();profile.Apply();
            foreach(var o in new Object[]{profile.Skin,profile.transform,profile.Marker(false),profile.Marker(true)})
                PrefabUtility.RecordPrefabInstancePropertyModifications(o);
        }
    }
    [CustomEditor(typeof(Groom))]
    public sealed class GroomInspector:UnityEditor.Editor
    {
        public override void OnInspectorGUI(){
            DrawDefaultInspector();var hair=(Groom)target;
            if(hair.NearMesh)GUILayout.Label($"Nah   {hair.NearMesh.vertexCount:N0}     Mittel   {hair.MidMesh.vertexCount:N0}    Vertices");
            EditorGUILayout.HelpBox("Form und Farbe mit der Schaltfläche übernehmen. Im Editor entstehen neue Assets in Assets/AxisCharacters. Wind und Flexibilität reagieren im Spiel direkt.",MessageType.Info);
            using(new EditorGUI.DisabledScope(EditorUtility.IsPersistent(hair))){
                bool salon=!hair.GetComponent<AnimalRig>()&&Groom.IsSalonStyle(hair.style);
                bool preset=salon&&GUILayout.Button("Frisur mit empfohlenen Einstellungen aufbauen");
                if(preset||GUILayout.Button("Haare oder Fell neu aufbauen")){
                    if(!Application.isPlaying){Undo.RecordObject(hair,"AXIS 75");if(hair.Renderer)Undo.RecordObject(hair.Renderer,"AXIS 75");}
                    if(preset)hair.SetStyle(hair.style);else hair.Rebuild();
                    if(!Application.isPlaying){
                        CharacterAssets.Store(hair.gameObject,CharacterAssets.NewFolder(hair.name+"_Groom"));
                        PrefabUtility.RecordPrefabInstancePropertyModifications(hair);PrefabUtility.RecordPrefabInstancePropertyModifications(hair.Renderer);
                        EditorUtility.SetDirty(hair);EditorUtility.SetDirty(hair.Renderer);
                    }
                }
            }
            if(EditorUtility.IsPersistent(hair)){GUILayout.Label("Zum Ändern das Prefab öffnen.");return;}
            EditorGUILayout.Space(9);GUILayout.Label("Vorbereitete Varianten",EditorStyles.boldLabel);
            if(!Application.isPlaying&&GUILayout.Button("Aktuelles Mesh als Variante merken")){
                Undo.RecordObject(hair,"AXIS 75");
                string title=(hair.VariantCount+1)+"   "+(hair.GetComponent<AnimalRig>()?"Fell":hair.style.ToString())+"   "+hair.lengthCm.ToString("0.#")+" cm";
                if(!hair.StoreVariant(title))Debug.LogWarning("Zuerst das Mesh im Editor aufbauen.");
                PrefabUtility.RecordPrefabInstancePropertyModifications(hair);EditorUtility.SetDirty(hair);
            }
            for(int i=0;i<hair.VariantCount;i++){
                EditorGUILayout.BeginHorizontal();
                if(GUILayout.Button(hair.VariantName(i))){
                    if(!Application.isPlaying)Undo.RecordObjects(new Object[]{hair,hair.Renderer},"AXIS 75");
                    if(!hair.UseVariant(i))Debug.LogWarning("Diese Variante ist für ein anderes Ausgangsmesh gespeichert.");
                    else if(!Application.isPlaying){
                        PrefabUtility.RecordPrefabInstancePropertyModifications(hair);PrefabUtility.RecordPrefabInstancePropertyModifications(hair.Renderer);
                        EditorUtility.SetDirty(hair);EditorUtility.SetDirty(hair.Renderer);
                    }
                }
                if(!Application.isPlaying&&GUILayout.Button("×",GUILayout.Width(28))){
                    Undo.RecordObject(hair,"AXIS 75");hair.RemoveVariant(i);PrefabUtility.RecordPrefabInstancePropertyModifications(hair);EditorUtility.SetDirty(hair);
                }
                EditorGUILayout.EndHorizontal();
            }
        }
    }
}
