/*
╔═ BadLayout.cs ════════════════════════════════════════════════════════════════════════
║  samples · layout rules
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      check_code --self-test
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections.Generic;

namespace Driftward.Economy
{
    public class BadLayout
    {
        List<int> counts = new List<int>(); // expect: explicit-access

        /// <summary>XML doc comments are not used.</summary>
        public int GetTotal() // expect-1: no-xml-doc
        {
            var total = 0; // expect: explicit-type
            foreach (var count in counts) // expect: explicit-type
            {
                if (count > 0)
                    total += count; // expect: braces
            }

            if (int.TryParse("1", out var parsed)) // expect: explicit-type
            {
                total += parsed;
            }

            return total;
        }

        #region Nesting
        // expect-1: no-region
        public void ShowDeep(bool isOn)
        {
            foreach (int count in counts)
            {
                if (count > 0)
                {
                    while (isOn)
                    {
                        if (count > 1) // expect: nesting
                        {
                            isOn = false;
                        }
                    }
                }
                else if (count < 0)
                {
                    isOn = true;
                }
            }
        }
        #endregion
    }
}
