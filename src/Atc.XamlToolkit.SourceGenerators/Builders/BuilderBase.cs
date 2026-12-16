namespace Atc.XamlToolkit.SourceGenerators.Builders;

internal abstract class BuilderBase
{
    private const int IndentSpaces = 4;
    private const int MaxCachedIndentLevel = 16;

    private static readonly string[] IndentCache = CreateIndentCache();

    private readonly StringBuilder sb = new();

    /// <summary>
    /// The raised property names by field name (without a leading '@'), with the name as written for nameof.
    /// </summary>
    private readonly SortedDictionary<string, string> cachedArgsNames = new(StringComparer.Ordinal);
    private string indent = string.Empty;
    private bool wasLastCallAppendLine = true;
    private bool isFirstMember = true;
    private int uniqueVarCounter;
    private int openContainingTypes;

    public int IndentLevel { get; private set; }

    public XamlPlatform XamlPlatform { get; set; } = XamlPlatform.Wpf;

    /// <summary>
    /// Gets or sets a value indicating whether a raise of a known property name uses a cached
    /// <c>PropertyChangedEventArgs</c> field, as <see cref="AppendPropertyChangedRaise"/> does.
    /// </summary>
    public bool RaiseWithCachedArgs { get; set; }

    /// <summary>
    /// Appends the statement that raises <c>PropertyChanged</c> for a name: <c>OnPropertyChanged(&lt;Name&gt;ChangedArgs);</c>
    /// with cached event args, or <c>&lt;methodName&gt;(&lt;nameofExpression&gt;);</c> by name, as before, when the class does not
    /// use cached args or the name is not a plain identifier.
    /// </summary>
    /// <param name="nameofExpression">The <c>nameof(...)</c> expression of the property.</param>
    /// <param name="methodName">The by-name method to call without cached args.</param>
    /// <param name="raisesByName">True to raise by name whatever the class uses: the property is <c>[Obsolete]</c>, which
    /// only its own setter may name without a diagnostic, and the args field is outside it.</param>
    public void AppendPropertyChangedRaise(
        string nameofExpression,
        string methodName,
        bool raisesByName = false)
    {
        if (RaiseWithCachedArgs &&
            !raisesByName &&
            TryGetPlainIdentifier(nameofExpression, out var name, out var nameAsWritten))
        {
            cachedArgsNames[name] = nameAsWritten;
            AppendLine($"{NameConstants.OnPropertyChanged}({name}ChangedArgs);");
            return;
        }

        AppendLine($"{methodName}({nameofExpression});");
    }

    /// <summary>
    /// nameof(Name) or nameof(@Name) with a plain identifier inside; name has no leading '@', nameAsWritten keeps it.
    /// </summary>
    private static bool TryGetPlainIdentifier(
        string nameofExpression,
        out string name,
        out string nameAsWritten)
    {
        name = string.Empty;
        nameAsWritten = string.Empty;

        const string prefix = "nameof(";
        if (!nameofExpression.StartsWith(prefix, StringComparison.Ordinal) ||
            !nameofExpression.EndsWith(")", StringComparison.Ordinal))
        {
            return false;
        }

        var written = nameofExpression.Substring(prefix.Length, nameofExpression.Length - prefix.Length - 1).Trim();
        var content = written.StartsWith("@", StringComparison.Ordinal)
            ? written.Substring(1)
            : written;

        if (content.Length == 0 ||
            !(char.IsLetter(content[0]) || content[0] == '_'))
        {
            return false;
        }

        foreach (var c in content)
        {
            if (!char.IsLetterOrDigit(c) && c != '_')
            {
                return false;
            }
        }

        name = content;
        nameAsWritten = written;
        return true;
    }

    private void AppendCachedArgsFields()
    {
        if (cachedArgsNames.Count == 0)
        {
            return;
        }

        AppendLine();

        foreach (var pair in cachedArgsNames)
        {
            AppendLine($"private static readonly {QualifiedNames.PropertyChangedEventArgs} {pair.Key}ChangedArgs = new {QualifiedNames.PropertyChangedEventArgs}(nameof({pair.Value}));");
        }
    }

    public string GetUniqueVariableName(string prefix)
        => $"{prefix}{uniqueVarCounter++}";

    public void IncreaseIndent()
    {
        IndentLevel++;
        indent = IndentLevel < MaxCachedIndentLevel
            ? IndentCache[IndentLevel]
            : new string(' ', IndentLevel * IndentSpaces);
    }

    public bool DecreaseIndent()
    {
        if (IndentLevel == 0)
        {
            return false;
        }

        IndentLevel--;
        indent = IndentLevel < MaxCachedIndentLevel
            ? IndentCache[IndentLevel]
            : new string(' ', IndentLevel * IndentSpaces);
        return true;
    }

    private static string[] CreateIndentCache()
    {
        var cache = new string[MaxCachedIndentLevel];

        for (var i = 0; i < MaxCachedIndentLevel; i++)
        {
            cache[i] = new string(' ', i * IndentSpaces);
        }

        return cache;
    }

    public void AppendLineBeforeMember()
    {
        if (!isFirstMember)
        {
            sb.AppendLine();
        }

        isFirstMember = false;
    }

    public void AppendLine(string line)
    {
        if (wasLastCallAppendLine)
        {
            sb.Append(indent);
        }

        sb.AppendLine(line);
        wasLastCallAppendLine = true;
    }

    public void AppendLine()
    {
        sb.AppendLine();
        wasLastCallAppendLine = true;
    }

    /// <summary>
    /// Appends the XML doc comments copied from the source member. When there are none and
    /// generateDocumentation is set, appends a summary with the fallback text instead.
    /// </summary>
    /// <param name="documentationComments">The XML doc comments copied from the source member.</param>
    /// <param name="generateDocumentation">Whether to append the fallback summary when there are no doc comments.</param>
    /// <param name="fallbackSummary">The text of the summary appended when there are no doc comments.</param>
    public void AppendDocumentation(
        EquatableArray<string> documentationComments,
        bool generateDocumentation,
        string fallbackSummary)
    {
        if (!documentationComments.IsEmpty)
        {
            foreach (var documentationComment in documentationComments)
            {
                // Re-indent each line: the source member may be nested deeper than the
                // generated member, e.g. in a block-scoped namespace.
                foreach (var line in documentationComment.Split('\n'))
                {
                    AppendLine(line.Trim());
                }
            }
        }
        else if (generateDocumentation)
        {
            AppendSummary(fallbackSummary);
        }
    }

    public void AppendSummary(string summary)
    {
        AppendLine("/// <summary>");
        AppendLine($"/// {summary}");
        AppendLine("/// </summary>");
    }

    public void Append(string stringToAppend)
    {
        if (wasLastCallAppendLine)
        {
            sb.Append(indent);
            wasLastCallAppendLine = false;
        }

        sb.Append(stringToAppend);
    }

    /// <summary>
    /// Appends the using directives the generated code needs, so it does not depend on the
    /// global usings of the consumer project: System namespaces first, then the others, then
    /// the using static and alias directives of text copied as written. Namespaces that enclose
    /// the generated class are in scope already. Of two aliases with the same name, the first
    /// is kept, as one file cannot have both.
    /// </summary>
    /// <param name="namespaces">The namespaces the generated code uses.</param>
    /// <param name="classNamespaceName">The namespace of the generated class.</param>
    /// <param name="usingDirectives">The using static and alias directives, without <c>using</c> and the semicolon, or null for none.</param>
    public void AppendUsings(
        IEnumerable<string> namespaces,
        string classNamespaceName,
        IEnumerable<string>? usingDirectives = null)
    {
        var sortedNamespaces = namespaces
            .Where(x => x != classNamespaceName &&
                        !classNamespaceName.StartsWith(x + ".", StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(x => x == "System" || x.StartsWith("System.", StringComparison.Ordinal) ? 0 : 1)
            .ThenBy(x => x, StringComparer.Ordinal);

        foreach (var sortedNamespace in sortedNamespaces)
        {
            AppendLine($"using {sortedNamespace};");
        }

        if (usingDirectives is null)
        {
            return;
        }

        var aliasNames = new HashSet<string>(StringComparer.Ordinal);
        var directives = new List<string>();

        foreach (var directive in usingDirectives.Distinct(StringComparer.Ordinal))
        {
            var aliasNameEnd = directive.IndexOf(" = ", StringComparison.Ordinal);
            if (aliasNameEnd < 0 ||
                aliasNames.Add(directive.Substring(0, aliasNameEnd)))
            {
                directives.Add(directive);
            }
        }

        var sortedDirectives = directives
            .OrderBy(x => x.StartsWith("static ", StringComparison.Ordinal) ? 0 : 1)
            .ThenBy(x => x, StringComparer.Ordinal);
        foreach (var sortedDirective in sortedDirectives)
        {
            AppendLine($"using {sortedDirective};");
        }
    }

    /// <summary>
    /// Appends the namespace, the containing types of a nested class and the class header.
    /// </summary>
    /// <param name="toGenerate">The model of the class whose code is generated.</param>
    public void AppendTypeStart(GenerateBase toGenerate)
    {
        AppendLine();

        if (toGenerate.NamespaceName.Length > 0)
        {
            AppendLine($"namespace {toGenerate.NamespaceName};");
            AppendLine();
        }

        foreach (var containingTypeDeclaration in toGenerate.ContainingTypeDeclarations)
        {
            AppendLine(containingTypeDeclaration);
            AppendLine("{");
            IncreaseIndent();
            openContainingTypes++;
        }

        var staticModifier = toGenerate.IsStatic ? " static" : string.Empty;

        foreach (var classAttribute in toGenerate.ClassAttributes)
        {
            AppendLine(classAttribute);
        }

        var baseList = toGenerate.BaseList.Length > 0
            ? $" : {toGenerate.BaseList}"
            : string.Empty;

        AppendLine($"{toGenerate.ClassAccessModifier}{staticModifier} partial class {toGenerate.ClassName}{toGenerate.TypeParameterList}{baseList}");
        AppendLine("{");
        IncreaseIndent();
    }

    public void GenerateEnd()
    {
        AppendCachedArgsFields();
        DecreaseIndent();
        AppendLine("}");

        while (openContainingTypes > 0)
        {
            DecreaseIndent();
            AppendLine("}");
            openContainingTypes--;
        }

        sb.AppendLine();
        sb.AppendLine("#nullable disable");
    }

    public override string ToString()
        => sb.ToString();

    public SourceText ToSourceText()
    {
        // Drop the final line break. It is one character on Unix and two on Windows.
        var str = sb.ToString().TrimEnd('\r', '\n');
        return SourceText.From(
            str,
            Encoding.UTF8);
    }
}