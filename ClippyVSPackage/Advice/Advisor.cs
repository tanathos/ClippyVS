using Microsoft.VisualStudio.Shell;
using Community.VisualStudio.Toolkit;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Editor;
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

            if (tip.Action != TipAction.None)
                buttons.Add(new BalloonButton(tip.ActionText, () => RunAction(tip, context)));

            buttons.Add(new BalloonButton("Not now", _balloon.HideBalloon));
            buttons.Add(new BalloonButton("Don't show this tip again", () => DisableTip(tip)));

            _balloon.ShowBalloon(tip.Render(context), _anchor, buttons.ToArray());
        }

        private void RunAction(Tip tip, AdviceContext context)
        {
            _balloon.HideBalloon();

            switch (tip.Action)
            {
                case TipAction.ShowErrorList:
                    VS.Commands.ExecuteAsync("View.ErrorList").FireAndForget();
                    break;

                case TipAction.GoToLine:
                    CodeFinding finding = tip.Finding(context);
                    if (finding != null)
                        GoToLineAsync(context.DocumentPath, finding.Line).FireAndForget();
                    break;
            }
        }

        /// <summary>
        /// Opens the file (if it is not already) and puts the caret on the line, in the middle of the editor
        /// </summary>
        private static async System.Threading.Tasks.Task GoToLineAsync(string path, int lineNumber)
        {
            DocumentView view = await VS.Documents.OpenAsync(path);
            IWpfTextView textView = view?.TextView;
            if (textView == null)
                return;

            ITextSnapshot snapshot = textView.TextSnapshot;
            int index = Math.Max(0, Math.Min(lineNumber - 1, snapshot.LineCount - 1));
            ITextSnapshotLine line = snapshot.GetLineFromLineNumber(index);

            textView.Caret.MoveTo(line.Start);
            textView.ViewScroller.EnsureSpanVisible(new SnapshotSpan(line.Start, line.Length), EnsureSpanVisibleOptions.AlwaysCenter);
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
