namespace Atc.XamlToolkit.SourceGenerators.Inspectors.Helpers;

[SuppressMessage("Design", "MA0051:Method is too long", Justification = "OK.")]
internal static class FrameworkElementInspectorHelper
{
    public static List<T> InspectPropertyAttributes<T>(
        Compilation compilation,
        INamedTypeSymbol classSymbol,
        IEnumerable<AttributeData> propertyAttributes,
        XamlPlatform xamlPlatform)
        where T : BaseFrameworkElementPropertyToGenerate
    {
        var propertiesToGenerate = new List<T>();

        var ownerType = classSymbol.Name + classSymbol.GetTypeParameterList();

        // Project-level default for the GenerateDocumentation flag, opted in via
        // [assembly: GenerateDocumentationDefault]. When present, attributes that
        // don't set the flag explicitly still emit the default summary.
        var generateDocumentationDefault = HasGenerateDocumentationDefaultAttribute(classSymbol);

        foreach (var propertyAttribute in propertyAttributes)
        {
            var options = FrameworkElementPropertyOptions.Read(propertyAttribute);

            string? propertyName = null;

            if (options.Name is { } nameValue)
            {
                propertyName = nameValue
                    .RemovePrefixFromField()
                    .EnsureFirstCharacterToUpper();
            }

            if (propertyName is null)
            {
                continue;
            }

            object? defaultValue = null;

            var requiredNamespaces = new SortedSet<string>(StringComparer.Ordinal);

            var type = propertyAttribute.ExtractClassFirstArgumentType(ref defaultValue, out var isNullableValueType, requiredNamespaces);
            var qualifiedType = GetQualifiedTypeName(propertyAttribute.AttributeClass?.TypeArguments.FirstOrDefault(), type);

            const bool isReadOnly = false;

            var useNewKeyword = classSymbol.HasBaseTypeThePropertyName(propertyName);

            Extract(
                options,
                type,
                qualifiedType,
                xamlPlatform,
                generateDocumentationDefault,
                out var propertyChangedCallback,
                out var coerceValueCallback,
                out var validateValueCallback,
                out var flags,
                out var defaultUpdateSourceTrigger,
                out var isAnimationProhibited,
                out var category,
                out var description,
                out var generateDocumentation,
                ref defaultValue);

            defaultValue = options.DefaultValueExpression ?? defaultValue;
            var copiedDefaultValue = options.DefaultValueExpression ?? (options.IsDefaultValueSet ? defaultValue?.ToString() : null);

            var metadataType = ResolveMetadataType(
                options,
                xamlPlatform,
                ref flags,
                defaultUpdateSourceTrigger,
                isAnimationProhibited,
                out var ignoredMetadataType);

            var userPropertyChangedCallback = propertyChangedCallback;
            var generatePartialHooks = options.GeneratePartialHooks;
            if (generatePartialHooks)
            {
                propertyChangedCallback = GetGeneratedPropertyChangedCallbackName(propertyName);
            }

            var userCoerceValueCallback = coerceValueCallback;
            var generateCoerceHook = HasGenerateCoerceHook(options, xamlPlatform);
            if (generateCoerceHook)
            {
                coerceValueCallback = GetGeneratedCoerceValueCallbackName(propertyName);
            }

            defaultValue = UseTypeDefaultWhereNullIsInvalid(
                defaultValue,
                propertyAttribute.AttributeClass?.TypeArguments.FirstOrDefault(),
                qualifiedType,
                propertyChangedCallback ?? coerceValueCallback ?? validateValueCallback ?? flags ?? defaultUpdateSourceTrigger ?? isAnimationProhibited?.ToString());

            BaseFrameworkElementPropertyToGenerate propertyToGenerate = BaseFrameworkElementPropertyToGenerate.Create<T>(
                classSymbol.IsStatic,
                ownerType,
                propertyName,
                qualifiedType,
                isReadOnly,
                useNewKeyword,
                defaultValue,
                propertyChangedCallback,
                coerceValueCallback,
                validateValueCallback,
                flags,
                defaultUpdateSourceTrigger,
                isAnimationProhibited,
                category,
                description,
                generateDocumentation);

            propertyToGenerate = propertyToGenerate with
            {
                IdentifierHidesInherited = HasAccessibleBaseTypeMember(classSymbol, propertyName + "Property"),
                IsNullableValueType = isNullableValueType,
                GeneratePartialHooks = generatePartialHooks,
                UserPropertyChangedCallback = generatePartialHooks ? userPropertyChangedCallback : null,
                GenerateCoerceHook = generateCoerceHook,
                UserCoerceValueCallback = generateCoerceHook ? userCoerceValueCallback : null,
                SetterAccessModifier = options.SetterAccessModifier,
            };
            ApplyMetadataType(ref propertyToGenerate, metadataType, ignoredMetadataType);
            ApplyAccessOptions(ref propertyToGenerate, options);
            ApplyAvaloniaRegistrationOptions(ref propertyToGenerate, options, xamlPlatform);
            ApplyAddOwner(ref propertyToGenerate, options, xamlPlatform);
            ApplyReadOnlyKey(ref propertyToGenerate, options, xamlPlatform);
            DropSetterModifierThatIsNotMoreRestrictive(ref propertyToGenerate, options);
            DropMetadataOverrideForOwnerThatIsNotADependencyObject(ref propertyToGenerate, classSymbol);
            NoteDependencyPropertyWithMetadataInAStaticClass(ref propertyToGenerate, xamlPlatform);
            var usingDirectives = AddImportsForCopiedText(compilation, propertyAttribute, classSymbol, classSymbol, options, copiedDefaultValue, requiredNamespaces);
            propertyToGenerate = propertyToGenerate with
            {
                AccessModifier = classSymbol.NarrowAccessModifier(propertyToGenerate.AccessModifier),
                SetterAccessModifier = classSymbol.NarrowAccessModifier(propertyToGenerate.SetterAccessModifier),
                PropertyKeyAccessModifier = classSymbol.NarrowAccessModifier(propertyToGenerate.PropertyKeyAccessModifier),
                RequiredNamespaces = new EquatableArray<string>(requiredNamespaces.ToArray()),
                UsingDirectives = usingDirectives,
                DiagnosticLocation = propertyToGenerate.IgnoredOptions.IsEmpty ? null : DiagnosticLocation.From(propertyAttribute),
            };

            propertiesToGenerate.Add((T)propertyToGenerate);
        }

        return propertiesToGenerate;
    }

    public static T InspectPropertyAttribute<T>(
        Compilation compilation,
        XamlPlatform xamlPlatform,
        INamedTypeSymbol classSymbol,
        IFieldSymbol fieldSymbol,
        AttributeData propertyAttribute)
        where T : BaseFrameworkElementPropertyToGenerate
        => InspectMemberAttribute<T>(compilation, xamlPlatform, classSymbol, fieldSymbol, fieldSymbol.Type, partialDeclaration: null, propertyAttribute);

    /// <summary>
    /// Gets a partial property of the class that the generator implements, with its declaration and its attribute:
    /// one the class declares itself (a property template carries fields only), that the generator can implement, and
    /// that carries one of the attributes. A direct property keeps its value in the backing field of the <c>field</c>
    /// keyword, so it needs a <c>set</c> accessor and C# 14, as an <c>[ObservableProperty]</c> partial property does.
    /// </summary>
    /// <param name="memberSymbol">A member of the class, or of a property template it uses.</param>
    /// <param name="classSymbol">The class.</param>
    /// <param name="primaryAttributeName">The attribute's class name, such as <c>DependencyPropertyAttribute</c>.</param>
    /// <param name="secondaryAttributeName">The attribute's name without the suffix, such as <c>DependencyProperty</c>.</param>
    /// <returns>The property, its declaration and its attribute, or <c>null</c> for any other member.</returns>
    public static (IPropertySymbol Property, PropertyDeclarationSyntax Declaration, AttributeData Attribute)? GetImplementedPartialProperty(
        ISymbol memberSymbol,
        INamedTypeSymbol classSymbol,
        string primaryAttributeName,
        string secondaryAttributeName)
    {
        if (memberSymbol is not IPropertySymbol propertySymbol ||
            !SymbolEqualityComparer.Default.Equals(propertySymbol.ContainingType, classSymbol) ||
            !(primaryAttributeName == NameConstants.DirectPropertyAttribute
                ? propertySymbol.IsImplementablePartialDefinition() && propertySymbol.GetDeclarationThatCanUseFieldKeyword() is not null
                : propertySymbol.IsImplementableWithoutBackingField()) ||
            propertySymbol.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is not PropertyDeclarationSyntax declaration)
        {
            return null;
        }

        var propertyAttribute = propertySymbol
            .GetAttributes()
            .FirstOrDefault(x =>
                x.GetToolkitAttributeName() == primaryAttributeName ||
                x.GetToolkitAttributeName() == secondaryAttributeName);

        return propertyAttribute is null
            ? null
            : (propertySymbol, declaration, propertyAttribute);
    }

    /// <summary>
    /// Reads <c>[DependencyProperty]</c>, <c>[StyledProperty]</c> or <c>[DirectProperty]</c> on a partial property,
    /// whose implementation the generator writes. The declaration gives the name, the modifiers and the accessors.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="xamlPlatform">The platform.</param>
    /// <param name="classSymbol">The class that declares the property.</param>
    /// <param name="propertySymbol">The partial property's definition.</param>
    /// <param name="declaration">The declaration of the partial property.</param>
    /// <param name="propertyAttribute">The attribute.</param>
    /// <returns>The property to generate.</returns>
    public static DependencyPropertyToGenerate InspectPartialPropertyAttribute(
        Compilation compilation,
        XamlPlatform xamlPlatform,
        INamedTypeSymbol classSymbol,
        IPropertySymbol propertySymbol,
        PropertyDeclarationSyntax declaration,
        AttributeData propertyAttribute)
        => InspectMemberAttribute<DependencyPropertyToGenerate>(compilation, xamlPlatform, classSymbol, propertySymbol, propertySymbol.Type, declaration, propertyAttribute);

    private static T InspectMemberAttribute<T>(
        Compilation compilation,
        XamlPlatform xamlPlatform,
        INamedTypeSymbol classSymbol,
        ISymbol memberSymbol,
        ITypeSymbol memberType,
        PropertyDeclarationSyntax? partialDeclaration,
        AttributeData propertyAttribute)
        where T : BaseFrameworkElementPropertyToGenerate
    {
        var options = FrameworkElementPropertyOptions.Read(propertyAttribute);

        var ownerType = classSymbol.Name + classSymbol.GetTypeParameterList();

        // PropertyName names the property independently of the field. A partial property has the name it is
        // declared with.
        var propertyName = partialDeclaration is null
            ? GetPropertyNameOfField(memberSymbol.Name)
            : memberSymbol.Name;
        var statedPropertyName = partialDeclaration is null ? options.PropertyName : null;
        var isPropertyNameUsable = statedPropertyName is null || IsUsableIdentifier(statedPropertyName);
        if (statedPropertyName is not null && isPropertyNameUsable)
        {
            propertyName = statedPropertyName;
        }

        var type = memberType.ToGeneratedCodeTypeName();
        var qualifiedType = GetQualifiedTypeName(memberType, type);

        // The CLR property of a field hides one of a base class. A partial property states 'new' itself. The
        // identifier field is looked at on its own: a base class may have the one and not the other.
        var useNewKeyword = partialDeclaration is null &&
                            classSymbol.HasBaseTypeThePropertyName(propertyName);

        object? defaultValue = null;

        var generateDocumentationDefault = HasGenerateDocumentationDefaultAttribute(classSymbol);

        Extract(
            options,
            type,
            qualifiedType,
            xamlPlatform,
            generateDocumentationDefault,
            out var propertyChangedCallback,
            out var coerceValueCallback,
            out var validateValueCallback,
            out var flags,
            out var defaultUpdateSourceTrigger,
            out var isAnimationProhibited,
            out var category,
            out var description,
            out var generateDocumentation,
            ref defaultValue);

        defaultValue = options.DefaultValueExpression ?? defaultValue;
        var copiedDefaultValue = options.DefaultValueExpression ?? (options.IsDefaultValueSet ? defaultValue?.ToString() : null);

        var metadataType = ResolveMetadataType(
            options,
            xamlPlatform,
            ref flags,
            defaultUpdateSourceTrigger,
            isAnimationProhibited,
            out var ignoredMetadataType);

        var userPropertyChangedCallback = propertyChangedCallback;
        var generatePartialHooks = options.GeneratePartialHooks;
        if (generatePartialHooks)
        {
            propertyChangedCallback = GetGeneratedPropertyChangedCallbackName(propertyName);
        }

        var userCoerceValueCallback = coerceValueCallback;
        var generateCoerceHook = HasGenerateCoerceHook(options, xamlPlatform);
        if (generateCoerceHook)
        {
            coerceValueCallback = GetGeneratedCoerceValueCallbackName(propertyName);
        }

        defaultValue = UseTypeDefaultWhereNullIsInvalid(
            defaultValue,
            memberType,
            qualifiedType,
            propertyChangedCallback ?? coerceValueCallback ?? validateValueCallback ?? flags ?? defaultUpdateSourceTrigger ?? isAnimationProhibited?.ToString());

        BaseFrameworkElementPropertyToGenerate propertyToGenerate = BaseFrameworkElementPropertyToGenerate.Create<T>(
            classSymbol.IsStatic,
            ownerType,
            propertyName,
            qualifiedType,
            memberSymbol is IFieldSymbol { IsReadOnly: true } or IPropertySymbol { SetMethod: null },
            useNewKeyword,
            defaultValue,
            propertyChangedCallback,
            coerceValueCallback,
            validateValueCallback,
            flags,
            defaultUpdateSourceTrigger,
            isAnimationProhibited,
            category,
            description,
            generateDocumentation);

        propertyToGenerate = propertyToGenerate with
        {
            IdentifierHidesInherited = HasAccessibleBaseTypeMember(classSymbol, propertyName + "Property"),
            IsNullableValueType = memberType.IsNullableValueTypeOrUnknown(),
        };

        if (!isPropertyNameUsable)
        {
            AddIgnoredOption(ref propertyToGenerate, NameConstants.PropertyName, "the name is not a valid C# identifier; the name of the field is used");
        }

        propertyToGenerate = propertyToGenerate with
        {
            GeneratePartialHooks = generatePartialHooks,
            UserPropertyChangedCallback = generatePartialHooks ? userPropertyChangedCallback : null,
            GenerateCoerceHook = generateCoerceHook,
            UserCoerceValueCallback = generateCoerceHook ? userCoerceValueCallback : null,
            SetterAccessModifier = options.SetterAccessModifier,
        };
        ApplyMetadataType(ref propertyToGenerate, metadataType, ignoredMetadataType);
        ApplyAccessOptions(ref propertyToGenerate, options);
        ApplyAvaloniaRegistrationOptions(ref propertyToGenerate, options, xamlPlatform);
        ApplyAddOwner(ref propertyToGenerate, options, xamlPlatform);
        ApplyReadOnlyKey(ref propertyToGenerate, options, xamlPlatform);

        if (propertyAttribute.IsAttribute(AttributeMetadataNames.DirectProperty))
        {
            ApplyDirectProperty(ref propertyToGenerate, options, memberSymbol, partialDeclaration is not null);
        }

        if (partialDeclaration is null)
        {
            DropSetterModifierThatIsNotMoreRestrictive(ref propertyToGenerate, options);
        }

        DropMetadataOverrideForOwnerThatIsNotADependencyObject(ref propertyToGenerate, classSymbol);
        NoteDependencyPropertyWithMetadataInAStaticClass(ref propertyToGenerate, xamlPlatform);
        propertyToGenerate = propertyToGenerate with
        {
            AccessModifier = classSymbol.NarrowAccessModifier(propertyToGenerate.AccessModifier),
            SetterAccessModifier = classSymbol.NarrowAccessModifier(propertyToGenerate.SetterAccessModifier),
            PropertyKeyAccessModifier = classSymbol.NarrowAccessModifier(propertyToGenerate.PropertyKeyAccessModifier),
        };

        if (partialDeclaration is not null)
        {
            ApplyPartialPropertyDeclaration(ref propertyToGenerate, options, compilation, classSymbol, (IPropertySymbol)memberSymbol, partialDeclaration);
        }

        var requiredNamespaces = new SortedSet<string>(StringComparer.Ordinal);
        memberType.AddRequiredNamespacesTo(requiredNamespaces);
        var usingDirectives = AddImportsForCopiedText(compilation, propertyAttribute, classSymbol, memberSymbol.ContainingType, options, copiedDefaultValue, requiredNamespaces);
        propertyToGenerate = propertyToGenerate with
        {
            RequiredNamespaces = new EquatableArray<string>(requiredNamespaces.ToArray()),
            UsingDirectives = usingDirectives,
            DiagnosticLocation = propertyToGenerate.IgnoredOptions.IsEmpty ? null : DiagnosticLocation.From(propertyAttribute),
        };

        // A partial property keeps its own comments; they are read only to document the identifier field.
        var documentationComments = memberSymbol switch
        {
            IFieldSymbol fieldSymbol => fieldSymbol.ExtractDocumentationComments(),
            IPropertySymbol propertySymbol => propertySymbol.ExtractPropertyDocumentationComments(),
            _ => null,
        };
        propertyToGenerate = propertyToGenerate with { DocumentationComments = new EquatableArray<string>(documentationComments?.ToArray() ?? []) };

        return (T)propertyToGenerate;
    }

    /// <summary>
    /// Tells whether a class can have direct properties: their setter calls <c>SetAndRaise</c>, which
    /// <c>AvaloniaObject</c> declares. Any other class gets none (AtcXamlToolkit0039).
    /// </summary>
    /// <param name="classSymbol">The class.</param>
    /// <returns><see langword="true"/> for a class that derives from <c>AvaloniaObject</c>.</returns>
    public static bool CanOwnDirectProperties(INamedTypeSymbol classSymbol)
        => classSymbol.InheritsFrom(NameConstants.AvaloniaObject);

    /// <summary>
    /// Tells whether a member with <c>[DirectProperty]</c> also carries <c>[StyledProperty]</c>,
    /// <c>[AttachedProperty]</c> or <c>[DependencyProperty]</c>: a member is one kind of property, and the other
    /// attribute wins, so <c>[DirectProperty]</c> is left out (AtcXamlToolkit0013).
    /// </summary>
    /// <param name="memberSymbol">The field or property.</param>
    /// <returns><see langword="true"/> when the member carries another property attribute.</returns>
    public static bool HasOtherPropertyAttributeThanDirectProperty(
        ISymbol memberSymbol)
        => memberSymbol.GetAttributes().Any(static x => x.GetToolkitAttributeName()
            is NameConstants.StyledProperty or NameConstants.StyledPropertyAttribute
            or NameConstants.AttachedProperty or NameConstants.AttachedPropertyAttribute
            or NameConstants.DependencyProperty or NameConstants.DependencyPropertyAttribute);

    /// <summary>
    /// The name of the property the generator makes from a field: <c>PropertyName</c> when it is an identifier, else
    /// the field's name without a leading underscore, with a capital first letter.
    /// </summary>
    /// <param name="fieldSymbol">The field.</param>
    /// <param name="propertyAttribute">The property attribute of the field.</param>
    /// <returns>The name of the generated property.</returns>
    public static string GetPropertyNameOfField(
        IFieldSymbol fieldSymbol,
        AttributeData propertyAttribute)
    {
        var statedPropertyName = FrameworkElementPropertyOptions.Read(propertyAttribute).PropertyName;
        return statedPropertyName is not null && IsUsableIdentifier(statedPropertyName)
            ? statedPropertyName
            : GetPropertyNameOfField(fieldSymbol.Name);
    }

    private static string GetPropertyNameOfField(string fieldName)
        => (fieldName.StartsWith("_", StringComparison.Ordinal) ? fieldName.Substring(1) : fieldName).EnsureFirstCharacterToUpper();

    private static bool HasAccessibleBaseTypeMember(
        INamedTypeSymbol classSymbol,
        string memberName)
    {
        for (var baseType = classSymbol.BaseType; baseType is not null; baseType = baseType.BaseType)
        {
            if (baseType.GetMembers(memberName).Any(static x => x.DeclaredAccessibility != Accessibility.Private))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The declaration of a partial property says what PropertyName, AccessModifier, SetterAccessModifier and
    /// GenerateClrAccessors say for a field, so those options are ignored. The identifier field takes the property's
    /// accessibility, and the implementation repeats the declaration's modifiers, as the compiler requires.
    /// </summary>
    private static void ApplyPartialPropertyDeclaration(
        ref BaseFrameworkElementPropertyToGenerate propertyToGenerate,
        FrameworkElementPropertyOptions options,
        Compilation compilation,
        INamedTypeSymbol classSymbol,
        IPropertySymbol propertySymbol,
        PropertyDeclarationSyntax declaration)
    {
        if (options.PropertyName is not null)
        {
            AddIgnoredOption(ref propertyToGenerate, NameConstants.PropertyName, "a partial property has the name it is declared with");
        }

        if (options.IsAccessModifierSet)
        {
            AddIgnoredOption(ref propertyToGenerate, NameConstants.AccessModifier, "a partial property has the accessibility it is declared with, which its identifier field takes too");
        }

        if (options.IsSetterAccessModifierSet)
        {
            AddIgnoredOption(ref propertyToGenerate, NameConstants.SetterAccessModifier, "a partial property declares the accessibility of its accessors");
        }

        if (!options.GenerateClrAccessors)
        {
            AddIgnoredOption(ref propertyToGenerate, NameConstants.GenerateClrAccessors, "a partial property is declared, so its implementation is always generated");
        }

        var setterModifiers = declaration.GetAccessorModifiers(SyntaxKind.SetAccessorDeclaration);

        // A field's read-only property gets a private setter; a partial property's setter is as declared, and one as
        // accessible as the property lets any code that reads it set it, through the key of a dependency property.
        if (propertySymbol is { SetMethod: not null, DeclaredAccessibility: not Accessibility.Private } &&
            setterModifiers.Length == 0)
        {
            if (propertyToGenerate.UsesPropertyKey)
            {
                AddIgnoredOption(ref propertyToGenerate, NameConstants.IsReadOnly, $"the set accessor is as accessible as the property and writes through the key, so any code that can read '{propertySymbol.Name}' can set it too; only bindings and styles are kept out. Declare 'private set', or another accessibility narrower than the property's, or leave the set accessor out");
            }
            else if (propertyToGenerate.IsReadOnlyDirectProperty)
            {
                AddIgnoredOption(ref propertyToGenerate, NameConstants.IsReadOnly, $"the set accessor is as accessible as the property, so any code that can read '{propertySymbol.Name}' can set it too; only bindings and SetValue are kept out. Declare 'private set', or another accessibility narrower than the property's");
            }
        }

        propertyToGenerate = propertyToGenerate with
        {
            AccessModifier = classSymbol.NarrowAccessModifier(GetAccessModifier(propertySymbol.DeclaredAccessibility)),
            GenerateClrAccessors = true,
            PartialPropertyModifiers = declaration.GetModifiersWithoutPartial(),
            GetterAccessModifier = declaration.GetAccessorModifiers(SyntaxKind.GetAccessorDeclaration),
            SetterAccessModifier = setterModifiers,

            // Read at the type: a #nullable directive may stand between the attributes and the type.
            NullableAnnotationsDisabled = !compilation
                .GetSemanticModel(declaration.SyntaxTree)
                .GetNullableContext(declaration.Type.SpanStart)
                .AnnotationsEnabled(),
        };
    }

    /// <summary>
    /// The C# modifier of an accessibility; empty for public, as the options give it.
    /// </summary>
    private static string GetAccessModifier(Accessibility accessibility)
        => accessibility switch
        {
            Accessibility.Private => "private",
            Accessibility.ProtectedAndInternal => "private protected",
            Accessibility.Protected => "protected",
            Accessibility.Internal => "internal",
            Accessibility.ProtectedOrInternal => "protected internal",
            _ => string.Empty,
        };

    /// <summary>
    /// The default value and the callbacks are copied as written, so they may need the usings of the attribute's file.
    /// </summary>
    private static EquatableArray<string> AddImportsForCopiedText(
        Compilation compilation,
        AttributeData propertyAttribute,
        INamedTypeSymbol classSymbol,
        INamedTypeSymbol declaringType,
        FrameworkElementPropertyOptions options,
        string? copiedDefaultValue,
        ISet<string> requiredNamespaces)
    {
        var usingDirectives = new SortedSet<string>(StringComparer.Ordinal);
        CopiedTextImportsInspector.AddImportsFor(
            compilation,
            propertyAttribute,
            classSymbol,
            declaringType,
            [copiedDefaultValue, options.PropertyChangedCallback, options.CoerceValueCallback, options.ValidateValueCallback],
            requiredNamespaces,
            usingDirectives);

        return new EquatableArray<string>(usingDirectives.ToArray());
    }

    /// <summary>
    /// Inherits, DefaultBindingMode and EnableDataValidation are arguments of the Avalonia
    /// registration. Only the Avalonia attributes have them.
    /// </summary>
    private static void ApplyAvaloniaRegistrationOptions(
        ref BaseFrameworkElementPropertyToGenerate propertyToGenerate,
        FrameworkElementPropertyOptions options,
        XamlPlatform xamlPlatform)
    {
        if (xamlPlatform != XamlPlatform.Avalonia)
        {
            return;
        }

        propertyToGenerate = propertyToGenerate with
        {
            Inherits = options.Inherits,
            DefaultBindingMode = options.DefaultBindingMode,
            EnableDataValidation = options.EnableDataValidation,
        };
    }

    /// <summary>
    /// AccessModifier, GenerateClrAccessors and TargetType decide how the generated members
    /// are declared; they do not change the registration.
    /// </summary>
    private static void ApplyAccessOptions(
        ref BaseFrameworkElementPropertyToGenerate propertyToGenerate,
        FrameworkElementPropertyOptions options)
    {
        propertyToGenerate = propertyToGenerate with
        {
            AccessModifier = options.AccessModifier,
            TargetType = options.TargetType,
            NullElementHandling = options.NullElementHandling,
        };

        // The second parameter of Set{Name} is called value, so that name is taken.
        var elementParameterName = options.ElementParameterName;
        if (elementParameterName is not null)
        {
            if (elementParameterName != "value" && IsUsableIdentifier(elementParameterName))
            {
                propertyToGenerate = propertyToGenerate with { ElementParameterName = elementParameterName };
            }
            else
            {
                AddIgnoredOption(ref propertyToGenerate, NameConstants.ElementParameterName, "the name is 'value', which the second parameter has, or not a valid C# identifier; 'element' is used");
            }
        }

        propertyToGenerate = propertyToGenerate with
        {
            BrowsableForTargetType = options.BrowsableForTargetType,
        };

        if (propertyToGenerate is { BrowsableForTargetType: true, TargetType: null })
        {
            AddIgnoredOption(ref propertyToGenerate, NameConstants.BrowsableForTargetType, "it needs TargetType, which names the type the property is offered on");
        }

        propertyToGenerate = propertyToGenerate with
        {
            GenerateClrAccessors = options.GenerateClrAccessors,
        };
    }

    /// <summary>
    /// A direct property keeps its value in the attributed field, or in the backing field of a partial property. It is
    /// registered with its unset value only when UnsetValue states one, and without a setter when it is read-only: the
    /// CLR setter of a field's property is then private, unless SetterAccessModifier says otherwise, as for a read-only
    /// dependency property.
    /// </summary>
    private static void ApplyDirectProperty(
        ref BaseFrameworkElementPropertyToGenerate propertyToGenerate,
        FrameworkElementPropertyOptions options,
        ISymbol memberSymbol,
        bool isPartialProperty)
    {
        propertyToGenerate = propertyToGenerate with
        {
            DirectPropertyBackingField = isPartialProperty ? "field" : memberSymbol.Name,
            IsReadOnlyDirectProperty = options.IsReadOnly,
            HasExplicitDefaultValue = options.IsDefaultValueSet,
        };

        if (options.IsReadOnly &&
            !isPartialProperty &&
            !options.IsSetterAccessModifierSet)
        {
            propertyToGenerate = propertyToGenerate with { SetterAccessModifier = "private" };
        }
    }

    /// <summary>
    /// AddOwnerOf = typeof(X) shares the existing property of X instead of registering a new
    /// one. Only WPF has AddOwner in this form.
    /// </summary>
    private static void ApplyAddOwner(
        ref BaseFrameworkElementPropertyToGenerate propertyToGenerate,
        FrameworkElementPropertyOptions options,
        XamlPlatform xamlPlatform)
    {
        if (xamlPlatform != XamlPlatform.Wpf)
        {
            return;
        }

        propertyToGenerate = propertyToGenerate with
        {
            AddOwnerOf = options.AddOwnerOf,
            HasExplicitDefaultValue =
                options.IsDefaultValueSet ||
                options.DefaultValueExpression is not null,
        };

        if (propertyToGenerate.AddOwnerOf is null)
        {
            return;
        }

        if (options.IsValidateValueCallbackSet)
        {
            AddIgnoredOption(
                ref propertyToGenerate,
                NameConstants.ValidateValueCallback,
                "validation belongs to the registration of the property that AddOwnerOf shares");
        }

        if (options.IsReadOnly)
        {
            AddIgnoredOption(
                ref propertyToGenerate,
                NameConstants.IsReadOnly,
                "a property shared with AddOwnerOf is as writable as the shared property");
        }
    }

    /// <summary>
    /// What can reach a member with a given modifier, as a set: 1 = derived types in other
    /// assemblies, 2 = other types in this assembly, 4 = derived types in this assembly,
    /// 8 = everything else.
    /// </summary>
    private static int GetAccessibilityDomain(string modifier)
        => modifier switch
        {
            "private" => 0,
            "private protected" => 4,
            "internal" => 2 | 4,
            "protected" => 1 | 4,
            "protected internal" => 1 | 2 | 4,
            _ => 1 | 2 | 4 | 8,
        };

    /// <summary>
    /// C# only accepts an accessor modifier that is more restrictive than the property
    /// (CS0273). The Get and Set methods of an attached property are separate methods, so
    /// the rule does not apply to them.
    /// </summary>
    private static void DropSetterModifierThatIsNotMoreRestrictive(
        ref BaseFrameworkElementPropertyToGenerate propertyToGenerate,
        FrameworkElementPropertyOptions options)
    {
        if (propertyToGenerate is AttachedPropertyToGenerate ||
            propertyToGenerate.IsOwnerTypeStatic ||
            !options.IsSetterAccessModifierSet ||
            propertyToGenerate.SetterAccessModifier == propertyToGenerate.AccessModifier)
        {
            return;
        }

        var propertyDomain = GetAccessibilityDomain(propertyToGenerate.AccessModifier);
        var setterDomain = GetAccessibilityDomain(propertyToGenerate.SetterAccessModifier);

        if ((setterDomain & propertyDomain) == setterDomain &&
            setterDomain != propertyDomain)
        {
            return;
        }

        propertyToGenerate = propertyToGenerate with { SetterAccessModifier = string.Empty };
        AddIgnoredOption(
            ref propertyToGenerate,
            NameConstants.SetterAccessModifier,
            "the setter of a property has to be more restrictive than the property, which AccessModifier sets");
    }

    /// <summary>
    /// Metadata that is created with callbacks or flags takes a default value, and null is
    /// not a value of a value type: registering it throws when the class is first used.
    /// </summary>
    private static object? UseTypeDefaultWhereNullIsInvalid(
        object? defaultValue,
        ITypeSymbol? typeSymbol,
        string type,
        string? anyOtherMetadata)
        => defaultValue is null &&
           anyOtherMetadata is not null &&
           typeSymbol is { IsValueType: true, TypeKind: not TypeKind.Error } &&
           typeSymbol.OriginalDefinition.SpecialType != SpecialType.System_Nullable_T
            ? $"default({type})"
            : defaultValue;

    /// <summary>
    /// The type as the generated code writes it: with global:: and its namespace, or as written
    /// when it cannot be resolved. The default value is worked out from the short name.
    /// </summary>
    /// <param name="typeSymbol">The type; <c>null</c> when it is not known.</param>
    /// <param name="typeName">The short name of the type.</param>
    /// <returns>The type as the generated code writes it.</returns>
    public static string GetQualifiedTypeName(
        ITypeSymbol? typeSymbol,
        string typeName)
        => typeSymbol is null or { TypeKind: TypeKind.Error }
            ? typeName
            : typeSymbol.ToFullyQualifiedTypeName();

    private static bool IsUsableIdentifier(string name)
        => SyntaxFacts.IsValidIdentifier(name) &&
           SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None;

    /// <summary>
    /// AddOwner with metadata is an override of the metadata, which WPF only allows for an
    /// owner that derives from DependencyObject; for any other owner it throws when the class
    /// is first used. A static class, or a class without a base class, is not one.
    /// DependencyProperty.Register with metadata throws for an owner that is not a
    /// DependencyObject, such as a static class. An attached property is what such a class
    /// can own; without metadata Register works, so only that case is reported.
    /// </summary>
    private static void NoteDependencyPropertyWithMetadataInAStaticClass(
        ref BaseFrameworkElementPropertyToGenerate propertyToGenerate,
        XamlPlatform xamlPlatform)
    {
        if (xamlPlatform != XamlPlatform.Wpf ||
            propertyToGenerate is AttachedPropertyToGenerate ||
            !propertyToGenerate.IsOwnerTypeStatic ||
            propertyToGenerate.UsesPropertyKey ||
            !propertyToGenerate.IgnoredOptions.IsEmpty ||
            propertyToGenerate.AddOwnerOf is not null ||
            !(propertyToGenerate.HasAnyMetadata || propertyToGenerate.MetadataType is not null))
        {
            return;
        }

        AddIgnoredOption(
            ref propertyToGenerate,
            "DependencyProperty",
            "a static class is not a DependencyObject, so registering a property with metadata for it throws when the class is first used; use [AttachedProperty]");
    }

    private static void DropMetadataOverrideForOwnerThatIsNotADependencyObject(
        ref BaseFrameworkElementPropertyToGenerate propertyToGenerate,
        INamedTypeSymbol classSymbol)
    {
        if (propertyToGenerate.AddOwnerOf is null ||
            !(classSymbol.IsStatic || classSymbol.BaseType?.SpecialType == SpecialType.System_Object))
        {
            return;
        }

        var hasOverride =
            propertyToGenerate.HasExplicitDefaultValue ||
            !string.IsNullOrEmpty(propertyToGenerate.PropertyChangedCallback) ||
            !string.IsNullOrEmpty(propertyToGenerate.CoerceValueCallback) ||
            !string.IsNullOrEmpty(propertyToGenerate.Flags) ||
            !string.IsNullOrEmpty(propertyToGenerate.DefaultUpdateSourceTrigger) ||
            propertyToGenerate.IsAnimationProhibited is not null;

        if (!hasOverride)
        {
            return;
        }

        propertyToGenerate = propertyToGenerate with
        {
            DropsMetadataOverride = true,
            GeneratePartialHooks = false,
            GenerateCoerceHook = false,
        };

        AddIgnoredOption(
            ref propertyToGenerate,
            NameConstants.AddOwnerOf,
            "the default value, callbacks and metadata options are left out, because metadata can only be overridden for an owner that derives from DependencyObject");
    }

    private static void AddIgnoredOption(
        ref BaseFrameworkElementPropertyToGenerate propertyToGenerate,
        string option,
        string reason)
        => propertyToGenerate = propertyToGenerate with
        {
            IgnoredOptions = new EquatableArray<IgnoredOption>(
                propertyToGenerate.IgnoredOptions.Append(new IgnoredOption(option, reason)).ToArray()),
        };

    /// <summary>
    /// MetadataType asks for a metadata class. FrameworkPropertyMetadata is what the generator
    /// picks as soon as a flag is set, so it is expressed as the flag None. PropertyMetadata
    /// and UIPropertyMetadata are passed on, unless an option is set that they cannot carry.
    /// </summary>
    private static string? ResolveMetadataType(
        FrameworkElementPropertyOptions options,
        XamlPlatform xamlPlatform,
        ref string? flags,
        string? defaultUpdateSourceTrigger,
        bool? isAnimationProhibited,
        out string? ignoredBecause)
    {
        ignoredBecause = null;

        if (xamlPlatform != XamlPlatform.Wpf)
        {
            return null;
        }

        var metadataType = options.MetadataType;
        switch (metadataType)
        {
            case NameConstants.FrameworkPropertyMetadata:
                if (string.IsNullOrEmpty(flags))
                {
                    flags = QualifiedNames.WpfFrameworkPropertyMetadataOptions + ".None";
                }

                return null;
            case NameConstants.PropertyMetadata:
            case NameConstants.UIPropertyMetadata:
                if (!string.IsNullOrEmpty(flags))
                {
                    ignoredBecause = "Flags needs FrameworkPropertyMetadata";
                }
                else if (!string.IsNullOrEmpty(defaultUpdateSourceTrigger))
                {
                    ignoredBecause = "DefaultUpdateSourceTrigger needs FrameworkPropertyMetadata";
                }
                else if (isAnimationProhibited is not null &&
                         metadataType == NameConstants.PropertyMetadata)
                {
                    ignoredBecause = "IsAnimationProhibited needs UIPropertyMetadata or FrameworkPropertyMetadata";
                }

                return ignoredBecause is null ? metadataType : null;
            default:
                return null;
        }
    }

    private static void ApplyMetadataType(
        ref BaseFrameworkElementPropertyToGenerate propertyToGenerate,
        string? metadataType,
        string? ignoredBecause)
    {
        propertyToGenerate = propertyToGenerate with { MetadataType = metadataType };

        if (ignoredBecause is not null)
        {
            AddIgnoredOption(ref propertyToGenerate, NameConstants.MetadataType, ignoredBecause);
        }
    }

    /// <summary>
    /// IsReadOnly = true registers a read-only dependency property with a key. Only WPF has
    /// them. The setter writes through the key and is private unless stated otherwise.
    /// </summary>
    private static void ApplyReadOnlyKey(
        ref BaseFrameworkElementPropertyToGenerate propertyToGenerate,
        FrameworkElementPropertyOptions options,
        XamlPlatform xamlPlatform)
    {
        if (xamlPlatform != XamlPlatform.Wpf ||
            propertyToGenerate.AddOwnerOf is not null ||
            !options.IsReadOnly)
        {
            if (xamlPlatform == XamlPlatform.Wpf &&
                options.IsPropertyKeyAccessModifierSet)
            {
                AddIgnoredOption(ref propertyToGenerate, NameConstants.PropertyKeyAccessModifier, "only a read-only property (IsReadOnly = true, without AddOwnerOf) has a key");
            }

            return;
        }

        // A static class is not a DependencyObject, so a read-only property cannot be
        // registered for it other than as an attached property.
        if (propertyToGenerate is not AttachedPropertyToGenerate &&
            propertyToGenerate.IsOwnerTypeStatic)
        {
            AddIgnoredOption(ref propertyToGenerate, NameConstants.IsReadOnly, "a read-only property in a static class has to be an [AttachedProperty]");
            return;
        }

        propertyToGenerate = propertyToGenerate with { UsesPropertyKey = true };

        // Public reads as an empty modifier, so look at whether the option was stated at all.
        if (options.IsPropertyKeyAccessModifierSet)
        {
            var keyModifier = options.PropertyKeyAccessModifier;
            propertyToGenerate = propertyToGenerate with { PropertyKeyAccessModifier = keyModifier.Length == 0 ? "public" : keyModifier };
        }

        // An explicit SetterAccessModifier = Public reads as "no modifier" too, so look at
        // whether the option was stated at all.
        if (!options.IsSetterAccessModifierSet)
        {
            propertyToGenerate = propertyToGenerate with { SetterAccessModifier = "private" };
        }
    }

    /// <summary>
    /// Only WPF has a coerce callback.
    /// </summary>
    private static bool HasGenerateCoerceHook(
        FrameworkElementPropertyOptions options,
        XamlPlatform xamlPlatform)
        => xamlPlatform == XamlPlatform.Wpf &&
           options.GenerateCoerceHook;

    /// <summary>
    /// The generated static callback that is registered with the property system and
    /// calls the typed Coerce{Name} partial method.
    /// </summary>
    private static string GetGeneratedCoerceValueCallbackName(
        string propertyName)
        => $"Coerce{propertyName}PropertyCallback";

    /// <summary>
    /// The generated static callback that is registered with the property system and
    /// calls the typed On{Name}Changed partial method.
    /// </summary>
    private static string GetGeneratedPropertyChangedCallbackName(
        string propertyName)
        => $"On{propertyName}PropertyChangedCallback";

    internal static bool HasGenerateDocumentationDefaultAttribute(
        INamedTypeSymbol classSymbol)
    {
        var assemblySymbol = classSymbol.ContainingAssembly;
        if (assemblySymbol is null)
        {
            return false;
        }

        foreach (var attribute in assemblySymbol.GetAttributes())
        {
            if (attribute.GetToolkitAttributeName()
                is NameConstants.GenerateDocumentationDefault
                or NameConstants.GenerateDocumentationDefaultAttribute)
            {
                return true;
            }
        }

        return false;
    }

    private static void Extract(
        FrameworkElementPropertyOptions options,
        string type,
        string qualifiedType,
        XamlPlatform xamlPlatform,
        bool generateDocumentationDefault,
        out string? propertyChangedCallback,
        out string? coerceValueCallback,
        out string? validateValueCallback,
        out string? flags,
        out string? defaultUpdateSourceTrigger,
        out bool? isAnimationProhibited,
        out string? category,
        out string? description,
        out bool generateDocumentation,
        ref object? defaultValue)
    {
        // A callback written as null is not set.
        propertyChangedCallback = options.PropertyChangedCallback;
        coerceValueCallback = options.CoerceValueCallback;
        validateValueCallback = options.ValidateValueCallback;
        flags = options.Flags;
        defaultUpdateSourceTrigger = options.DefaultUpdateSourceTrigger;
        isAnimationProhibited = options.IsAnimationProhibited;
        category = options.Category;
        description = options.Description;

        // Three-state resolution mirrors ObservablePropertyInspector / RelayCommandInspector:
        // explicit per-attribute value wins; otherwise fall back to assembly-level
        // [GenerateDocumentationDefault].
        generateDocumentation = options.GenerateDocumentation ?? generateDocumentationDefault;

        defaultValue = options.IsDefaultValueSet
            ? GetStatedDefaultValueAsWritten(options, type, qualifiedType, xamlPlatform)
            : defaultValue?.TransformDefaultValueIfNeeded(type, xamlPlatform, qualifiedType);

        defaultValue ??= type.IsKnownValueType()
            ? SimpleTypeFactory.CreateDefaultValueAsStrForType(type, xamlPlatform, qualifiedType)
            : null;
    }

    /// <summary>
    /// The <c>DefaultValue</c> the attribute states, or the <c>UnsetValue</c> of <c>[DirectProperty]</c>, as the
    /// generated code writes it for the type: <c>5</c> on a double is <c>5d</c>, <c>Red</c> on a brush is
    /// <c>Brushes.Red</c>. The check of its type (<c>AtcXamlToolkit0040</c>) looks at this text, so the two cannot
    /// differ.
    /// </summary>
    /// <param name="options">The options of the attribute.</param>
    /// <param name="type">The property type as the default value is worked out from: the short name.</param>
    /// <param name="qualifiedType">The property type as the generated code writes it.</param>
    /// <param name="xamlPlatform">The platform.</param>
    /// <returns>The text; <c>null</c> when the attribute states no default value, or states <c>null</c>.</returns>
    public static string? GetStatedDefaultValueAsWritten(
        FrameworkElementPropertyOptions options,
        string type,
        string qualifiedType,
        XamlPlatform xamlPlatform)
        => options.IsDefaultValueSet
            ? options.GetDefaultValue(type)?.TransformDefaultValueIfNeeded(type, xamlPlatform, qualifiedType)
            : null;
}