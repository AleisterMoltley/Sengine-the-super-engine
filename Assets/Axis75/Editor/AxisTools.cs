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
            string name=!pipeline?"Standard":pipeline.GetType().Name switch {
                "HDRenderPipelineAsset"=>"HDRP/Lit",
                "UniversalRenderPipelineAsset"=>"Universal Render Pipeline/Lit",
                _=>throw new System.NotSupportedException("Unsupported pipeline: "+pipeline.name)
            };
            var shader=Shader.Find(name);
            if(!shader)throw new System.InvalidOperationException("Missing shader: "+name);
            // Restrict conversion to shipped assets, even if a game adds its own materials.
            var index=AssetDatabase.GUIDToAssetPath("704fb7d085554b099197385f85d94c2a");
            int converted=0;
            foreach(string row in File.ReadLines(index)){
                var path=AssetDatabase.GUIDToAssetPath(row.Split(' ')[0]);
                var m=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!m){Debug.LogWarning("Missing Sengine material: "+row);continue;}
                if(m.shader==shader)continue;
                string old=m.shader.name;
                if(old!="Standard"&&old!="HDRP/Lit"&&old!="Universal Render Pipeline/Lit"){
                    Debug.LogWarning("Skipped custom shader on "+path);continue;
                }
                var color=m.color;
                var texture=m.mainTexture;
                var scale=m.mainTextureScale;
                var offset=m.mainTextureOffset;
                float gloss=m.GetFloat(old=="Standard"?"_Glossiness":"_Smoothness");
                float metal=m.GetFloat("_Metallic");
                var emission=m.GetColor(old=="HDRP/Lit"?"_EmissiveColor":"_EmissionColor");
                Undo.RecordObject(m,"Convert Sengine material");
                var defaults=new Material(shader);
                m.shader=shader;
                m.CopyPropertiesFromMaterial(defaults);
                Object.DestroyImmediate(defaults);
                m.color=color;
                m.mainTexture=texture;
                m.mainTextureScale=scale;
                m.mainTextureOffset=offset;
                m.SetFloat(name=="Standard"?"_Glossiness":"_Smoothness",gloss);
                m.SetFloat("_Metallic",metal);
                m.SetColor(name=="HDRP/Lit"?"_EmissiveColor":"_EmissionColor",emission);
                if(name!="HDRP/Lit"&&emission.maxColorComponent>0)m.EnableKeyword("_EMISSION");
                var editor=UnityEditor.Editor.CreateEditor(m) as MaterialEditor;
                if(editor){
                    editor.customShaderGUI?.ValidateMaterial(m);
                    Object.DestroyImmediate(editor);
                }
                EditorUtility.SetDirty(m);
                converted++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"Sengine: converted {converted} materials to {name}.");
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
