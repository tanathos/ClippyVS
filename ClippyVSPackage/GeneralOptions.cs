using Community.VisualStudio.Toolkit;
using Recoding.ClippyVSPackage.Advice;
using System.ComponentModel;

namespace Recoding.ClippyVSPackage
{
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

        [Category("General")]
        [DisplayName("How talkative Clippy is")]
        [Description("Off: never gives advice. Quiet, Normal and Chatty: how often Clippy offers tips")]
        [DefaultValue(Chattiness.Normal)]
        public Chattiness Chattiness { get; set; } = Chattiness.Normal;
    }
}
