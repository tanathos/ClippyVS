using System;

namespace Recoding.ClippyVSPackage.Tests
{
    /// <summary>
    /// A clock the tests can move
    /// </summary>
    internal sealed class FakeClock
    {
        public DateTime Now { get; set; } = TestData.Start;

        public void Advance(TimeSpan time) => Now += time;

        public Func<DateTime> AsFunc() => () => Now;
    }
}
