using Gesher.App.Presentation;
using Gesher.Contracts.V1;

namespace Gesher.App.Tests.Presentation;

public sealed class ConversationListPresenterTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 23, 19, 0, 0, TimeSpan.Zero);

    [Fact]
    public void FindByHandle_ReturnsConversationOfThatMessage()
    {
        MessageDto[] messages =
        [
            new() { Handle = "ancs:1", DisplayName = "Synthetic A", Body = "One" },
            new() { Handle = "ancs:2", DisplayName = "Synthetic B", Body = "Two" }
        ];

        Assert.Equal("Synthetic A", ConversationListPresenter.FindByHandle(messages, "ancs:1")?.Title);
        Assert.Null(ConversationListPresenter.FindByHandle(messages, "ancs:3"));
    }

    [Fact]
    public void Build_GroupsBySender_OrdersByLatest()
    {
        MessageDto[] messages =
        [
            Msg("1", "Ada", "Ada", "hi", Now.AddMinutes(-10)),
            Msg("2", "Bob", "Bob", "yo", Now.AddMinutes(-1)),
            Msg("3", "Ada", "Ada", "later", Now.AddMinutes(-2))
        ];

        IReadOnlyList<ConversationSummary> list = ConversationListPresenter.Build(messages);

        Assert.Equal(2, list.Count);
        Assert.Equal("Bob", list[0].Title);
        Assert.Equal("yo", list[0].Preview);
        Assert.Equal("Ada", list[1].Title);
        Assert.Equal("later", list[1].Preview);
        Assert.Equal(2, list[1].MessageCount);
    }

    [Fact]
    public void Build_MarksUnknownSenders()
    {
        MessageDto[] messages =
        [
            Msg("1", "+15551212", "+15551212", "ping", Now, isGroupUnknown: false),
            Msg("2", "group", "", "hello", Now, isGroupUnknown: true)
        ];

        IReadOnlyList<ConversationSummary> list = ConversationListPresenter.Build(messages);

        Assert.Contains(list, c => c.IsUnknown && c.Title == "+15551212");
        Assert.Contains(list, c => c.IsUnknown && c.Key == "group");
    }

    [Fact]
    public void RowSubtitle_IncludesTimeAndPreview()
    {
        ConversationSummary item = new("Ada", "Ada", "hello there", Now.AddMinutes(-5), 1, false);
        string text = ConversationListPresenter.RowSubtitle(item, Now);
        Assert.Contains("5 min ago", text, StringComparison.Ordinal);
        Assert.Contains("hello there", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Thread_ReturnsChronologicalMessagesForKey()
    {
        MessageDto[] messages =
        [
            Msg("1", "Ada", "Ada", "first", Now.AddMinutes(-10)),
            Msg("2", "Bob", "Bob", "other", Now.AddMinutes(-5)),
            Msg("3", "Ada", "Ada", "second", Now.AddMinutes(-1))
        ];

        IReadOnlyList<MessageDto> thread = ConversationListPresenter.Thread(messages, "Ada");
        Assert.Equal(["first", "second"], thread.Select(m => m.Body).ToArray());
    }

    [Fact]
    public void SentAndReceivedSms_ShareThreadForFormattedNumber()
    {
        MessageDto sent = Msg("sent:123", "+15550100", "Test", "Reply", Now);
        MessageDto received = Msg("ancs:5", "+1 (555) 0100", "Test", "Hi", Now.AddMinutes(-1));
        MessageDto[] messages = [sent, received];
        var conversation = Assert.Single(ConversationListPresenter.Build(messages));
        Assert.Equal("+15550100", conversation.Key);
        Assert.Equal("Test", conversation.Title);
        Assert.EndsWith(": Reply", conversation.Preview);
        Assert.Equal([received, sent], ConversationListPresenter.Thread(messages, conversation.Key));
        Assert.True(sent.IsOutgoing);
        Assert.False(received.IsOutgoing);
    }

    private static MessageDto Msg(
        string handle,
        string sender,
        string displayName,
        string body,
        DateTimeOffset at,
        bool isGroupUnknown = false) =>
        new()
        {
            Handle = handle,
            SenderAddress = sender,
            DisplayName = displayName,
            Body = body,
            ReceivedAt = at,
            IsGroupUnknown = isGroupUnknown
        };
}
