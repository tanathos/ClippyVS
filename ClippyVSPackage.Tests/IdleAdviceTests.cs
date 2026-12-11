using Recoding.ClippyVSPackage.Advice;
using System;
using System.Linq;
using Xunit;

namespace Recoding.ClippyVSPackage.Tests
{
    public class IdleAdviceTests
    {
        private static readonly System.Collections.Generic.IReadOnlyList<Tip> Tips = TestData.ShippedTips();

        [Fact]
        public void There_are_idle_tips_and_they_are_rare()
        {
            var idle = Tips.Where(t => t.Event == AdviceEvent.Idle).ToList();

            Assert.True(idle.Count >= 3);
            Assert.All(idle, t => Assert.True(t.CooldownMinutes >= 1440, t.Id + " should not repeat within a day"));
        }

        [Fact]
        public void Idle_only_brings_idle_tips_and_nothing_else_does()
        {
            var scheduler = new AdviceScheduler(Tips, null, new FakeClock().AsFunc(), new Random(1));
            Tip tip = scheduler.Choose(new AdviceContext(AdviceEvent.Idle), Chattiness.Normal);

            Assert.NotNull(tip);
            Assert.StartsWith("idle-", tip.Id);

            Assert.DoesNotContain(Tips.Where(t => t.Event != AdviceEvent.Idle), t => t.AppliesTo(new AdviceContext(AdviceEvent.Idle)));
        }

        [Fact]
        public void An_idle_tip_is_not_repeated_the_same_day()
        {
            var clock = new FakeClock();
            var scheduler = new AdviceScheduler(Tips, null, clock.AsFunc(), new Random(1));
            var context = new AdviceContext(AdviceEvent.Idle);
            int idleCount = Tips.Count(t => t.Event == AdviceEvent.Idle);

            var seen = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < idleCount; i++)
            {
                clock.Advance(TimeSpan.FromMinutes(31));
                Tip tip = scheduler.Choose(context, Chattiness.Chatty);
                Assert.NotNull(tip);
                Assert.True(seen.Add(tip.Id), tip.Id + " came back within a day");
                scheduler.MarkShown(tip);
            }

            clock.Advance(TimeSpan.FromMinutes(31));
            Assert.Null(scheduler.Choose(context, Chattiness.Chatty));
        }
    }
}
