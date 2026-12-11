namespace Recoding.ClippyVSPackage.Advice
{
    /// <summary>
    /// The ids of the findings. They are part of tips.json: don't rename them.
    /// </summary>
    internal static class CodeFindings
    {
        public const string AsyncVoid = "AsyncVoid";
        public const string EmptyCatch = "EmptyCatch";
        public const string LongMethod = "LongMethod";
        public const string ManyTodos = "ManyTodos";
        public const string PublicField = "PublicField";
        public const string DeepNesting = "DeepNesting";
        public const string ManyParameters = "ManyParameters";
        public const string GiantFile = "GiantFile";
        public const string AutoMapper = "AutoMapper";
        public const string ThinWrapper = "ThinWrapper";
    }
}
