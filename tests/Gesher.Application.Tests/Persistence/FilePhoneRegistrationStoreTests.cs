using Gesher.Application.Persistence;
using Gesher.Core.Devices;

namespace Gesher.Application.Tests.Persistence;

public sealed class FilePhoneRegistrationStoreTests
{
    [Fact]
    public async Task SaveLoadClear_RoundTripsWithoutRehashing()
    {
        string path = Path.Combine(Path.GetTempPath(), $"gesher-reg-{Guid.NewGuid():N}.json");
        try
        {
            FilePhoneRegistrationStore store = new(path);
            DeviceId deviceId = DeviceId.FromBondKey("bond-key");
            await store.SaveAsync(new PhoneRegistration(deviceId, "iPhone"), CancellationToken.None);

            PhoneRegistration? loaded = await store.LoadAsync(CancellationToken.None);
            Assert.NotNull(loaded);
            Assert.Equal(deviceId, loaded.DeviceId);
            Assert.Equal("iPhone", loaded.DisplayName);

            await store.ClearAsync(CancellationToken.None);
            Assert.Null(await store.LoadAsync(CancellationToken.None));
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
