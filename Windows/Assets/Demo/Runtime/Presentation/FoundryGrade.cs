using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NightShift
{
    internal sealed class FoundryGrade : MonoBehaviour
    {
        private VolumeProfile profile;
        private ColorAdjustments grade;
        ChromaticAberration fringe;
        float fringeTime;
        internal void SteelImpact(){
            if(profile==null||showroom)return;
            if(!fringe)fringe=profile.Add<ChromaticAberration>();
            fringeTime=Time.unscaledTime+.14f;
            fringe.intensity.Override(.16f);
        }
        void LateUpdate(){
            if(fringe)fringe.intensity.value=.16f*Mathf.Pow(Mathf.Clamp01((fringeTime-Time.unscaledTime)/.14f),2);
        }
        private Bloom bloom;
        private Vignette vignette;
        private Light sun;
        private bool outdoors = true;
        private bool showroom,day;
        // Shared by the stage setup and the transient combat grade.
        float CombatEV => day ? .48f : .35f;
        float CombatContrast => day ? 8f : 10f;
        Tonemapping tone;
        Texture savedSky;
        DefaultReflectionMode savedReflection;
        AmbientMode savedAmbient;
        void SetDay(bool active){
            if(active==day)return;
            day=active;
            if(active){
                savedSky=RenderSettings.customReflectionTexture;
                savedReflection=RenderSettings.defaultReflectionMode;
                savedAmbient=RenderSettings.ambientMode;
                var sky=Resources.Load<Cubemap>("NightShift/Shear02/Shop");
                RenderSettings.ambientMode=AmbientMode.Trilight;
                RenderSettings.defaultReflectionMode=DefaultReflectionMode.Custom;
                RenderSettings.customReflectionTexture=sky;
                Shader.SetGlobalTexture("_Shop",sky);
            }else{
                RenderSettings.customReflectionTexture=savedSky;
                RenderSettings.defaultReflectionMode=savedReflection;
                RenderSettings.ambientMode=savedAmbient;
                Shader.SetGlobalTexture("_Shop",null);
            }
        }

        internal static FoundryGrade Attach(Camera camera, Light worldSun)
        {
            var lighting = camera.gameObject.AddComponent<FoundryGrade>();
            lighting.Initialize(camera, worldSun);
            return lighting;
        }

        private void Initialize(Camera camera, Light worldSun)
        {
            sun = worldSun;
            var data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            var volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Foundry Grade";
            volume.sharedProfile = profile;
            tone=profile.Add<Tonemapping>();tone.mode.Override(TonemappingMode.Neutral);
            grade = profile.Add<ColorAdjustments>();
            bloom = profile.Add<Bloom>();
            vignette = profile.Add<Vignette>();
            bloom.scatter.Override(.5f);bloom.highQualityFiltering.Override(!Application.isMobilePlatform);
            vignette.smoothness.Override(.42f);
            SetWorld(true);
        }

        private enum Palette { Yard, Steel, Fire, Hydro, Dusk }
        private Palette palette;
        internal void SetWorld(bool openAir, int stage = 0)
        {
            outdoors = openAir;
            palette = stage switch
            {
                1 or 2 or 6 or 8 or 9 or 14 or 21 or 22 or 24 => Palette.Steel,
                3 or 10 or 16 or 19 or 27 or 29 => Palette.Fire,
                4 or 7 or 11 or 12 or 13 or 15 or 18 or 20 or 23 or 26 or 28 => Palette.Hydro,
                17 or 25 or 30 => Palette.Dusk,
                _ => Palette.Yard
            };
            (float pitch, float yaw, Color32 key, float power) = palette switch
            {
                Palette.Steel => (42f, 88f, new Color32(252, 242, 212,255), 1.31f),
                Palette.Fire => (34f, -49f, new Color32(255, 191, 140,255), 1.72f),
                Palette.Hydro => (51f, 104f, new Color32(216, 239, 255,255), 1.24f),
                Palette.Dusk => (32f, 82f, new Color32(255, 184, 132,255), 1.80f),
                _ => (38f, 68f, new Color32(255, 224, 188,255), 1.76f)
            };
            SetDay(stage==2);if(day){pitch=44; yaw=58; key=Mathf.CorrelatedColorTemperatureToRGB(5500);power=2.0f;}
            sun.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            sun.shadows=LightShadows.Soft;sun.color = key;
            sun.intensity = power;
            sun.shadowStrength = day?.98f:.82f;
            if (!showroom) Apply();
        }

        internal void SetShowroom(bool visible)
        {
            showroom = visible;
            Apply();
        }

        private void Apply()
        {
            RenderSettings.ambientSkyColor = showroom ? new Color32(146, 162, 208, 255)
                : new Color32(168, 178, 198, 255);
            RenderSettings.ambientEquatorColor = showroom ? new Color32(128, 134, 166, 255)
                : new Color32(174, 164, 152, 255);
            RenderSettings.ambientGroundColor = showroom ? new Color32(132, 114, 108, 255)
                : new Color32(138, 126, 116, 255);
            if (!showroom)
            {
                bool copper = palette == Palette.Fire || palette == Palette.Dusk;
                RenderSettings.ambientSkyColor = copper ? new Color32(146, 161, 205,255) : new Color32(152, 177, 226,255);
                RenderSettings.ambientEquatorColor = palette == Palette.Hydro ? new Color32(148, 167, 174,255)
                    : copper ? new Color32(156, 139, 161,255) : new Color32(154, 157, 183,255);
                RenderSettings.ambientGroundColor = copper ? new Color32(161,104,82,255) : new Color32(142,121,107,255);
            }
            RenderSettings.ambientIntensity = showroom ? 0.98f : .81f;
            grade.postExposure.Override(showroom ? .01f : CombatEV);
            grade.contrast.Override(showroom ? 17f : CombatContrast);
            grade.saturation.Override(showroom ? 4f : 6f);
            bloom.threshold.Override(1.10f);
            bloom.intensity.Override(showroom ? .32f : .56f);
            vignette.intensity.Override(showroom ? .12f : .105f);
            tone.mode.Override(!showroom?TonemappingMode.ACES:TonemappingMode.Neutral);
            if(day&&!showroom){
                RenderSettings.ambientSkyColor=new Color32(193,215,240,255);
                RenderSettings.ambientEquatorColor=new Color32(167,190,213,255);
                RenderSettings.ambientGroundColor=new Color32(133,148,160,255);
                bloom.threshold.Override(1.10f);
                RenderSettings.ambientSkyColor*=.91f; RenderSettings.ambientEquatorColor*=.91f;
                RenderSettings.ambientGroundColor*=.91f;
                FocusAttack(0,0);
            }
        }

        // Pull the surroundings down during a windup, without tinting the UI or
        // changing the player's daylight baseline between moves.
        internal void FocusAttack(float wind,float impact)
        {
            if(showroom || profile==null) return;
            grade.postExposure.value=CombatEV-.04f*wind;
            grade.contrast.value=CombatContrast+3*wind;
            if(day){
                bloom.intensity.value=.58f+.05f*impact;
                vignette.intensity.value=.05f+.04f*wind;
                return;
            }
            bloom.intensity.value=.56f+.1f*impact;
            vignette.intensity.value=.105f+.055f*wind+.028f*impact;
        }

        private void OnDestroy()
        {
            SetDay(false);if (profile == null) return;
            foreach (VolumeComponent component in profile.components) Destroy(component);
            Destroy(profile);
        }
    }
}
