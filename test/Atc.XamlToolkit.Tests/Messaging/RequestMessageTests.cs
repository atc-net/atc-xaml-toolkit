namespace Atc.XamlToolkit.Tests.Messaging;

/// <summary>
/// A request message asks a question over the messenger: one recipient replies, and the sender gets the answer.
/// </summary>
public sealed class RequestMessageTests
{
    private readonly Messenger messenger = new();
    private readonly object recipient = new();
    private readonly object otherRecipient = new();

    [Fact]
    public void Request_OfAMessageOfItsOwnType_ReachesTheRecipientOfThatType_AndConvertsToTheAnswer()
    {
        // Arrange
        messenger.Register<CurrentUserRequest>(recipient, m => m.Reply("Ada"), keepTargetAlive: true);

        // Act
        string user = messenger.Request(new CurrentUserRequest());

        // Assert
        user.Should().Be("Ada");
    }

    [Fact]
    public void Request_ReturnsTheMessage_WithTheAnswer()
    {
        // Arrange
        messenger.Register<CurrentUserRequest>(recipient, m => m.Reply("Ada"), keepTargetAlive: true);

        // Act
        var request = messenger.Request(new CurrentUserRequest());

        // Assert
        request.HasReceivedResponse.Should().BeTrue();
        request.Response.Should().Be("Ada");
    }

    [Fact]
    public void Request_WithAToken_IsAnsweredByTheRecipientOfThatToken()
    {
        // Arrange
        messenger.Register<CurrentUserRequest>(recipient, "first", m => m.Reply("Ada"), keepTargetAlive: true);
        messenger.Register<CurrentUserRequest>(otherRecipient, "second", m => m.Reply("Grace"), keepTargetAlive: true);

        // Act
        string user = messenger.Request(new CurrentUserRequest(), "second");

        // Assert
        user.Should().Be("Grace");
    }

    [Fact]
    public void Request_ToARecipientOfDerivedMessages_IsAnswered()
    {
        // Arrange
        messenger.Register<RequestMessage<string>>(recipient, receiveDerivedMessagesToo: true, m => m.Reply("Linus"), keepTargetAlive: true);

        // Act
        string user = messenger.Request(new CurrentUserRequest());

        // Assert
        user.Should().Be("Linus");
    }

    [Fact]
    public void Request_NobodyReplies_ThrowsAnExceptionThatNamesTheMessage()
    {
        // Act
        var act = () => messenger.Request(new CurrentUserRequest());

        // Assert
        act.Should().Throw<InvalidOperationException>().WithMessage("No recipient replied to the CurrentUserRequest.*");
    }

    [Fact]
    public void Request_NobodyReplies_NamesAGenericMessageWithItsTypeArguments()
    {
        // Act
        var act = () => messenger.Request(new RequestMessage<int>());

        // Assert
        act.Should().Throw<InvalidOperationException>().WithMessage("No recipient replied to the RequestMessage<Int32>.*");
    }

    [Fact]
    public void Send_NobodyReplies_LeavesTheMessageWithoutAnAnswer()
    {
        // Arrange
        var request = new CurrentUserRequest();

        // Act
        messenger.Send(request);

        // Assert
        request.HasReceivedResponse.Should().BeFalse();
        request.Invoking(x => x.Response).Should().Throw<InvalidOperationException>().WithMessage("No recipient replied to the CurrentUserRequest.*");
    }

    [Fact]
    public void Request_TwoRecipientsReply_Throws()
    {
        // Arrange
        messenger.Register<CurrentUserRequest>(recipient, m => m.Reply("Ada"), keepTargetAlive: true);
        messenger.Register<CurrentUserRequest>(otherRecipient, m => m.Reply("Grace"), keepTargetAlive: true);

        // Act
        var act = () => messenger.Request(new CurrentUserRequest());

        // Assert
        act.Should().Throw<InvalidOperationException>().WithMessage("A recipient already replied to the CurrentUserRequest*");
    }

    [Fact]
    public void Request_ARecipientThatChecksHasReceivedResponse_LeavesTheFirstAnswer()
    {
        // Arrange
        messenger.Register<CurrentUserRequest>(recipient, m => m.Reply("Ada"), keepTargetAlive: true);
        messenger.Register<CurrentUserRequest>(
            otherRecipient,
            m =>
            {
                if (!m.HasReceivedResponse)
                {
                    m.Reply("Grace");
                }
            },
            keepTargetAlive: true);

        // Act
        string user = messenger.Request(new CurrentUserRequest());

        // Assert
        user.Should().Be("Ada");
    }

    [Fact]
    public async Task Request_OfAnAsyncMessage_AnsweredWithATask_GivesTheAnswerWhenTheTaskCompletes()
    {
        // Arrange
        var answer = new TaskCompletionSource<IReadOnlyList<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        messenger.Register<CustomerNamesRequest>(recipient, m => m.Reply(answer.Task), keepTargetAlive: true);

        // Act
        var names = AskForCustomerNamesAsync();
        var completedBeforeTheAnswer = names.IsCompleted;
        answer.SetResult(["Ada", "Grace"]);

        // Assert
        completedBeforeTheAnswer.Should().BeFalse();
        (await names).Should().Equal("Ada", "Grace");
    }

    [Fact]
    public async Task Request_OfAnAsyncMessage_AnsweredWithAValue_GivesTheValue()
    {
        // Arrange
        messenger.Register<CustomerNamesRequest>(recipient, m => m.Reply(["Linus"]), keepTargetAlive: true);

        // Act
        var names = await AskForCustomerNamesAsync();

        // Assert
        names.Should().Equal("Linus");
    }

    [Fact]
    public void Request_OfAnAsyncMessage_NobodyReplies_ThrowsBeforeAnythingIsAwaited()
    {
        // Act
        var act = () => messenger.Request(new CustomerNamesRequest());

        // Assert
        act.Should().Throw<InvalidOperationException>().WithMessage("No recipient replied to the CustomerNamesRequest.*");
    }

    [Fact]
    public async Task Reply_OfAnAsyncMessage_ASecondTime_Throws_AndKeepsTheFirstAnswer()
    {
        // Arrange
        var request = new CustomerNamesRequest();
        request.Reply(["Ada"]);

        // Act
        var act = () => request.Reply(Task.FromResult<IReadOnlyList<string>>(["Grace"]));

        // Assert
        act.Should().Throw<InvalidOperationException>().WithMessage("A recipient already replied to the CustomerNamesRequest*");
        (await request).Should().Equal("Ada");
    }

    [Fact]
    public void Reply_OfAnAsyncMessage_WithNoTask_Throws()
    {
        // Arrange
        var request = new CustomerNamesRequest();

        // Act
        var act = () => request.Reply((Task<IReadOnlyList<string>>)null!);

        // Assert
        act.Should().Throw<ArgumentNullException>();
        request.HasReceivedResponse.Should().BeFalse();
    }

    private async Task<IReadOnlyList<string>> AskForCustomerNamesAsync()
        => await messenger.Request(new CustomerNamesRequest());
}