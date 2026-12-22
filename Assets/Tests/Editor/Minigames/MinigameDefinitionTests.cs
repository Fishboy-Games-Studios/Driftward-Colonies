/*
╔═ MinigameDefinitionTests.cs ══════════════════════════════════════════════════════════
║  tests · minigames
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Unity Test Runner  →  EditMode
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using Driftward.Minigames;
using NUnit.Framework;
using UnityEditor;

namespace Driftward.Tests.Minigames
{
    /*
    ┏━ MinigameDefinitionTests ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  checks every minigame asset under Assets/Data/Minigames
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Unity Test Runner   EditMode, one per run
    */
    public class MinigameDefinitionTests
    {
        [Test]
        public void There_are_six_minigames_with_sensible_numbers()
        {
            string[] guids = AssetDatabase.FindAssets("t:MinigameDefinition", new[] { "Assets/Data/Minigames" });
            Assert.That(guids.Length, Is.EqualTo(6));
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                MinigameDefinition definition = AssetDatabase.LoadAssetAtPath<MinigameDefinition>(path);
                Assert.That(definition.FindProblem(), Is.Null, path);
                Assert.That(definition.durationSeconds, Is.InRange(10f, 20f), path);
                Assert.That(definition.minReward, Is.GreaterThanOrEqualTo(1), path);
                Assert.That(definition.minReward, Is.LessThanOrEqualTo(definition.maxReward), path);
                Assert.That(definition.howToPlay, Is.Not.Empty, path);
            }
        }

        [Test]
        public void Problem_catches_bad_numbers()
        {
            MinigameDefinition definition = UnityEngine.ScriptableObject.CreateInstance<MinigameDefinition>();
            try
            {
                definition.id = "test";
                definition.durationSeconds = 25;
                StringAssert.Contains("10 to 20 seconds", definition.FindProblem());
                definition.durationSeconds = 15;
                definition.minReward = 9;
                definition.maxReward = 3;
                StringAssert.Contains("minimum", definition.FindProblem());
                definition.minReward = 1;
                Assert.That(definition.FindProblem(), Is.EqualTo("has no prefab"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(definition);
            }
        }
    }
}
