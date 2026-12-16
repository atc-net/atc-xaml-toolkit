namespace Atc.XamlToolkit.XamlStyler.DocumentManipulation;

internal sealed class AttributeRemovalService : IProcessElementService
{
    private List<AttributeSelector>? initializedAttributes;
    private List<string> initializedElementNamespaces = [];

    public List<NameSelector> NodeNames { get; } = new();

    public List<XNamespace> NamespaceDeclarations { get; } = new();

    public List<AttributeSelector> Attributes { get; } = new();

    /// <summary>
    /// Gets the prefixes whose elements are removed with their content, such as the design-time
    /// <c>d:</c>: once its declaration is removed, such an element no longer compiles.
    /// </summary>
    public List<string> ElementPrefixes { get; } = new();

    public bool IsEnabled { get; set; } = true;

    public void Initialize(XElement element)
    {
        initializedAttributes = Attributes
            .Select(a => new AttributeSelector(
                a.Name,
                element.GetNamespaceOfPrefix(a.Namespace ?? string.Empty)?.NamespaceName ?? a.Namespace,
                a.Value))
            .ToList();

        initializedElementNamespaces = ElementPrefixes
            .Select(prefix => element.GetNamespaceOfPrefix(prefix)?.NamespaceName)
            .OfType<string>()
            .ToList();
    }

    public void ProcessElement(XElement element)
    {
        if (initializedAttributes is null)
        {
            throw new InvalidOperationException("AttributeRemovalService not initialized.");
        }

        if (!IsEnabled)
        {
            return;
        }

        if (element.Parent is { } parent &&
            initializedElementNamespaces.Contains(element.Name.NamespaceName, StringComparer.Ordinal))
        {
            RemoveElement(parent, element);
            return;
        }

        if (!element.HasAttributes)
        {
            return;
        }

        if (NodeNames.Count != 0 && !NodeNames.Any(ns => ns.IsMatch(element.Name)))
        {
            return;
        }

        var elementAttributeList = element.Attributes().ToList();

        foreach (var removedAttribute in GetAttributesToRemove(element, elementAttributeList, initializedAttributes))
        {
            elementAttributeList.Remove(removedAttribute);
        }

        element.ReplaceAttributes(elementAttributeList);
    }

    private List<XAttribute> GetAttributesToRemove(
        XElement element,
        List<XAttribute> elementAttributeList,
        List<AttributeSelector> initializedAttributes)
    {
        var removedAttributeList = new List<XAttribute>();

        foreach (var elementAttribute in elementAttributeList)
        {
            if (elementAttribute.IsNamespaceDeclaration)
            {
                // The prefix alone is not enough: a nested element may reuse it for another namespace.
                // A declaration an element below still uses, such as mc: for mc:AlternateContent, stays.
                if (NamespaceDeclarations.Any(ns => ns.NamespaceName == elementAttribute.Name.ToString()) &&
                    initializedAttributes.Any(a => string.Equals(a.Namespace, elementAttribute.Value, StringComparison.Ordinal)) &&
                    !element.DescendantsAndSelf().Any(e => string.Equals(e.Name.NamespaceName, elementAttribute.Value, StringComparison.Ordinal)))
                {
                    removedAttributeList.Add(elementAttribute);
                }
            }
            else
            {
                foreach (var attribute in initializedAttributes)
                {
                    if (attribute.IsMatch(elementAttribute)
                        && (string.IsNullOrEmpty(attribute.Value)
                            || string.Equals(attribute.Value, elementAttribute.Value, StringComparison.Ordinal)))
                    {
                        removedAttributeList.Add(elementAttribute);
                        break;
                    }
                }
            }
        }

        return removedAttributeList;
    }

    /// <summary>
    /// The element goes with the white space before it; a parent left with only white space is emptied.
    /// </summary>
    private static void RemoveElement(
        XElement parent,
        XElement element)
    {
        if (element.PreviousNode is XText previousText &&
            string.IsNullOrWhiteSpace(previousText.Value))
        {
            previousText.Remove();
        }

        element.Remove();

        if (parent.Nodes().All(x => x is XText text && string.IsNullOrWhiteSpace(text.Value)))
        {
            parent.RemoveNodes();
        }
    }
}