namespace HarryTools.TextEffects {
    /// <summary>
    /// A tag of the form &lt;name=argument&gt; that the parser replaces with TextMeshPro markup. It has no closing tag.
    /// Register it with <see cref="TextSubstitutions.Register"/>
    /// </summary>
    public interface ITextSubstitution {
        /// <summary> Tag name, compared without case. It cannot be a reserved tag name </summary>
        string TagName { get; }

        /// <summary> Builds the TextMeshPro markup that replaces the tag. False removes the tag and reports a warning </summary>
        bool TryResolve(string _argument, out string _tmpMarkup);

        /// <summary> Editor validation of the argument. False adds '_message' as a warning </summary>
        bool Validate(string _argument, out string _message);
    }
}
