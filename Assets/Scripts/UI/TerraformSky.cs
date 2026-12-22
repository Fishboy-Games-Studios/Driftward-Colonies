/*
╔═ TerraformSky.cs ═════════════════════════════════════════════════════════════════════
║  visuals · terraforming
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      FullGame, MoneyLoopTest scenes  →  skybox
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using Driftward.Economy;
using UnityEngine;

namespace Driftward.UI
{
    /*
    ┏━ TerraformSky ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  tints a copied procedural sky as Fresh Air and Living Soil grow
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      economy                     ColonyEconomy
    ┃      skyProject                  string   "fresh_air"
    ┃      dustySky, clearSky          Color
    ┃      dustyAtmosphere             float    1.8
    ┃      clearAtmosphere             float    1
    ┃      groundProject               string   "living_soil"
    ┃      dustyGround, livingGround   Color
    ┃      fadeSpeed                   float    1.5, min 0.1
    ┃      nightBrightness             float    0.3, 0 to 1
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      any scene object   needs Skybox/Procedural
    */
    public class TerraformSky : MonoBehaviour
    {
        private const float BareGroundShade = 0.7f;
        private const float NightFadePerSecond = 0.5f;

        [SerializeField] private ColonyEconomy economy;

        // Unity's procedural sky works backwards from what you'd expect: the
        // higher a channel of the tint, the LESS of that color the air
        // scatters. So a low red tint gives a dusty orange sky, and 0.5 gray
        // gives Unity's normal blue one.
        [Header("Fresh Air: the sky")]
        [Tooltip("Id of the project that clears the sky.")]
        [SerializeField] private string skyProject = "fresh_air";
        [SerializeField] private Color dustySky = new Color(0.25f, 0.62f, 0.85f);
        [SerializeField] private Color clearSky = new Color(0.5f, 0.5f, 0.5f);
        [Tooltip("How thick and hazy the air looks, before and after.")]
        [SerializeField] private float dustyAtmosphere = 1.8f;
        [SerializeField] private float clearAtmosphere = 1f;

        [Header("Living Soil: the far-off ground")]
        [SerializeField] private string groundProject = "living_soil";
        [SerializeField] private Color dustyGround = new Color(0.45f, 0.3f, 0.22f);
        [SerializeField] private Color livingGround = new Color(0.24f, 0.4f, 0.2f);

        [Tooltip("How quickly the colors follow along.")]
        [SerializeField, Min(0.1f)] private float fadeSpeed = 1.5f;

        private static readonly int SkyTintID = Shader.PropertyToID("_SkyTint");
        private static readonly int GroundColorID = Shader.PropertyToID("_GroundColor");
        private static readonly int AtmosphereID = Shader.PropertyToID("_AtmosphereThickness");
        private static readonly int ExposureID = Shader.PropertyToID("_Exposure");

        [Header("Long nights")]
        [Tooltip("How bright the sky and the sun are at night, compared with the day.")]
        [SerializeField, Range(0, 1)] private float nightBrightness = 0.3f;

        private float shownNight;
        private float dayExposure = 1f;
        private Light sun;
        private float sunIntensity = 1f;

        private Material sky;
        private float shownAir;
        private float shownSoil;
        private bool isFirstUpdate = true;

        private void Start()
        {
            if (RenderSettings.skybox == null || !RenderSettings.skybox.HasProperty(SkyTintID))
            {
                enabled = false;
                return;
            }

            sky = new Material(RenderSettings.skybox);
            RenderSettings.skybox = sky;
            if (sky.HasProperty(ExposureID))
            {
                dayExposure = sky.GetFloat(ExposureID);
            }

            sun = RenderSettings.sun;
            if (sun != null)
            {
                sunIntensity = sun.intensity;
            }
        }

        private void Update()
        {
            if (sky == null || economy == null || economy.Model == null)
            {
                return;
            }

            float air = (float)economy.Model.GetProjectStage(skyProject);
            float soil = (float)economy.Model.GetProjectStage(groundProject);
            float blend = isFirstUpdate ? 1f : 1f - Mathf.Exp(-fadeSpeed * Time.unscaledDeltaTime);
            isFirstUpdate = false;
            shownAir = Mathf.Lerp(shownAir, air, blend);
            shownSoil = Mathf.Lerp(shownSoil, soil, blend);

            // Each kind of planet starts from its own sky and bare ground.
            dustySky = economy.Model.Planet.skyColor;
            dustyGround = economy.Model.Planet.groundColor * BareGroundShade;
            Apply(sky, shownAir, shownSoil);

            // Dusk and dawn take a couple of seconds.
            shownNight = Mathf.MoveTowards(shownNight, economy.Model.IsNight ? 1f : 0f, Time.unscaledDeltaTime * NightFadePerSecond);
            float light = Mathf.Lerp(1f, nightBrightness, shownNight);
            if (sky.HasProperty(ExposureID))
            {
                sky.SetFloat(ExposureID, dayExposure * light);
            }

            if (sun != null)
            {
                sun.intensity = sunIntensity * light;
            }
        }

        /*
        ┌─ TerraformSky ──────────────────────────────────
        │  tints a skybox material to match two project stages
        ├─ in ────────────────────────────────────────────
        │      material   Material   Skybox/Procedural
        │      air        float      Fresh Air stage, 0 to 1
        │      soil       float      Living Soil stage, 0 to 1
        */
        public void Apply(Material material, float air, float soil)
        {
            material.SetColor(SkyTintID, Color.Lerp(dustySky, clearSky, air));
            material.SetColor(GroundColorID, Color.Lerp(dustyGround, livingGround, soil));
            if (material.HasProperty(AtmosphereID))
            {
                material.SetFloat(AtmosphereID, Mathf.Lerp(dustyAtmosphere, clearAtmosphere, air));
            }
        }

        private void OnDestroy()
        {
            if (sky != null)
            {
                Destroy(sky);
            }
        }
    }
}
