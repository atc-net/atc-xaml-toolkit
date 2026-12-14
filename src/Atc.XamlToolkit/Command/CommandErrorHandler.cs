namespace Atc.XamlToolkit.Command;

/// <summary>
/// The error handler of the async commands that were given none.
/// </summary>
public static class CommandErrorHandler
{
    /// <summary>
    /// Gets or sets the handler for the async commands that were given none, such as the commands that
    /// <c>[RelayCommand]</c> generates. <see langword="null"/>, the default, leaves their exceptions as they are.
    /// </summary>
    /// <remarks>
    /// A command reads it when an exception has to be handled, so a handler set after the commands were
    /// created applies to them too. It is shared by the whole process: set it once, when the application starts.
    /// It is for async commands only: a UI dispatcher passes the exceptions of <c>Post</c> to the handler given to
    /// its constructor.
    /// </remarks>
    public static IErrorHandler? Default { get; set; }
}