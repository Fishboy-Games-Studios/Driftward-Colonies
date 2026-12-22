/*
╔═ ResourceType.cs ═════════════════════════════════════════════════════════════════════
║  data · buildings
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      ColonyEconomyModel, ColonyGoals, ColonyModifiers, BuildingRow, Icons
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
namespace Driftward.Economy
{
    /*
    ┏━ ResourceType ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  names per-second flows; append new ones, never reorder
    ┣━ cases ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Sunlight    0
    ┃      Water       1
    ┃      Harvest     2
    ┃      Colonists   3   population, homes make them
    ┃      Ore         4
    */
    public enum ResourceType
    {
        Sunlight = 0,
        Water = 1,
        Harvest = 2,
        Colonists = 3,
        Ore = 4,
    }
}
