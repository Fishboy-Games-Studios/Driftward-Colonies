/*
╔═ FileScoped.cs ═══════════════════════════════════════════════════════════════════════
║  samples · namespace style
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      check_code --self-test
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
namespace Driftward.UI; // expect: block-namespace

public class FileScoped
{
    public SharedKind second;
}
