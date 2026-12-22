/*
╔═ GoodWallet.cs ═══════════════════════════════════════════════════════════════════════
║  samples · code that passes every rule
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      WalletChange   enum
║      WalletEntry    struct
║      GoodWallet     class
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      check_code --self-test
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;

namespace Driftward.Economy
{
    /*
    ┏━ WalletChange ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  why a balance moved
    ┣━ cases ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Earned   income
    ┃      Spent    a purchase
    */
    public enum WalletChange
    {
        Earned,
        Spent,
    }

    public struct WalletEntry
    {
        public WalletChange change;
        public double amount;
    }

    /*
    ┏━ GoodWallet ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds credits and records each change
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      credits    double   50 at the start
    ┃      isLocked   bool
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      CanSpend             →  bool
    ┃      TrySpend(double)     →  bool
    ┃      AddIncome(double)    →  void
    */
    public class GoodWallet
    {
        private const double StartingCredits = 50;
        private const int MaxEntries = 20;

        private readonly List<WalletEntry> entries = new List<WalletEntry>();
        private double credits = StartingCredits;
        private bool isLocked;
        private string ownerID = "";

        public event Action BalanceChanged;

        public bool CanSpend => !isLocked;

        public string OwnerID => ownerID;

        public void Start()
        {
            BalanceChanged += OnBalanceChanged;
        }

        /*
        ┌─ GoodWallet ────────────────────────────────────
        │  takes the cost out when there are enough credits
        ├─ example ───────────────────────────────────────
        │      50 credits, cost 20  →  true, 30 left
        */
        public bool TrySpend(double cost)
        {
            if (isLocked || cost > credits)
            {
                return false;
            }

            credits -= cost;
            AddEntry(WalletChange.Spent, cost);
            return true;
        }

        public void AddIncome(double amount)
        {
            credits += amount;
            AddEntry(WalletChange.Earned, amount);
        }

        private void AddEntry(WalletChange change, double amount)
        {
            if (entries.Count >= MaxEntries)
            {
                entries.RemoveAt(0);
            }

            WalletEntry entry = new WalletEntry { change = change, amount = amount };
            entries.Add(entry);
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].amount < 0) return;
            }

            BalanceChanged?.Invoke();
        }

        private void OnBalanceChanged()
        {
            isLocked = credits < 0;
        }
    }
}
