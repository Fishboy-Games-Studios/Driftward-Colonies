// expect+4: box-file-header
using System;

/*
╔═ Wrong.cs ════════════════════════════════════════════════════════════════════════════
║  samples · comment boxes
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      check_code --self-test
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      BadBoxes   class
║      Gone       class
*/
// expect-8: box-title, box-declares
// expect-5: box-shape
// expect-4: box-shape
namespace Driftward.UI
{
    // expect+2: box-summary
    /*
    ┏━ BadBoxes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  shows what a box may not do
    ┃  a second line of prose
    ┣━ notes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      anything
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Show()     →  void
    ┃      Vanish()   →  void
    ┗━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    */
    // expect-7: box-shape
    // expect-11: box-methods
    // expect-4: box-shape
    public class BadBoxes
    {
        // expect+3: box-summary
        /*
        ┌─ BadBoxes ──────────────────────────────────────
        │  this summary runs on for far longer than twelve words so that it should be flagged
        ├─ example ─────── keep-width
        │      nothing  →  nothing
        */
        // expect-3: box-shape
        public void Show()
        {
        }

        // expect+2: box-title
        /*
        ┌─ Show ──────────────────────────────────────────
        │  hides the panel
        */
        public void Hide()
        {
        }

        // expect+2: box-shape
        /*
        ┏━ BadBoxes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃  a type box on a method
        */
        public void Close()
        {
        }
    }
}
