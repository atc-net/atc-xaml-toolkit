// ReSharper disable InvertIf
// ReSharper disable StringLiteralTypo
// ReSharper disable MergeIntoPattern
namespace Atc.XamlToolkit.SourceGenerators.Builders;

[SuppressMessage("Design", "MA0051:Method is too long", Justification = "OK.")]
internal abstract class CommandBuilderBase : BuilderBase
{
    /// <summary>
    /// Gets or sets the expression that reads the view model's <c>IUiDispatcher</c>, e.g.
    /// <c>this.uiDispatcher</c>. When set, <c>AutoSetIsBusy</c> code sets <c>IsBusy</c> through it
    /// whenever it is not null; null keeps the platform's dispatcher.
    /// </summary>
    public string? UiDispatcherMemberAccess { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the commands are the portable ones of the core package, as the
    /// compilation has no platform package. Their code then uses no platform type: <c>AutoSetIsBusy</c> sets
    /// <c>IsBusy</c> on the thread the command started on, through the <c>SynchronizationContext</c> its
    /// <c>await</c> resumes on, or through the view model's <c>IUiDispatcher</c> when it has one.
    /// </summary>
    public bool UsesPortableRelayCommands { get; set; }

    public virtual void GenerateRelayCommands(
        CommandBuilderBase builder,
        EquatableArray<RelayCommandToGenerate> relayCommandsToGenerate)
    {
        if (relayCommandsToGenerate.IsEmpty)
        {
            return;
        }

        builder.AppendLineBeforeMember();

        AppendPrivateBackingFields(builder, relayCommandsToGenerate);

        builder.AppendLine();

        AppendPublicProperties(builder, relayCommandsToGenerate);

        AppendValueTaskAdapterMethods(builder, relayCommandsToGenerate);
    }

    public virtual void GenerateRelayCommandMethods(
        CommandBuilderBase builder,
        EquatableArray<RelayCommandToGenerate> relayCommandsToGenerate,
        DisposeCommandsToGenerate? disposeCommands)
    {
        if (relayCommandsToGenerate.IsEmpty)
        {
            return;
        }

        AppendCancelMethods(builder, relayCommandsToGenerate);

        AppendDisposeCommandsMethod(builder, relayCommandsToGenerate, disposeCommands);
    }

    /// <summary>
    /// Returns the namespaces the generated command code refers to by simple names. The portable commands
    /// use no platform type, so they need no platform namespace.
    /// </summary>
    /// <param name="xamlPlatform">The platform the commands are generated for.</param>
    /// <param name="usesPortableRelayCommands">Whether the commands are the core package's portable commands.</param>
    /// <param name="commands">The commands of the class.</param>
    /// <returns>The namespaces, empty when the class has no commands.</returns>
    public static List<string> GetCommandUsings(
        XamlPlatform xamlPlatform,
        bool usesPortableRelayCommands,
        EquatableArray<RelayCommandToGenerate> commands)
    {
        var namespaces = new List<string>();

        if (commands.IsEmpty)
        {
            return namespaces;
        }

        namespaces.Add("Atc.XamlToolkit.Command");

        if (commands.Any(c => c.UseTask || c.ExecuteOnBackgroundThread))
        {
            // Task and CancellationToken
            namespaces.Add("System.Threading");
            namespaces.Add("System.Threading.Tasks");
        }

        if (usesPortableRelayCommands)
        {
            return namespaces;
        }

        switch (xamlPlatform)
        {
            case XamlPlatform.Wpf when commands.Any(c => c.AutoSetIsBusy):
                // Application.Current and the dispatcher extension methods
                namespaces.Add("System.Windows");
                namespaces.Add("System.Windows.Threading");
                break;
            case XamlPlatform.WinUI:
                namespaces.Add("Microsoft.UI.Dispatching");

                if (commands.Any(c => c.UseTask))
                {
                    // INotifyPropertyChanged
                    namespaces.Add("System.ComponentModel");
                }

                break;
        }

        return namespaces;
    }

    /// <summary>
    /// Emits a Task-returning adapter for each ValueTask-returning command method,
    /// because the command constructors only accept Task-returning delegates.
    /// </summary>
    /// <param name="builder">The builder the adapter methods are appended to.</param>
    /// <param name="commands">The commands of the class, of which those with a ValueTask-returning method get an adapter.</param>
    protected static void AppendValueTaskAdapterMethods(
        CommandBuilderBase builder,
        EquatableArray<RelayCommandToGenerate> commands)
    {
        var emittedAdapters = new HashSet<string>(StringComparer.Ordinal);

        foreach (var cmd in commands)
        {
            // Overloads of one method each need an adapter with their own parameters.
            if (cmd.ValueTaskMethodName is null ||
                !emittedAdapters.Add($"{cmd.MethodName}({string.Join(",", cmd.ParameterTypes)})"))
            {
                continue;
            }

            var parameters = new List<string>();

            for (var i = 0; i < cmd.ParameterNames.Count; i++)
            {
                parameters.Add($"{cmd.ParameterTypes[i]} {cmd.ParameterNames[i]}");
            }

            builder.AppendLine();
            builder.AppendLine($"private {QualifiedNames.Task} {cmd.MethodName}({string.Join(", ", parameters)})");
            builder.AppendLine($"    => {cmd.ValueTaskMethodName}({string.Join(", ", cmd.ParameterNames)}).AsTask();");
        }
    }

    protected static void AppendPrivateBackingFields(
        CommandBuilderBase builder,
        EquatableArray<RelayCommandToGenerate> commands)
    {
        foreach (var cmd in commands)
        {
            var interfaceType = cmd.GetInterfaceType();
            var generic = cmd.GetGenericArgAsString();
            var fieldName = cmd.GetFieldName();

            builder.AppendLine($"private {interfaceType}{generic}? {fieldName};");

            // Also generate backing field for cancel command if supports cancellation
            if (cmd.SupportsCancellation && cmd.UseTask)
            {
                var cancelFieldName = cmd.GetCancelFieldName();
                builder.AppendLine($"private {QualifiedNames.IRelayCommand}? {cancelFieldName};");
            }
        }
    }

    protected static void AppendPublicProperties(
        CommandBuilderBase builder,
        EquatableArray<RelayCommandToGenerate> commands)
    {
        for (var i = 0; i < commands.Count; i++)
        {
            var cmd = commands[i];
            var interfaceType = cmd.GetInterfaceType();
            var implementationType = cmd.GetImplementationType(builder.UsesPortableRelayCommands);
            var generic = cmd.GetGenericArgAsString();
            var propName = cmd.GetCommandAsPropertyName();
            var fieldName = cmd.GetFieldName();
            var execExpr = BuildExecuteExpression(cmd);
            var canExecExpr = BuildCanExecuteExpression(cmd);
            var hasCan = canExecExpr is not null;
            var appendAsMultiLine = hasCan ||
                                    cmd.ExecuteOnBackgroundThread ||
                                    cmd.AutoSetIsBusy;

            // A member of a base class with the name is hidden (AtcXamlToolkit0038).
            var modifiers = cmd.HidesInheritedCommand ? "public new" : "public";

            builder.AppendDocumentation(cmd.DocumentationComments, cmd.GenerateDocumentation, $"Gets the {propName}.");

            // For WinUI async commands, generate full properties with PropertyChanged subscription
            // A control, behavior or helper class has no OnPropertyChanged to raise it with, and the
            // portable commands of a library without a platform package do not know the head that binds them.
            var needsPropertyChangedSubscription =
                builder.XamlPlatform == XamlPlatform.WinUI &&
                !builder.UsesPortableRelayCommands &&
                cmd.UseTask &&
                builder is not FrameworkElementBuilder;

            if (needsPropertyChangedSubscription)
            {
                // Generate full property with getter
                builder.AppendLine($"{modifiers} {interfaceType}{generic} {propName}");
                builder.AppendLine("{");
                builder.IncreaseIndent();
                builder.AppendLine("get");
                builder.AppendLine("{");
                builder.IncreaseIndent();
                builder.AppendLine($"if ({fieldName} == null)");
                builder.AppendLine("{");
                builder.IncreaseIndent();

                // Create command
                if (appendAsMultiLine)
                {
                    builder.AppendLine($"{fieldName} = new {implementationType}{generic}(");
                    builder.IncreaseIndent();

                    if (cmd.AutoSetIsBusy)
                    {
                        AppendAutoSetIsBusyBlock(
                            builder,
                            cmd,
                            execExpr,
                            hasCan);
                    }
                    else
                    {
                        var suffix = hasCan ? "," : ");";
                        builder.AppendLine($"{execExpr}{suffix}");
                    }

                    if (hasCan)
                    {
                        builder.AppendLine($"{canExecExpr});");
                    }

                    builder.DecreaseIndent();
                }
                else
                {
                    builder.AppendLine($"{fieldName} = new {implementationType}{generic}({execExpr});");
                }

                // Subscribe to PropertyChanged for x:Bind support
                builder.AppendLine($"if ({fieldName} is {QualifiedNames.INotifyPropertyChanged} inpc)");
                builder.AppendLine("{");
                builder.IncreaseIndent();
                builder.AppendLine("inpc.PropertyChanged += (s, e) =>");
                builder.AppendLine("{");
                builder.IncreaseIndent();
                builder.AppendLine("if (e.PropertyName == \"IsExecuting\")");
                builder.AppendLine("{");
                builder.IncreaseIndent();
                builder.AppendPropertyChangedRaise($"nameof({propName})", NameConstants.OnPropertyChanged);
                builder.DecreaseIndent();
                builder.AppendLine("}");
                builder.DecreaseIndent();
                builder.AppendLine("};");
                builder.DecreaseIndent();
                builder.AppendLine("}");

                builder.DecreaseIndent();
                builder.AppendLine("}");
                builder.AppendLine($"return {fieldName};");
                builder.DecreaseIndent();
                builder.AppendLine("}");
                builder.DecreaseIndent();
                builder.AppendLine("}");
            }
            else if (appendAsMultiLine)
            {
                builder.AppendLine($"{modifiers} {interfaceType}{generic} {propName} => {fieldName} ??= new {implementationType}{generic}(");
                builder.IncreaseIndent();

                if (cmd.AutoSetIsBusy)
                {
                    AppendAutoSetIsBusyBlock(
                        builder,
                        cmd,
                        execExpr,
                        hasCan);
                }
                else
                {
                    var suffix = hasCan ? "," : ");";
                    builder.AppendLine($"{execExpr}{suffix}");
                }

                if (hasCan)
                {
                    builder.AppendLine($"{canExecExpr});");
                }

                builder.DecreaseIndent();
            }
            else
            {
                builder.AppendLine($"{modifiers} {interfaceType}{generic} {propName} => {fieldName} ??= new {implementationType}{generic}({execExpr});");
            }

            // If this command supports cancellation, append the cancel command property immediately after
            if (cmd.SupportsCancellation && cmd.UseTask)
            {
                builder.AppendLine();
                var cancelCommandPropName = RelayCommandToGenerateExtensions.ToCancelCommandName(propName);
                var cancelCommandFieldName = cmd.GetCancelFieldName();
                var cancelMethodName = cmd.GetCancelMethodName();

                if (cmd.GenerateDocumentation)
                {
                    builder.AppendLine("/// <summary>");
                    builder.AppendLine($"/// Gets the cancel command for {propName}.");
                    builder.AppendLine("/// </summary>");
                }

                var cancelCommandType = builder.UsesPortableRelayCommands
                    ? QualifiedNames.PortableRelayCommand
                    : QualifiedNames.RelayCommand;

                var cancelCommandModifiers = cmd.HidesInheritedCancelCommand ? "public new" : "public";
                builder.AppendLine($"{cancelCommandModifiers} {QualifiedNames.IRelayCommand} {cancelCommandPropName} => {cancelCommandFieldName} ??= new {cancelCommandType}({cancelMethodName});");
            }

            if (i < commands.Count - 1)
            {
                builder.AppendLine();
            }
        }
    }

    private static void AppendCancelMethods(
        CommandBuilderBase builder,
        EquatableArray<RelayCommandToGenerate> commands)
    {
        var first = true;

        foreach (var cmd in commands)
        {
            if (!cmd.SupportsCancellation || !cmd.UseTask)
            {
                continue;
            }

            if (first)
            {
                builder.AppendLine();
                first = false;
            }
            else
            {
                builder.AppendLine();
            }

            var propName = cmd.GetCommandAsPropertyName();
            var cancelMethodName = cmd.GetCancelMethodName();

            // Generate the cancel method
            if (cmd.GenerateDocumentation)
            {
                builder.AppendLine("/// <summary>");
                builder.AppendLine($"/// Cancels the running {propName}.");
                builder.AppendLine("/// </summary>");
            }

            builder.AppendLine(cmd.HidesInheritedCancelMethod
                ? $"public new void {cancelMethodName}()"
                : $"public void {cancelMethodName}()");
            builder.AppendLine("{");
            builder.IncreaseIndent();
            builder.AppendLine($"{propName}.Cancel();");
            builder.DecreaseIndent();
            builder.AppendLine("}");
        }
    }

    /// <summary>
    /// All async commands (IRelayCommandAsync) implement IDisposable, and DisposeCommands() disposes them. It is null
    /// without async commands, or when the class declares a member of the name; it overrides or hides the one of a base
    /// class, and calls it.
    /// </summary>
    private static void AppendDisposeCommandsMethod(
        CommandBuilderBase builder,
        EquatableArray<RelayCommandToGenerate> commands,
        DisposeCommandsToGenerate? disposeCommands)
    {
        if (disposeCommands is null)
        {
            return;
        }

        builder.AppendLine();

        // DisposeCommands() has no source member to copy docs from, so it gets a fixed summary
        // whenever the class opts into documented commands (copied docs or GenerateDocumentation).
        var hasDocumentedCommands = false;

        foreach (var cmd in commands)
        {
            if (cmd.GenerateDocumentation || !cmd.DocumentationComments.IsEmpty)
            {
                hasDocumentedCommands = true;
                break;
            }
        }

        if (hasDocumentedCommands)
        {
            builder.AppendSummary("Disposes the async commands and releases their cancellation resources.");
        }

        builder.AppendLine($"{disposeCommands.Modifiers} void {NameConstants.DisposeCommands}()");
        builder.AppendLine("{");
        builder.IncreaseIndent();

        foreach (var cmd in commands)
        {
            if (!cmd.UseTask)
            {
                continue;
            }

            var propName = cmd.GetCommandAsPropertyName();
            builder.AppendLine($"{propName}.Dispose();");
        }

        if (disposeCommands.CallsBase)
        {
            builder.AppendLine($"base.{NameConstants.DisposeCommands}();");
        }

        builder.DecreaseIndent();
        builder.AppendLine("}");
    }

    private static void AppendAutoSetIsBusyBlock(
        CommandBuilderBase builder,
        RelayCommandToGenerate cmd,
        string execExpr,
        bool hasCan)
    {
        var hasExecExprCancellationTokenNone = execExpr.Contains(QualifiedNames.CancellationTokenNone);

        var useAsyncLambda = hasExecExprCancellationTokenNone ||
                             cmd.GetParameterTypesWithoutCancellationToken().Length > 0 ||
                             execExpr.StartsWith(QualifiedNames.TaskRun + "(", StringComparison.Ordinal);

        var execExprContainParameters = execExpr.Contains("(x)") ||
                                        execExpr.Contains("(x, ") ||
                                        execExpr.Contains("(x.");

        var useAwait = false;
        var useDispatcherInvokeAsync = false;
        var useDispatcherInvoke = false;
        var hasCancellationToken = cmd.HasParameterTypesOfCancellationToken();
        var supportsCancellation = cmd.SupportsCancellation && hasCancellationToken;

        // With ParameterValue(s) the command itself takes no parameter
        var parameterNamesWithoutCt = cmd.ParameterValues.IsEmpty
            ? cmd.GetParameterNamesWithoutCancellationToken()
            : [];

        switch (cmd.UseTask)
        {
            case false when execExpr.StartsWith(QualifiedNames.TaskRun + "(", StringComparison.Ordinal):
                // The work runs on a background thread: wait for it, so IsBusy stays set until it is done
                builder.AppendLine(
                    execExprContainParameters
                        ? "async x =>"
                        : "async () =>");
                useDispatcherInvokeAsync = true;
                break;
            case false:
                builder.AppendLine(
                    execExprContainParameters
                        ? "x =>"
                        : "() =>");
                useDispatcherInvoke = true;
                break;
            case true when supportsCancellation &&
                           (parameterNamesWithoutCt.Length > 1 ||
                            (parameterNamesWithoutCt.Length == 1 && cmd.ExecuteOnBackgroundThread)):
                // When AutoSetIsBusy + SupportsCancellation with multiple parameters (or with one
                // parameter on a background thread), the lambda must accept the parameter(s) as x
                // AND CancellationToken
                builder.AppendLine("async (x, cancellationToken) =>");
                useAwait = true;
                useDispatcherInvokeAsync = true;
                break;
            case true when supportsCancellation && parameterNamesWithoutCt.Length > 0:
                // When AutoSetIsBusy + SupportsCancellation with parameters,
                // the lambda must accept the parameters AND CancellationToken.
                // This case comes before the "(x" text check below: a method parameter
                // that is itself named x would otherwise be mistaken for the lambda parameter.
                var paramList = string.Join(", ", parameterNamesWithoutCt);
                builder.AppendLine($"async ({paramList}, cancellationToken) =>");
                useAwait = true;
                useDispatcherInvokeAsync = true;
                break;
            case true when execExprContainParameters:
                builder.AppendLine("async x =>");
                useAwait = true;
                useDispatcherInvokeAsync = true;
                break;
            case true when supportsCancellation:
                // When AutoSetIsBusy + SupportsCancellation without parameters,
                // the lambda must accept CancellationToken only
                builder.AppendLine($"async ({QualifiedNames.CancellationToken} cancellationToken) =>");
                useAwait = true;
                useDispatcherInvokeAsync = true;
                break;
            case true when useAsyncLambda:
            case true when cmd.IsAsync:
                builder.AppendLine("async () =>");
                useAwait = true;
                useDispatcherInvokeAsync = true;
                break;
            case true when !execExprContainParameters ||
                           !execExpr.StartsWith(QualifiedNames.TaskRun + "(", StringComparison.Ordinal) ||
                           !execExpr.StartsWith("() => ", StringComparison.Ordinal):
                builder.AppendLine("async () =>");
                useDispatcherInvokeAsync = true;
                break;
        }

        builder.AppendLine("{");
        builder.IncreaseIndent();

        // For WinUI with dispatcher invocation, capture the DispatcherQueue once at the start
        string? capturedDispatcherVar = null;

        if ((useDispatcherInvokeAsync || useDispatcherInvoke) &&
            builder.XamlPlatform == XamlPlatform.WinUI &&
            !builder.UsesPortableRelayCommands)
        {
            capturedDispatcherVar = builder.GetUniqueVariableName("dispatcherQueue");
            builder.AppendLine($"var {capturedDispatcherVar} = {QualifiedNames.WinUIDispatcherQueue}.GetForCurrentThread();");
            builder.AppendLine();
        }

        if (useDispatcherInvokeAsync)
        {
            AppendDispatcherInvokeAsync(builder, "IsBusy = true", capturedDispatcherVar);
        }
        else if (useDispatcherInvoke)
        {
            AppendDispatcherInvoke(builder, "IsBusy = true", capturedDispatcherVar);
        }
        else
        {
            builder.AppendLine("IsBusy = true;");
        }

        builder.AppendLine();
        builder.AppendLine("try");
        builder.AppendLine("{");
        builder.IncreaseIndent();

        // A platform command sets IsBusy back through the platform's dispatcher, from any thread. A portable
        // command resumes on the SynchronizationContext captured when it started, the UI thread's for a command
        // started by a control, and sets it there.
        var continueOnCapturedContext = builder.UsesPortableRelayCommands
            ? "true"
            : "false";

        if (cmd.UseTask)
        {
            if (useAwait &&
                !execExpr.StartsWith(QualifiedNames.TaskRun + "(", StringComparison.Ordinal) &&
                !execExpr.StartsWith("() => ", StringComparison.Ordinal))
            {
                if (execExpr.StartsWith("x => ", StringComparison.Ordinal))
                {
                    execExpr = execExpr.Replace("x => ", string.Empty);
                }

                builder.AppendLine(
                    execExpr.EndsWith(")", StringComparison.Ordinal)
                        ? $"await {execExpr}.ConfigureAwait({continueOnCapturedContext});"
                        : $"await {execExpr}().ConfigureAwait({continueOnCapturedContext});");
            }
            else
            {
                builder.AppendLine($"await {QualifiedNames.Task}");
                builder.IncreaseIndent();
                builder.AppendLine($".Run({execExpr.RemoveTaskDotRun()})");
                builder.AppendLine($".ConfigureAwait({continueOnCapturedContext});");
                builder.DecreaseIndent();
            }
        }
        else
        {
            if (execExpr.StartsWith(QualifiedNames.TaskRun + "(", StringComparison.Ordinal))
            {
                builder.AppendLine($"await {QualifiedNames.Task}");
                builder.IncreaseIndent();
                builder.AppendLine($".Run({execExpr.RemoveTaskDotRun()})");
                builder.AppendLine($".ConfigureAwait({continueOnCapturedContext});");
                builder.DecreaseIndent();
            }
            else
            {
                builder.AppendLine($"{execExpr};");
            }
        }

        builder.DecreaseIndent();
        builder.AppendLine("}");
        builder.AppendLine("finally");
        builder.AppendLine("{");
        builder.IncreaseIndent();

        if (useDispatcherInvokeAsync)
        {
            AppendDispatcherInvokeAsync(builder, "IsBusy = false", capturedDispatcherVar);
        }
        else if (useDispatcherInvoke)
        {
            AppendDispatcherInvoke(builder, "IsBusy = false", capturedDispatcherVar);
        }
        else
        {
            builder.AppendLine("IsBusy = false;");
        }

        builder.DecreaseIndent();
        builder.AppendLine("}");
        builder.DecreaseIndent();
        builder.AppendLine(hasCan ? "}," : "});");
    }

    protected static void AppendDispatcherInvokeAsync(
        CommandBuilderBase builder,
        string action,
        string? capturedDispatcherVar = null)
    {
        if (builder.UiDispatcherMemberAccess is not { } uiDispatcherMember)
        {
            AppendPlatformDispatcherInvokeAsync(builder, action, capturedDispatcherVar);
            return;
        }

        // Read at each update, so a member assigned later is used from then on
        var uiDispatcherVar = builder.GetUniqueVariableName("uiDispatcher");
        builder.AppendLine($"{QualifiedNames.IUiDispatcher}? {uiDispatcherVar} = {uiDispatcherMember};");
        builder.AppendLine($"if ({uiDispatcherVar} is not null)");
        builder.AppendLine("{");
        builder.IncreaseIndent();
        builder.AppendLine($"await {uiDispatcherVar}");
        builder.IncreaseIndent();
        builder.AppendLine($".InvokeAsync(() => {action})");
        builder.AppendLine(".ConfigureAwait(false);");
        builder.DecreaseIndent();
        builder.DecreaseIndent();
        builder.AppendLine("}");
        builder.AppendLine("else");
        builder.AppendLine("{");
        builder.IncreaseIndent();
        AppendPlatformDispatcherInvokeAsync(builder, action, capturedDispatcherVar);
        builder.DecreaseIndent();
        builder.AppendLine("}");
    }

    protected static void AppendDispatcherInvoke(
        CommandBuilderBase builder,
        string action,
        string? capturedDispatcherVar = null)
    {
        if (builder.UiDispatcherMemberAccess is not { } uiDispatcherMember)
        {
            AppendPlatformDispatcherInvoke(builder, action, capturedDispatcherVar);
            return;
        }

        var uiDispatcherVar = builder.GetUniqueVariableName("uiDispatcher");
        builder.AppendLine($"{QualifiedNames.IUiDispatcher}? {uiDispatcherVar} = {uiDispatcherMember};");
        builder.AppendLine($"if ({uiDispatcherVar} is not null)");
        builder.AppendLine("{");
        builder.IncreaseIndent();
        builder.AppendLine($"{uiDispatcherVar}.Invoke(() => {action});");
        builder.DecreaseIndent();
        builder.AppendLine("}");
        builder.AppendLine("else");
        builder.AppendLine("{");
        builder.IncreaseIndent();
        AppendPlatformDispatcherInvoke(builder, action, capturedDispatcherVar);
        builder.DecreaseIndent();
        builder.AppendLine("}");
    }

    private static void AppendPlatformDispatcherInvokeAsync(
        CommandBuilderBase builder,
        string action,
        string? capturedDispatcherVar)
    {
        if (builder.UsesPortableRelayCommands)
        {
            // On the thread the command started on: an await before it resumed there
            builder.AppendLine($"{action};");
            return;
        }

        switch (builder.XamlPlatform)
        {
            case XamlPlatform.Wpf:
                // Read at each update and run inline without an Application (unit tests, shutdown)
                var dispatcherVar = builder.GetUniqueVariableName("dispatcher");
                builder.AppendLine($"var {dispatcherVar} = {QualifiedNames.WpfApplication}.Current?.Dispatcher;");
                builder.AppendLine($"if ({dispatcherVar} is not null)");
                builder.AppendLine("{");
                builder.IncreaseIndent();
                builder.AppendLine($"await {dispatcherVar}");
                builder.IncreaseIndent();
                builder.AppendLine($".InvokeAsyncIfRequired(() => {action})");
                builder.AppendLine(".ConfigureAwait(false);");
                builder.DecreaseIndent();
                builder.DecreaseIndent();
                builder.AppendLine("}");
                builder.AppendLine("else");
                builder.AppendLine("{");
                builder.IncreaseIndent();
                builder.AppendLine($"{action};");
                builder.DecreaseIndent();
                builder.AppendLine("}");
                break;
            case XamlPlatform.WinUI:
                // Use the captured dispatcher variable if provided, otherwise get a new one
                var varName = capturedDispatcherVar;
                if (varName is null)
                {
                    varName = builder.GetUniqueVariableName("dispatcherQueue");
                    builder.AppendLine($"var {varName} = {QualifiedNames.WinUIDispatcherQueue}.GetForCurrentThread();");
                }

                builder.AppendLine($"if ({varName} is not null)");
                builder.AppendLine("{");
                builder.IncreaseIndent();
                builder.AppendLine($"await {varName}");
                builder.IncreaseIndent();
                builder.AppendLine($".InvokeAsyncIfRequired(() => {action})");
                builder.AppendLine(".ConfigureAwait(false);");
                builder.DecreaseIndent();
                builder.DecreaseIndent();
                builder.AppendLine("}");
                builder.AppendLine("else");
                builder.AppendLine("{");
                builder.IncreaseIndent();
                builder.AppendLine($"{action};");
                builder.DecreaseIndent();
                builder.AppendLine("}");
                break;
            case XamlPlatform.Avalonia:
                builder.AppendLine($"await {QualifiedNames.AvaloniaDispatcher}.UIThread");
                builder.IncreaseIndent();
                builder.AppendLine($".InvokeAsync(() => {action});");
                builder.DecreaseIndent();
                break;
        }
    }

    private static void AppendPlatformDispatcherInvoke(
        CommandBuilderBase builder,
        string action,
        string? capturedDispatcherVar)
    {
        if (builder.UsesPortableRelayCommands)
        {
            // A synchronous command runs on the thread it started on
            builder.AppendLine($"{action};");
            return;
        }

        switch (builder.XamlPlatform)
        {
            case XamlPlatform.Wpf:
                // Read at each update and run inline without an Application (unit tests, shutdown)
                var dispatcherVar = builder.GetUniqueVariableName("dispatcher");
                builder.AppendLine($"var {dispatcherVar} = {QualifiedNames.WpfApplication}.Current?.Dispatcher;");
                builder.AppendLine($"if ({dispatcherVar} is not null)");
                builder.AppendLine("{");
                builder.IncreaseIndent();
                builder.AppendLine($"{dispatcherVar}.InvokeIfRequired(() => {action});");
                builder.DecreaseIndent();
                builder.AppendLine("}");
                builder.AppendLine("else");
                builder.AppendLine("{");
                builder.IncreaseIndent();
                builder.AppendLine($"{action};");
                builder.DecreaseIndent();
                builder.AppendLine("}");
                break;
            case XamlPlatform.WinUI:
                // Use the captured dispatcher variable if provided, otherwise get a new one
                var varName = capturedDispatcherVar;
                if (varName is null)
                {
                    varName = builder.GetUniqueVariableName("dispatcherQueue");
                    builder.AppendLine($"var {varName} = {QualifiedNames.WinUIDispatcherQueue}.GetForCurrentThread();");
                }

                builder.AppendLine($"if ({varName} is not null)");
                builder.AppendLine("{");
                builder.IncreaseIndent();
                builder.AppendLine($"{varName}.InvokeIfRequired(() => {action});");
                builder.DecreaseIndent();
                builder.AppendLine("}");
                builder.AppendLine("else");
                builder.AppendLine("{");
                builder.IncreaseIndent();
                builder.AppendLine($"{action};");
                builder.DecreaseIndent();
                builder.AppendLine("}");
                break;
            case XamlPlatform.Avalonia:
                builder.AppendLine($"{QualifiedNames.AvaloniaDispatcher}.UIThread.Invoke(() => {action});");
                break;
        }
    }

    private static string BuildExecuteExpression(RelayCommandToGenerate cmd)
        => cmd.AutoSetIsBusy
            ? BuildExecuteExpressionForAutoSetIsBusy(cmd)
            : BuildExecuteExpressionForNoAutoSetIsBusy(cmd);

    private static string BuildExecuteExpressionForNoAutoSetIsBusy(
        RelayCommandToGenerate cmd)
    {
        if (!cmd.ParameterValues.IsEmpty)
        {
            var arguments = GetParameterValueArguments(cmd);

            // With SupportsCancellation the command passes its token to the method
            if (cmd.SupportsCancellation && cmd.HasParameterTypesOfCancellationToken())
            {
                return cmd.ExecuteOnBackgroundThread
                    ? $"cancellationToken => {QualifiedNames.TaskRun}(() => {cmd.MethodName}({arguments}), cancellationToken)"
                    : $"cancellationToken => {cmd.MethodName}({arguments})";
            }

            return cmd is { ExecuteOnBackgroundThread: true, UseTask: true }
                ? $"() => {QualifiedNames.TaskRun}(() => {cmd.MethodName}({arguments}))"
                : $"() => {cmd.MethodName}({arguments})";
        }

        var filteredParameterTypes = cmd.GetParameterTypesWithoutCancellationToken();
        var hasCt = cmd.HasParameterTypesOfCancellationToken();

        // When SupportsCancellation is true but the method doesn't have CancellationToken parameter,
        // we need to wrap it in a lambda that accepts the CancellationToken (but doesn't use it)
        if (cmd.SupportsCancellation && !hasCt)
        {
            if (cmd.ExecuteOnBackgroundThread)
            {
                // Task.Run stops waiting for the method when the command is cancelled
                return filteredParameterTypes.Length switch
                {
                    0 => $"ct => {QualifiedNames.TaskRun}(() => {cmd.MethodName}(), ct)",
                    1 => $"(x, ct) => {QualifiedNames.TaskRun}(() => {cmd.MethodName}(x), ct)",
                    _ => $"(x, ct) => {QualifiedNames.TaskRun}(() => {cmd.MethodName}({cmd.GetParameterTypesWithoutCancellationTokenAsItemNumberArgsAsCommaSeparated()}), ct)",
                };
            }

            if (filteredParameterTypes.Length == 0)
            {
                // async (ct) => await MethodAsync()
                return $"async (ct) => await {cmd.MethodName}()";
            }
            else if (filteredParameterTypes.Length == 1)
            {
                // async (param, ct) => await MethodAsync(param)
                return $"async (x, ct) => await {cmd.MethodName}(x)";
            }
            else
            {
                // async (tuple, ct) => await MethodAsync(tuple.Item1, tuple.Item2)
                var args = cmd.GetParameterTypesWithoutCancellationTokenAsItemNumberArgsAsCommaSeparated();
                return $"async (x, ct) => await {cmd.MethodName}({args})";
            }
        }

        if (filteredParameterTypes.Length > 0)
        {
            if (filteredParameterTypes.Length == 1)
            {
                // When SupportsCancellation = true and ExecuteOnBackgroundThread = true,
                // don't wrap in Task.Run - let the command handle it via the executeOnBackgroundThread parameter
                if (cmd.ExecuteOnBackgroundThread && !(cmd.SupportsCancellation && hasCt))
                {
                    var paramCall = hasCt
                        ? $"(x, {QualifiedNames.CancellationTokenNone})"
                        : "(x)";

                    return $"x => {QualifiedNames.TaskRun}(() => {cmd.MethodName}{paramCall})";
                }

                // When SupportsCancellation = true and ExecuteOnBackgroundThread = true,
                // run the method on a background thread with the command's token
                if (cmd.SupportsCancellation && hasCt && cmd.ExecuteOnBackgroundThread)
                {
                    return $"(x, cancellationToken) => {QualifiedNames.TaskRun}(() => {cmd.MethodName}(x, cancellationToken), cancellationToken)";
                }

                // When SupportsCancellation = true and method has CancellationToken, pass method with explicit cast
                if (cmd.SupportsCancellation && hasCt)
                {
                    var paramType = filteredParameterTypes[0];
                    return $"({QualifiedNames.Func}<{paramType}, {QualifiedNames.CancellationToken}, {QualifiedNames.Task}>){cmd.MethodName}";
                }

                if (hasCt)
                {
                    return $"x => {cmd.MethodName}(x, {QualifiedNames.CancellationTokenNone})";
                }

                return cmd.ReturnsValue
                    ? $"x => {cmd.MethodName}(x)"
                    : cmd.MethodName;
            }

            var args = cmd.GetParameterTypesWithoutCancellationTokenAsItemNumberArgsAsCommaSeparated();

            var call = hasCt
                ? $"({args}, {QualifiedNames.CancellationTokenNone})"
                : $"({args})";

            // When SupportsCancellation = true and ExecuteOnBackgroundThread = true,
            // don't wrap in Task.Run
            if (cmd.ExecuteOnBackgroundThread && !(cmd.SupportsCancellation && hasCt))
            {
                return $"x => {QualifiedNames.TaskRun}(() => {cmd.MethodName}{call})";
            }

            // When SupportsCancellation = true and method has CancellationToken,
            // pass the command's token on instead of CancellationToken.None
            if (cmd.SupportsCancellation && hasCt)
            {
                return cmd.ExecuteOnBackgroundThread
                    ? $"(x, cancellationToken) => {QualifiedNames.TaskRun}(() => {cmd.MethodName}({args}, cancellationToken), cancellationToken)"
                    : $"(x, cancellationToken) => {cmd.MethodName}({args}, cancellationToken)";
            }

            return $"x => {cmd.MethodName}{call}";
        }

        // When SupportsCancellation = true and ExecuteOnBackgroundThread = true,
        // don't wrap in Task.Run - let the command handle it
        if (cmd.ExecuteOnBackgroundThread && !(cmd.SupportsCancellation && hasCt))
        {
            return hasCt
                ? $"() => {QualifiedNames.TaskRun}(() => {cmd.MethodName}({QualifiedNames.CancellationTokenNone}))"
                : $"() => {QualifiedNames.TaskRun}({cmd.MethodName})";
        }

        // When SupportsCancellation = true and ExecuteOnBackgroundThread = true,
        // run the method on a background thread with the command's token
        if (cmd.SupportsCancellation && hasCt && cmd.ExecuteOnBackgroundThread)
        {
            return $"cancellationToken => {QualifiedNames.TaskRun}(() => {cmd.MethodName}(cancellationToken), cancellationToken)";
        }

        // When SupportsCancellation = true and method has CancellationToken, pass method with explicit cast
        if (cmd.SupportsCancellation && hasCt)
        {
            return $"({QualifiedNames.Func}<{QualifiedNames.CancellationToken}, {QualifiedNames.Task}>){cmd.MethodName}";
        }

        if (hasCt)
        {
            return $"() => {cmd.MethodName}({QualifiedNames.CancellationTokenNone})";
        }

        return cmd.ReturnsValue
            ? $"() => {cmd.MethodName}()"
            : cmd.MethodName;
    }

    private static string BuildExecuteExpressionForAutoSetIsBusy(
        RelayCommandToGenerate cmd)
    {
        if (!cmd.ParameterValues.IsEmpty)
        {
            var arguments = GetParameterValueArguments(cmd);

            if (!cmd.ExecuteOnBackgroundThread)
            {
                return $"{cmd.MethodName}({arguments})";
            }

            // With SupportsCancellation the lambda provides the command's token
            return cmd.SupportsCancellation && cmd.HasParameterTypesOfCancellationToken()
                ? $"{QualifiedNames.TaskRun}(() => {cmd.MethodName}({arguments}), cancellationToken)"
                : $"{QualifiedNames.TaskRun}(() => {cmd.MethodName}({arguments}))";
        }

        var filteredParameterTypes = cmd.GetParameterTypesWithoutCancellationToken();
        var hasCt = cmd.HasParameterTypesOfCancellationToken();

        if (filteredParameterTypes.Length > 0)
        {
            if (filteredParameterTypes.Length == 1)
            {
                if (cmd.ExecuteOnBackgroundThread)
                {
                    // With SupportsCancellation the lambda provides the command's token
                    if (cmd.SupportsCancellation && hasCt)
                    {
                        return $"{QualifiedNames.TaskRun}(() => {cmd.MethodName}(x, cancellationToken), cancellationToken)";
                    }

                    var paramCall = hasCt
                        ? $"(x, {QualifiedNames.CancellationTokenNone})"
                        : "(x)";

                    return cmd.UseTask
                        ? $"() => {cmd.MethodName}{paramCall}"
                        : $"{QualifiedNames.TaskRun}(() => {cmd.MethodName}{paramCall})";
                }

                // When both AutoSetIsBusy and SupportsCancellation are true,
                // the lambda will provide the actual parameter names, so use them
                if (cmd.SupportsCancellation && hasCt)
                {
                    var paramNames = cmd.GetParameterNamesWithoutCancellationToken();
                    return $"{cmd.MethodName}({paramNames[0]}, cancellationToken)";
                }

                return hasCt
                    ? $"{cmd.MethodName}(x, {QualifiedNames.CancellationTokenNone})"
                    : $"{cmd.MethodName}(x)";
            }

            var args = cmd.GetParameterTypesWithoutCancellationTokenAsItemNumberArgsAsCommaSeparated();

            // When both AutoSetIsBusy and SupportsCancellation are true with multiple parameters,
            // the lambda receives the parameters as one tuple (x) plus the CancellationToken
            if (cmd.SupportsCancellation && hasCt)
            {
                return cmd.ExecuteOnBackgroundThread
                    ? $"{QualifiedNames.TaskRun}(() => {cmd.MethodName}({args}, cancellationToken), cancellationToken)"
                    : $"{cmd.MethodName}({args}, cancellationToken)";
            }

            var call = hasCt
                ? $"({args}, {QualifiedNames.CancellationTokenNone})"
                : $"({args})";

            // The lambda parameter (x) is emitted by AppendAutoSetIsBusyBlock
            return cmd.ExecuteOnBackgroundThread
                ? $"{QualifiedNames.TaskRun}(() => {cmd.MethodName}{call})"
                : $"{cmd.MethodName}{call}";
        }

        if (cmd.ExecuteOnBackgroundThread)
        {
            // With SupportsCancellation the lambda provides the command's token
            if (cmd.SupportsCancellation && hasCt)
            {
                return $"{QualifiedNames.TaskRun}(() => {cmd.MethodName}(cancellationToken), cancellationToken)";
            }

            return hasCt
                ? $"{QualifiedNames.TaskRun}(() => {cmd.MethodName}({QualifiedNames.CancellationTokenNone}))"
                : $"{QualifiedNames.TaskRun}({cmd.MethodName})";
        }

        if (cmd.UseTask)
        {
            // When both AutoSetIsBusy and SupportsCancellation are true,
            // the wrapper lambda will accept CancellationToken and pass it through
            return cmd.SupportsCancellation && hasCt
                ? $"{cmd.MethodName}(cancellationToken)"
                : hasCt
                    ? $"{cmd.MethodName}({QualifiedNames.CancellationTokenNone})"
                    : cmd.MethodName;
        }

        return cmd.SupportsCancellation && hasCt
            ? $"{cmd.MethodName}(cancellationToken)"
            : hasCt
                ? $"{cmd.MethodName}({QualifiedNames.CancellationTokenNone})"
                : $"{cmd.MethodName}()";
    }

    /// <summary>
    /// The arguments for a command with ParameterValue(s): the values, then the cancellation
    /// token when the method takes one - the command's own token with SupportsCancellation.
    /// </summary>
    private static string GetParameterValueArguments(RelayCommandToGenerate cmd)
    {
        var arguments = cmd.GetParameterValuesAsCommaSeparated();

        if (!cmd.HasParameterTypesOfCancellationToken())
        {
            return arguments!;
        }

        return cmd.SupportsCancellation
            ? $"{arguments}, cancellationToken"
            : $"{arguments}, {QualifiedNames.CancellationTokenNone}";
    }

    private static string? BuildCanExecuteExpression(RelayCommandToGenerate cmd)
    {
        if (string.IsNullOrWhiteSpace(cmd.CanExecuteName))
        {
            return null;
        }

        if (!cmd.ParameterValues.IsEmpty)
        {
            // The command takes no parameter - the fixed values are passed in a lambda.
            var negation = cmd.InvertCanExecute ? "!" : string.Empty;
            var arguments = cmd.CanExecuteTakesNoParameters
                ? string.Empty
                : cmd.GetParameterValuesAsCommaSeparated();

            return cmd.UsePropertyForCanExecute
                ? $"() => {negation}{cmd.CanExecuteName}"
                : $"() => {negation}{cmd.CanExecuteName}({arguments})";
        }

        var types = cmd.ParameterTypes;
        var paramCount = types.Length;
        var isCancellationOnly = paramCount == 1 &&
                                 RelayCommandToGenerateExtensions.IsCancellationTokenTypeName(types[0]);

        var filteredParameterTypes = cmd.GetParameterTypesWithoutCancellationToken();

        string? expr;

        if (cmd.UsePropertyForCanExecute)
        {
            if (paramCount == 0 || isCancellationOnly)
            {
                expr = cmd.InvertCanExecute
                    ? $"() => !{cmd.CanExecuteName}"
                    : $"() => {cmd.CanExecuteName}";
            }
            else if (paramCount == 1)
            {
                expr = cmd.InvertCanExecute
                    ? $"_ => !{cmd.CanExecuteName}"
                    : $"_ => {cmd.CanExecuteName}";
            }
            else
            {
                expr = cmd.InvertCanExecute
                    ? $"x => !{cmd.CanExecuteName}"
                    : $"x => {cmd.CanExecuteName}";
            }
        }
        else if (cmd.CanExecuteTakesNoParameters)
        {
            // The method takes none of the command's parameters
            expr = cmd.InvertCanExecute
                ? $"_ => !{cmd.CanExecuteName}()"
                : $"_ => {cmd.CanExecuteName}()";
        }
        else
        {
            switch (filteredParameterTypes.Length)
            {
                case 1:
                    // A method group cannot be negated, nor convert when the method's parameter is of
                    // another type than the command's - wrap it in a lambda.
                    expr = cmd.InvertCanExecute
                        ? $"x => !{cmd.CanExecuteName}(x)"
                        : cmd.CanExecuteUsesLambda
                            ? $"x => {cmd.CanExecuteName}(x)"
                            : cmd.CanExecuteName;
                    break;
                case > 1:
                {
                    var args = cmd.GetParameterTypesWithoutCancellationTokenAsItemNumberArgsAsCommaSeparated();

                    expr = cmd.InvertCanExecute
                        ? $"x => !{cmd.CanExecuteName}({args})"
                        : $"x => {cmd.CanExecuteName}({args})";
                    break;
                }

                default:
                    expr = cmd.InvertCanExecute
                        ? $"() => !{cmd.CanExecuteName}()"
                        : cmd.CanExecuteUsesLambda
                            ? $"() => {cmd.CanExecuteName}()"
                            : cmd.CanExecuteName;
                    break;
            }
        }

        return expr;
    }
}