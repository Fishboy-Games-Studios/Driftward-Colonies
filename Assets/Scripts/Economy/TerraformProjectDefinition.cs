using System;
using System.Collections.Generic;

namespace Driftward.Economy
{
    /// <summary>
    /// One step in making the planet livable: Fresh Air, then First Rain,
    /// Living Soil and Blooming Life. Projects go one at a time, in order.
    ///
    /// The player pays credits to start one. After that it is fed by the
    /// colony's SPARE resources: whatever buildings make beyond what other
    /// buildings use. So building extra Sun Catchers speeds up Fresh Air.
    /// When it's done, the colony gets a lasting bonus.
    /// </summary>
    [Serializable]
    public class TerraformProjectDefinition
    {
        /// <summary>Never shown. Used by the save file and by levels that need this project.</summary>
        public string id;

        public string displayName;

        /// <summary>One line of flavor text.</summary>
        public string description;

        /// <summary>Credits to start it.</summary>
        public double startCost = 1000;

        /// <summary>Colony level needed before it can start (0 = the first level).</summary>
        public int requiredLevel;

        /// <summary>
        /// Which spare resources feed it, and how much progress each spare
        /// unit per second gives. "Sunlight 1" means 10 spare Sunlight per
        /// second adds 10 progress per second.
        /// </summary>
        public List<ResourceAmount> feeds = new List<ResourceAmount>();

        /// <summary>Progress needed to finish.</summary>
        public double progressNeeded = 1000;

        // ---------- The lasting bonus ----------

        /// <summary>Raises the highest Happiness can go (0.2 = 20 points more).</summary>
        public double happinessCapBonus;

        /// <summary>Makes buildings produce more of a resource (0.5 = 50% more Water).</summary>
        public List<ResourceAmount> outputBonus = new List<ResourceAmount>();

        /// <summary>Makes every building earn more credits (0.25 = 25% more).</summary>
        public double creditsBonus;
    }
}
