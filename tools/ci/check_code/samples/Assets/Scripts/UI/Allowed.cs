/*
╔═ Allowed.cs ══════════════════════════════════════════════════════════════════════════
║  samples · overrides
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      check_code --self-test
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
// check:allow-file full-words single letters are the maths notation here
namespace Driftward.UI
{
    public class Allowed
    {
        public double GetArea(double r)
        {
            return 3.14159 * r * r; // check:allow named-numbers pi, as written in the formula
        }

        // check:allow named-numbers the whole method is a table of pixel offsets
        public double GetOffset(int row)
        {
            double offset = row * 12.5;
            return offset + 40;
        }

        public double GetHalf(double v)
        {
            // check:allow named-numbers
            return v / 2; // expect: named-numbers
        }
        // expect-3: allow-needs-reason
    }
}
