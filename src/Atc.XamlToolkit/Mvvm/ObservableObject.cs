namespace Atc.XamlToolkit.Mvvm;

/// <summary>
/// A base class for objects of which the properties must be observable.
/// </summary>
/// <seealso cref="INotifyPropertyChanged" />
public abstract class ObservableObject : IObservableObject
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(Type Type, string PropertyName), bool> VerifiedPropertyNames = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="ObservableObject"/> class. An instance that implements
    /// <see cref="ICultureChangeListener"/> is registered with <see cref="CultureChange"/>, held weakly.
    /// </summary>
    [SuppressMessage("Major Code Smell", "S3060:\"is\" should not be used with \"this\"", Justification = "OK - every derived class that is a listener registers here, once.")]
    protected ObservableObject()
    {
        if (this is ICultureChangeListener listener)
        {
            CultureChange.Register(listener);
        }
    }

    /// <summary>
    /// Occurs when a property value changes.
    /// </summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <inheritdoc />
    public void RaisePropertyChanged(
        [CallerMemberName] string? propertyName = null)
    {
        var handler = PropertyChanged;
        if (handler is null)
        {
            return;
        }

        VerifyPropertyName(propertyName);
        handler(this, PropertyChangedEventArgsCache.Get(propertyName));
    }

    /// <inheritdoc />
    public void RaisePropertyChanged<T>(Expression<Func<T>> propertyExpression)
    {
        var handler = PropertyChanged;
        if (handler is null)
        {
            return;
        }

        var propertyName = GetPropertyName(propertyExpression);
        if (!string.IsNullOrEmpty(propertyName))
        {
            RaisePropertyChanged(propertyName);
        }
    }

    /// <inheritdoc />
    public void VerifyPropertyName(string? propertyName)
    {
        if (string.IsNullOrEmpty(propertyName))
        {
            return;
        }

        // The reflection lookup only runs the first time a name is raised for a type;
        // property changes are a hot path.
        var key = (GetType(), propertyName);
        if (VerifiedPropertyNames.ContainsKey(key))
        {
            return;
        }

        if (!HasProperty(key.Item1, propertyName))
        {
            // A type descriptor can list names of one instance only: such a name is not remembered for the type.
            if (HasDescriptorProperty(propertyName))
            {
                return;
            }

            throw new ArgumentException("Property not found", propertyName);
        }

        VerifiedPropertyNames.TryAdd(key, value: true);
    }

    private bool HasDescriptorProperty(string propertyName)
    {
        foreach (PropertyDescriptor descriptor in TypeDescriptor.GetProperties(this))
        {
            if (string.Equals(descriptor.Name, propertyName, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasProperty(
        Type type,
        string propertyName)
    {
        // "Item[]" is the conventional name for indexer change notifications.
        var name = propertyName.EndsWith("[]", StringComparison.Ordinal)
            ? propertyName[..^2]
            : propertyName;

        for (var current = type; current is not null && current != typeof(object); current = current.BaseType)
        {
            foreach (var property in current.GetTypeInfo().DeclaredProperties)
            {
                if (string.Equals(property.Name, name, StringComparison.Ordinal))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Gets the name of the property.
    /// </summary>
    /// <typeparam name="T">The type of the property.</typeparam>
    /// <param name="propertyExpression">The property expression.</param>
    /// <returns>The name of the property.</returns>
    protected static string GetPropertyName<T>(
        Expression<Func<T>> propertyExpression)
    {
        ArgumentNullException.ThrowIfNull(propertyExpression);

        if (propertyExpression.Body is not MemberExpression body)
        {
            throw new ArgumentException("Invalid argument", nameof(propertyExpression));
        }

        if (body.Member is not PropertyInfo property)
        {
            throw new ArgumentException("Argument is not a property", nameof(propertyExpression));
        }

        return property.Name;
    }

    /// <summary>
    /// Called when property changed.
    /// </summary>
    /// <param name="propertyName">Name of the property.</param>
    [SuppressMessage("Major Code Smell", "S4144:Methods should not have identical implementations", Justification = "OK.")]
    protected void OnPropertyChanged(
        [CallerMemberName] string? propertyName = null)
    {
        var handler = PropertyChanged;
        if (handler is null)
        {
            return;
        }

        VerifyPropertyName(propertyName);
        handler(this, PropertyChangedEventArgsCache.Get(propertyName));
    }

    /// <summary>
    /// Raises <see cref="PropertyChanged"/> with event arguments the caller keeps, such as a static field,
    /// so a raise looks up and allocates nothing. The name is not checked.
    /// </summary>
    /// <param name="e">The event arguments.</param>
    protected void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        PropertyChanged?.Invoke(this, e);
    }

    protected bool Set<T>(
        Expression<Func<T>> propertyExpression,
        ref T field,
        T newValue)
    {
        if (EqualityComparer<T>.Default.Equals(field, newValue))
        {
            return false;
        }

        field = newValue;
        RaisePropertyChanged(propertyExpression);
        return true;
    }

    protected bool Set<T>(
        string? propertyName,
        ref T field,
        T newValue)
    {
        if (EqualityComparer<T>.Default.Equals(field, newValue))
        {
            return false;
        }

        field = newValue;
        RaisePropertyChanged(propertyName);
        return true;
    }

    protected bool Set<T>(
        ref T field,
        T newValue,
        [CallerMemberName] string? propertyName = null)
        => Set(propertyName, ref field, newValue);
}