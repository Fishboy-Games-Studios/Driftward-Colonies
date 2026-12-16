using System;
using System.Collections.Generic;
using System.Linq;
using Driftward.Economy;
using Driftward.Save;

namespace Driftward.Research
{
    /// <summary>
    /// One colony's Research Lab: what has been studied, what is being
    /// studied now, and the community building chosen. Pure C#; ColonyEconomy
    /// keeps one, ticks it, and makes a new one when the colony drifts.
    ///
    /// One item is studied at a time. Within a branch, items go in order.
    /// Finishing Nature unlocks the Seed Vault, Discovery the Observatory,
    /// and Community a choice of one community building.
    /// </summary>
    public sealed class ResearchLab
    {
        private readonly ResearchSettings settings;
        private readonly HashSet<string> done = new HashSet<string>();

        public ResearchLab(ResearchSettings settings)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public ResearchSettings Settings => settings;

        /// <summary>The item being studied, or null.</summary>
        public ResearchItem Current { get; private set; }

        /// <summary>Seconds of study done on Current (at normal speed).</summary>
        public double Progress { get; private set; }

        public double CurrentFraction => Current == null ? 0 : Math.Min(1, Progress / Current.StudySeconds);

        /// <summary>The chosen community building's id, or "" if none yet.</summary>
        public string CommunityBuildingId { get; private set; } = "";

        public SpecialBuilding CommunityBuilding => settings.CommunityChoices.FirstOrDefault(b => b != null && b.id == CommunityBuildingId);

        public int DoneCount => done.Count;

        public bool IsDone(string id) => id != null && done.Contains(id);

        public bool IsOpen(ColonyEconomyModel model) => model != null && model.Level >= settings.RequiredLevel;

        public bool IsBranchDone(ResearchBranch branch)
        {
            List<ResearchItem> items = settings.InBranch(branch).ToList();
            return items.Count > 0 && items.All(i => done.Contains(i.id));
        }

        /// <summary>The next item to study in a branch, or null when the branch is finished.</summary>
        public ResearchItem NextIn(ResearchBranch branch) => settings.InBranch(branch).FirstOrDefault(i => !done.Contains(i.id));

        /// <summary>True if any finished item unlocks this feature (for example galaxy_map).</summary>
        public bool HasUnlock(string unlock) =>
            !string.IsNullOrEmpty(unlock) && settings.Items.Any(i => i != null && i.unlock == unlock && done.Contains(i.id));

        /// <summary>Why this item can't start now, or "" if it can.</summary>
        public string WhyNot(ResearchItem item, ColonyEconomyModel model)
        {
            if (item == null) return "Nothing to study.";
            if (!IsOpen(model)) return $"The Research Lab opens at {model?.GetLevel(settings.RequiredLevel).displayName ?? "Outpost"}.";
            if (done.Contains(item.id)) return "Already studied.";
            if (Current != null) return $"Studying {Current.displayName}.";
            if (NextIn(item.branch) != item) return $"Study {NextIn(item.branch)?.displayName} first.";
            if (model.Credits < item.cost) return "Not enough credits.";
            return "";
        }

        public bool CanStart(ResearchItem item, ColonyEconomyModel model) => WhyNot(item, model) == "";

        /// <summary>Pays for and starts studying an item. Returns false and changes nothing if it can't.</summary>
        public bool TryStart(ResearchItem item, ColonyEconomyModel model)
        {
            if (!CanStart(item, model) || !model.TrySpendCredits(item.cost))
            {
                return false;
            }

            Current = item;
            Progress = 0;
            return true;
        }

        /// <summary>
        /// Studies for this many seconds at this speed (1 = normal). Returns
        /// the item that finished, or null. Leftover time is not carried to
        /// another item, because the player picks the next one.
        /// </summary>
        public ResearchItem Advance(double seconds, double speed = 1)
        {
            if (Current == null || seconds <= 0)
            {
                return null;
            }

            Progress += seconds * Math.Max(0, speed);
            if (Progress < Current.StudySeconds - 1e-9)
            {
                return null;
            }

            ResearchItem finished = Current;
            done.Add(finished.id);
            Current = null;
            Progress = 0;
            return finished;
        }

        /// <summary>Study seconds left on Current at this speed.</summary>
        public double SecondsLeft(double speed = 1) =>
            Current == null ? 0 : Math.Max(0, Current.StudySeconds - Progress) / Math.Max(0.01, speed);

        /// <summary>The community buildings to choose from: only once Community is finished and before one is chosen.</summary>
        public IReadOnlyList<SpecialBuilding> CommunityOffer() =>
            IsBranchDone(ResearchBranch.Community) && CommunityBuildingId == ""
                ? settings.CommunityChoices.Where(b => b != null).ToList()
                : new List<SpecialBuilding>();

        /// <summary>Builds one community building for this colony. Only one per colony.</summary>
        public bool TryChooseCommunityBuilding(string id)
        {
            if (!CommunityOffer().Any(b => b.id == id))
            {
                return false;
            }

            CommunityBuildingId = id;
            return true;
        }

        /// <summary>Special buildings this colony has: Seed Vault, Observatory and the community choice.</summary>
        public List<SpecialBuilding> SpecialBuildings()
        {
            var list = new List<SpecialBuilding>();
            if (IsBranchDone(ResearchBranch.Nature)) list.Add(settings.NatureBuilding);
            if (CommunityBuilding != null) list.Add(CommunityBuilding);
            if (IsBranchDone(ResearchBranch.Discovery)) list.Add(settings.DiscoveryBuilding);
            return list;
        }

        /// <summary>Every change from finished research and the special buildings.</summary>
        public ColonyModifiers Modifiers()
        {
            var m = new ColonyModifiers();
            foreach (ResearchItem item in settings.Items.Where(i => i != null && done.Contains(i.id)))
            {
                m.Add(item.effects);
            }

            foreach (SpecialBuilding b in SpecialBuildings())
            {
                m.Add(b.effects);
            }

            return m;
        }

        // ---------- Saving ----------

        public void WriteTo(ColonySaveData data)
        {
            data.researchDone = settings.Items.Where(i => i != null && done.Contains(i.id)).Select(i => i.id).ToList();
            data.researchCurrent = Current?.id ?? "";
            data.researchProgress = Progress;
            data.communityBuilding = CommunityBuildingId;
        }

        /// <summary>Restores from a save. Saves before version 6 have no research. Unknown ids are dropped.</summary>
        public void ReadFrom(ColonySaveData data)
        {
            done.Clear();
            Current = null;
            Progress = 0;
            CommunityBuildingId = "";
            if (data == null || data.version < 6)
            {
                return;
            }

            foreach (string id in data.researchDone ?? new List<string>())
            {
                if (settings.Find(id) != null)
                {
                    done.Add(id);
                }
            }

            ResearchItem current = settings.Find(data.researchCurrent);
            if (current != null && !done.Contains(current.id))
            {
                Current = current;
                Progress = Math.Max(0, Math.Min(current.StudySeconds, data.researchProgress));
            }

            if (settings.CommunityChoices.Any(b => b != null && b.id == data.communityBuilding) && IsBranchDone(ResearchBranch.Community))
            {
                CommunityBuildingId = data.communityBuilding;
            }
        }
    }
}
