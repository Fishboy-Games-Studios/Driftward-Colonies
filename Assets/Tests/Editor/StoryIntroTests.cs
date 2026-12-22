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
    // The short story shown the very first time the game opens.
    public class StoryIntroTests
    {
        private static StoryIntro Fresh()
        {
            StoryIntro s = new StoryIntro();
            s.ReadFrom(null);
            return s;
        }

        [Test]
        public void A_brand_new_player_sees_the_story_from_the_first_line()
        {
            StoryIntro s = Fresh();

            Assert.That(s.Seen, Is.False);
            Assert.That(s.Index, Is.EqualTo(0));
            Assert.That(s.Line, Is.EqualTo(StoryIntro.Lines[0]));
            Assert.That(s.ButtonText, Is.EqualTo("Next"));
        }

        [Test]
        public void Next_walks_every_line_and_the_last_one_ends_it()
        {
            StoryIntro s = Fresh();

            for (int i = 1; i < StoryIntro.Lines.Length; i++)
            {
                Assert.That(s.Next(), Is.False);
                Assert.That(s.Line, Is.EqualTo(StoryIntro.Lines[i]));
            }

            Assert.That(s.ButtonText, Is.EqualTo("Begin"));
            Assert.That(s.Next(), Is.True);
            Assert.That(s.Seen, Is.True);
            Assert.That(s.Next(), Is.False);
        }

        [Test]
        public void Skip_ends_it_for_good()
        {
            StoryIntro s = Fresh();
            s.Next();
            s.Skip();

            Assert.That(s.Seen, Is.True);
            Assert.That(s.Next(), Is.False);
        }

        [Test]
        public void Seeing_it_is_saved_so_it_never_shows_again()
        {
            StoryIntro s = Fresh();
            s.Skip();
            ColonySaveData data = new ColonySaveData { version = ColonySaveData.CurrentVersion };
            s.WriteTo(data);

            StoryIntro loaded = new StoryIntro();
            loaded.ReadFrom(data);

            Assert.That(data.introSeen, Is.True);
            Assert.That(loaded.Seen, Is.True);
        }

        [Test]
        public void A_save_where_it_was_not_finished_shows_it_again()
        {
            StoryIntro loaded = new StoryIntro();
            loaded.ReadFrom(new ColonySaveData { version = ColonySaveData.CurrentVersion, introSeen = false });

            Assert.That(loaded.Seen, Is.False);
        }

        [Test]
        public void Players_from_before_the_story_existed_skip_it()
        {
            StoryIntro loaded = new StoryIntro();
            loaded.ReadFrom(new ColonySaveData { version = 9 });

            Assert.That(loaded.Seen, Is.True);
        }

        [Test]
        public void Replay_shows_the_story_again_from_the_first_line()
        {
            StoryIntro s = Fresh();
            s.Next();
            s.Skip();

            s.Replay();

            Assert.That(s.Seen, Is.False);
            Assert.That(s.Index, Is.EqualTo(0));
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
