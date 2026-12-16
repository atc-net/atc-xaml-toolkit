namespace Atc.XamlToolkit.Tests.Messaging;

public sealed class MessengerTests
{
    [Fact]
    [SuppressMessage("Major Code Smell", "S1215:\"GC.Collect\" should not be called", Justification = "Required to verify weak-reference cleanup behaviour.")]
    [SuppressMessage("Usage", "xUnit1051:Calls to methods which accept CancellationToken should use TestContext.Current.CancellationToken", Justification = "Test does not need cancellation.")]
    public Task RequestCleanup_PrunesDeadRecipients_OnSubsequentCalls_WhenNoSynchronizationContext()
        => Task.Run(() =>
        {
            // Run on a worker thread so SynchronizationContext.Current is null
            // when the Messenger is constructed (the previously broken branch).
            SynchronizationContext.SetSynchronizationContext(null);

            var messenger = new Messenger();
            GetCapturedSynchronizationContext(messenger)
                .Should()
                .BeNull("the test must exercise the no-context branch of RequestCleanup");

            // Arrange: register a recipient and let it become eligible for collection.
            // A NoInlining helper guarantees the local is off the stack frame
            // before we trigger GC (Release/tiered JIT can elide locals otherwise).
            RegisterAndAbandonRecipient<int>(messenger);
            ForceFullGarbageCollection();

            GetStrictRecipientsCount<int>(messenger)
                .Should()
                .Be(1, "the dead WeakAction is still listed until Cleanup runs");

            // Act 1: first cleanup runs synchronously and must reset the flag.
            messenger.RequestCleanup();

            // Assert 1: cleanup ran — dead entry pruned and flag cleared so the
            // next RequestCleanup is allowed to dispatch again.
            GetStrictRecipientsCount<int>(messenger)
                .Should()
                .Be(0, "Cleanup should have removed the dead recipient");
            IsCleanupPending(messenger)
                .Should()
                .BeFalse("Cleanup resets the flag on its way out so future requests can fire");

            // Arrange 2: register another short-lived recipient to create a new dead entry.
            RegisterAndAbandonRecipient<int>(messenger);
            ForceFullGarbageCollection();

            // Act 2: second cleanup. With the bug, this is a no-op because the flag is stuck.
            messenger.RequestCleanup();

            // Assert 2: the second cleanup actually ran and pruned the new dead entry.
            GetStrictRecipientsCount<int>(messenger)
                .Should()
                .Be(0, "RequestCleanup must dispatch a fresh cleanup after a prior synchronous run");
            IsCleanupPending(messenger)
                .Should()
                .BeFalse();
        });

    /// <summary>
    /// Without a context the cleanup runs inline. Run on every registration it would scan every recipient each
    /// time, so registering N recipients would cost O(N²).
    /// </summary>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Fact]
    [SuppressMessage("Major Code Smell", "S1215:\"GC.Collect\" should not be called", Justification = "Required to verify weak-reference cleanup behaviour.")]
    [SuppressMessage("Usage", "xUnit1051:Calls to methods which accept CancellationToken should use TestContext.Current.CancellationToken", Justification = "Test does not need cancellation.")]
    public Task Register_WithoutASynchronizationContext_CleansUpOnlyEvery64Changes()
        => Task.Run(() =>
        {
            SynchronizationContext.SetSynchronizationContext(null);

            var messenger = new Messenger();
            var recipients = new List<object>();

            // The first change: a recipient that is collected.
            RegisterAndAbandonRecipient<int>(messenger);
            ForceFullGarbageCollection();

            // Changes 2 to 63 leave the dead recipient listed.
            RegisterLiveRecipients<int>(messenger, recipients, count: 62);

            GetStrictRecipientsCount<int>(messenger)
                .Should()
                .Be(63, "a registration does not scan the recipients");

            // The 64th change runs the cleanup.
            RegisterLiveRecipients<int>(messenger, recipients, count: 1);

            GetStrictRecipientsCount<int>(messenger)
                .Should()
                .Be(63, "the cleanup removed the dead recipient and kept the 63 live ones");

            GC.KeepAlive(recipients);
        });

    /// <summary>
    /// The changes between two inline cleanups grow with the recipients the last cleanup kept, so each scan is
    /// spread over as many changes as it has recipients to scan.
    /// </summary>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Fact]
    [SuppressMessage("Major Code Smell", "S1215:\"GC.Collect\" should not be called", Justification = "Required to verify weak-reference cleanup behaviour.")]
    [SuppressMessage("Usage", "xUnit1051:Calls to methods which accept CancellationToken should use TestContext.Current.CancellationToken", Justification = "Test does not need cancellation.")]
    public Task Register_WithoutASynchronizationContext_CleansUpAfterAsManyChangesAsTheLastCleanupKept()
        => Task.Run(() =>
        {
            SynchronizationContext.SetSynchronizationContext(null);

            var messenger = new Messenger();
            var recipients = new List<object>();

            RegisterLiveRecipients<int>(messenger, recipients, count: 200);
            messenger.Cleanup();

            RegisterAndAbandonRecipient<int>(messenger);
            ForceFullGarbageCollection();
            RegisterLiveRecipients<int>(messenger, recipients, count: 198);

            GetStrictRecipientsCount<int>(messenger)
                .Should()
                .Be(399, "199 changes are fewer than the 200 recipients the last cleanup kept");

            RegisterLiveRecipients<int>(messenger, recipients, count: 1);

            GetStrictRecipientsCount<int>(messenger)
                .Should()
                .Be(399, "the 200th change ran the cleanup, which removed the dead recipient");

            GC.KeepAlive(recipients);
        });

    /// <summary>
    /// Without a context an unregistered recipient stays listed until the next cleanup; it gets no message meanwhile.
    /// </summary>
    /// <param name="keepTargetAlive">Whether the messenger holds the target of the recipient's action strongly.</param>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [SuppressMessage("Usage", "xUnit1051:Calls to methods which accept CancellationToken should use TestContext.Current.CancellationToken", Justification = "Test does not need cancellation.")]
    public Task UnRegister_WithoutASynchronizationContext_TheRecipientGetsNoMessageBeforeTheCleanup(
        bool keepTargetAlive)
        => Task.Run(() =>
        {
            SynchronizationContext.SetSynchronizationContext(null);

            var messenger = new Messenger();
            var recipient = new object();
            var received = 0;

            messenger.Register<int>(recipient, _ => received++, keepTargetAlive);
            messenger.UnRegister<int>(recipient);

            GetStrictRecipientsCount<int>(messenger)
                .Should()
                .Be(1, "the cleanup has not run yet");

            messenger.Send(1);

            received
                .Should()
                .Be(0);

            GC.KeepAlive(recipient);
        });

    [Fact]
    public void Reset_AndDefault_ProduceASingleSharedInstance()
    {
        Messenger.Reset();

        var first = Messenger.Default;
        var second = Messenger.Default;

        second.Should().BeSameAs(first);

        Messenger.Reset();

        var third = Messenger.Default;
        third.Should().NotBeSameAs(first);
    }

    [Fact]
    public void Send_DoesNotDoubleFire_WhenMultipleSubclassListenerTypesRegistered()
    {
        // Regression: SendToTargetOrType used to call SendToList unconditionally
        // inside the foreach over subclass-listener types, reusing the previous
        // iteration's list when the current iteration's type did not match.
        // That caused the matching handler to fire once per registered type.
        var messenger = new Messenger();
        var derivedReceiver = new object();
        var unrelatedReceiver = new object();

        var derivedHits = 0;
        messenger.Register<DerivedMessage>(
            derivedReceiver,
            receiveDerivedMessagesToo: true,
            _ => derivedHits++);

        // A second subclass-listener type forces the bug path: the loop sees
        // two keys, only one matches, and the unconditional dispatch used to
        // re-send the matched list a second time.
        messenger.Register<UnrelatedMessage>(
            unrelatedReceiver,
            receiveDerivedMessagesToo: true,
            _ => { });

        messenger.Send(new DerivedMessage());

        derivedHits
            .Should()
            .Be(1, "subclass-listener handlers must fire exactly once per Send");
    }

    [Fact]
    public void Send_DispatchesToBothSubclassAndStrictListeners()
    {
        var messenger = new Messenger();
        var subclassReceiver = new object();
        var strictReceiver = new object();

        var subclassHits = 0;
        var strictHits = 0;

        messenger.Register<DerivedMessage>(
            subclassReceiver,
            receiveDerivedMessagesToo: true,
            _ => subclassHits++);

        messenger.Register<DerivedMessage>(
            strictReceiver,
            _ => strictHits++);

        messenger.Send(new DerivedMessage());

        subclassHits.Should().Be(1);
        strictHits.Should().Be(1);
    }

    [Fact]
    [SuppressMessage("Major Code Smell", "S1215:\"GC.Collect\" should not be called", Justification = "Required to verify weak-reference cleanup behaviour.")]
    public void Cleanup_RemovesDeadRecipients_AndDropsEmptyTypeKeys()
    {
        var messenger = new Messenger();

        RegisterAndAbandonRecipient<int>(messenger);
        ForceFullGarbageCollection();

        var typeMap = GetStrictTypeMap(messenger);
        typeMap.Contains(typeof(int))
            .Should()
            .BeTrue("the type bucket exists until Cleanup runs");

        messenger.Cleanup();

        typeMap.Contains(typeof(int))
            .Should()
            .BeFalse("Cleanup must drop type keys whose recipient list is empty");
    }

    [Fact]
    public void IRecipient_Register_DispatchesMessageToRecipientReceive()
    {
        var messenger = new Messenger();
        var recipient = new RecordingRecipient();

        messenger.Register(recipient, keepTargetAlive: true);
        messenger.Send(new DerivedMessage());

        recipient.ReceivedMessages.Should().HaveCount(1);
    }

    [Fact]
    public void IRecipient_Register_WithToken_FiltersByToken()
    {
        var messenger = new Messenger();
        var alpha = new RecordingRecipient();
        var beta = new RecordingRecipient();
        var tokenA = new object();
        var tokenB = new object();

        messenger.Register(alpha, tokenA, keepTargetAlive: true);
        messenger.Register(beta, tokenB, keepTargetAlive: true);

        messenger.Send(new DerivedMessage(), tokenA);

        alpha.ReceivedMessages.Should().HaveCount(1);
        beta.ReceivedMessages.Should().BeEmpty();
    }

    [Fact]
    public void IRecipient_UnRegister_StopsFurtherDelivery()
    {
        var messenger = new Messenger();
        var recipient = new RecordingRecipient();

        messenger.Register(recipient, keepTargetAlive: true);
        messenger.Send(new DerivedMessage());
        messenger.UnRegister(recipient);
        messenger.Send(new DerivedMessage());

        recipient.ReceivedMessages.Should().HaveCount(1, "the second send must not reach the unregistered recipient");
    }

    [Fact]
    public void Send_DispatchesToAllRegisteredHandlersForMessageType()
    {
        var messenger = new Messenger();
        var receiverA = new object();
        var receiverB = new object();
        var receiverC = new object();
        var hitsA = 0;
        var hitsB = 0;
        var hitsC = 0;

        messenger.Register<DerivedMessage>(receiverA, _ => hitsA++);
        messenger.Register<DerivedMessage>(receiverB, _ => hitsB++);
        messenger.Register<DerivedMessage>(receiverC, _ => hitsC++);

        messenger.Send(new DerivedMessage());

        (hitsA, hitsB, hitsC).Should().Be((1, 1, 1));
    }

    [Fact]
    public void UnRegister_TargetingOneRecipient_LeavesOtherSubscriptionsIntact()
    {
        var messenger = new Messenger();
        var alpha = new object();
        var beta = new object();
        var alphaHits = 0;
        var betaHits = 0;

        messenger.Register<DerivedMessage>(alpha, _ => alphaHits++);
        messenger.Register<DerivedMessage>(beta, _ => betaHits++);

        messenger.UnRegister<DerivedMessage>(alpha);
        messenger.Send(new DerivedMessage());

        alphaHits.Should().Be(0, "unregistered recipient must not receive further messages");
        betaHits.Should().Be(1, "other recipients must remain subscribed");
    }

    [Fact]
    public void Send_WithToken_FiltersByToken_ForActionBasedRegistrations()
    {
        // Mirrors IRecipient_Register_WithToken_FiltersByToken but for the
        // Action<T>-based registration path.
        var messenger = new Messenger();
        var receiver = new object();
        var tokenA = new object();
        var tokenB = new object();
        var hitsA = 0;
        var hitsB = 0;

        messenger.Register<DerivedMessage>(receiver, tokenA, _ => hitsA++);
        messenger.Register<DerivedMessage>(receiver, tokenB, _ => hitsB++);

        messenger.Send(new DerivedMessage(), tokenA);

        hitsA.Should().Be(1);
        hitsB.Should().Be(0, "send is scoped to tokenA — tokenB subscribers must not fire");
    }

    [Fact]
    [SuppressMessage("Major Code Smell", "S1215:\"GC.Collect\" should not be called", Justification = "Required to verify weak-reference cleanup behaviour.")]
    public void Send_DoesNotInvokeHandler_ForGarbageCollectedRecipient()
    {
        var messenger = new Messenger();
        var hits = 0;

        // Local helper keeps the recipient out of the calling stack frame so
        // GC can collect it once the helper returns.
        RegisterShortLivedHandler(messenger, () => hits++);
        ForceFullGarbageCollection();

        messenger.Send(new DerivedMessage());

        hits.Should().Be(0, "the registered recipient was collected — its handler must not fire");
    }

    [Fact]
    public void Send_DoesNotInvokeNewlyRegisteredRecipient_DuringSameDispatch()
    {
        // The dispatch path snapshots the recipient list before iterating, so a
        // recipient that registers itself from inside another recipient's
        // handler must NOT be invoked for the in-flight message — only for
        // subsequent sends.
        var messenger = new Messenger();
        var earlyHits = 0;
        var lateHits = 0;
        var earlyReceiver = new object();
        var lateReceiver = new object();

        messenger.Register<DerivedMessage>(
            earlyReceiver,
            _ =>
            {
                earlyHits++;

                // Register a second recipient mid-dispatch.
                if (earlyHits == 1)
                {
                    messenger.Register<DerivedMessage>(lateReceiver, _ => lateHits++);
                }
            });

        messenger.Send(new DerivedMessage());

        earlyHits.Should().Be(1, "the existing recipient fires once");
        lateHits.Should().Be(0, "the recipient registered mid-dispatch must not receive the in-flight message");

        messenger.Send(new DerivedMessage());

        earlyHits.Should().Be(2);
        lateHits.Should().Be(1, "a recipient registered mid-dispatch becomes active for subsequent sends");
    }

    [Fact]
    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "Test thread captures any exception so the assertion can fail the test.")]
    [SuppressMessage("Usage", "xUnit1051:Calls to methods which accept CancellationToken should use TestContext.Current.CancellationToken", Justification = "Cancellation here is the test's internal time budget, not test-framework cancellation.")]
    public async Task Send_AndRegister_OnDifferentThreads_DoNotCorruptInternalState()
    {
        // Stress-test: spin one thread spamming Register while another spams
        // Send. Neither should throw, and the messenger's internal dictionaries
        // must remain consistent. The pre-fix `.Keys` enumeration in
        // SendToTargetOrType could throw InvalidOperationException under this
        // workload — the test pins the post-fix behaviour.
        var messenger = new Messenger();
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(250));
        var registerErrors = new System.Collections.Concurrent.ConcurrentBag<Exception>();
        var sendErrors = new System.Collections.Concurrent.ConcurrentBag<Exception>();

        var registerTask = Task.Run(() =>
        {
            try
            {
                while (!cts.IsCancellationRequested)
                {
                    var recipient = new object();
                    messenger.Register<DerivedMessage>(recipient, _ => { });
                    messenger.Register<UnrelatedMessage>(
                        recipient,
                        receiveDerivedMessagesToo: true,
                        _ => { });
                }
            }
            catch (Exception ex)
            {
                registerErrors.Add(ex);
            }
        });

        var sendTask = Task.Run(() =>
        {
            try
            {
                while (!cts.IsCancellationRequested)
                {
                    messenger.Send(new DerivedMessage());
                }
            }
            catch (Exception ex)
            {
                sendErrors.Add(ex);
            }
        });

        await Task.WhenAll(registerTask, sendTask);

        registerErrors.Should().BeEmpty("Register must not throw under concurrent Send");
        sendErrors.Should().BeEmpty("Send must not throw under concurrent Register");
    }

    [Fact]
    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "Test thread captures any exception so the assertion can fail the test.")]
    [SuppressMessage("Usage", "xUnit1051:Calls to methods which accept CancellationToken should use TestContext.Current.CancellationToken", Justification = "Cancellation here is the test's internal time budget, not test-framework cancellation.")]
    [SuppressMessage("Reliability", "AsyncFixer02:Long-running or blocking operations inside an async method", Justification = "Synchronous test setup; the work below is genuinely async via Task.Run.")]
    public async Task Send_AndUnRegister_OnDifferentThreads_DoNotCorruptInternalState()
    {
        // Mirror of the register/send race: ensure UnRegister can run
        // concurrently with Send without throwing.
        var messenger = new Messenger();
        var recipients = new List<object>(32);

        for (var i = 0; i < 32; i++)
        {
            recipients.Add(new object());
        }

        foreach (var recipient in recipients)
        {
            messenger.Register<DerivedMessage>(recipient, _ => { });
        }

        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(250));
        var unregisterErrors = new System.Collections.Concurrent.ConcurrentBag<Exception>();
        var sendErrors = new System.Collections.Concurrent.ConcurrentBag<Exception>();

        var unregisterTask = Task.Run(() =>
        {
            try
            {
                var index = 0;

                while (!cts.IsCancellationRequested)
                {
                    var recipient = recipients[index % recipients.Count];
                    messenger.UnRegister<DerivedMessage>(recipient);
                    messenger.Register<DerivedMessage>(recipient, _ => { });
                    index++;
                }
            }
            catch (Exception ex)
            {
                unregisterErrors.Add(ex);
            }
        });

        var sendTask = Task.Run(() =>
        {
            try
            {
                while (!cts.IsCancellationRequested)
                {
                    messenger.Send(new DerivedMessage());
                }
            }
            catch (Exception ex)
            {
                sendErrors.Add(ex);
            }
        });

        await Task.WhenAll(unregisterTask, sendTask);

        unregisterErrors.Should().BeEmpty("UnRegister must not throw under concurrent Send");
        sendErrors.Should().BeEmpty("Send must not throw under concurrent UnRegister");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void RegisterShortLivedHandler(
        Messenger messenger,
        Action onMessage)
    {
        var recipient = new object();
        messenger.Register<DerivedMessage>(recipient, _ => onMessage());

        // recipient leaves scope — eligible for GC.
    }

    [Fact]
    public void Send_DoesNotRequestCleanup_WhenAllRecipientsAreAlive()
    {
        var context = new RecordingSynchronizationContext();
        var messenger = CreateMessengerOn(context);
        var recipient = new object();

        messenger.Register<DerivedMessage>(recipient, _ => { });
        context.RunPosted();

        for (var i = 0; i < 10; i++)
        {
            messenger.Send(new DerivedMessage());
        }

        context.PostCount
            .Should()
            .Be(1, "only Register asks for a cleanup; sending to live recipients leaves nothing to clean up");

        GC.KeepAlive(recipient);
    }

    [Fact]
    [SuppressMessage("Major Code Smell", "S1215:\"GC.Collect\" should not be called", Justification = "Required to verify weak-reference cleanup behaviour.")]
    public void Send_RequestsCleanup_WhenItMeetsADeadRecipient()
    {
        var context = new RecordingSynchronizationContext();
        var messenger = CreateMessengerOn(context);

        RegisterAndAbandonRecipient<DerivedMessage>(messenger);
        context.RunPosted();
        ForceFullGarbageCollection();

        messenger.Send(new DerivedMessage());

        context.PostCount
            .Should()
            .Be(2, "a dead recipient found while sending must still lead to a cleanup");
    }

    [Fact]
    [SuppressMessage("Major Code Smell", "S1215:\"GC.Collect\" should not be called", Justification = "Required to verify weak-reference cleanup behaviour.")]
    public void RequestCleanup_CleansUpInline_WhenThePostedCleanupNeverRuns()
    {
        // The context accepts the posted cleanup but never runs it - as a
        // dispatcher that has stopped pumping does.
        var context = new RecordingSynchronizationContext();
        var messenger = CreateMessengerOn(context);

        RegisterAndAbandonRecipient<int>(messenger);
        ForceFullGarbageCollection();

        for (var i = 0; i < 100; i++)
        {
            messenger.RequestCleanup();
        }

        var typeMap = GetStrictTypeMap(messenger);
        typeMap.Contains(typeof(int))
            .Should()
            .BeFalse("dead recipients must still be removed when the posted cleanup is never run");
    }

    [Fact]
    [SuppressMessage("Major Code Smell", "S1215:\"GC.Collect\" should not be called", Justification = "Required to verify weak-reference cleanup behaviour.")]
    public void RequestCleanup_CleansUpInline_OnlyAfter64IgnoredRequests()
    {
        // Registering requests a cleanup, which is posted; later requests are ignored while it is pending.
        var context = new RecordingSynchronizationContext();
        var messenger = CreateMessengerOn(context);

        RegisterAndAbandonRecipient<int>(messenger);
        ForceFullGarbageCollection();
        var typeMap = GetStrictTypeMap(messenger);

        for (var i = 0; i < 63; i++)
        {
            messenger.RequestCleanup();
        }

        typeMap.Contains(typeof(int))
            .Should()
            .BeTrue("63 ignored requests are not enough to give up on the posted cleanup");

        messenger.RequestCleanup();

        typeMap.Contains(typeof(int))
            .Should()
            .BeFalse("the 64th ignored request runs the cleanup on the calling thread");
    }

    [Fact]
    public void Register_DoesNotThrow_WhenTheContextRejectsThePostedCleanup()
    {
        var messenger = CreateMessengerOn(new RejectingSynchronizationContext());
        var recipient = new object();
        var hits = 0;

        var exception = Record.Exception(() => messenger.Register<DerivedMessage>(recipient, _ => hits++, keepTargetAlive: true));
        messenger.Send(new DerivedMessage());

        exception.Should().BeNull();
        hits.Should().Be(1);
    }

    private sealed class RejectingSynchronizationContext : SynchronizationContext
    {
        public override void Post(
            SendOrPostCallback d,
            object? state)
            => throw new InvalidOperationException("The context has shut down.");
    }

    private static Messenger CreateMessengerOn(SynchronizationContext context)
    {
        // The messenger posts its cleanups to the context it was created on.
        var original = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(context);

        try
        {
            return new Messenger();
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(original);
        }
    }

    private sealed class RecordingSynchronizationContext : SynchronizationContext
    {
        private readonly List<(SendOrPostCallback Callback, object? State)> posted = [];

        public int PostCount { get; private set; }

        public override void Post(
            SendOrPostCallback d,
            object? state)
        {
            PostCount++;
            posted.Add((d, state));
        }

        public void RunPosted()
        {
            var callbacks = posted.ToList();
            posted.Clear();

            foreach (var (callback, state) in callbacks)
            {
                callback(state);
            }
        }
    }

    private sealed class DerivedMessage;

    private sealed class UnrelatedMessage;

    private sealed class RecordingRecipient : IRecipient<DerivedMessage>
    {
        public List<DerivedMessage> ReceivedMessages { get; } = [];

        public void Receive(DerivedMessage message)
        {
            ReceivedMessages.Add(message);
        }
    }

    [Fact]
    public void Register_WithAClosure_StillReceives_AfterAGarbageCollection_WhileTheRecipientLives()
    {
        // Arrange
        var messenger = new Messenger();
        var recipient = new object();
        var received = new List<int>();
        RegisterAClosure(messenger, recipient, received, offset: 1);
        ForceFullGarbageCollection();

        // Act
        messenger.Send(new GenericMessage<int>(10));

        // Assert
        received.Should().Equal(11);
        GC.KeepAlive(recipient);
    }

    [Fact]
    public void Register_WithAClosureThatCapturesTheRecipient_LetsTheRecipientGo()
    {
        // Arrange
        var messenger = new Messenger();
        var recipient = RegisterAClosureThatCapturesItsRecipient(messenger);

        // Act
        ForceFullGarbageCollection();

        // Assert
        recipient.IsAlive.Should().BeFalse("the registration must not keep its recipient alive");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void RegisterAClosure(
        Messenger messenger,
        object recipient,
        List<int> received,
        int offset)
        => messenger.Register<GenericMessage<int>>(recipient, message => received.Add(message.Content + offset));

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference RegisterAClosureThatCapturesItsRecipient(
        Messenger messenger)
    {
        var recipient = new List<int>();
        var offset = 1;
        messenger.Register<GenericMessage<int>>(recipient, message => recipient.Add(message.Content + offset));
        return new WeakReference(recipient);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void RegisterAndAbandonRecipient<TMessage>(
        Messenger messenger)
    {
        var recipient = new object();
        messenger.Register<TMessage>(recipient, _ => { });

        // recipient leaves scope when this helper returns — the JIT cannot
        // keep it alive past the method boundary.
    }

    private static void RegisterLiveRecipients<TMessage>(
        Messenger messenger,
        List<object> recipients,
        int count)
    {
        for (var i = 0; i < count; i++)
        {
            var recipient = new object();
            recipients.Add(recipient);
            messenger.Register<TMessage>(recipient, _ => { });
        }
    }

    [SuppressMessage("Major Code Smell", "S1215:\"GC.Collect\" should not be called", Justification = "Required to verify weak-reference cleanup behaviour.")]
    private static void ForceFullGarbageCollection()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    private static SynchronizationContext? GetCapturedSynchronizationContext(
        Messenger messenger)
        => (SynchronizationContext?)GetPrivateField(messenger, "context");

    [Fact]
    public void Send_AfterRegisteringAnotherRecipient_ReachesBoth()
    {
        // Arrange
        var messenger = CreateMessengerOn(null);
        var first = 0;
        var second = 0;
        var firstRecipient = new object();
        var secondRecipient = new object();
        messenger.Register<int>(firstRecipient, _ => first++, keepTargetAlive: true);
        messenger.Send(1);

        // Act
        messenger.Register<int>(secondRecipient, _ => second++, keepTargetAlive: true);
        messenger.Send(2);

        // Assert
        Assert.Equal(2, first);
        Assert.Equal(1, second);
    }

    [Fact]
    public void Send_AfterUnregisteringARecipient_DoesNotReachIt()
    {
        // Arrange
        var messenger = CreateMessengerOn(null);
        var kept = 0;
        var removed = 0;
        var keptRecipient = new object();
        var removedRecipient = new object();
        messenger.Register<int>(keptRecipient, _ => kept++, keepTargetAlive: true);
        messenger.Register<int>(removedRecipient, _ => removed++, keepTargetAlive: true);
        messenger.Send(1);

        // Act
        messenger.UnRegister<int>(removedRecipient);
        messenger.Send(2);

        // Assert
        Assert.Equal(2, kept);
        Assert.Equal(1, removed);
    }

    [Fact]
    public void Send_AfterARecipientOfABaseTypeRegistersLater_ReachesIt()
    {
        // Arrange
        var messenger = CreateMessengerOn(null);
        var received = 0;
        var recipient = new object();
        messenger.Send("first");

        // Act
        messenger.Register<object>(recipient, receiveDerivedMessagesToo: true, _ => received++, keepTargetAlive: true);
        messenger.Send("second");

        // Assert
        Assert.Equal(1, received);
    }

    [Fact]
    public void Send_AfterTheLastRecipientOfABaseTypeWasCleanedUp_DoesNotReachAnyone()
    {
        // Arrange
        var messenger = CreateMessengerOn(null);
        var received = 0;
        var recipient = new object();
        messenger.Register<object>(recipient, receiveDerivedMessagesToo: true, _ => received++, keepTargetAlive: true);
        messenger.Send("first");
        messenger.UnRegister<object>(recipient);
        messenger.Cleanup();

        // Act
        messenger.Send("second");

        // Assert
        Assert.Equal(1, received);
    }

    [Fact]
    public void Send_WhenNothingChanged_AllocatesNothingForTheRecipients()
    {
        // Arrange
        var messenger = CreateMessengerOn(null);
        var recipients = new List<object>();

        for (var i = 0; i < 100; i++)
        {
            var recipient = new object();
            recipients.Add(recipient);
            messenger.Register<int>(recipient, DoNothing, keepTargetAlive: true);
        }

        messenger.Register<object>(new object(), receiveDerivedMessagesToo: true, DoNothingWithAnObject, keepTargetAlive: true);
        messenger.Send(1);

        // Act
        var before = GC.GetAllocatedBytesForCurrentThread();

        for (var i = 0; i < 100; i++)
        {
            messenger.Send(1);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        // Assert: each recipient call allocates a little of its own (about 24 bytes), which is not what this
        // checks. Copying the recipients on each send would add about 2 KB on top of that.
        Assert.True(allocated <= 100 * 101 * 32, $"Sending allocated {allocated} bytes.");
        GC.KeepAlive(recipients);
    }

    private static void DoNothing(int message)
    {
        // Nothing: a static method for a recipient.
    }

    private static void DoNothingWithAnObject(object message)
    {
        // Nothing: a static method for a recipient.
    }

    private static bool IsCleanupPending(Messenger messenger)
        => (int)GetPrivateField(messenger, "cleanupPending")! != 0;

    private static int GetStrictRecipientsCount<TMessage>(Messenger messenger)
    {
        var dict = GetStrictTypeMap(messenger);
        return dict.Contains(typeof(TMessage))
            ? (int)dict[typeof(TMessage)]!.GetType().GetProperty("Count")!.GetValue(dict[typeof(TMessage)])!
            : 0;
    }

    /// <summary>
    /// The recipient lists of the strict registrations by message type.
    /// </summary>
    private static System.Collections.IDictionary GetStrictTypeMap(
        Messenger messenger)
    {
        var table = GetPrivateField(messenger, "recipientsStrictAction")!;
        return (System.Collections.IDictionary)table.GetType().GetProperty("Lists")!.GetValue(table)!;
    }

    private static object? GetPrivateField(
        object instance,
        string fieldName)
    {
        var field = instance.GetType().GetField(
            fieldName,
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        field.Should().NotBeNull($"private field '{fieldName}' should exist on {instance.GetType().Name}");
        return field!.GetValue(instance);
    }
}