namespace Atc.XamlToolkit.Messaging;

/// <summary>
/// The exceptions of a request message, which name its type.
/// </summary>
internal static class RequestMessageExceptions
{
    public static InvalidOperationException CreateNoResponse(Type messageType)
        => new($"No recipient replied to the {GetName(messageType)}. Register a recipient that calls Reply, or send a question that may go unanswered with Send and check HasReceivedResponse.");

    public static InvalidOperationException CreateDuplicateReply(
        Type messageType)
        => new($"A recipient already replied to the {GetName(messageType)}: only one recipient may reply. A recipient that should only answer when no other did checks HasReceivedResponse first.");

    private static string GetName(Type type)
    {
        if (!type.IsGenericType)
        {
            return type.Name;
        }

        var name = type.Name;
        var tick = name.IndexOf('`', StringComparison.Ordinal);
        if (tick >= 0)
        {
            name = name[..tick];
        }

        return $"{name}<{string.Join(", ", type.GetGenericArguments().Select(GetName))}>";
    }
}