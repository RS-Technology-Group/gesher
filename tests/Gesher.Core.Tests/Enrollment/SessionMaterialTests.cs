using Gesher.Core.Enrollment;

namespace Gesher.Core.Tests.Enrollment;

public sealed class SessionMaterialTests
{
    [Fact]
    public void SessionCode_AcceptsValidLength()
    {
        Assert.Equal("4829", new SessionCode("4829").ToString());
        Assert.Throws<ArgumentException>(() => new SessionCode(" "));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SessionCode("12"));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SessionCode("1234567890123"));
    }

    [Fact]
    public void TemporaryAdapterName_RequiresGesherPrefix()
    {
        Assert.Equal("Gesher-7K4Q", new TemporaryAdapterName("Gesher-7K4Q").ToString());
        Assert.Throws<ArgumentException>(() => new TemporaryAdapterName("Other-7K4Q"));
        Assert.Throws<ArgumentException>(() => new TemporaryAdapterName(" "));
        Assert.True(TemporaryAdapterName.IsTemporaryAlias("Gesher-ABCD"));
        Assert.False(TemporaryAdapterName.IsTemporaryAlias("Notebook"));
        Assert.False(TemporaryAdapterName.IsTemporaryAlias(null));
        Assert.False(TemporaryAdapterName.IsTemporaryAlias(" "));
    }
}
