/*
╔═ ResearchLab.cs ══════════════════════════════════════════════════════════════════════
║  game logic · research
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      ColonyEconomy  →  one lab per colony
║      ResearchPanel  →  Research tab
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using System.Linq;
using Driftward.Economy;
using Driftward.Save;

namespace Driftward.Research
{
    /*
    ┏━ ResearchLab ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  tracks one colony's research: done, in progress, community building
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      settings              ResearchSettings
    ┃      done                  HashSet<string>   item ids
    ┃      Current               ResearchItem      null when idle, one at a time
    ┃      Progress              double            study seconds at normal speed
    ┃      CommunityBuildingID   string            "" until chosen
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      DescribeWhyBlocked(ResearchItem, ColonyEconomyModel)  →  string, "" if it can start
    ┃      TryStart(ResearchItem, ColonyEconomyModel)            →  bool
    ┃      TickStudy(double, double)                             →  ResearchItem
    ┃      TryChooseCommunityBuilding(string)                    →  bool
    ┃      GetModifiers()                                        →  ColonyModifiers
    ┃      ReadFrom(ColonySaveData)                              →  void
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ColonyEconomy   new one each colony, after a drift
    */
    public sealed class ResearchLab
    {
        private const int FirstVersionWithResearch = 6;

        private const double CompletionTolerance = 1e-9;
        private const double SlowestStudySpeed = 0.01;

        private readonly ResearchSettings settings;
        private readonly HashSet<string> done = new HashSet<string>();

        public ResearchLab(ResearchSettings settings)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public ResearchSettings Settings => settings;

        public ResearchItem Current { get; private set; }

        public double Progress { get; private set; }

        public double CurrentFraction => Current == null ? 0 : Math.Min(1, Progress / Current.StudySeconds);

        public string CommunityBuildingID { get; private set; } = "";

        public SpecialBuilding CommunityBuilding => settings.CommunityChoices.FirstOrDefault(b => b != null && b.id == CommunityBuildingID);

        public int DoneCount => done.Count;

        public bool IsDone(string id) => id != null && done.Contains(id);

        public bool IsOpen(ColonyEconomyModel model) => model != null && model.Level >= settings.RequiredLevel;

        public bool IsBranchDone(ResearchBranch branch)
        {
            List<ResearchItem> items = settings.GetItemsInBranch(branch).ToList();
            return items.Count > 0 && items.All(i => done.Contains(i.id));
        }

        public ResearchItem FindNextInBranch(ResearchBranch branch) => settings.GetItemsInBranch(branch).FirstOrDefault(i => !done.Contains(i.id));

        public bool HasUnlock(string unlock) =>
            !string.IsNullOrEmpty(unlock) && settings.Items.Any(i => i != null && i.unlock == unlock && done.Contains(i.id));

        /*
        ┌─ ResearchLab ───────────────────────────────────
        │  says why an item can't start now
        ├─ example ───────────────────────────────────────
        │      while studying Compost Beds  →  "Studying Compost Beds."; can start  →  ""
        */
        public string DescribeWhyBlocked(ResearchItem item, ColonyEconomyModel model)
        {
            if (item == null) return "Nothing to study.";
            if (!IsOpen(model)) return $"The Research Lab opens at {model?.GetLevel(settings.RequiredLevel).displayName ?? "Outpost"}.";
            if (done.Contains(item.id)) return "Already studied.";
            if (Current != null) return $"Studying {Current.displayName}.";
            if (FindNextInBranch(item.branch) != item) return $"Study {FindNextInBranch(item.branch)?.displayName} first.";
            if (model.Credits < item.cost) return "Not enough credits.";
            return "";
        }

        public bool CanStart(ResearchItem item, ColonyEconomyModel model) => DescribeWhyBlocked(item, model) == "";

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

        /*
        ┌─ ResearchLab ───────────────────────────────────
        │  studies for a while; leftover time is not carried over
        ├─ in ────────────────────────────────────────────
        │      seconds   double
        │      speed     double   1 = normal
        ├─ out ───────────────────────────────────────────
        │      ResearchItem   the item finished, or null
        ├─ example ───────────────────────────────────────
        │      5 min item, 4 min done, 120 s  →  that item
        */
        public ResearchItem TickStudy(double seconds, double speed = 1)
        {
            if (Current == null || seconds <= 0)
            {
                return null;
            }

            Progress += seconds * Math.Max(0, speed);
            if (Progress < Current.StudySeconds - CompletionTolerance)
            {
                return null;
            }

            ResearchItem finished = Current;
            done.Add(finished.id);
            Current = null;
            Progress = 0;
            return finished;
        }

        public double GetSecondsLeft(double speed = 1) =>
            Current == null ? 0 : Math.Max(0, Current.StudySeconds - Progress) / Math.Max(SlowestStudySpeed, speed);

        /*
        ┌─ ResearchLab ───────────────────────────────────
        │  lists community buildings to pick once Community is done
        ├─ example ───────────────────────────────────────
        │      Community not finished  →  empty
        */
        public IReadOnlyList<SpecialBuilding> GetCommunityOffer() =>
            IsBranchDone(ResearchBranch.Community) && CommunityBuildingID == ""
                ? settings.CommunityChoices.Where(b => b != null).ToList()
                : new List<SpecialBuilding>();

        public bool TryChooseCommunityBuilding(string id)
        {
            if (!GetCommunityOffer().Any(b => b.id == id))
            {
                return false;
            }

            CommunityBuildingID = id;
            return true;
        }

        public List<SpecialBuilding> GetSpecialBuildings()
        {
            List<SpecialBuilding> list = new List<SpecialBuilding>();
            if (IsBranchDone(ResearchBranch.Nature)) list.Add(settings.NatureBuilding);
            if (CommunityBuilding != null) list.Add(CommunityBuilding);
            if (IsBranchDone(ResearchBranch.Discovery)) list.Add(settings.DiscoveryBuilding);
            return list;
        }

        public ColonyModifiers GetModifiers()
        {
            ColonyModifiers modifiers = new ColonyModifiers();
            foreach (ResearchItem item in settings.Items.Where(i => i != null && done.Contains(i.id)))
            {
                modifiers.Add(item.effects);
            }

            foreach (SpecialBuilding building in GetSpecialBuildings())
            {
                modifiers.Add(building.effects);
            }

            return modifiers;
        }

        // ─── saving ──────────────────────────────────────────────────────

        public void WriteTo(ColonySaveData data)
        {
            data.researchDone = settings.Items.Where(i => i != null && done.Contains(i.id)).Select(i => i.id).ToList();
            data.researchCurrent = Current?.id ?? "";
            data.researchProgress = Progress;
            data.communityBuilding = CommunityBuildingID;
        }

        /*
        ┌─ ResearchLab ───────────────────────────────────
        │  restores research; unknown ids are dropped
        ├─ example ───────────────────────────────────────
        │      version 5 save  →  nothing studied
        */
        public void ReadFrom(ColonySaveData data)
        {
            done.Clear();
            Current = null;
            Progress = 0;
            CommunityBuildingID = "";
            if (data == null || data.version < FirstVersionWithResearch)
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
                CommunityBuildingID = data.communityBuilding;
            }
        }
    }
}
