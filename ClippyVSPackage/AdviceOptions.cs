using Community.VisualStudio.Toolkit;
using System.ComponentModel;

namespace Recoding.ClippyVSPackage
{
    /// <summary>
    /// What the user asked Clippy not to say again. Not shown in the options dialog.
    /// </summary>
    internal class AdviceOptions : BaseOptionModel<AdviceOptions>
    {
        [Browsable(false)]
        public string DisabledTips { get; set; } = string.Empty;

        public string[] GetDisabledTipIds() => DisabledTips.Split(new[] { ';' }, System.StringSplitOptions.RemoveEmptyEntries);

        public void SetDisabledTipIds(string[] ids) => DisabledTips = string.Join(";", ids);
    }
}
