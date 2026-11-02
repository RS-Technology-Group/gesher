using Gesher.Core.Notifications;

namespace Gesher.Core.Tests.Notifications;

public sealed class AncsCommandsTests
{
    [Fact]
    public void BuildGetNotificationAttributes_ContainsUidAndRequestedFields()
    {
        byte[] command = AncsCommands.BuildGetNotificationAttributes(0x01020304);
        Assert.Equal(AncsCommands.GetNotificationAttributes, command[0]);
        Assert.Equal(0x04, command[1]);
        Assert.Equal(0x03, command[2]);
        Assert.Equal(0x02, command[3]);
        Assert.Equal(0x01, command[4]);
        Assert.Equal(AncsCommands.AttributeDate, command[5]);
        Assert.Equal(AncsCommands.AttributeAppIdentifier, command[6]);
        Assert.Equal(AncsCommands.AttributeTitle, command[7]);
        Assert.Equal(AncsCommands.AttributeMessage, command[10]);
    }

    [Fact]
    public void BuildPerformNotificationAction_ContainsUidAndAction()
    {
        byte[] command = AncsCommands.BuildPerformNotificationAction(0x0A0B0C0D, AncsCommands.ActionIdNegative);
        Assert.Equal(AncsCommands.PerformNotificationAction, command[0]);
        Assert.Equal(0x0D, command[1]);
        Assert.Equal(0x0C, command[2]);
        Assert.Equal(0x0B, command[3]);
        Assert.Equal(0x0A, command[4]);
        Assert.Equal(AncsCommands.ActionIdNegative, command[5]);
    }
}



