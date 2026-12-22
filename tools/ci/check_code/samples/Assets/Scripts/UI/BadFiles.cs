/*
╔═ BadFiles.cs ═════════════════════════════════════════════════════════════════════════
║  samples · what may share a file
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      SharedKind    enum
║      Loner         struct
║      SecondPanel   class
║      BadFiles      class
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      check_code --self-test
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
namespace Driftward.UI
{
    public enum SharedKind // expect: helper-own-file
    {
        Plain,
        Fancy,
    }

    public struct Loner // expect: helper-belongs
    {
        public double amount;
    }

    public class SecondPanel // expect: one-class-per-file
    {
        public SharedKind kind;

        public void Show()
        {
        }
    }

    public class BadFiles
    {
        public SharedKind kind;
        public SecondPanel panel;

        public void Hide()
        {
        }
    }
}
