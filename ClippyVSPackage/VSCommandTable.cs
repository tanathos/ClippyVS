using System;

namespace Recoding.ClippyVSPackage
{
    /// <summary>
    /// Identifiers declared in ClippyVSPackage.vsct (they must be kept in sync by hand)
    /// </summary>
    internal sealed partial class PackageGuids
    {
        public const string ClippyVSPackageString = "6aae52ac-8840-421f-bb35-60b52ab431e2";
        public const string ClippyVSCmdSetString = "fbed79a9-1faa-4dc3-9f96-9fb39d31bfdb";
        public const string OptionsPageString = "663638f6-c16c-4401-84db-8bc093182cf8";

        public static readonly Guid ClippyVSPackage = new Guid(ClippyVSPackageString);
        public static readonly Guid ClippyVSCmdSet = new Guid(ClippyVSCmdSetString);
    }

    internal sealed partial class PackageIds
    {
        public const int ShowClippy = 0x0100;
    }
}
