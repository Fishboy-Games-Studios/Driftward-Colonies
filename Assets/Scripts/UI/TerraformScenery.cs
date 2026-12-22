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

        private const float MaxGrassBlend = 0.8f;
        private const float VisibleScale = 0.01f;
        private const float FullTurnInPi = 2f;
        private const int FullTurnDegrees = 360;
        private const float ScatterHalfWidth = 8f;

        private const float GroundHalfHeight = 0.05f;
        private const float GroundCenterZ = 20f;
        private const float GroundDiameter = 60f;

        private const float CraterX = -2.5f;
        private const float CraterZ = 14f;
        private const float CraterLift = 0.01f;
        private const float CraterWidth = 7f;
        private const float CraterHalfHeight = 0.02f;
        private const float CraterDepth = 4f;

        private const float PondLift = 0.03f;
        private const float PondFullWidth = 6.4f;
        private const float PondHalfHeight = 0.04f;
        private const float PondFullDepth = 3.6f;

        private const int FurrowCount = 6;
        private const float FurrowX = 3.2f;
        private const float FurrowLift = 0.02f;
        private const float FurrowStartZ = 11.5f;
        private const float FurrowSpacing = 0.9f;
        private const float FurrowDarkening = 0.7f;
        private const float FurrowFullLength = 4.5f;
        private const float FurrowHeight = 0.06f;
        private const float FurrowWidth = 0.35f;

        private const float GrowLifeSpan = 0.2f;

        private const float RainPhaseStep = 0.37f;
        private const float RainFallsPerSecond = 1.2f;
        private const float RainMinZ = 6f;
        private const float RainMaxZ = 26f;
        private const float RainDropWidth = 0.04f;
        private const float RainDropLength = 0.6f;
        private const float RainRed = 0.7f;
        private const float RainGreen = 0.85f;

        private const int RockCount = 9;
        private const float RockLift = 0.15f;
        private const float RockMinZ = 9f;
        private const float RockMaxZ = 30f;
        private const float RockMinSize = 0.4f;
        private const float RockMaxSize = 1.1f;
        private const int RockMaxTiltDegrees = 40;
        private const float RockRed = 0.5f;
        private const float RockGreen = 0.42f;
        private const float RockBlue = 0.38f;

        private const int TreeCount = 14;
        private const float TreeMinZ = 12f;
        private const float TreeMaxZ = 32f;
        private const float TreeMinSize = 0.7f;
        private const float TreeMaxSize = 1.3f;
        private const float TreeLatestStart = 0.8f;
        private const float TrunkHalfHeight = 0.6f;
        private const float TrunkWidth = 0.25f;
        private const float TrunkRed = 0.45f;
        private const float TrunkGreen = 0.3f;
        private const float TrunkBlue = 0.2f;
        private const float DarkLeafRed = 0.25f;
        private const float DarkLeafGreen = 0.55f;
        private const float DarkLeafBlue = 0.25f;
        private const float LightLeafRed = 0.45f;
        private const float LightLeafGreen = 0.7f;
        private const float LightLeafBlue = 0.3f;
        private const float LeafShadePerX = 0.07f;
        private const float LeafShadeMiddle = 0.5f;
        private const int CrownLayers = 3;
        private const float CrownBaseHeight = 1.4f;
        private const float CrownLayerRise = 0.45f;
        private const float CrownBaseSize = 1.1f;
        private const float CrownLayerShrink = 0.3f;
        private const int CrownTurnDegrees = 45;
        private const int CrownLayerTwistDegrees = 20;

        private const int FlowerCount = 24;
        private const float FlowerHalfWidth = 6f;
        private const float FlowerLift = 0.12f;
        private const float FlowerMinZ = 8.5f;
        private const float FlowerMaxZ = 20f;
        private const int FlowerTurnDegrees = 45;
        private const float FlowerSize = 0.25f;
        private const float FlowerEarliestStart = 0.1f;
        private const float FlowerLatestStart = 0.9f;
        private const float PinkPetalGreen = 0.55f;
        private const float PinkPetalBlue = 0.7f;
        private const float YellowPetalGreen = 0.85f;
        private const float YellowPetalBlue = 0.3f;
        private const float WhitePetalRed = 0.95f;
        private const float WhitePetalGreen = 0.95f;

        private const int BirdCount = 3;
        private const float BirdsAppearAtLife = 0.6f;
        private const float BirdOrbitSpeed = 0.4f;
        private const float BirdOrbitRadiusX = 5f;
        private const float BirdOrbitRadiusZ = 3f;
        private const float BirdOrbitCenterZ = 16f;
        private const float BirdHeight = 5.5f;
        private const float BirdHeightStep = 0.4f;
        private const float WingFlapSpeed = 10f;
        private const float WingFlapDegrees = 30f;
        private const int WingSideStep = 2;
        private const float WingOffset = 0.3f;
        private const float WingLength = 0.6f;
        private const float WingThickness = 0.05f;
        private const float WingWidth = 0.25f;
        private const float BirdGrey = 0.2f;
        private const float BirdBlue = 0.25f;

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
            groundColor = Color.Lerp(groundColor, grassColor, life * MaxGrassBlend);
            ApplyColor(ground, groundColor);
        }

        private void ShowPond(float water)
        {
            float fill = Mathf.SmoothStep(0f, 1f, water);
            pond.gameObject.SetActive(fill > VisibleScale);
            pond.localScale = new Vector3(PondFullWidth * fill, PondHalfHeight, PondFullDepth * fill);
        }

        private void ShowFurrows(float soil)
        {
            for (int i = 0; i < furrows.Count; i++)
            {
                float grow = Mathf.Clamp01(soil * furrows.Count - i);
                furrows[i].gameObject.SetActive(grow > VisibleScale);
                furrows[i].localScale = new Vector3(FurrowFullLength * grow, FurrowHeight, FurrowWidth);
            }
        }

        private void ShowGrowers(float life)
        {
            foreach (Grower grower in growers)
            {
                float grow = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((life - grower.StartsAt) / GrowLifeSpan));
                grower.Item.gameObject.SetActive(grow > VisibleScale);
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
                    float offset = i * RainPhaseStep % 1f;
                    dropPosition.y = RainTop * (1f - Mathf.Repeat(time * RainFallsPerSecond + offset, 1f));
                    rain[i].localPosition = dropPosition;
                }
            }
        }

        private void ShowBirds(float life, float time)
        {
            for (int i = 0; i < birds.Count; i++)
            {
                birds[i].gameObject.SetActive(life > BirdsAppearAtLife);
                float angle = time * BirdOrbitSpeed + i * Mathf.PI * FullTurnInPi / birds.Count;
                birds[i].localPosition = new Vector3(Mathf.Cos(angle) * BirdOrbitRadiusX, BirdHeight + i * BirdHeightStep, BirdOrbitCenterZ + Mathf.Sin(angle) * BirdOrbitRadiusZ);
                birds[i].localRotation = Quaternion.Euler(0, -angle * Mathf.Rad2Deg, 0);
                float flap = Mathf.Sin(time * WingFlapSpeed + i) * WingFlapDegrees;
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

            ground = CreateShape(PrimitiveType.Cylinder, "Ground", new Vector3(0, -GroundHalfHeight, GroundCenterZ), new Vector3(GroundDiameter, GroundHalfHeight, GroundDiameter), dustColor).GetComponent<Renderer>();

            CreateShape(PrimitiveType.Cylinder, "Crater", new Vector3(CraterX, CraterLift, CraterZ), new Vector3(CraterWidth, CraterHalfHeight, CraterDepth), craterColor);
            pond = CreateShape(PrimitiveType.Cylinder, "Pond", new Vector3(CraterX, PondLift, CraterZ), Vector3.one, waterColor).transform;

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
            for (int i = 0; i < RockCount; i++)
            {
                Transform rock = CreateShape(PrimitiveType.Cube, "Rock", new Vector3(GetRandomInRange(random, -ScatterHalfWidth, ScatterHalfWidth), RockLift, GetRandomInRange(random, RockMinZ, RockMaxZ)),
                    Vector3.one * GetRandomInRange(random, RockMinSize, RockMaxSize), new Color(RockRed, RockGreen, RockBlue)).transform;
                rock.localRotation = Quaternion.Euler(GetRandomInRange(random, 0, RockMaxTiltDegrees), GetRandomInRange(random, 0, FullTurnDegrees), GetRandomInRange(random, 0, RockMaxTiltDegrees));
            }
        }

        private void AddFurrows()
        {
            for (int i = 0; i < FurrowCount; i++)
            {
                furrows.Add(CreateShape(PrimitiveType.Cube, "Furrow", new Vector3(FurrowX, FurrowLift, FurrowStartZ + i * FurrowSpacing), Vector3.zero, soilColor * FurrowDarkening).transform);
            }
        }

        private void AddTrees(System.Random random)
        {
            for (int i = 0; i < TreeCount; i++)
            {
                AddTree(new Vector3(GetRandomInRange(random, -ScatterHalfWidth, ScatterHalfWidth), 0, GetRandomInRange(random, TreeMinZ, TreeMaxZ)), GetRandomInRange(random, TreeMinSize, TreeMaxSize),
                    GetRandomInRange(random, 0f, TreeLatestStart), GetRandomInRange(random, 0, FullTurnDegrees));
            }
        }

        private void AddFlowers(System.Random random)
        {
            Color[] petals = { new Color(1f, PinkPetalGreen, PinkPetalBlue), new Color(1f, YellowPetalGreen, YellowPetalBlue), new Color(WhitePetalRed, WhitePetalGreen, 1f) };
            for (int i = 0; i < FlowerCount; i++)
            {
                Transform flower = CreateShape(PrimitiveType.Cube, "Flower", new Vector3(GetRandomInRange(random, -FlowerHalfWidth, FlowerHalfWidth), FlowerLift, GetRandomInRange(random, FlowerMinZ, FlowerMaxZ)),
                    Vector3.zero, petals[i % petals.Length]).transform;
                flower.localRotation = Quaternion.Euler(0, FlowerTurnDegrees, 0);
                growers.Add(new Grower { Item = flower, FullScale = Vector3.one * FlowerSize, StartsAt = GetRandomInRange(random, FlowerEarliestStart, FlowerLatestStart) });
            }
        }

        private void AddBirds()
        {
            for (int i = 0; i < BirdCount; i++)
            {
                Transform bird = new GameObject("Bird").transform;
                bird.SetParent(transform, false);
                for (int side = -1; side <= 1; side += WingSideStep)
                {
                    Transform pivot = new GameObject("Wing").transform;
                    pivot.SetParent(bird, false);
                    Transform wing = CreateShape(PrimitiveType.Cube, "Feathers", new Vector3(side * WingOffset, 0, 0), new Vector3(WingLength, WingThickness, WingWidth),
                        new Color(BirdGrey, BirdGrey, BirdBlue)).transform;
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
                Transform drop = CreateShape(PrimitiveType.Cube, "Rain", new Vector3(GetRandomInRange(random, -ScatterHalfWidth, ScatterHalfWidth), GetRandomInRange(random, 0, RainTop), GetRandomInRange(random, RainMinZ, RainMaxZ)),
                    new Vector3(RainDropWidth, RainDropLength, RainDropWidth), new Color(RainRed, RainGreen, 1f)).transform;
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
            Transform trunk = CreateShape(PrimitiveType.Cylinder, "Trunk", new Vector3(0, TrunkHalfHeight, 0), new Vector3(TrunkWidth, TrunkHalfHeight, TrunkWidth), new Color(TrunkRed, TrunkGreen, TrunkBlue)).transform;
            trunk.SetParent(tree, false);
            Color leaves = Color.Lerp(new Color(DarkLeafRed, DarkLeafGreen, DarkLeafBlue), new Color(LightLeafRed, LightLeafGreen, LightLeafBlue), at.x * LeafShadePerX + LeafShadeMiddle);
            for (int i = 0; i < CrownLayers; i++)
            {
                Transform crown = CreateShape(PrimitiveType.Cube, "Leaves", new Vector3(0, CrownBaseHeight + i * CrownLayerRise, 0), Vector3.one * (CrownBaseSize - i * CrownLayerShrink), leaves).transform;
                crown.SetParent(tree, false);
                crown.localRotation = Quaternion.Euler(0, CrownTurnDegrees + i * CrownLayerTwistDegrees, 0);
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
