namespace Atc.XamlToolkit.Tests.Mvvm;

public sealed class ObservableValidatorTests
{
    [Fact]
    public void HasErrors_IsFalse_BeforeAnyValidation()
    {
        var sut = new TestPersonValidator();
        sut.HasErrors.Should().BeFalse();
    }

    [Fact]
    public void ValidateAllProperties_FlagsRequiredField_WhenInitialised()
    {
        var sut = new TestPersonValidator();
        sut.RunValidateAllProperties()
            .Should().BeFalse("an empty FirstName must fail [Required] validation");

        sut.HasErrors.Should().BeTrue();
        sut.GetErrors(nameof(TestPersonValidator.FirstName)).Cast<string>()
            .Should().Contain("First name is required");
    }

    [Fact]
    public void PropertyChange_TriggersValidation_WhenAutoValidateIsOn()
    {
        var sut = new TestPersonValidator(validateOnPropertyChanged: true);

        // Setting an invalid value should produce an error.
        sut.FirstName = "A"; // < 2 chars
        sut.GetErrors(nameof(TestPersonValidator.FirstName)).Cast<string>()
            .Should().Contain(e => e.Contains("at least 2 characters", StringComparison.Ordinal));

        // Setting a valid value should clear it.
        sut.FirstName = "Alice";
        sut.GetErrors(nameof(TestPersonValidator.FirstName)).Cast<string>()
            .Should().BeEmpty();
    }

    [Fact]
    public void ErrorsChanged_FiresWith_PropertyName_OnAddAndClear()
    {
        var sut = new TestPersonValidator(validateOnPropertyChanged: true);
        var notifications = new List<string?>();
        sut.ErrorsChanged += (_, e) => notifications.Add(e.PropertyName);

        sut.FirstName = "A";    // invalid → ErrorsChanged(FirstName)
        sut.FirstName = "Alice"; // valid → ErrorsChanged(FirstName) again to clear

        notifications.Should().Contain(nameof(TestPersonValidator.FirstName));
        notifications.Where(n => n == nameof(TestPersonValidator.FirstName))
            .Should().HaveCountGreaterThanOrEqualTo(2);
    }

    [Fact]
    public void HasErrors_RaisesPropertyChanged_WhenErrorStateFlips()
    {
        var sut = new TestPersonValidator(validateOnPropertyChanged: true);
        var hasErrorsRaises = 0;
        sut.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(sut.HasErrors))
            {
                hasErrorsRaises++;
            }
        };

        sut.FirstName = "A";    // gains errors
        sut.FirstName = "Alice"; // clears errors

        hasErrorsRaises.Should().BeGreaterThanOrEqualTo(2);
    }

    [Fact]
    public void ObservableValidator_DoesNotRequire_ViewModelBase_OrMessenger()
    {
        // Smoke test — proves the class can stand alone without ViewModelBase's UI-state baggage.
        var sut = new TestPersonValidator();
        sut.Should().BeAssignableTo<ObservableValidator>();
        sut.Should().NotBeAssignableTo<ViewModelBase>();
    }

    [Fact]
    public void ValidateAllProperties_DiscoversValidationAttributes_OnPrivateBackingField()
    {
        // Source-generated [ObservableProperty] places validation attributes on
        // the camelCase private backing field. ObservableValidator's metadata
        // builder must look there when nothing is on the public property.
        var sut = new TestSourceGeneratedStyleValidator();

        sut.RunValidateAllProperties().Should().BeFalse(
            "validation attributes on the camelCase backing field must be discovered");

        sut.HasErrors.Should().BeTrue();
        sut.GetErrors(nameof(TestSourceGeneratedStyleValidator.FirstName)).Cast<string>()
            .Should().Contain(e => e.Contains("required", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ValidateProperty_DiscoversValidationAttributes_OnPrivateBackingField()
    {
        // Same shape as above but exercising the per-property path that
        // [NotifyDataErrorInfo]-generated setters take at runtime.
        var sut = new TestSourceGeneratedStyleValidator();

        sut.SetFirstName("A"); // < 2 chars

        sut.HasErrors.Should().BeTrue();
        sut.GetErrors(nameof(TestSourceGeneratedStyleValidator.FirstName)).Cast<string>()
            .Should().Contain(e => e.Contains("at least 2 characters", StringComparison.Ordinal));
    }

    [Fact]
    public void ValidateProperty_BuildsValidationCacheLazily_WithoutInitializeValidationCall()
    {
        // Pin the lazy-init contract: callers using [NotifyDataErrorInfo]
        // — which emits inline ValidateProperty(...) calls in the setter —
        // must not need to invoke InitializeValidation() to opt in.
        // The cache builds itself on first ValidateProperty invocation.
        var sut = new TestLazyValidator();

        sut.SetFirstNameDirect("A"); // invalid (< 2 chars)

        sut.HasErrors.Should().BeTrue();
        sut.GetErrors(nameof(TestLazyValidator.FirstName)).Cast<string>()
            .Should().Contain(e => e.Contains("at least 2 characters", StringComparison.Ordinal));
    }

    [Fact]
    public void Revalidation_DoesNotReportHasErrorsFalse_WhileThePropertyStaysInvalid()
    {
        var sut = new TestPersonValidator(validateOnPropertyChanged: true);
        var reportedHasErrors = new List<bool>();
        sut.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ObservableValidator.HasErrors))
            {
                reportedHasErrors.Add(sut.HasErrors);
            }
        };

        sut.FirstName = "A"; // invalid: too short
        sut.FirstName = "B"; // still invalid, same error
        sut.FirstName = "C"; // still invalid, same error

        reportedHasErrors
            .Should()
            .Equal([true], "HasErrors flipped once and never went back to false");
    }

    [Fact]
    public void HasErrors_IsReportedOnEveryTransition_ThroughEveryWayOfValidating()
    {
        var sut = new TestPersonValidator();
        var reportedHasErrors = new List<bool>();
        sut.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ObservableValidator.HasErrors))
            {
                reportedHasErrors.Add(sut.HasErrors);
            }
        };

        sut.RunValidateAllProperties();          // empty name: invalid
        sut.RunValidateAllProperties();          // still invalid: no report
        sut.FirstName = "Alice";
        sut.RunValidateAllProperties();          // valid again
        sut.RunValidateFirstName(string.Empty);  // invalid through ValidateProperty
        sut.RunClearAllErrors();                 // cleared
        sut.RunClearAllErrors();                 // already clear: no report

        reportedHasErrors
            .Should()
            .Equal([true, false, true, false], "HasErrors is reported each time it changes, and only then");
    }

    [Fact]
    public void Validation_RaisesErrorsChangedOnce_PerChangeOfAPropertysErrors()
    {
        var sut = new TestPersonValidator(validateOnPropertyChanged: true);
        sut.FirstName = "Alice";
        var notifications = new List<string?>();
        sut.ErrorsChanged += (_, e) => notifications.Add(e.PropertyName);

        sut.FirstName = string.Empty; // two errors at once: required + minimum length
        sut.FirstName = string.Empty; // unchanged value: no property change, no validation
        sut.RunValidateFirstName(string.Empty); // same errors again
        sut.FirstName = "Alice"; // valid again

        notifications
            .Should()
            .Equal([nameof(TestPersonValidator.FirstName), nameof(TestPersonValidator.FirstName)], "once when the errors appeared and once when they were cleared");
    }

    /// <summary>
    /// A binding listens for its own property's name: an empty name means the object's own (entity-level) errors,
    /// so WPF, WinUI and Avalonia keep showing a property's errors that go without an event naming it.
    /// </summary>
    [Fact]
    public void ClearAllErrors_RaisesErrorsChanged_ForEveryPropertyThatHadErrors()
    {
        var sut = new TestPersonValidator();
        sut.RunValidateAllProperties();
        sut.RunAddError("Email", "Email is taken");
        var notifications = new List<string?>();
        sut.ErrorsChanged += (_, e) => notifications.Add(e.PropertyName);

        sut.RunClearAllErrors();

        notifications.Should().Contain([nameof(TestPersonValidator.FirstName), "Email"]);
        sut.HasErrors.Should().BeFalse();
    }

    [Fact]
    public void ValidateAllProperties_RaisesErrorsChanged_ForAPropertyWhoseErrorsWent()
    {
        var sut = new TestPersonValidator();
        sut.RunValidateAllProperties();
        sut.FirstName = "Alice"; // no validation on property change here
        var notifications = new List<string?>();
        sut.ErrorsChanged += (_, e) => notifications.Add(e.PropertyName);

        sut.RunValidateAllProperties().Should().BeTrue();

        notifications.Should().Contain(nameof(TestPersonValidator.FirstName));
        sut.GetErrors(nameof(TestPersonValidator.FirstName)).Cast<string>().Should().BeEmpty();
    }

    [Fact]
    public void ValidateAllProperties_RaisesErrorsChanged_ForAnErrorNoRuleGives_WhenItDropsIt()
    {
        var sut = new TestPersonValidator();
        sut.FirstName = "Alice";
        sut.RunAddError("Email", "Email is taken");
        var notifications = new List<string?>();
        sut.ErrorsChanged += (_, e) => notifications.Add(e.PropertyName);

        sut.RunValidateAllProperties().Should().BeTrue();

        notifications.Should().Contain("Email");
        sut.GetErrors("Email").Cast<string>().Should().BeEmpty();
        sut.HasErrors.Should().BeFalse();
    }

    [Fact]
    public void ValidateAllProperties_RaisesNothingForAProperty_WhoseErrorsStayTheSame()
    {
        var sut = new TestPersonValidator();
        sut.RunValidateAllProperties();
        var notifications = new List<string?>();
        sut.ErrorsChanged += (_, e) => notifications.Add(e.PropertyName);

        sut.RunValidateAllProperties().Should().BeFalse();

        notifications.Should().NotContain(nameof(TestPersonValidator.FirstName));
        sut.GetErrors(nameof(TestPersonValidator.FirstName)).Cast<string>()
            .Should().Equal("First name is required", "First name must be at least 2 characters");
    }

    [Fact]
    public void ValidationMetadata_IsDiscoveredOncePerType_NotOncePerInstance()
    {
        // Reading a property's attributes through reflection constructs the attribute,
        // so the number of constructions equals the number of reflection scans.
        var before = CountingRequiredAttribute.InstanceCount;

        var first = new TestCountingValidator();
        var second = new TestCountingValidator();
        var third = new TestCountingValidator();

        (CountingRequiredAttribute.InstanceCount - before)
            .Should()
            .BeLessThanOrEqualTo(1, "the scan result must be shared by all instances of the type");

        // The shared metadata still validates each instance on its own.
        first.Name = "set";
        first.RunValidateAllProperties().Should().BeTrue();
        second.RunValidateAllProperties().Should().BeFalse();
        third.RunValidateAllProperties().Should().BeFalse();
    }

    private sealed class TestCountingValidator : ObservableValidator
    {
        public TestCountingValidator()
        {
            InitializeValidation(validateOnPropertyChanged: false);
        }

        [CountingRequired]
        public string Name { get; set; } = string.Empty;

        public bool RunValidateAllProperties()
            => ValidateAllProperties();
    }

    [AttributeUsage(AttributeTargets.Property)]
    private sealed class CountingRequiredAttribute : ValidationAttribute
    {
        private static int instanceCount;

        [SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed", Justification = "Called when the attribute is read through reflection.")]
        public CountingRequiredAttribute()
            => Interlocked.Increment(ref instanceCount);

        public static int InstanceCount => Volatile.Read(ref instanceCount);

        public override bool IsValid(object? value)
            => value is string { Length: > 0 };
    }

    private sealed class TestLazyValidator : ObservableValidator
    {
        private string firstName = string.Empty;

        [Required(ErrorMessage = "First name is required")]
        [MinLength(2, ErrorMessage = "First name must be at least 2 characters")]
        public string FirstName => firstName;

        public void SetFirstNameDirect(string value)
        {
            firstName = value;
            ValidateProperty(value, nameof(FirstName));
        }
    }

    [SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed", Justification = "Test type — validation attributes are discovered via reflection on the private camelCase backing field.")]
    private sealed class TestSourceGeneratedStyleValidator : ObservableValidator
    {
        /// <summary>
        /// Validation attributes intentionally on the camelCase private field
        /// — this mirrors what the [ObservableProperty] generator emits.
        /// </summary>
        [Required(ErrorMessage = "First name is required")]
        [MinLength(2, ErrorMessage = "First name must be at least 2 characters")]
        private string firstName = string.Empty;

        public string FirstName
        {
            get => firstName;
            set
            {
                if (firstName == value)
                {
                    return;
                }

                firstName = value;
                RaisePropertyChanged();
            }
        }

        public void SetFirstName(string value)
        {
            FirstName = value;
            ValidateProperty(value, nameof(FirstName));
        }

        public bool RunValidateAllProperties()
            => ValidateAllProperties();
    }

    private sealed class TestPersonValidator : ObservableValidator
    {
        private string firstName = string.Empty;

        public TestPersonValidator(bool validateOnPropertyChanged = false)
        {
            InitializeValidation(validateOnPropertyChanged);
        }

        [Required(ErrorMessage = "First name is required")]
        [MinLength(2, ErrorMessage = "First name must be at least 2 characters")]
        public string FirstName
        {
            get => firstName;
            set
            {
                if (firstName == value)
                {
                    return;
                }

                firstName = value;
                RaisePropertyChanged();
            }
        }

        public bool RunValidateAllProperties()
            => ValidateAllProperties();

        public void RunValidateFirstName(string value)
            => ValidateProperty(value, nameof(FirstName));

        public void RunClearAllErrors()
            => ClearAllErrors();

        public void RunAddError(
            string propertyName,
            string error)
            => AddError(propertyName, error);
    }
}