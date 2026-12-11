using Recoding.ClippyVSPackage.Advice;
using System;
using System.Linq;
using Xunit;

namespace Recoding.ClippyVSPackage.Tests
{
    public class AdviceSchedulerTests
    {
        private static readonly System.Collections.Generic.IReadOnlyList<Tip> Tips = TestData.ShippedTips();
        private static readonly AdviceContext CSharpFile = new AdviceContext(AdviceEvent.FileOpened, @"C:\x\Foo.CS");

        private static AdviceScheduler Scheduler(FakeClock clock, string[] disabled = null, int seed = 1)
            => new AdviceScheduler(Tips, disabled, clock.AsFunc(), new Random(seed));

        [Fact]
        public void A_csharp_file_gets_a_csharp_tip()
        {
            Tip tip = Scheduler(new FakeClock()).Choose(CSharpFile, Chattiness.Normal);

            Assert.NotNull(tip);
            Assert.Contains(".cs", tip.Extensions);
        }

        [Fact]
        public void Clippy_keeps_quiet_right_after_a_balloon_and_speaks_again_later_with_another_tip()
        {
            var clock = new FakeClock();
            AdviceScheduler scheduler = Scheduler(clock);

            Tip first = scheduler.Choose(CSharpFile, Chattiness.Normal);
            scheduler.MarkShown(first);

            Assert.Null(scheduler.Choose(CSharpFile, Chattiness.Normal));

            clock.Advance(TimeSpan.FromMinutes(11));
            Tip second = scheduler.Choose(CSharpFile, Chattiness.Normal);

            Assert.NotNull(second);
            Assert.NotEqual(first.Id, second.Id);
        }

        [Fact]
        public void A_tip_is_not_repeated_before_its_cooldown_ends()
        {
            var clock = new FakeClock();
            var only = new[] { new Tip { Id = "t", Event = AdviceEvent.FileOpened, Text = "x", CooldownMinutes = 60 } };
            var scheduler = new AdviceScheduler(only, null, clock.AsFunc(), new Random(1));

            scheduler.MarkShown(scheduler.Choose(CSharpFile, Chattiness.Chatty));

            clock.Advance(TimeSpan.FromMinutes(30));
            Assert.Null(scheduler.Choose(CSharpFile, Chattiness.Chatty));

            clock.Advance(TimeSpan.FromMinutes(31));
            Assert.NotNull(scheduler.Choose(CSharpFile, Chattiness.Chatty));
        }

        [Fact]
        public void Off_never_speaks()
        {
            Assert.Null(Scheduler(new FakeClock()).Choose(CSharpFile, Chattiness.Off));
        }

        [Theory]
        [InlineData("Quiet", 4)]
        [InlineData("Normal", 15)]
        public void The_session_cap_is_respected(string levelName, int cap)
        {
            var level = (Chattiness)Enum.Parse(typeof(Chattiness), levelName);
            var clock = new FakeClock();
            var tips = Enumerable.Range(0, 100).Select(i => new Tip { Id = "t" + i, Event = AdviceEvent.FileOpened, Text = "x" }).ToList();
            var scheduler = new AdviceScheduler(tips, null, clock.AsFunc(), new Random(5));
            int shown = 0;

            for (int i = 0; i < 100; i++)
            {
                clock.Advance(TimeSpan.FromHours(5));
                Tip tip = scheduler.Choose(CSharpFile, level);
                if (tip != null)
                {
                    scheduler.MarkShown(tip);
                    shown++;
                }
            }

            Assert.Equal(cap, shown);
        }

        [Fact]
        public void Disabled_tips_are_never_chosen()
        {
            string[] csTips = Tips.Where(t => t.Extensions.Contains(".cs") && t.When?.Finding == null).Select(t => t.Id).ToArray();

            Assert.Null(Scheduler(new FakeClock(), csTips).Choose(CSharpFile, Chattiness.Chatty));
        }

        [Fact]
        public void Nothing_is_said_for_an_unknown_file_type_or_an_unrelated_event()
        {
            AdviceScheduler scheduler = Scheduler(new FakeClock());

            Assert.Null(scheduler.Choose(new AdviceContext(AdviceEvent.FileOpened, "a.xyz"), Chattiness.Chatty));
            Assert.Null(scheduler.Choose(new AdviceContext(AdviceEvent.FileSaved, "a.cs"), Chattiness.Chatty));
        }

        [Fact]
        public void Every_tip_can_be_reached()
        {
            // Regression test for the old Random.Next(0, Count - 1), which never picked the last sentence
            var clock = new FakeClock();
            var csTips = Tips.Where(t => t.Event == AdviceEvent.FileOpened && t.Extensions.Contains(".cs") && t.When?.Finding == null).ToList();
            var scheduler = Scheduler(clock, seed: 3);
            var seen = new System.Collections.Generic.HashSet<string>();

            for (int i = 0; i < 2000; i++)
            {
                clock.Advance(TimeSpan.FromMinutes(1));
                Tip tip = scheduler.Choose(CSharpFile, Chattiness.Chatty);
                if (tip != null)
                    seen.Add(tip.Id);

                // Never "shown": the cooldown and the interval must not hide any tip from the draw
            }

            Assert.Equal(csTips.Select(t => t.Id).OrderBy(x => x), seen.OrderBy(x => x));
        }

        [Fact]
        public void The_highest_priority_wins()
        {
            var tips = new[]
            {
                new Tip { Id = "low", Event = AdviceEvent.FileOpened, Text = "x", Priority = 0 },
                new Tip { Id = "high", Event = AdviceEvent.FileOpened, Text = "x", Priority = 5 }
            };

            for (int seed = 0; seed < 20; seed++)
                Assert.Equal("high", new AdviceScheduler(tips, null, null, new Random(seed)).Choose(CSharpFile, Chattiness.Chatty).Id);
        }

        [Fact]
        public void Weights_change_how_often_a_tip_is_drawn()
        {
            var tips = new[]
            {
                new Tip { Id = "rare", Event = AdviceEvent.FileOpened, Text = "x", Weight = 1 },
                new Tip { Id = "common", Event = AdviceEvent.FileOpened, Text = "x", Weight = 9 }
            };
            var scheduler = new AdviceScheduler(tips, null, null, new Random(11));

            int common = Enumerable.Range(0, 1000).Count(_ => scheduler.Choose(CSharpFile, Chattiness.Chatty).Id == "common");

            Assert.InRange(common, 850, 950);
        }
    }
}
