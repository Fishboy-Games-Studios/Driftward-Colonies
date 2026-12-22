/*
╔═ ResearchLab.cs ══════════════════════════════════════════════════════════════════════
║  game logic · research
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      ColonyEconomy  →  one lab per colony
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
    ┃      CommunityBuildingId   string            "" until chosen
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      WhyNot(ResearchItem, ColonyEconomyModel)     →  string, "" if it can start
    ┃      TryStart(ResearchItem, ColonyEconomyModel)   →  bool
    ┃      Advance(double, double)                      →  ResearchItem
    ┃      TryChooseCommunityBuilding(string)           →  bool
    ┃      Modifiers()                                  →  ColonyModifiers
    ┃      ReadFrom(ColonySaveData)                     →  void
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ColonyEconomy   new one each colony, after a drift
    */
    public sealed class ResearchLab
    {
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

        public ResearchItem NextIn(ResearchBranch branch) => settings.InBranch(branch).FirstOrDefault(i => !done.Contains(i.id));

        public bool HasUnlock(string unlock) =>
            !string.IsNullOrEmpty(unlock) && settings.Items.Any(i => i != null && i.unlock == unlock && done.Contains(i.id));

        /*
        ┌─ ResearchLab ───────────────────────────────────
        │  says why an item can't start now
        ├─ example ───────────────────────────────────────
        │      while studying Compost Beds  →  "Studying Compost Beds."; can start  →  ""
        */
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

        public double SecondsLeft(double speed = 1) =>
            Current == null ? 0 : Math.Max(0, Current.StudySeconds - Progress) / Math.Max(0.01, speed);

        /*
        ┌─ ResearchLab ───────────────────────────────────
        │  community buildings to pick from, once, after Community
        ├─ example ───────────────────────────────────────
        │      Community not finished  →  empty
        */
        public IReadOnlyList<SpecialBuilding> CommunityOffer() =>
            IsBranchDone(ResearchBranch.Community) && CommunityBuildingId == ""
                ? settings.CommunityChoices.Where(b => b != null).ToList()
                : new List<SpecialBuilding>();

        public bool TryChooseCommunityBuilding(string id)
        {
            if (!CommunityOffer().Any(b => b.id == id))
            {
                return false;
            }

            CommunityBuildingId = id;
            return true;
        }

        public List<SpecialBuilding> SpecialBuildings()
        {
            List<SpecialBuilding> list = new List<SpecialBuilding>();
            if (IsBranchDone(ResearchBranch.Nature)) list.Add(settings.NatureBuilding);
            if (CommunityBuilding != null) list.Add(CommunityBuilding);
            if (IsBranchDone(ResearchBranch.Discovery)) list.Add(settings.DiscoveryBuilding);
            return list;
        }

        public ColonyModifiers Modifiers()
        {
            ColonyModifiers m = new ColonyModifiers();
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

        // ─── saving ──────────────────────────────────────────────────────

        public void WriteTo(ColonySaveData data)
        {
            data.researchDone = settings.Items.Where(i => i != null && done.Contains(i.id)).Select(i => i.id).ToList();
            data.researchCurrent = Current?.id ?? "";
            data.researchProgress = Progress;
            data.communityBuilding = CommunityBuildingId;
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
