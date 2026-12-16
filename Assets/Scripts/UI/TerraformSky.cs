using Driftward.Economy;
using UnityEngine;

namespace Driftward.UI
{
    /// <summary>
    /// Tints the sky as the planet is terraformed. Fresh Air turns the
    /// dusty orange sky clear and blue, and Living Soil turns the far-off
    /// ground from dust to rich earth. While a project runs, the colors
    /// drift along with its progress, so finishing it fades in rather than
    /// snapping. Water and plants are shown by TerraformScenery.
    ///
    /// Works with Unity's built-in procedural sky (Skybox/Procedural), which
    /// the sandbox scene uses. It changes a copy of the sky material, never
    /// the asset itself. Put it on any object and drag in the Colony.
    /// </summary>
    public class TerraformSky : MonoBehaviour
    {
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

        private static readonly int SkyTintId = Shader.PropertyToID("_SkyTint");
        private static readonly int GroundColorId = Shader.PropertyToID("_GroundColor");
        private static readonly int AtmosphereId = Shader.PropertyToID("_AtmosphereThickness");

        private Material sky;
        private float shownAir;
        private float shownSoil;
        private bool first = true;

        private void Start()
        {
            if (RenderSettings.skybox == null || !RenderSettings.skybox.HasProperty(SkyTintId))
            {
                enabled = false;
                return;
            }

            sky = new Material(RenderSettings.skybox);
            RenderSettings.skybox = sky;
        }

        private void Update()
        {
            if (sky == null || economy == null || economy.Model == null)
            {
                return;
            }

            float air = (float)economy.Model.GetProjectStage(skyProject);
            float soil = (float)economy.Model.GetProjectStage(groundProject);
            float blend = first ? 1f : 1f - Mathf.Exp(-fadeSpeed * Time.unscaledDeltaTime);
            first = false;
            shownAir = Mathf.Lerp(shownAir, air, blend);
            shownSoil = Mathf.Lerp(shownSoil, soil, blend);
            Apply(sky, shownAir, shownSoil);
        }

        /// <summary>Sets a sky material for this much Fresh Air and Living Soil (each 0 to 1).</summary>
        public void Apply(Material material, float air, float soil)
        {
            material.SetColor(SkyTintId, Color.Lerp(dustySky, clearSky, air));
            material.SetColor(GroundColorId, Color.Lerp(dustyGround, livingGround, soil));
            if (material.HasProperty(AtmosphereId))
            {
                material.SetFloat(AtmosphereId, Mathf.Lerp(dustyAtmosphere, clearAtmosphere, air));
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
