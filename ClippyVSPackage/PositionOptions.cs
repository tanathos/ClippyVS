using Community.VisualStudio.Toolkit;
using System.ComponentModel;

namespace Recoding.ClippyVSPackage
{
    /// <summary>
    /// Where Clippy was left, relative to the main window. Not shown in the options dialog.
    /// NaN means "never positioned": the default position is used.
    /// </summary>
    internal class PositionOptions : BaseOptionModel<PositionOptions>
    {
        [Browsable(false)]
        public double RelativeTop { get; set; } = double.NaN;

        [Browsable(false)]
        public double RelativeLeft { get; set; } = double.NaN;
    }
}
