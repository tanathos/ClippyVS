using Community.VisualStudio.Toolkit;
using Microsoft.VisualStudio.Shell;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Recoding.ClippyVSPackage
{
    /// <summary>
    /// The Tools > Options > Clippy VS > General page
    /// </summary>
    internal partial class OptionsProvider
    {
        [ComVisible(true)]
        [Guid(PackageGuids.OptionsPageString)]
        public class GeneralOptionsPage : BaseOptionPage<GeneralOptions> { }
    }

    /// <summary>
    /// The user's preferences
    /// </summary>
    internal class GeneralOptions : BaseOptionModel<GeneralOptions>
    {
        [Category("General")]
        [DisplayName("Show at startup")]
        [Description("If true shows Clippy at the VS startup")]
        [DefaultValue(true)]
        public bool ShowAtStartup { get; set; } = true;
    }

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
