/*
╔═ TerraformScenery.cs ═════════════════════════════════════════════════════════════════
║  visuals · terraforming
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MoneyLoopTest scene  →  planet patch before the camera
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections.Generic;
using Driftward.Economy;
using UnityEngine;

namespace Driftward.UI
{
    /*
    ┏━ TerraformScenery ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  builds a low-poly planet patch that rains, darkens and blooms
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      economy                  ColonyEconomy
    ┃      waterProject             string        "first_rain": rain, crater fills
    ┃      soilProject              string        "living_soil": earth, tilled rows
    ┃      lifeProject              string        "blooming_life": grass, trees, birds
    ┃      dustColor, soilColor     Color
    ┃      grassColor, waterColor   Color
    ┃      craterColor              Color
    ┃      seed                     int           7, places trees and rocks
    ┃      fadeSpeed                float         1.5, min 0.1
    ┃      RainDrops                const int     60
    ┃      RainTop                  const float   9
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Show(float, bool, float, float, float)   →  void
    ┃      Build()                                  →  void
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      empty object at the camera's focus   built from primitives at start
    */
    public class TerraformScenery : MonoBehaviour
    {
        [SerializeField] private ColonyEconomy economy;

        [Header("Which project changes what")]
        [SerializeField] private string waterProject = "first_rain";
        [SerializeField] private string soilProject = "living_soil";
        [SerializeField] private string lifeProject = "blooming_life";

        [Header("Colors")]
        [SerializeField] private Color dustColor = new Color(0.66f, 0.45f, 0.32f);
        [SerializeField] private Color soilColor = new Color(0.36f, 0.25f, 0.17f);
        [SerializeField] private Color grassColor = new Color(0.36f, 0.56f, 0.25f);
        [SerializeField] private Color waterColor = new Color(0.25f, 0.55f, 0.85f);
        [SerializeField] private Color craterColor = new Color(0.42f, 0.3f, 0.24f);

        [Tooltip("Changes where trees, rocks and flowers go.")]
        [SerializeField] private int seed = 7;

        [Tooltip("How quickly the scenery follows along, so changes grow in rather than pop.")]
        [SerializeField, Min(0.1f)] private float fadeSpeed = 1.5f;

        private const int RainDrops = 60;
        private const float RainTop = 9f;

        private static readonly int BaseColorID = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorID = Shader.PropertyToID("_Color");

        // CreatePrimitive's own material comes from the render pipeline's editor
        // resources, which aren't in a player build, so built games drew the
        // scenery pink. This material lives in Resources so builds include it
        // and its URP Lit shader.
        private const string ShapeMaterialPath = "SceneryLit";
        private static Material shapeMaterial;

        private readonly List<Grower> growers = new List<Grower>();
        private readonly List<Transform> rain = new List<Transform>();
        private readonly List<Transform> birds = new List<Transform>();
        private readonly List<Transform> furrows = new List<Transform>();
        private Renderer ground;
        private Transform pond;
        private MaterialPropertyBlock block;
        private bool isBuilt;
        private float shownWater;
        private float shownSoil;
        private float shownLife;
        private bool isFirstUpdate = true;

        // Something that grows in once Blooming Life gets past its own point.
        /*
        ┏━ Grower ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃  holds one tree, rock or flower that grows in
        ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      Item        Transform
        ┃      FullScale   Vector3
        ┃      StartsAt    float   life stage it starts growing
        ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      TerraformScenery.Build   lives with the scenery
        */
        private struct Grower
        {
            public Transform Item;
            public Vector3 FullScale;
            public float StartsAt;
        }

        private void Awake()
        {
            Build();
        }

        private void Update()
        {
            if (economy == null || economy.Model == null)
            {
                return;
            }

            ColonyEconomyModel model = economy.Model;
            // Each kind of planet starts from its own bare ground: snow, sand or dust.
            dustColor = model.Planet.groundColor;
            float blend = isFirstUpdate ? 1f : 1f - Mathf.Exp(-fadeSpeed * Time.unscaledDeltaTime);
            isFirstUpdate = false;
            shownWater = Mathf.Lerp(shownWater, (float)model.GetProjectStage(waterProject), blend);
            shownSoil = Mathf.Lerp(shownSoil, (float)model.GetProjectStage(soilProject), blend);
            shownLife = Mathf.Lerp(shownLife, (float)model.GetProjectStage(lifeProject), blend);
            bool raining = model.IsProjectRunning && model.CurrentProject?.id == waterProject;
            Show(shownWater, raining, shownSoil, shownLife, Time.time);
        }

        /*
        ┌─ TerraformScenery ──────────────────────────────
        │  poses the scenery for given project stages; editor tools use it too
        ├─ in ────────────────────────────────────────────
        │      water, soil, life   float   0 to 1 each
        │      raining             bool    while First Rain runs
        │      time                float   seconds, moves rain and birds
        ├─ example ───────────────────────────────────────
        │      1, false, 0.5, 0, 0  →  full pond, half-dark soil, bare ground
        */
        public void Show(float water, bool raining, float soil, float life, float time)
        {
            Build();

            ApplyGroundColor(soil, life);
            ShowPond(water);
            ShowFurrows(soil);
            ShowGrowers(life);
            ShowRain(raining, time);
            ShowBirds(life, time);
        }

        private void ApplyGroundColor(float soil, float life)
        {
            Color groundColor = Color.Lerp(dustColor, soilColor, soil);
            groundColor = Color.Lerp(groundColor, grassColor, life * 0.8f);
            ApplyColor(ground, groundColor);
        }

        private void ShowPond(float water)
        {
            float fill = Mathf.SmoothStep(0f, 1f, water);
            pond.gameObject.SetActive(fill > 0.01f);
            pond.localScale = new Vector3(6.4f * fill, 0.04f, 3.6f * fill);
        }

        private void ShowFurrows(float soil)
        {
            for (int i = 0; i < furrows.Count; i++)
            {
                float grow = Mathf.Clamp01(soil * furrows.Count - i);
                furrows[i].gameObject.SetActive(grow > 0.01f);
                furrows[i].localScale = new Vector3(4.5f * grow, 0.06f, 0.35f);
            }
        }

        private void ShowGrowers(float life)
        {
            foreach (Grower grower in growers)
            {
                float grow = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((life - grower.StartsAt) / 0.2f));
                grower.Item.gameObject.SetActive(grow > 0.01f);
                grower.Item.localScale = grower.FullScale * grow;
            }
        }

        // check:allow one-thing raining is the state shown: drops hidden or falling
        private void ShowRain(bool raining, float time)
        {
            for (int i = 0; i < rain.Count; i++)
            {
                rain[i].gameObject.SetActive(raining);
                if (raining)
                {
                    Vector3 dropPosition = rain[i].localPosition;
                    float offset = i * 0.37f % 1f;
                    dropPosition.y = RainTop * (1f - Mathf.Repeat(time * 1.2f + offset, 1f));
                    rain[i].localPosition = dropPosition;
                }
            }
        }

        private void ShowBirds(float life, float time)
        {
            for (int i = 0; i < birds.Count; i++)
            {
                birds[i].gameObject.SetActive(life > 0.6f);
                float angle = time * 0.4f + i * Mathf.PI * 2f / birds.Count;
                birds[i].localPosition = new Vector3(Mathf.Cos(angle) * 5f, 5.5f + i * 0.4f, 16f + Mathf.Sin(angle) * 3f);
                birds[i].localRotation = Quaternion.Euler(0, -angle * Mathf.Rad2Deg, 0);
                float flap = Mathf.Sin(time * 10f + i) * 30f;
                birds[i].GetChild(0).localRotation = Quaternion.Euler(0, 0, flap);
                birds[i].GetChild(1).localRotation = Quaternion.Euler(0, 0, -flap);
            }
        }

        public void Build()
        {
            if (isBuilt)
            {
                return;
            }

            isBuilt = true;
            block = new MaterialPropertyBlock();
            System.Random random = new System.Random(seed);

            ground = CreateShape(PrimitiveType.Cylinder, "Ground", new Vector3(0, -0.05f, 20f), new Vector3(60f, 0.05f, 60f), dustColor).GetComponent<Renderer>();

            CreateShape(PrimitiveType.Cylinder, "Crater", new Vector3(-2.5f, 0.01f, 14f), new Vector3(7f, 0.02f, 4f), craterColor);
            pond = CreateShape(PrimitiveType.Cylinder, "Pond", new Vector3(-2.5f, 0.03f, 14f), Vector3.one, waterColor).transform;

            AddRocks(random);
            AddFurrows();
            AddTrees(random);
            AddFlowers(random);
            AddBirds();
            AddRainDrops(random);
            pond.gameObject.SetActive(false);
        }

        private static float GetRandomInRange(System.Random random, float min, float max)
        {
            return min + (float)random.NextDouble() * (max - min);
        }

        private void AddRocks(System.Random random)
        {
            for (int i = 0; i < 9; i++)
            {
                Transform rock = CreateShape(PrimitiveType.Cube, "Rock", new Vector3(GetRandomInRange(random, -8f, 8f), 0.15f, GetRandomInRange(random, 9f, 30f)),
                    Vector3.one * GetRandomInRange(random, 0.4f, 1.1f), new Color(0.5f, 0.42f, 0.38f)).transform;
                rock.localRotation = Quaternion.Euler(GetRandomInRange(random, 0, 40), GetRandomInRange(random, 0, 360), GetRandomInRange(random, 0, 40));
            }
        }

        private void AddFurrows()
        {
            for (int i = 0; i < 6; i++)
            {
                furrows.Add(CreateShape(PrimitiveType.Cube, "Furrow", new Vector3(3.2f, 0.02f, 11.5f + i * 0.9f), Vector3.zero, soilColor * 0.7f).transform);
            }
        }

        private void AddTrees(System.Random random)
        {
            for (int i = 0; i < 14; i++)
            {
                AddTree(new Vector3(GetRandomInRange(random, -8f, 8f), 0, GetRandomInRange(random, 12f, 32f)), GetRandomInRange(random, 0.7f, 1.3f),
                    GetRandomInRange(random, 0f, 0.8f), GetRandomInRange(random, 0, 360));
            }
        }

        private void AddFlowers(System.Random random)
        {
            Color[] petals = { new Color(1f, 0.55f, 0.7f), new Color(1f, 0.85f, 0.3f), new Color(0.95f, 0.95f, 1f) };
            for (int i = 0; i < 24; i++)
            {
                Transform flower = CreateShape(PrimitiveType.Cube, "Flower", new Vector3(GetRandomInRange(random, -6f, 6f), 0.12f, GetRandomInRange(random, 8.5f, 20f)),
                    Vector3.zero, petals[i % petals.Length]).transform;
                flower.localRotation = Quaternion.Euler(0, 45, 0);
                growers.Add(new Grower { Item = flower, FullScale = Vector3.one * 0.25f, StartsAt = GetRandomInRange(random, 0.1f, 0.9f) });
            }
        }

        private void AddBirds()
        {
            for (int i = 0; i < 3; i++)
            {
                Transform bird = new GameObject("Bird").transform;
                bird.SetParent(transform, false);
                for (int side = -1; side <= 1; side += 2)
                {
                    Transform pivot = new GameObject("Wing").transform;
                    pivot.SetParent(bird, false);
                    Transform wing = CreateShape(PrimitiveType.Cube, "Feathers", new Vector3(side * 0.3f, 0, 0), new Vector3(0.6f, 0.05f, 0.25f),
                        new Color(0.2f, 0.2f, 0.25f)).transform;
                    wing.SetParent(pivot, false);
                }

                bird.gameObject.SetActive(false);
                birds.Add(bird);
            }
        }

        private void AddRainDrops(System.Random random)
        {
            for (int i = 0; i < RainDrops; i++)
            {
                Transform drop = CreateShape(PrimitiveType.Cube, "Rain", new Vector3(GetRandomInRange(random, -8f, 8f), GetRandomInRange(random, 0, RainTop), GetRandomInRange(random, 6f, 26f)),
                    new Vector3(0.04f, 0.6f, 0.04f), new Color(0.7f, 0.85f, 1f)).transform;
                drop.gameObject.SetActive(false);
                rain.Add(drop);
            }
        }

        // A low-poly tree: a trunk and a few tilted cubes for leaves.
        private void AddTree(Vector3 at, float size, float startsAt, float turn)
        {
            Transform tree = new GameObject("Tree").transform;
            tree.SetParent(transform, false);
            tree.localPosition = at;
            tree.localRotation = Quaternion.Euler(0, turn, 0);
            Transform trunk = CreateShape(PrimitiveType.Cylinder, "Trunk", new Vector3(0, 0.6f, 0), new Vector3(0.25f, 0.6f, 0.25f), new Color(0.45f, 0.3f, 0.2f)).transform;
            trunk.SetParent(tree, false);
            Color leaves = Color.Lerp(new Color(0.25f, 0.55f, 0.25f), new Color(0.45f, 0.7f, 0.3f), at.x * 0.07f + 0.5f);
            for (int i = 0; i < 3; i++)
            {
                Transform crown = CreateShape(PrimitiveType.Cube, "Leaves", new Vector3(0, 1.4f + i * 0.45f, 0), Vector3.one * (1.1f - i * 0.3f), leaves).transform;
                crown.SetParent(tree, false);
                crown.localRotation = Quaternion.Euler(0, 45 + i * 20, 0);
            }

            growers.Add(new Grower { Item = tree, FullScale = Vector3.one * size, StartsAt = startsAt });
            tree.localScale = Vector3.zero;
        }

        private GameObject CreateShape(PrimitiveType type, string name, Vector3 position, Vector3 scale, Color color)
        {
            GameObject shape = GameObject.CreatePrimitive(type);
            shape.name = name;
            shape.transform.SetParent(transform, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = scale;

            // Nothing here needs to be tapped or bumped into.
            Collider collider = shape.GetComponent<Collider>();
            if (Application.isPlaying)
            {
                Destroy(collider);
            }
            else
            {
                DestroyImmediate(collider);
            }

            Renderer shapeRenderer = shape.GetComponent<Renderer>();
            if (shapeMaterial == null)
            {
                shapeMaterial = Resources.Load<Material>(ShapeMaterialPath);
            }

            if (shapeMaterial != null)
            {
                shapeRenderer.sharedMaterial = shapeMaterial;
            }

            shapeRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ApplyColor(shapeRenderer, color);
            return shape;
        }

        // Colors one shape without making a new material for it.
        private void ApplyColor(Renderer shapeRenderer, Color color)
        {
            shapeRenderer.GetPropertyBlock(block);
            block.SetColor(BaseColorID, color);
            block.SetColor(ColorID, color);
            shapeRenderer.SetPropertyBlock(block);
        }
    }
}
