namespace Atc.XamlToolkit.SourceGenerators.Generators;

/// <summary>
/// Source generator for generating view model properties and commands.
/// </summary>
[Generator]
public sealed class ViewModelGenerator : IIncrementalGenerator
{
    private const string PropertyChangedCore = nameof(PropertyChangedCore);

    /// <summary>
    /// Initializes the source generator.
    /// </summary>
    /// <param name="context">The initialization context.</param>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        ////#if DEBUG
        ////        if (!System.Diagnostics.Debugger.IsAttached)
        ////        {
        ////            System.Diagnostics.Debugger.Launch();
        ////        }
        ////#endif

        var viewModelsToGenerate = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (syntaxNode, _) => ViewModelGeneratorHelper.IsSyntaxTarget(syntaxNode),
                transform: static (context, _) => ViewModelGeneratorHelper.GetSemanticTarget(context))
            .Where(static target => target is not null)
            .WithTrackingName("ViewModelGenerator.SemanticTarget")
            .Collect()
            .Select(static (viewModels, _) => HintNameHelper.ToOnePerClassWithUniqueHintNames(
                viewModels,
                static vm => vm.HintNameOrDefault,
                static (vm, hintName) => vm with { HintName = hintName }))
            .WithTrackingName("ViewModelGenerator.Deduplicated")
            .SelectMany(static (viewModels, _) => viewModels);

        // One output per class: an edit only regenerates the files of the classes whose model changed.
        context.RegisterSourceOutput(
            viewModelsToGenerate,
            static (spc, source) => Execute(spc, source));

        // The diagnostics point into the syntax trees of the compilation, so that #pragma
        // applies to them. Only the classes with something to report are combined with it,
        // so an edit does not regenerate the files of the others.
        context.RegisterSourceOutput(
            viewModelsToGenerate
                .Where(static x => x is { HasAnythingToReport: true })
                .Combine(context.CompilationProvider),
            static (spc, pair) => ReportProblems(spc, pair.Left!, pair.Right));

        // Classes annotated with [INotifyPropertyChanged] — emit the INPC scaffolding
        // (event + RaisePropertyChanged + OnPropertyChanged + Set<T>) so the class can act
        // as its own INPC source without inheriting from ObservableObject. Compatible with
        // [ObservableProperty] on the same class.
        var inpcTargets = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (syntaxNode, _) => ViewModelGeneratorHelper.IsINotifyPropertyChangedTarget(syntaxNode),
                transform: static (context, _) => ViewModelGeneratorHelper.GetINotifyPropertyChangedTarget(context))
            .Where(static target => target is not null)
            .WithTrackingName("ViewModelGenerator.INotifyPropertyChangedTarget")
            .Collect()
            .Select(static (targets, _) => HintNameHelper.ToOnePerClassWithUniqueHintNames(
                targets,
                static target => target.HintNameOrDefault,
                static (target, hintName) => target with { HintName = hintName }))
            .WithTrackingName("ViewModelGenerator.INotifyPropertyChangedDeduplicated")
            .SelectMany(static (targets, _) => targets);

        context.RegisterSourceOutput(
            inpcTargets,
            static (spc, target) => ExecuteINotifyPropertyChanged(spc, target));

        ViewModelDiagnosticHelper.RegisterAll(context);
    }

    /// <summary>
    /// Executes the source generation process.
    /// </summary>
    /// <param name="context">The source production context.</param>
    /// <param name="viewModelToGenerate">The ViewModel to generate.</param>
    private static void Execute(
        SourceProductionContext context,
        ViewModelToGenerate? viewModelToGenerate)
    {
        if (viewModelToGenerate is null)
        {
            return;
        }

        var viewModelBuilder = new ViewModelBuilder
        {
            XamlPlatform = viewModelToGenerate.XamlPlatform,
            UiDispatcherMemberAccess = viewModelToGenerate.UiDispatcherMemberAccess,
        };

        viewModelBuilder.GenerateStart(viewModelToGenerate);

        viewModelBuilder.GenerateRelayCommands(viewModelBuilder, viewModelToGenerate.RelayCommandsToGenerate);

        viewModelBuilder.GenerateProperties(viewModelToGenerate.PropertiesToGenerate);

        viewModelBuilder.GenerateRelayCommandMethods(viewModelBuilder, viewModelToGenerate.RelayCommandsToGenerate);

        if (viewModelToGenerate.CultureChange is not null)
        {
            viewModelBuilder.GenerateCultureChange(viewModelToGenerate.CultureChange);
        }

        viewModelBuilder.GenerateEnd();

        var sourceText = viewModelBuilder.ToSourceText();

        context.AddSource(
            viewModelToGenerate.GeneratedFileName,
            sourceText);
    }

    private static void ReportProblems(
        SourceProductionContext context,
        ViewModelToGenerate viewModelToGenerate,
        Compilation compilation)
    {
        if (!viewModelToGenerate.ConflictingUiDispatcherMemberNames.IsEmpty)
        {
            context.ReportDiagnostic(
                DiagnosticFactory.CreateMoreThanOneUiDispatcherMember(
                    viewModelToGenerate.ClassName,
                    string.Join(", ", viewModelToGenerate.ConflictingUiDispatcherMemberNames),
                    viewModelToGenerate.ClassLocation?.ToLocation(compilation) ?? Location.None));
        }

        foreach (var duplicateCommand in viewModelToGenerate.DuplicateCommands)
        {
            context.ReportDiagnostic(
                DiagnosticFactory.CreateDuplicateRelayCommandName(
                    duplicateCommand.CommandName,
                    viewModelToGenerate.ClassName,
                    duplicateCommand.Location?.ToLocation(compilation)));
        }
    }

    private static void ExecuteINotifyPropertyChanged(
        SourceProductionContext context,
        INotifyPropertyChangedTarget? target)
    {
        if (target is null)
        {
            return;
        }

        var sb = new StringBuilder();
        sb.AppendLine("// <auto-generated>");
        sb.AppendLine("#nullable enable");
        sb.AppendLine("using System.Collections.Generic;");
        sb.AppendLine("using System.ComponentModel;");
        sb.AppendLine("using System.Runtime.CompilerServices;");
        sb.AppendLine();

        if (target.NamespaceName.Length > 0)
        {
            sb.AppendLine($"namespace {target.NamespaceName};");
            sb.AppendLine();
        }

        // A nested class is emitted inside partial declarations of its containing types.
        var depth = 0;

        foreach (var containingTypeDeclaration in target.ContainingTypeDeclarations)
        {
            var containingTypeIndent = new string(' ', depth * 4);
            sb.AppendLine($"{containingTypeIndent}{containingTypeDeclaration}");
            sb.AppendLine($"{containingTypeIndent}{{");
            depth++;
        }

        AppendINotifyPropertyChangedClass(sb, target, new string(' ', depth * 4));

        while (depth > 0)
        {
            depth--;
            sb.Append(' ', depth * 4);
            sb.AppendLine("}");
        }

        sb.AppendLine();
        sb.Append("#nullable disable");

        context.AddSource(
            $"{target.HintNameOrDefault}.INotifyPropertyChanged.g.cs",
            SourceText.From(sb.ToString(), Encoding.UTF8));
    }

    // 'new ' for a generated member that hides a member of the base class.
    private static string New(
        INotifyPropertyChangedTarget target,
        string memberName)
        => target.HidingMembers.Contains(memberName, StringComparer.Ordinal)
            ? "new "
            : string.Empty;

    private static void AppendSummary(
        StringBuilder sb,
        INotifyPropertyChangedTarget target,
        string indent,
        string summary)
    {
        if (!target.GenerateDocumentation)
        {
            return;
        }

        sb.AppendLine($"{indent}    /// <summary>");
        sb.AppendLine($"{indent}    /// {summary}");
        sb.AppendLine($"{indent}    /// </summary>");
    }

    // A class that follows the culture registers with CultureChange when the event gets its first
    // subscriber: it has no base constructor to register in. It catches up on a culture change
    // made between its construction and that subscription.
    private static void AppendCultureFollowingPropertyChangedEvent(
        StringBuilder sb,
        INotifyPropertyChangedTarget target,
        string indent)
    {
        sb.AppendLine($"{indent}    private readonly int cultureGenerationAtCreation = {QualifiedNames.CultureChange}.Generation;");
        sb.AppendLine();
        sb.AppendLine($"{indent}    private int cultureChangeRegistration;");
        sb.AppendLine();
        sb.AppendLine($"{indent}    private event {QualifiedNames.PropertyChangedEventHandler}? {PropertyChangedCore};");
        sb.AppendLine();
        AppendSummary(sb, target, indent, "Occurs when a property value changes.");
        sb.AppendLine($"{indent}    public {New(target, NameConstants.PropertyChanged)}event {QualifiedNames.PropertyChangedEventHandler}? PropertyChanged");
        sb.AppendLine($"{indent}    {{");
        sb.AppendLine($"{indent}        add");
        sb.AppendLine($"{indent}        {{");

        // The subscriber is added first, so that a hook that throws while catching up does not drop it.
        sb.AppendLine($"{indent}            {PropertyChangedCore} += value;");
        sb.AppendLine($"{indent}            {QualifiedNames.CultureChange}.RegisterOnFirstSubscriber(this, ref cultureChangeRegistration, cultureGenerationAtCreation);");
        sb.AppendLine($"{indent}        }}");
        sb.AppendLine($"{indent}        remove => {PropertyChangedCore} -= value;");
        sb.AppendLine($"{indent}    }}");
    }

    private static void AppendINotifyPropertyChangedClass(
        StringBuilder sb,
        INotifyPropertyChangedTarget target,
        string indent)
    {
        // The Set method's type parameter must not shadow a type parameter of the class.
        var setTypeParameter = target.TypeParameterList.Length == 0 && target.ContainingTypeDeclarations.IsEmpty
            ? "T"
            : "TPropertyValue";

        // A protected member in a sealed class is reported by the compiler (CS0628).
        var helperAccessModifier = target.IsSealed ? "private" : "protected";

        sb.AppendLine($"{indent}{target.AccessModifier} partial class {target.ClassName}{target.TypeParameterList} : {QualifiedNames.INotifyPropertyChanged}");
        sb.AppendLine($"{indent}{{");

        if (target.FollowsCulture)
        {
            AppendCultureFollowingPropertyChangedEvent(sb, target, indent);
        }
        else
        {
            AppendSummary(sb, target, indent, "Occurs when a property value changes.");
            sb.AppendLine($"{indent}    public {New(target, NameConstants.PropertyChanged)}event {QualifiedNames.PropertyChangedEventHandler}? PropertyChanged;");
        }

        sb.AppendLine();
        var eventToRaise = target.FollowsCulture
            ? PropertyChangedCore
            : NameConstants.PropertyChanged;

        AppendSummary(sb, target, indent, "Raises the <see cref=\"PropertyChanged\"/> event for a property.");
        sb.AppendLine($"{indent}    {helperAccessModifier} {New(target, NameConstants.RaisePropertyChanged)}void RaisePropertyChanged([{QualifiedNames.CallerMemberName}] string? propertyName = null)");
        sb.AppendLine($"{indent}        => {eventToRaise}?.Invoke(this, {QualifiedNames.PropertyChangedEventArgsCache}.Get(propertyName));");
        sb.AppendLine();
        AppendSummary(sb, target, indent, "Raises the <see cref=\"PropertyChanged\"/> event for a property.");
        sb.AppendLine($"{indent}    {helperAccessModifier} {New(target, NameConstants.OnPropertyChanged)}void OnPropertyChanged([{QualifiedNames.CallerMemberName}] string? propertyName = null)");
        sb.AppendLine($"{indent}        => RaisePropertyChanged(propertyName);");
        sb.AppendLine();
        AppendSummary(sb, target, indent, "Sets the field and raises the <see cref=\"PropertyChanged\"/> event when the value is different.");
        sb.AppendLine($"{indent}    {helperAccessModifier} {New(target, NameConstants.Set)}bool Set<{setTypeParameter}>(ref {setTypeParameter} field, {setTypeParameter} newValue, [{QualifiedNames.CallerMemberName}] string? propertyName = null)");
        sb.AppendLine($"{indent}    {{");
        sb.AppendLine($"{indent}        if ({QualifiedNames.EqualityComparer}<{setTypeParameter}>.Default.Equals(field, newValue))");
        sb.AppendLine($"{indent}        {{");
        sb.AppendLine($"{indent}            return false;");
        sb.AppendLine($"{indent}        }}");
        sb.AppendLine();
        sb.AppendLine($"{indent}        field = newValue;");
        sb.AppendLine($"{indent}        RaisePropertyChanged(propertyName);");
        sb.AppendLine($"{indent}        return true;");
        sb.AppendLine($"{indent}    }}");
        sb.AppendLine($"{indent}}}");
    }
}