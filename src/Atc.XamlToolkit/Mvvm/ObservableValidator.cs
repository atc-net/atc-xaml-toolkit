// ReSharper disable ConvertIfStatementToSwitchStatement
// ReSharper disable ForeachCanBePartlyConvertedToQueryUsingAnotherGetEnumerator
// ReSharper disable InvertIf
namespace Atc.XamlToolkit.Mvvm;

/// <summary>
/// A lightweight base class that combines <see cref="INotifyPropertyChanged"/> (via
/// <see cref="ObservableObject"/>) with <see cref="INotifyDataErrorInfo"/> validation driven by
/// <see cref="System.ComponentModel.DataAnnotations"/> attributes.
/// </summary>
/// <remarks>
/// <para>
/// Use this when you need property-change notifications and validation but do <i>not</i> want the
/// UI-state members (<c>IsEnabled</c>, <c>IsVisible</c>, <c>IsBusy</c>, <c>IsDirty</c>,
/// <c>IsSelected</c>) or the messenger integration that <see cref="ViewModelBase"/> bundles in.
/// Typical scenarios: domain entities, data-transfer objects exposed to the UI directly, or
/// non-MVVM POCOs where validation matters.
/// </para>
/// <para>
/// <see cref="ViewModelBase"/> derives from <see cref="ObservableValidator"/>, so any code that
/// already targets <see cref="ViewModelBase"/> keeps working unchanged — the validation API on
/// <see cref="ViewModelBase"/> is now provided by this class.
/// </para>
/// </remarks>
[SuppressMessage("Design", "CA1030:Use events where appropriate", Justification = "OK.")]
public abstract class ObservableValidator : ObservableObject, INotifyDataErrorInfo
{
    /// <summary>
    /// The validation metadata only depends on the type, so it is discovered once per type
    /// and shared by all its instances. The dictionaries are never modified after they are built.
    /// </summary>
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, Dictionary<string, PropertyValidationMetadata>> ValidationCaches = new();
    private static readonly Dictionary<string, PropertyValidationMetadata> NoValidationMetadata = new(StringComparer.Ordinal);

    private readonly Dictionary<string, List<string>> errors = new(StringComparer.Ordinal);
    private Dictionary<string, PropertyValidationMetadata> validationCache = NoValidationMetadata;
    private bool validationCacheBuilt;
    private bool lastReportedHasErrors;

    /// <summary>
    /// Occurs when the validation errors have changed for a property or for the entire entity.
    /// </summary>
    public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

    /// <summary>
    /// Gets a value indicating whether the entity has validation errors.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool HasErrors => errors.Count > 0;

    /// <summary>
    /// Initializes validation for the instance. Call from your constructor to opt into automatic
    /// validation.
    /// </summary>
    /// <param name="validateOnPropertyChanged">If <see langword="true"/>, validates each property automatically when it changes.</param>
    /// <param name="validateAllPropertiesOnInit">If <see langword="true"/>, validates every property immediately so <see cref="HasErrors"/> reflects the initial state.</param>
    protected void InitializeValidation(
        bool validateOnPropertyChanged = true,
        bool validateAllPropertiesOnInit = false)
    {
        EnsureValidationCacheBuilt();

        if (validateOnPropertyChanged)
        {
            PropertyChanged -= OnPropertyChangedValidation;
            PropertyChanged += OnPropertyChangedValidation;
        }

        if (validateAllPropertiesOnInit)
        {
            ValidateAllProperties();
        }
    }

    /// <summary>
    /// Gets the validation errors for a specified property or for the entire entity.
    /// </summary>
    /// <param name="propertyName">
    /// The name of the property to retrieve validation errors for;
    /// or <see langword="null"/> or <see cref="string.Empty"/>, to retrieve entity-level errors.
    /// </param>
    /// <returns>The validation errors for the property or entity.</returns>
    public System.Collections.IEnumerable GetErrors(string? propertyName)
    {
        if (string.IsNullOrEmpty(propertyName))
        {
            return errors.SelectMany(x => x.Value);
        }

        return errors.TryGetValue(propertyName, out var propertyErrors)
            ? propertyErrors
            : Enumerable.Empty<string>();
    }

    /// <summary>
    /// Validates a property value using data annotation attributes.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <param name="propertyName">The name of the property to validate.</param>
    /// <returns><see langword="true"/> if the property is valid; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// This method uses <see cref="System.ComponentModel.DataAnnotations.Validator"/> to validate
    /// the property against any data annotation attributes defined on it.
    /// If validation fails, errors are stored and the <see cref="ErrorsChanged"/> event is raised.
    /// For properties generated by source generators (e.g., ObservableProperty), this method will
    /// look for validation attributes on the backing field (camelCase field name).
    /// </remarks>
    protected bool ValidateProperty(
        object? value,
        [CallerMemberName] string? propertyName = null)
    {
        if (string.IsNullOrEmpty(propertyName))
        {
            return true;
        }

        EnsureValidationCacheBuilt();

        var validationAttributes = GetValidationAttributes(propertyName!);

        if (validationAttributes.Count == 0)
        {
            ClearErrors(propertyName!);
            return true;
        }

        var validationContext = new System.ComponentModel.DataAnnotations.ValidationContext(this)
        {
            MemberName = propertyName,
        };

        // Work out the complete new error list first and publish it in one step, so
        // listeners never see the property as valid in between and are only notified
        // when its errors actually change.
        List<string>? newErrors = null;

        foreach (var attribute in validationAttributes)
        {
            var result = attribute.GetValidationResult(value, validationContext);
            if (result != System.ComponentModel.DataAnnotations.ValidationResult.Success &&
                result is not null)
            {
                var error = result.ErrorMessage ?? "Validation error";

                newErrors ??= [];
                if (!newErrors.Contains(error, StringComparer.Ordinal))
                {
                    newErrors.Add(error);
                }
            }
        }

        if (newErrors is null)
        {
            ClearErrors(propertyName!);
            return true;
        }

        if (errors.TryGetValue(propertyName!, out var currentErrors) &&
            currentErrors.SequenceEqual(newErrors, StringComparer.Ordinal))
        {
            return false;
        }

        errors[propertyName!] = newErrors;
        OnErrorsChanged(propertyName!);

        return false;
    }

    /// <summary>
    /// Validates all properties on the instance that have data annotation attributes.
    /// </summary>
    /// <returns><see langword="true"/> if all properties are valid; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// This method iterates through all public properties and validates them using <see cref="ValidateProperty"/>.
    /// It also checks private backing fields for validation attributes (useful for source-generated properties).
    /// Uses cached metadata for optimal performance.
    /// Errors that no attribute gives (added with <see cref="AddError"/>) are cleared.
    /// <see cref="ErrorsChanged"/> is raised once for each property whose errors changed, an error that went included,
    /// so a binding to that property follows; a property whose errors stay the same raises nothing.
    /// It is then raised once with an empty name, for the object's errors as a whole.
    /// </remarks>
    protected bool ValidateAllProperties()
    {
        EnsureValidationCacheBuilt();

        // A binding asks for its property's errors again only when an event names that property: an empty name
        // means the object's own errors. So every error that goes is cleared by its name, never all at once.
        var errorsNoRuleGives = errors.Keys
            .Where(propertyName => !validationCache.ContainsKey(propertyName))
            .ToList();

        foreach (var propertyName in errorsNoRuleGives)
        {
            ClearErrors(propertyName);
        }

        var isValid = true;

        // Use cached metadata instead of reflection
        foreach (var (propertyName, metadata) in validationCache)
        {
            var value = metadata.Property.GetValue(this);
            var propertyIsValid = ValidateProperty(value, propertyName);
            isValid = isValid && propertyIsValid;
        }

        OnErrorsChanged(string.Empty);
        return isValid;
    }

    /// <summary>
    /// Adds a validation error for the specified property.
    /// </summary>
    /// <param name="propertyName">The name of the property.</param>
    /// <param name="error">The error message.</param>
    protected void AddError(
        string propertyName,
        string error)
    {
        if (!errors.ContainsKey(propertyName))
        {
            errors[propertyName] = [];
        }

        if (errors[propertyName].Contains(error, StringComparer.Ordinal))
        {
            return;
        }

        errors[propertyName].Add(error);
        OnErrorsChanged(propertyName);
    }

    /// <summary>
    /// Clears all validation errors for the specified property.
    /// </summary>
    /// <param name="propertyName">The name of the property.</param>
    protected void ClearErrors(string propertyName)
    {
        if (errors.Remove(propertyName))
        {
            OnErrorsChanged(propertyName);
        }
    }

    /// <summary>
    /// Clears all validation errors for all properties.
    /// </summary>
    /// <remarks>
    /// <see cref="ErrorsChanged"/> is raised once for each property that had errors, so a binding to that property
    /// follows, then once with an empty name, for the object's errors as a whole.
    /// </remarks>
    protected void ClearAllErrors()
    {
        if (errors.Count <= 0)
        {
            return;
        }

        // A binding asks for its property's errors again only when an event names that property.
        var propertyNames = errors.Keys.ToList();
        errors.Clear();

        foreach (var propertyName in propertyNames.Where(x => x.Length > 0))
        {
            OnErrorsChanged(propertyName);
        }

        OnErrorsChanged(string.Empty);
    }

    /// <summary>
    /// Raises the <see cref="ErrorsChanged"/> event.
    /// </summary>
    /// <param name="propertyName">The name of the property that has changed.</param>
    protected virtual void OnErrorsChanged(string propertyName)
    {
        ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(propertyName));

        // Raise PropertyChanged for HasErrors so bindings and commands can react to validation
        // state changes - only when the value actually changes.
        var hasErrors = HasErrors;
        if (hasErrors == lastReportedHasErrors)
        {
            return;
        }

        lastReportedHasErrors = hasErrors;
        RaisePropertyChanged(nameof(HasErrors));
    }

    /// <summary>
    /// Returns the set of property names that <see cref="OnPropertyChangedValidation"/> should
    /// skip. Override to exclude derived-class state-tracking properties (e.g.
    /// <see cref="ViewModelBase.IsBusy"/>) from re-validation.
    /// </summary>
    /// <param name="propertyName">The candidate property name.</param>
    /// <returns><see langword="true"/> if the property should be skipped; otherwise <see langword="false"/>.</returns>
    protected virtual bool ShouldSkipValidationOnPropertyChanged(
        string propertyName)
        => propertyName is nameof(HasErrors);

    /// <summary>
    /// Handles property changes and validates properties that have validation attributes.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="args">The property changed event arguments.</param>
    private void OnPropertyChangedValidation(
        object? sender,
        PropertyChangedEventArgs args)
    {
        if (args.PropertyName is null)
        {
            return;
        }

        if (ShouldSkipValidationOnPropertyChanged(args.PropertyName))
        {
            return;
        }

        // Use cached metadata for fast lookup
        if (validationCache.TryGetValue(args.PropertyName, out var metadata))
        {
            var value = metadata.Property.GetValue(this);
            ValidateProperty(value, args.PropertyName);
        }
    }

    /// <summary>
    /// Lazily resolves the validation cache on the first call from <see cref="ValidateProperty"/> or
    /// <see cref="InitializeValidation"/>. The cache is built once per type and shared by all
    /// instances of that type. The flag avoids repeated lookups when both
    /// <see cref="InitializeValidation"/> and inline validation (via
    /// <c>[NotifyDataErrorInfo]</c>) are used on the same instance.
    /// </summary>
    private void EnsureValidationCacheBuilt()
    {
        if (validationCacheBuilt)
        {
            return;
        }

        validationCache = ValidationCaches.GetOrAdd(GetType(), static type => BuildValidationCache(type));
        validationCacheBuilt = true;
    }

    /// <summary>
    /// Builds the validation cache by scanning all properties for validation attributes.
    /// This is done once per type to avoid repeated reflection calls.
    /// </summary>
    private static Dictionary<string, PropertyValidationMetadata> BuildValidationCache(
        Type type)
    {
        var cache = new Dictionary<string, PropertyValidationMetadata>(StringComparer.Ordinal);
        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);

        foreach (var property in properties)
        {
            if (!property.CanRead || property.GetIndexParameters().Length > 0)
            {
                continue;
            }

            var validationAttributes = GetValidationAttributesForProperty(type, property);

            if (validationAttributes.Count > 0)
            {
                cache[property.Name] = new PropertyValidationMetadata
                {
                    Property = property,
                    ValidationAttributes = validationAttributes,
                };
            }
        }

        return cache;
    }

    /// <summary>
    /// Gets validation attributes for a specific property, including backing fields.
    /// </summary>
    /// <param name="property">The property to scan for validation attributes.</param>
    /// <returns>A list of validation attributes.</returns>
    [SuppressMessage("Design", "S3011:Make sure this accessibility bypass is safe here", Justification = "Intended.")]
    private static List<System.ComponentModel.DataAnnotations.ValidationAttribute> GetValidationAttributesForProperty(
        Type type,
        PropertyInfo property)
    {
        var attributes = new List<System.ComponentModel.DataAnnotations.ValidationAttribute>();

        // Try to get attributes from the public property first
        var propertyAttributes = property
            .GetCustomAttributes(typeof(System.ComponentModel.DataAnnotations.ValidationAttribute), inherit: true)
            .OfType<System.ComponentModel.DataAnnotations.ValidationAttribute>();
        attributes.AddRange(propertyAttributes);

        // If no attributes found, try the backing field (for source-generated properties)
        if (attributes.Count == 0)
        {
            var backingFieldName = char.ToLowerInvariant(property.Name[0]) + property.Name[1..];
            var backingField = type.GetField(backingFieldName, BindingFlags.NonPublic | BindingFlags.Instance);

            if (backingField is not null)
            {
                var fieldAttributes = backingField
                    .GetCustomAttributes(typeof(System.ComponentModel.DataAnnotations.ValidationAttribute), inherit: true)
                    .OfType<System.ComponentModel.DataAnnotations.ValidationAttribute>();
                attributes.AddRange(fieldAttributes);
            }
        }

        return attributes;
    }

    /// <summary>
    /// Gets all validation attributes for a property, including those on backing fields.
    /// Uses cached metadata for optimal performance.
    /// </summary>
    /// <param name="propertyName">The name of the property.</param>
    /// <returns>A list of validation attributes.</returns>
    private List<System.ComponentModel.DataAnnotations.ValidationAttribute> GetValidationAttributes(
        string propertyName)
        => validationCache.TryGetValue(propertyName, out var metadata)
            ? metadata.ValidationAttributes
            : [];
}