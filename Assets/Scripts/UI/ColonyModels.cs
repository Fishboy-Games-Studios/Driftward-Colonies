/*
╔═ ColonyModels.cs ═════════════════════════════════════════════════════════════════════
║  visuals · colony buildings
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      FullGame scene  →  beside the scenery
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections.Generic;
using Driftward.Economy;
using UnityEngine;

namespace Driftward.UI
{
    /*
    ┏━ ColonyModels ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  stands simple shapes in for owned buildings until real models exist
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      economy     ColonyEconomy
    ┃      centre      Vector3                (0, 0, 20)
    ┃      MaxCopies   const int              3 of each building
    ┃      models      Dictionary<int, GO>    by spot
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Copies(int)                                     →  int
    ┃      Spots(Vector3, int, IReadOnlyList<Vector3>)     →  List<Vector3>
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      the "Scenery" object   lives for the scene
    */
    public sealed class ColonyModels : MonoBehaviour
    {
        [SerializeField] private ColonyEconomy economy;

        [Tooltip("The middle of the colony, where the camera looks.")]
        [SerializeField] private Vector3 centre = new Vector3(0f, 0f, 20f);

        public const int MaxCopies = 3;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly Color[] Palette =
        {
            Theme.Coral, Theme.Sky, Theme.Sun, Theme.Mint, Theme.Violet, Theme.Clay, Theme.Rose,
        };

        private readonly Dictionary<int, GameObject> models = new Dictionary<int, GameObject>();
        private List<Vector3> spots;
        private Material material;
        private MaterialPropertyBlock block;

        /*
        ┌─ ColonyModels ──────────────────────────────────
        │  how many models stand for this many buildings
        ├─ example ───────────────────────────────────────
        │      0, 1, 10, 50  →  0, 1, 2, 3
        */
        public static int Copies(int owned) => owned <= 0 ? 0 : owned < 10 ? 1 : owned < 50 ? 2 : MaxCopies;

        /*
        ┌─ ColonyModels ──────────────────────────────────
        │  picks free spots outward from the middle, off the crater and field
        ├─ in ────────────────────────────────────────────
        │      middle      Vector3
        │      count       int
        │      obstacles   IReadOnlyList<Vector3>   rocks and trees
        */
        public static List<Vector3> Spots(Vector3 middle, int count, IReadOnlyList<Vector3> obstacles)
        {
            var found = new List<Vector3>();
            for (int ring = 0; found.Count < count && ring < 12; ring++)
            {
                int around = Mathf.Max(1, ring * 6);
                for (int i = 0; i < around && found.Count < count; i++)
                {
                    float angle = i / (float)around * Mathf.PI * 2f + ring * 0.5f;
                    Vector3 p = middle + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * (ring * 2.1f);
                    if (IsFree(p, obstacles))
                    {
                        found.Add(p);
                    }
                }
            }

            return found;
        }

        private static bool IsFree(Vector3 p, IReadOnlyList<Vector3> obstacles)
        {
            // TerraformScenery's crater (later a pond) and its tilled field.
            float cx = (p.x + 2.5f) / 4.5f, cz = (p.z - 14f) / 3f;
            bool onCrater = cx * cx + cz * cz < 1f;
            bool onField = Mathf.Abs(p.x - 3.2f) < 3.1f && p.z > 10.4f && p.z < 17f;
            if (onCrater || onField)
            {
                return false;
            }

            foreach (Vector3 o in obstacles)
            {
                if (new Vector2(p.x - o.x, p.z - o.z).sqrMagnitude < 1.2f * 1.2f)
                {
                    return false;
                }
            }

            return true;
        }

        private void Update()
        {
            ColonyEconomyModel m = economy != null ? economy.Model : null;
            if (m == null)
            {
                return;
            }

            if (spots == null)
            {
                spots = Spots(centre, m.BuildingCount * MaxCopies, Obstacles());
            }

            // Every copy keeps its own spot, so buying one never moves the others.
            for (int i = 0; i < m.BuildingCount; i++)
            {
                int wanted = Copies(m.GetOwned(i));
                for (int copy = 0; copy < MaxCopies; copy++)
                {
                    int spot = copy * m.BuildingCount + i;
                    bool there = models.ContainsKey(spot);
                    if (copy < wanted && !there && spot < spots.Count)
                    {
                        models[spot] = Create(i, spots[spot]);
                    }
                    else if (copy >= wanted && there)
                    {
                        Destroy(models[spot]);
                        models.Remove(spot);
                    }
                }
            }
        }

        private List<Vector3> Obstacles()
        {
            var found = new List<Vector3>();
            foreach (Transform child in transform)
            {
                if (child.name == "Rock" || child.name == "Tree")
                {
                    found.Add(child.position);
                }
            }

            return found;
        }

        // ─── shapes ──────────────────────────────────────────────────────

        private GameObject Create(int building, Vector3 at)
        {
            var model = new GameObject("Building");
            Transform t = model.transform;
            t.position = at;
            t.SetParent(transform, true);
            Color color = Palette[building % Palette.Length];
            switch (building % 3)
            {
                case 0: // A little house with a roof.
                    Part(t, PrimitiveType.Cube, new Vector3(0, 0.45f, 0), new Vector3(1.1f, 0.9f, 1.1f), 0, Theme.Cream);
                    Part(t, PrimitiveType.Cube, new Vector3(0, 0.95f, 0), new Vector3(0.85f, 0.85f, 1.2f), 45, color);
                    break;
                case 1: // A dome on a base.
                    Part(t, PrimitiveType.Cylinder, new Vector3(0, 0.05f, 0), new Vector3(1.7f, 0.05f, 1.7f), 0, Theme.Line);
                    Part(t, PrimitiveType.Sphere, Vector3.zero, new Vector3(1.5f, 1.2f, 1.5f), 0, color);
                    break;
                default: // A tower.
                    Part(t, PrimitiveType.Cylinder, new Vector3(0, 0.9f, 0), new Vector3(0.6f, 0.9f, 0.6f), 0, Theme.Cream);
                    Part(t, PrimitiveType.Sphere, new Vector3(0, 1.9f, 0), Vector3.one * 0.7f, 0, color);
                    break;
            }

            t.localScale = Vector3.zero;
            Tween.Run(t, "grow", 0.4f, k => t.localScale = Vector3.one * k, Ease.OutBack);
            return model;
        }

        private void Part(Transform parent, PrimitiveType type, Vector3 position, Vector3 scale, float tilt, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(0, 0, tilt);
            go.transform.localScale = scale;

            // The scenery's material, which player builds include.
            if (material == null)
            {
                material = Resources.Load<Material>("SceneryLit");
                block = new MaterialPropertyBlock();
            }

            Renderer r = go.GetComponent<Renderer>();
            r.sharedMaterial = material;
            block.SetColor(BaseColorId, color);
            r.SetPropertyBlock(block);
        }
    }
}
