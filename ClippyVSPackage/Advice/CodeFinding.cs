namespace Recoding.ClippyVSPackage.Advice
{
    /// <summary>
    /// Something worth a word that was found in a source file
    /// </summary>
    internal sealed class CodeFinding
    {
        public CodeFinding(string id, int line, string symbol = null, int count = 1)
        {
            Id = id;
            Line = line;
            Symbol = symbol ?? string.Empty;
            Count = count;
        }

        /// <summary>
        /// What was found, one of <see cref="CodeFindings"/>. Tips refer to it in tips.json.
        /// </summary>
        public string Id { get; }

        /// <summary>
        /// 1-based line of the (first) occurrence
        /// </summary>
        public int Line { get; }

        /// <summary>
        /// The method or field concerned, when there is one
        /// </summary>
        public string Symbol { get; }

        /// <summary>
        /// How many there are, or how big it is (lines, parameters, nesting levels...)
        /// </summary>
        public int Count { get; }
    }
}
