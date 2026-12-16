namespace Atc.XamlToolkit.Tests.Mvvm;

[Collection(nameof(DefaultMessengerGroup))]
public sealed class ViewModelBaseMessengerTests
{
    [Fact]
    public void MessengerInstance_DefaultReplacedAfterTheViewModelWasCreated_IsTheNewDefault()
        => WithDefaultMessenger(new Messenger(), replacement =>
        {
            // Arrange
            var sut = new MessengerViewModel();

            // Act
            Messenger.OverrideDefault(replacement);

            // Assert
            Assert.Same(replacement, sut.CurrentMessenger);
        });

    [Fact]
    public void MessengerInstance_DefaultReplacedAfterTheViewModelUsedIt_KeepsTheMessengerItUsed()
        => WithDefaultMessenger(new Messenger(), replacement =>
        {
            // Arrange
            var sut = new MessengerViewModel();
            var used = sut.CurrentMessenger;

            // Act
            Messenger.OverrideDefault(replacement);

            // Assert
            Assert.Same(used, sut.CurrentMessenger);
            Assert.NotSame(replacement, sut.CurrentMessenger);
        });

    [Fact]
    public void Cleanup_DefaultReplacedAfterRegistering_UnregistersFromTheMessengerRegisteredWith()
        => WithDefaultMessenger(new Messenger(), replacement =>
        {
            // Arrange
            var sut = new MessengerViewModel();
            var registeredWith = sut.CurrentMessenger;
            sut.ListenForNotifications();
            Messenger.OverrideDefault(replacement);

            // Act
            sut.Cleanup();
            registeredWith.Send(new NotificationMessage("After cleanup"));

            // Assert
            Assert.Equal(0, sut.NotificationCount);
        });

    [Fact]
    public void MessengerInstance_GivenToTheConstructor_IsKeptWhenTheDefaultIsReplaced()
        => WithDefaultMessenger(new Messenger(), replacement =>
        {
            // Arrange
            var given = new Messenger();
            var sut = new MessengerViewModel(given);

            // Act
            Messenger.OverrideDefault(replacement);

            // Assert
            Assert.Same(given, sut.CurrentMessenger);
        });

    [Fact]
    public void MessengerInstance_NullGivenToTheConstructor_IsTheDefault()
        => WithDefaultMessenger(new Messenger(), replacement =>
        {
            // Arrange
            Messenger.OverrideDefault(replacement);

            // Act
            var sut = new MessengerViewModel(messenger: null);

            // Assert
            Assert.Same(replacement, sut.CurrentMessenger);
        });

    /// <summary>
    /// Puts the default back as it was, so the other tests see the messenger they expect.
    /// </summary>
    private static void WithDefaultMessenger(
        Messenger replacement,
        Action<Messenger> test)
    {
        var original = Messenger.Default;

        try
        {
            test(replacement);
        }
        finally
        {
            Messenger.OverrideDefault(original);
        }
    }

    private sealed class MessengerViewModel : ViewModelBase
    {
        public MessengerViewModel()
        {
        }

        public MessengerViewModel(IMessenger? messenger)
            : base(messenger)
        {
        }

        public IMessenger CurrentMessenger => MessengerInstance;

        public int NotificationCount { get; private set; }

        public void ListenForNotifications()
            => MessengerInstance.Register<NotificationMessage>(this, _ => NotificationCount++);
    }
}