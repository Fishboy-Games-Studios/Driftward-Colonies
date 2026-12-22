/*
╔═ WrongName.cs ════════════════════════════════════════════════════════════════════════
║  samples · file and namespace
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      check_code --self-test
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
namespace Driftward.Economy // expect: namespace-folder
{
    public class SomethingElse // expect: file-name
    {
        public SharedKind first;
    }
}
