namespace Atc.XamlToolkit.Tests.Messaging;

public sealed class MessengerExtensionsTests
{
    [Fact]
    public void Register_WithOneBool_KeepsTheRecipientAlive_AndDoesNotDeliverDerivedMessages()
    {
        // Arrange - the bool in Register<BaseMessage>(recipient, true) is keepTargetAlive.
        var messenger = new Messenger();
        var (recipient, received) = RegisterWithOneBool(messenger);

        // Act
        ForceFullGarbageCollection();
        messenger.Send(new SubMessage());
        messenger.Send(new BaseMessage());

        // Assert
        Assert.True(recipient.IsAlive);
        Assert.Equal([typeof(BaseMessage)], received);
    }

    [Fact]
    public void Register_HasNoOverloadWithReceiveDerivedMessagesToo()
    {
        // RegisterDerived is the one way to receive derived messages through an IRecipient,
        // so a lone bool can only mean keepTargetAlive.
        var overloads = typeof(MessengerExtensions)
            .GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(x => x.Name == nameof(MessengerExtensions.Register))
            .Where(x => x.GetParameters().Any(p => p.Name == "receiveDerivedMessagesToo"));

        Assert.Empty(overloads);
    }

    [Fact]
    public void RegisterDerived_DeliversMessagesOfTheTypeAndOfDerivedTypes()
    {
        // Arrange
        var messenger = new Messenger();
        var recipient = new BaseRecipient();
        messenger.RegisterDerived<BaseMessage>(recipient);

        // Act
        messenger.Send(new BaseMessage());
        messenger.Send(new SubMessage());

        // Assert
        Assert.Equal([typeof(BaseMessage), typeof(SubMessage)], recipient.Received);
    }

    [Fact]
    public void RegisterDerived_WithAToken_DeliversOnlyMessagesSentWithTheToken()
    {
        // Arrange
        var messenger = new Messenger();
        var recipient = new BaseRecipient();
        messenger.RegisterDerived<BaseMessage>(recipient, token: "orders");

        // Act
        messenger.Send(new SubMessage(), token: "orders");
        messenger.Send(new SubMessage(), token: "customers");
        messenger.Send(new SubMessage());

        // Assert
        Assert.Equal([typeof(SubMessage)], recipient.Received);
    }

    [Fact]
    public void RegisterDerived_DoesNotKeepTheRecipientAlive()
    {
        // Arrange
        var messenger = new Messenger();
        var recipient = RegisterDerivedAndForget(messenger);

        // Act
        ForceFullGarbageCollection();

        // Assert
        Assert.False(recipient.IsAlive);
    }

    [Fact]
    public void UnRegister_StopsMessagesRegisteredWithRegisterDerived()
    {
        // Arrange
        var messenger = new Messenger();
        var recipient = new BaseRecipient();
        messenger.RegisterDerived<BaseMessage>(recipient);

        // Act
        messenger.UnRegister<BaseMessage>(recipient);
        messenger.Send(new SubMessage());

        // Assert
        Assert.Empty(recipient.Received);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference Recipient, List<Type> Received) RegisterWithOneBool(
        IMessenger messenger)
    {
        var recipient = new BaseRecipient();
        messenger.Register<BaseMessage>(recipient, true);
        return (new WeakReference(recipient), recipient.Received);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference RegisterDerivedAndForget(IMessenger messenger)
    {
        var recipient = new BaseRecipient();
        messenger.RegisterDerived<BaseMessage>(recipient);
        return new WeakReference(recipient);
    }

    [SuppressMessage("Major Code Smell", "S1215:\"GC.Collect\" should not be called", Justification = "Required to verify weak-reference cleanup behaviour.")]
    private static void ForceFullGarbageCollection()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    [SuppressMessage("Design", "CA1812:Avoid uninstantiated internal classes", Justification = "Sent as a message.")]
    private class BaseMessage;

    private sealed class SubMessage : BaseMessage;

    private sealed class BaseRecipient : IRecipient<BaseMessage>
    {
        public List<Type> Received { get; } = [];

        public void Receive(BaseMessage message)
            => Received.Add(message.GetType());
    }
}