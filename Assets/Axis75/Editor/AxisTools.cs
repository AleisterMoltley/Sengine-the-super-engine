using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using System.IO;
using System.Linq;
namespace Axis75.Editor
{
    public static class AxisTools
    {
        [MenuItem("Tools/Axis 75/Materialien an Render Pipeline anpassen")]
        public static void AdaptMaterials()
        {
            var pipeline=GraphicsSettings.currentRenderPipeline;
            string type=pipeline?pipeline.GetType().Name:"";
            var shader=Shader.Find(!pipeline?"Standard":type.Contains("HDRender")?"HDRP/Lit":"Universal Render Pipeline/Lit");
            if(!shader){Debug.LogError("AXIS 75: Kein kompatibler Lit-Shader gefunden.");return;}
            string folder=Path.GetDirectoryName(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("AxisTools t:MonoScript")
                .First(g=>AssetDatabase.GUIDToAssetPath(g).EndsWith("/Axis75/Editor/AxisTools.cs"))));
            folder=Path.GetDirectoryName(folder).Replace('\\','/');
            foreach(string guid in AssetDatabase.FindAssets("t:Material",new[]{folder})){
                var m=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if(!m || m.shader==shader)continue;
                Color c=m.HasProperty("_BaseColor")?m.GetColor("_BaseColor"):m.HasProperty("_Color")?m.GetColor("_Color"):Color.white;
                float gloss=m.HasProperty("_Smoothness")?m.GetFloat("_Smoothness"):m.HasProperty("_Glossiness")?m.GetFloat("_Glossiness"):.5f;
                var tex=m.mainTexture;Undo.RecordObject(m,"AXIS 75 Material");m.shader=shader;m.mainTexture=tex;
                m.SetColor(m.HasProperty("_BaseColor")?"_BaseColor":"_Color",c);
                m.SetFloat(m.HasProperty("_Smoothness")?"_Smoothness":"_Glossiness",gloss);
                EditorUtility.SetDirty(m);
            }
            AssetDatabase.SaveAssets();Debug.Log("AXIS 75: "+shader.name);
        }
        [MenuItem("Tools/Axis 75/Gewähltes Rig für Retargeting vorbereiten")]
        public static void Prepare()
        {
            var go=Selection.activeGameObject;
            if(!go || !go.TryGetComponent<AxisRig>(out _)){Debug.LogWarning("Zuerst das prozedurale AXIS-Prefab in der Szene auswählen.");return;}
            var comp=go.GetComponent<AxisRetarget>();
            if(!comp)comp=Undo.AddComponent<AxisRetarget>(go);
            Undo.RecordObject(comp,"Assign source avatar");
            var path=AssetDatabase.FindAssets("Axis75Human t:Avatar").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(f=>f.EndsWith("/Axis75Human.asset"));
            if(path!=null)comp.sourceAvatar=AssetDatabase.LoadAssetAtPath<Avatar>(path);
            PrefabUtility.RecordPrefabInstancePropertyModifications(comp);
        }
    }
}
