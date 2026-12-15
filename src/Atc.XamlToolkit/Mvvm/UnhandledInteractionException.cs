namespace Atc.XamlToolkit.Mvvm;

/// <summary>
/// The exception of <see cref="Interaction{TInput, TOutput}.HandleAsync"/> when no handler is registered to answer.
/// </summary>
/// <remarks>
/// The view registers the handler, usually when it loads; a unit test registers one that gives the answer it needs.
/// A view model that can do without an answer asks <see cref="Interaction{TInput, TOutput}.HasHandler"/> first.
/// </remarks>
public sealed class UnhandledInteractionException : InvalidOperationException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UnhandledInteractionException"/> class.
    /// </summary>
    public UnhandledInteractionException()
        : base("No handler is registered to answer the interaction.")
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="UnhandledInteractionException"/> class.
    /// </summary>
    /// <param name="message">The message.</param>
    public UnhandledInteractionException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="UnhandledInteractionException"/> class.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="innerException">The exception that caused this one.</param>
    public UnhandledInteractionException(
        string message,
        Exception innerException)
        : base(message, innerException)
    {
    }

    internal UnhandledInteractionException(
        string? interactionName,
        Type inputType,
        Type outputType)
        : base(CreateMessage(interactionName, inputType, outputType))
    {
        InteractionName = interactionName;
    }

    /// <summary>
    /// Gets the name of the interaction nobody answered (<see cref="Interaction{TInput, TOutput}.Name"/>), if it has one.
    /// </summary>
    public string? InteractionName { get; }

    private static string CreateMessage(
        string? interactionName,
        Type inputType,
        Type outputType)
    {
        var type = $"Interaction<{FormatTypeName(inputType)}, {FormatTypeName(outputType)}>";
        var interaction = interactionName is null
            ? $"the {type}"
            : $"the interaction '{interactionName}' ({type})";

        return $"No handler is registered to answer {interaction}. The view registers one with RegisterHandler, usually when it loads; a unit test registers one that gives the answer.";
    }

    private static string FormatTypeName(Type type)
    {
        if (!type.IsGenericType)
        {
            return type.Name;
        }

        var name = type.Name;
        var tick = name.IndexOf('`', StringComparison.Ordinal);

        return $"{(tick < 0 ? name : name[..tick])}<{string.Join(", ", type.GetGenericArguments().Select(FormatTypeName))}>";
    }
}