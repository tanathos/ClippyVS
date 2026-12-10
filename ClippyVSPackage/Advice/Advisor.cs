using Microsoft.VisualStudio.Shell;
using Community.VisualStudio.Toolkit;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Recoding.ClippyVSPackage.Advice
{
    /// <summary>
    /// Connects the advice rules to Clippy: asks the scheduler for a tip and shows it in the balloon
    /// </summary>
    internal sealed class Advisor
    {
        private readonly Balloon _balloon;
        private readonly SpriteContainer _anchor;
        private readonly AdviceScheduler _scheduler;

        public Advisor(Balloon balloon, SpriteContainer anchor)
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            _balloon = balloon;
            _anchor = anchor;
            _scheduler = new AdviceScheduler(TipCatalog.Load(), AdviceOptions.Instance.GetDisabledTipIds());
        }

        /// <summary>
        /// Something happened in the IDE: Clippy may have something to say about it
        /// </summary>
        public void Offer(AdviceContext context)
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            // Don't talk over another balloon, or from a Clippy the user has sent away
            if (_balloon.IsVisible || !_anchor.IsVisible)
                return;

            Tip tip = _scheduler.Choose(context, GeneralOptions.Instance.Chattiness);
            if (tip == null)
                return;

            _scheduler.MarkShown(tip);

            var buttons = new List<BalloonButton>();

            if (tip.Action == TipAction.ShowErrorList)
                buttons.Add(new BalloonButton(tip.ActionText, () => RunAction(tip)));

            buttons.Add(new BalloonButton("Not now", _balloon.HideBalloon));
            buttons.Add(new BalloonButton("Don't show this tip again", () => DisableTip(tip)));

            _balloon.ShowBalloon(tip.Render(context), _anchor, buttons.ToArray());
        }

        private void RunAction(Tip tip)
        {
            _balloon.HideBalloon();

            if (tip.Action == TipAction.ShowErrorList)
                VS.Commands.ExecuteAsync("View.ErrorList").FireAndForget();
        }

        private void DisableTip(Tip tip)
        {
            _scheduler.Disable(tip.Id);

            AdviceOptions.Instance.SetDisabledTipIds(_scheduler.DisabledTipIds.OrderBy(id => id).ToArray());
            AdviceOptions.Instance.Save();

            _balloon.HideBalloon();
        }
    }
}
