using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;

namespace Sengine.HD
{
    // Keep demo lighting local to the loaded scene. Never edit the game's volume profile.
    static class DemoExposure
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= OnLoad;
            SceneManager.sceneLoaded += OnLoad;
            if (SceneManager.sceneCount == 1)
                OnLoad(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        static bool IsDemo(string path) => path switch
        {
            "Assets/Axis75/Demo/Axis75_Demo.unity" => true,
            "Assets/Axis75/Studio/Axis75_Studio.unity" => true,
            "Assets/Axis75Gameplay/Demo/Range.unity" => true,
            "Assets/Axis75Impact/Demo/AnimalFallLab.unity" => true,
            "Assets/Axis75Impact/Demo/AnimalJumpLab.unity" => true,
            "Assets/Axis75Impact/Demo/ImpactLab.unity" => true,
            "Assets/Axis75Impact/Demo/PawLab.unity" => true,
            "Assets/Axis75Impact/Demo/RecoveryLab.unity" => true,
            "Assets/Axis75Impact/Demo/TerrainLab.unity" => true,
            "Assets/Axis75Motion/Demo/Arsenal.unity" => true,
            _ => false
        };

        static void SetLux(Light light, float lux)
        {
            if (!light.TryGetComponent<HDAdditionalLightData>(out _))
                light.gameObject.AddComponent<HDAdditionalLightData>();
            light.lightUnit = LightUnit.Lux;
            light.intensity = lux;

            // HDRP resets directional lights to 100,000 lux on first pipeline startup.
            // Reapply once just before the first camera in this scene renders.
            void Restore(ScriptableRenderContext context, Camera camera)
            {
                if (light && camera.gameObject.scene != light.gameObject.scene) return;
                RenderPipelineManager.beginCameraRendering -= Restore;
                if (light) light.intensity = lux;
            }
            RenderPipelineManager.beginCameraRendering += Restore;
        }

        static void OnLoad(Scene scene, LoadSceneMode mode)
        {
            var pipeline = QualitySettings.renderPipeline;
            if (!pipeline) pipeline = GraphicsSettings.defaultRenderPipeline;
            if (!(pipeline is HDRenderPipelineAsset)
                || mode != LoadSceneMode.Single || !IsDemo(scene.path)) return;

            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var light in root.GetComponentsInChildren<Light>(true))
                {
                    if (light.type != LightType.Directional) continue;
                    float strength = light.intensity;
                    // HDRP may already have initialized the light to its daylight default.
                    if (strength > 100f)
                        strength = light.name == "Rim" ? .76f : light.name == "Fill" ? .44f : 1.18f;
                    SetLux(light, strength * Mathf.PI);
                }
                foreach (var camera in root.GetComponentsInChildren<Camera>(true))
                {
                    if (!camera.TryGetComponent<HDAdditionalCameraData>(out var data))
                        data = camera.gameObject.AddComponent<HDAdditionalCameraData>();
                    data.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color;
                    data.backgroundColorHDR = camera.backgroundColor.linear;
                    // A soft camera fill replaces the Built-in ambient light.
                    var fill = new GameObject("Sengine studio fill").AddComponent<Light>();
                    fill.transform.SetParent(camera.transform, false);
                    fill.type = LightType.Directional;
                    fill.shadows = LightShadows.None;
                    SetLux(fill, 1.65f);
                    var volume = camera.gameObject.AddComponent<Volume>();
                    volume.isGlobal = true;
                    volume.priority = 100;
                    var sky = volume.profile.Add<VisualEnvironment>();
                    sky.skyType.Override(0);
                    sky.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
                    volume.profile.Add<Fog>().enabled.Override(false);
                    volume.profile.Add<Bloom>().intensity.Override(0f);
                    var exposure = volume.profile.Add<Exposure>();
                    exposure.mode.Override(ExposureMode.Fixed);
                    exposure.fixedExposure.Override(-.45f);
                }
            }
        }
    }
}
