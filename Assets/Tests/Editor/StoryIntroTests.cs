/*
╔═ StoryIntroTests.cs ══════════════════════════════════════════════════════════════════
║  tests · story intro
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Unity Test Runner  →  EditMode
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using Driftward.Onboarding;
using Driftward.Save;
using NUnit.Framework;

namespace Driftward.Tests
{
    /*
    ┏━ StoryIntroTests ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  checks the short story shown the first time the game opens
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Unity Test Runner   EditMode, one per run
    */
    public class StoryIntroTests
    {
        private static StoryIntro MakeFreshIntro()
        {
            StoryIntro intro = new StoryIntro();
            intro.ReadFrom(null);
            return intro;
        }

        [Test]
        public void A_brand_new_player_sees_the_story_from_the_first_line()
        {
            StoryIntro intro = MakeFreshIntro();

            Assert.That(intro.IsSeen, Is.False);
            Assert.That(intro.Index, Is.EqualTo(0));
            Assert.That(intro.Line, Is.EqualTo(StoryIntro.Lines[0]));
            Assert.That(intro.ButtonText, Is.EqualTo("Next"));
        }

        [Test]
        public void Next_walks_every_line_and_the_last_one_ends_it()
        {
            StoryIntro intro = MakeFreshIntro();

            for (int i = 1; i < StoryIntro.Lines.Length; i++)
            {
                Assert.That(intro.TryFinishStory(), Is.False);
                Assert.That(intro.Line, Is.EqualTo(StoryIntro.Lines[i]));
            }

            Assert.That(intro.ButtonText, Is.EqualTo("Begin"));
            Assert.That(intro.TryFinishStory(), Is.True);
            Assert.That(intro.IsSeen, Is.True);
            Assert.That(intro.TryFinishStory(), Is.False);
        }

        [Test]
        public void Skip_ends_it_for_good()
        {
            StoryIntro intro = MakeFreshIntro();
            intro.TryFinishStory();
            intro.Skip();

            Assert.That(intro.IsSeen, Is.True);
            Assert.That(intro.TryFinishStory(), Is.False);
        }

        [Test]
        public void Seeing_it_is_saved_so_it_never_shows_again()
        {
            StoryIntro intro = MakeFreshIntro();
            intro.Skip();
            ColonySaveData data = new ColonySaveData { version = ColonySaveData.CurrentVersion };
            intro.WriteTo(data);

            StoryIntro loaded = new StoryIntro();
            loaded.ReadFrom(data);

            Assert.That(data.isIntroSeen, Is.True);
            Assert.That(loaded.IsSeen, Is.True);
        }

        [Test]
        public void A_save_where_it_was_not_finished_shows_it_again()
        {
            StoryIntro loaded = new StoryIntro();
            loaded.ReadFrom(new ColonySaveData { version = ColonySaveData.CurrentVersion, isIntroSeen = false });

            Assert.That(loaded.IsSeen, Is.False);
        }

        [Test]
        public void Players_from_before_the_story_existed_skip_it()
        {
            StoryIntro loaded = new StoryIntro();
            loaded.ReadFrom(new ColonySaveData { version = 9 });

            Assert.That(loaded.IsSeen, Is.True);
        }

        [Test]
        public void Replay_shows_the_story_again_from_the_first_line()
        {
            StoryIntro intro = MakeFreshIntro();
            intro.TryFinishStory();
            intro.Skip();

            intro.ShowAgain();

            Assert.That(intro.IsSeen, Is.False);
            Assert.That(intro.Index, Is.EqualTo(0));
        }

        [Test]
        public void Every_line_is_short_enough_for_one_screen()
        {
            foreach (string line in StoryIntro.Lines)
            {
                Assert.That(line.Length, Is.LessThanOrEqualTo(110), line);
            }
        }
    }
}
