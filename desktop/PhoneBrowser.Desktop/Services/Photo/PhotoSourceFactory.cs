using Microsoft.Extensions.DependencyInjection;
using PhoneBrowser.Desktop.Models;

namespace PhoneBrowser.Desktop.Services.Photo;

public class PhotoSourceFactory
{
    private readonly IServiceProvider provider;

    public PhotoSourceFactory(IServiceProvider serviceProvider)
    {
        provider = serviceProvider;
    }

    public IPhotoSourceService Create(ConnectionMode mode) => mode switch
    {
        ConnectionMode.Wireless => provider.GetRequiredService<HttpPhotoSourceService>(),
        ConnectionMode.Usb => provider.GetRequiredService<MtpPhotoSourceService>(),
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, null)
    };
}

