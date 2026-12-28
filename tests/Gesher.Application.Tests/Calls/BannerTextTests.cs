using System.Globalization;
using Gesher.Application.Calls;
using Gesher.Application.Localization;
using Gesher.Application.Notifications;
using Gesher.Core.Calls;

namespace Gesher.Application.Tests.Calls;

[CollectionDefinition("Banner language", DisableParallelization = true)]
public sealed class BannerLanguageCollection;

[Collection("Banner language")]
public sealed class BannerTextTests
{
    [Fact]
    public void Portuguese_TranslatesCallsAndNotifications()
    {
        try
        {
            BannerText.UseCulture(CultureInfo.GetCultureInfo("pt-BR"));
            Assert.Equal("iPhone conectado", BannerText.Connected);
            Assert.Equal("iPhone desconectado", BannerText.Disconnected);
            Assert.Equal("Chamada perdida", CallBannerCopy.Body(CallPhase.Missed));
            Assert.Equal(["answer", "Atender", "reject", "Recusar"], CallBannerCopy.Actions(CallPhase.Ringing));
            Assert.Equal("Ana (2 novas)", AppNotificationCoalescer.FormatLatest(2, "App", "Ana", "Oi").Summary);
        }
        finally
        {
            BannerText.UseCulture(CultureInfo.GetCultureInfo("en"));
        }

        Assert.Equal("Missed call", CallBannerCopy.Body(CallPhase.Missed));
    }
}
