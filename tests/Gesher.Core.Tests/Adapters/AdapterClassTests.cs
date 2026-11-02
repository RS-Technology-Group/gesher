using Gesher.Core.Adapters;

namespace Gesher.Core.Tests.Adapters;

public sealed class AdapterClassTests
{
    [Fact]
    public void RecommendedComputerLaptop_IsComputer()
    {
        AdapterClass adapterClass = new(AdapterClass.RecommendedComputerLaptop);
        Assert.True(adapterClass.IsComputer);
        Assert.Equal(1, adapterClass.MajorDeviceClass);
    }

    [Fact]
    public void UncategorizedServiceBits_IsNotComputer()
    {
        AdapterClass adapterClass = new(0x7c0000);
        Assert.False(adapterClass.IsComputer);
        Assert.Equal(0, adapterClass.MajorDeviceClass);
    }
}
