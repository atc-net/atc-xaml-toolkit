namespace Atc.XamlToolkit.Tests.Mvvm;

public sealed class InteractionTests
{
    [Fact]
    public async Task HandleAsync_WithoutAHandler_ThrowsUnhandledInteractionException()
    {
        // Arrange
        var sut = new Questions();

        // Act
        var exception = await Assert.ThrowsAsync<UnhandledInteractionException>(
            () => sut.ConfirmDelete.HandleAsync("Delete?", TestContext.Current.CancellationToken));

        // Assert
        Assert.Equal("ConfirmDelete", exception.InteractionName);
        Assert.Contains("the interaction 'ConfirmDelete' (Interaction<String, Boolean>)", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public Task HandleAsync_WithoutAHandler_ReturnsAFaultedTaskInsteadOfThrowing()
    {
        // Arrange
        var sut = new Interaction<string, bool>();

        // Act
        var task = sut.HandleAsync("Delete?", TestContext.Current.CancellationToken);

        // Assert
        Assert.True(task.IsFaulted);
        return Assert.ThrowsAsync<UnhandledInteractionException>(() => task);
    }

    [Fact]
    public async Task HandleAsync_WithoutAHandler_NamesGenericTypesAsWritten()
    {
        // Arrange
        var sut = new Interaction<List<int?>, IReadOnlyDictionary<string, int>>(name: null);

        // Act
        var exception = await Assert.ThrowsAsync<UnhandledInteractionException>(
            () => sut.HandleAsync([], TestContext.Current.CancellationToken));

        // Assert
        Assert.Null(exception.InteractionName);
        Assert.Contains(
            "the Interaction<List<Nullable<Int32>>, IReadOnlyDictionary<String, Int32>>.",
            exception.Message,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Name_OfAPropertyInitializer_IsThePropertyName()
        => Assert.Equal("ConfirmDelete", new Questions().ConfirmDelete.Name);

    [Fact]
    public void Name_OfAFieldInitializer_IsTheFieldName()
        => Assert.Equal("pickFile", new Questions().PickFile.Name);

    [Fact]
    public void Name_OfAnInteractionCreatedInAConstructor_IsNull()
        => Assert.Null(new Questions().CreatedInConstructor.Name);

    [Fact]
    public void Name_Given_IsTheNameGiven()
        => Assert.Equal("Confirm", new Interaction<string, bool>("Confirm").Name);

    [Fact]
    public async Task HandleAsync_WithAHandlerThatAnswersAtOnce_ReturnsTheAnswer()
    {
        // Arrange
        var sut = new Interaction<string, int>();
        using var registration = sut.RegisterHandler(question => question.Length);

        // Act
        var answer = await sut.HandleAsync("four", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(4, answer);
    }

    [Fact]
    public async Task HandleAsync_WithAnAsyncHandler_ReturnsTheAnswer()
    {
        // Arrange
        var sut = new Interaction<string, int>();
        using var registration = sut.RegisterHandler(async question =>
        {
            await Task.Yield();
            return question.Length;
        });

        // Act
        var answer = await sut.HandleAsync("four", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(4, answer);
    }

    [Fact]
    public async Task HandleAsync_GivesTheHandlerTheCancellationToken()
    {
        // Arrange
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        CancellationToken received = default;
        var sut = new Interaction<string, bool>();
        using var registration = sut.RegisterHandler((_, cancellationToken) =>
        {
            received = cancellationToken;
            return Task.FromResult(true);
        });

        // Act
        await sut.HandleAsync("Delete?", cancellation.Token);

        // Assert
        Assert.Equal(cancellation.Token, received);
    }

    [Fact]
    public async Task HandleAsync_WithACancelledToken_IsCancelledWithoutCallingTheHandler()
    {
        // Arrange
        var called = false;
        var sut = new Interaction<string, bool>();
        using var registration = sut.RegisterHandler(_ =>
        {
            called = true;
            return true;
        });

        // Act
        var task = sut.HandleAsync("Delete?", new CancellationToken(canceled: true));

        // Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
        Assert.True(task.IsCanceled);
        Assert.False(called);
    }

    [Fact]
    public async Task HandleAsync_WhenTheHandlerCancels_IsCancelled()
    {
        // Arrange
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var sut = new Interaction<string, bool>();
        using var registration = sut.RegisterHandler(async (_, cancellationToken) =>
        {
            await cancellation.CancelAsync();
            cancellationToken.ThrowIfCancellationRequested();
            return true;
        });

        // Act
        var task = sut.HandleAsync("Delete?", cancellation.Token);

        // Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
        Assert.True(task.IsCanceled);
    }

    [Fact]
    public async Task HandleAsync_WhenTheHandlerThrows_ReturnsAFaultedTask()
    {
        // Arrange
        var sut = new Interaction<string, bool>();
        Func<string, bool> handler = _ => throw new InvalidDataException("The dialog failed.");
        using var registration = sut.RegisterHandler(handler);

        // Act
        var task = sut.HandleAsync("Delete?", TestContext.Current.CancellationToken);

        // Assert
        var exception = await Assert.ThrowsAsync<InvalidDataException>(() => task);
        Assert.Equal("The dialog failed.", exception.Message);
    }

    [Fact]
    public async Task HandleAsync_WhenTheHandlerReturnsNoTask_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new Interaction<string, bool>();
#pragma warning disable MA0022 // The test is about a handler that returns null instead of a task.
        using var registration = sut.RegisterHandler((_, _) => null!);
#pragma warning restore MA0022

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => sut.HandleAsync("Delete?", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task HandleAsync_GivesTheHandlerTheQuestion()
    {
        // Arrange
        string? received = null;
        var sut = new Interaction<string, bool>();
        using var registration = sut.RegisterHandler(question =>
        {
            received = question;
            return true;
        });

        // Act
        await sut.HandleAsync("Delete the order?", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("Delete the order?", received);
    }

    [Fact]
    public async Task HandleAsync_WithTwoHandlers_TheNewestAnswers()
    {
        // Arrange
        var sut = new Interaction<string, string>();
        using var first = sut.RegisterHandler(_ => "first");
        using var second = sut.RegisterHandler(_ => "second");

        // Act
        var answer = await sut.HandleAsync("Who?", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("second", answer);
    }

    [Fact]
    public async Task HandleAsync_AfterTheNewestRegistrationIsDisposed_TheOneBeforeAnswers()
    {
        // Arrange
        var sut = new Interaction<string, string>();
        using var first = sut.RegisterHandler(_ => "first");
        var second = sut.RegisterHandler(_ => "second");

        // Act
        second.Dispose();
        var answer = await sut.HandleAsync("Who?", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("first", answer);
    }

    [Fact]
    public async Task HandleAsync_AfterAnOlderRegistrationIsDisposed_TheNewestStillAnswers()
    {
        // Arrange: a view created again registers before the old view disposes its registration.
        var sut = new Interaction<string, string>();
        var oldView = sut.RegisterHandler(_ => "old view");
        using var newView = sut.RegisterHandler(_ => "new view");

        // Act
        oldView.Dispose();
        var answer = await sut.HandleAsync("Who?", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("new view", answer);
    }

    [Fact]
    public async Task Dispose_Twice_RemovesOnlyItsOwnRegistration()
    {
        // Arrange
        var sut = new Interaction<string, string>();
        using var first = sut.RegisterHandler(_ => "first");
        var second = sut.RegisterHandler(_ => "second");

        // Act
        second.Dispose();
        second.Dispose();
        var answer = await sut.HandleAsync("Who?", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("first", answer);
    }

    [Fact]
    public async Task Dispose_OfTheSameHandlerRegisteredTwice_RemovesOneRegistration()
    {
        // Arrange
        var sut = new Interaction<string, string>();
        Func<string, string> handler = _ => "answer";
        using var first = sut.RegisterHandler(handler);
        var second = sut.RegisterHandler(handler);

        // Act
        second.Dispose();

        // Assert
        Assert.True(sut.HasHandler);
        Assert.Equal("answer", await sut.HandleAsync("Who?", TestContext.Current.CancellationToken));
    }

    [Fact]
    public void HasHandler_FollowsTheRegistrations()
    {
        // Arrange
        var sut = new Interaction<string, bool>();
        var before = sut.HasHandler;

        // Act
        var registration = sut.RegisterHandler(_ => true);
        var registered = sut.HasHandler;
        registration.Dispose();

        // Assert
        Assert.False(before);
        Assert.True(registered);
        Assert.False(sut.HasHandler);
    }

    [Fact]
    public void RegisterHandler_WithoutAHandler_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = new Interaction<string, bool>();

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => sut.RegisterHandler((Func<string, bool>)null!));
        Assert.Throws<ArgumentNullException>(() => sut.RegisterHandler((Func<string, Task<bool>>)null!));
        Assert.Throws<ArgumentNullException>(() => sut.RegisterHandler((Func<string, CancellationToken, Task<bool>>)null!));
        Assert.False(sut.HasHandler);
    }

    [Fact]
    public async Task HandleAsync_OnTheThreadThatRegistered_RunsTheHandlerAtOnce()
    {
        // Arrange
        var context = new QueueSynchronizationContext();
        Task<bool>? task = null;

        QueueSynchronizationContext.With(context, () =>
        {
            var sut = new Interaction<string, bool>();
            using var registration = sut.RegisterHandler(_ => true);

            // Act
            task = sut.HandleAsync("Delete?", TestContext.Current.CancellationToken);
        });

        // Assert
        Assert.NotNull(task);
        Assert.True(task.IsCompletedSuccessfully);
        Assert.True(await task);
        Assert.Equal(0, context.PostCount);
    }

    [Fact]
    public async Task HandleAsync_FromAnotherThread_RunsTheHandlerOnTheContextItWasRegisteredOn()
    {
        // Arrange
        var context = new QueueSynchronizationContext();
        var handledOn = new List<int>();
        var testThread = Environment.CurrentManagedThreadId;
        Task<bool>? task = null;

        QueueSynchronizationContext.With(context, () =>
        {
            var sut = new Interaction<string, bool>();
            using var registration = sut.RegisterHandler(_ =>
            {
                handledOn.Add(Environment.CurrentManagedThreadId);
                return true;
            });

            // Act
            task = HandleOnAnotherThread(() => sut.HandleAsync("Delete?", TestContext.Current.CancellationToken));
            var handledBeforeTheContextRan = handledOn.Count;
            context.RunUntil(task);

            Assert.Equal(0, handledBeforeTheContextRan);
        });

        // Assert
        Assert.NotNull(task);
        Assert.True(await task);
        Assert.Equal(1, context.PostCount);
        Assert.Equal([testThread], handledOn);
    }

    [Fact]
    public async Task HandleAsync_FromAnotherThread_CancelledBeforeTheContextRuns_DoesNotCallTheHandler()
    {
        // Arrange
        var context = new QueueSynchronizationContext();
        using var cancellation = new CancellationTokenSource();
        var called = false;
        Task<bool>? task = null;

        QueueSynchronizationContext.With(context, () =>
        {
            var sut = new Interaction<string, bool>();
            using var registration = sut.RegisterHandler(_ =>
            {
                called = true;
                return true;
            });

            // Act
            task = HandleOnAnotherThread(() => sut.HandleAsync("Delete?", cancellation.Token));
            cancellation.Cancel();
            context.RunPending();
        });

        // Assert
        Assert.NotNull(task);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
        Assert.False(called);
    }

    [Fact]
    public async Task HandleAsync_FromAnotherThread_WithAHandlerRegisteredWithoutAContext_RunsOnTheCallingThread()
    {
        // Arrange
        int? handledOn = null;
        var sut = new Interaction<string, bool>();
        using var registration = sut.RegisterHandler(_ =>
        {
            handledOn = Environment.CurrentManagedThreadId;
            return true;
        });
        Task<bool>? task = null;

        // Act
        var callingThread = RunOnAnotherThread(() => task = sut.HandleAsync("Delete?", TestContext.Current.CancellationToken));
        var answer = await task!;

        // Assert
        Assert.True(answer);
        Assert.Equal(callingThread, handledOn);
    }

    private static Task<bool> HandleOnAnotherThread(Func<Task<bool>> handle)
    {
        Task<bool>? task = null;
        RunOnAnotherThread(() => task = handle());

        return task!;
    }

    private static int RunOnAnotherThread(Action action)
    {
        var threadId = 0;
        var thread = new Thread(() =>
        {
            threadId = Environment.CurrentManagedThreadId;
            action();
        });

        thread.Start();
        thread.Join();

        return threadId;
    }

    private sealed class Questions
    {
        private readonly Interaction<string, string?> pickFile = new();

        public Questions()
        {
            CreatedInConstructor = new Interaction<string, bool>();
        }

        public Interaction<string, bool> ConfirmDelete { get; } = new();

        public Interaction<string, bool> CreatedInConstructor { get; }

        public Interaction<string, string?> PickFile => pickFile;
    }
}