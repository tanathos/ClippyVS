using System;
using System.Collections.Generic;
using System.Linq;

namespace Recoding.ClippyVSPackage.Advice
{
    /// <summary>
    /// Decides whether Clippy speaks, and what he says. It knows nothing about VS or WPF,
    /// so the rules can be tested and tuned in one place.
    /// </summary>
    internal sealed class AdviceScheduler
    {
        private readonly IReadOnlyList<Tip> _tips;
        private readonly Func<DateTime> _now;
        private readonly Random _random;

        private readonly HashSet<string> _disabled;
        private readonly Dictionary<string, DateTime> _lastShown = new Dictionary<string, DateTime>();
        private DateTime? _lastAnyShown;
        private int _shownThisSession;

        public AdviceScheduler(IReadOnlyList<Tip> tips, IEnumerable<string> disabledTipIds, Func<DateTime> now = null, Random random = null)
        {
            _tips = tips;
            _disabled = new HashSet<string>(disabledTipIds ?? Enumerable.Empty<string>(), StringComparer.Ordinal);
            _now = now ?? (() => DateTime.UtcNow);
            _random = random ?? new Random();
        }

        /// <summary>
        /// Minimum time between two balloons and the most balloons in a session, for each level
        /// </summary>
        internal static void GetLimits(Chattiness level, out TimeSpan minInterval, out int maxPerSession)
        {
            switch (level)
            {
                case Chattiness.Quiet:
                    minInterval = TimeSpan.FromMinutes(30);
                    maxPerSession = 4;
                    break;
                case Chattiness.Chatty:
                    minInterval = TimeSpan.FromMinutes(2);
                    maxPerSession = 60;
                    break;
                case Chattiness.Off:
                    minInterval = TimeSpan.MaxValue;
                    maxPerSession = 0;
                    break;
                default:
                    minInterval = TimeSpan.FromMinutes(10);
                    maxPerSession = 15;
                    break;
            }
        }

        /// <summary>
        /// The tip to show for this situation, or null if Clippy should keep quiet.
        /// The caller reports it with <see cref="MarkShown"/> once it is actually on screen.
        /// </summary>
        public Tip Choose(AdviceContext context, Chattiness level)
        {
            GetLimits(level, out TimeSpan minInterval, out int maxPerSession);

            if (level == Chattiness.Off || _shownThisSession >= maxPerSession)
                return null;

            DateTime now = _now();

            if (_lastAnyShown.HasValue && now - _lastAnyShown.Value < minInterval)
                return null;

            List<Tip> candidates = _tips
                .Where(t => t.AppliesTo(context))
                .Where(t => !_disabled.Contains(t.Id))
                .Where(t => !_lastShown.TryGetValue(t.Id, out DateTime last) || now - last >= TimeSpan.FromMinutes(t.CooldownMinutes))
                .ToList();

            // A tip written for this exact situation beats a generic one
            if (candidates.Count > 0)
            {
                int top = candidates.Max(t => t.Priority);
                candidates = candidates.Where(t => t.Priority == top).ToList();
            }

            return PickWeighted(candidates);
        }

        public void MarkShown(Tip tip)
        {
            DateTime now = _now();
            _lastShown[tip.Id] = now;
            _lastAnyShown = now;
            _shownThisSession++;
        }

        /// <summary>
        /// "Don't show this again"
        /// </summary>
        public void Disable(string tipId)
        {
            _disabled.Add(tipId);
        }

        public IReadOnlyCollection<string> DisabledTipIds => _disabled;

        private Tip PickWeighted(List<Tip> candidates)
        {
            if (candidates.Count == 0)
                return null;

            double total = candidates.Sum(t => Math.Max(t.Weight, 0));
            if (total <= 0)
                return candidates[_random.Next(candidates.Count)];

            double roll = _random.NextDouble() * total;
            foreach (Tip tip in candidates)
            {
                roll -= Math.Max(tip.Weight, 0);
                if (roll < 0)
                    return tip;
            }

            return candidates[candidates.Count - 1];
        }
    }
}
