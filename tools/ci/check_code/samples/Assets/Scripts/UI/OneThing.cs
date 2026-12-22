/*
╔═ OneThing.cs ═════════════════════════════════════════════════════════════════════════
║  samples · methods that may do more than one thing
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      check_code --self-test
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
namespace Driftward.UI
{
    public class OneThing
    {
        private const int Small = 3;

        private int count;

        public void SaveAndClose() // expect: one-thing
        {
            count = 0;
        }

        public void Show(bool isAnimated) // expect: one-thing
        {
            if (isAnimated)
            {
                count++;
            }
            else
            {
                count--;
            }
        }

        public void Refresh() // expect: one-thing
        {
            count++;
            // ─── second half ─────────────────────────────────────────────────
            count--;
        }

        /*
        ┌─ OneThing ──────────────────────────────────────
        │  loads the panel and plays the sound
        */
        public void Open() // expect: one-thing
        {
            count = Small;
        }

        public int GetBranchy(int a1, int a2) // expect: one-thing
        {
            if (a1 > 0 && a2 > 0 || a1 < 0 && a2 < 0)
            {
                return a1 > a2 ? a1 : a2;
            }

            for (int i = 0; i < a1; i++)
            {
                if (i == a2 || i == Small)
                {
                    return i;
                }
            }

            return a1 == a2 ? 0 : a1 < a2 ? 1 : a2 == Small ? Small : -1;
        }

        // check:allow one-thing the two halves share one animation
        public void HideAndReset()
        {
            count = 0;
        }

        public void SetCount(bool isOn) // expect: one-thing
        {
            count = isOn ? 1 : 0;
        }
    }
}
