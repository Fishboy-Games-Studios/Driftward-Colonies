/*
╔═ BadNumbers.cs ═══════════════════════════════════════════════════════════════════════
║  samples · number rules
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      check_code --self-test
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using UnityEngine;

namespace Driftward.Economy
{
    public class BadNumbers
    {
        private const double MaxOfflineSeconds = 28800;

        [SerializeField, Min(2)] private int startingLevel = 3;

        public int Limit => 8;

        public double ClampOffline(double seconds)
        {
            const double Minimum = 5; // expect: constants-first
            double capped = seconds > 28800 ? MaxOfflineSeconds : seconds; // expect: named-numbers
            return capped < Minimum ? 0 : capped * 0.5 - 1; // expect: named-numbers
        }

        public double GetBonus(int level = 4)
        {
            return level == -1 ? 0 : level * -2.5f; // expect: named-numbers
        }

        private const int LateConstant = 12; // expect: constants-first
    }
}
