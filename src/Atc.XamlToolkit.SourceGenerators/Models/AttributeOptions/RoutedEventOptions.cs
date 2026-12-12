namespace Atc.XamlToolkit.SourceGenerators.Models.AttributeOptions;

/// <summary>
/// The options of a <c>[RoutedEvent]</c>, read with <see cref="AttributeArguments"/>, so they read the same
/// whether or not the attribute resolves.
/// </summary>
/// <param name="RoutingStrategy"><c>Tunnel</c>, <c>Bubble</c> or <c>Direct</c>; <c>null</c> when not given or not one of them.</param>
/// <param name="HandlerType">The handler type as written in <c>typeof</c>, or the bound type's name; <c>null</c> when not set.</param>
/// <param name="AddOwnerOf">The type of <c>AddOwnerOf</c>; <c>null</c> when not set.</param>
/// <param name="GenerateRaiseMethod"><c>GenerateRaiseMethod</c>; <c>null</c> when not set.</param>
/// <param name="GenerateHandlerMethods"><c>GenerateHandlerMethods</c>; <c>null</c> when not set.</param>
/// <param name="GenerateDocumentation"><c>GenerateDocumentation</c>; <c>null</c> when not set.</param>
/// <param name="IsRaiseMethodAccessModifierSet">Whether <c>RaiseMethodAccessModifier</c> is set: public reads as empty too.</param>
/// <param name="RaiseMethodAccessModifier"><c>RaiseMethodAccessModifier</c> as a C# modifier; empty for public and when not set.</param>
internal sealed record RoutedEventOptions(
    string? RoutingStrategy,
    string? HandlerType,
    string? AddOwnerOf,
    bool? GenerateRaiseMethod,
    bool? GenerateHandlerMethods,
    bool? GenerateDocumentation,
    bool IsRaiseMethodAccessModifierSet,
    string RaiseMethodAccessModifier)
{
    /// <summary>
    /// Reads the options of a <c>[RoutedEvent]</c>.
    /// </summary>
    /// <param name="attribute">The attribute.</param>
    /// <returns>The options.</returns>
    public static RoutedEventOptions Read(AttributeData attribute)
    {
        var arguments = AttributeArguments.Of(attribute);
        var routingStrategy = arguments.GetConstructorEnumMemberName();
        var handlerType = arguments.TryGetConstant(NameConstants.HandlerType, out var constant) && constant.Value is ITypeSymbol typeSymbol
            ? AttributeArguments.ToInvariantString(typeSymbol)
            : (arguments.FindExpression(NameConstants.HandlerType) as TypeOfExpressionSyntax)?.Type.ToString();

        return new RoutedEventOptions(
            routingStrategy is "Tunnel" or "Bubble" or "Direct" ? routingStrategy : null,
            handlerType,
            arguments.GetTypeName(NameConstants.AddOwnerOf),
            arguments.GetBool(NameConstants.GenerateRaiseMethod),
            arguments.GetBool(NameConstants.GenerateHandlerMethods),
            arguments.GetBool(NameConstants.GenerateDocumentation),
            arguments.GetEnumMemberName(NameConstants.RaiseMethodAccessModifier) is not null,
            arguments.GetAccessModifier(NameConstants.RaiseMethodAccessModifier));
    }
}