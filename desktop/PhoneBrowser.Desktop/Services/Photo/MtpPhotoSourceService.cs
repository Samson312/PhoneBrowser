namespace PhoneBrowser.Desktop.Services.Photo;

using MediaDevices;
using Microsoft.Extensions.Logging;
using PhoneBrowser.Desktop.Errors;
using PhoneBrowser.Desktop.Models;
using PhoneBrowser.Desktop.Services.Mtp;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;

internal class MtpPhotoSourceService : IPhotoSourceService
{
    private const int ThumbnailPixelWidth = 320;

    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".heic", ".heif", ".webp", ".gif", ".bmp", ".dng"
    };

    private readonly MtpConnection mtpConnection;
    private readonly ILogger<MtpPhotoSourceService> logger;

    public MtpPhotoSourceService(
        MtpConnection mtpConnection,
        ILogger<MtpPhotoSourceService> logger)
    {
        this.mtpConnection = mtpConnection;
        this.logger = logger;
    }

    public async Task<Result<IReadOnlyList<PhotoItem>, PhotoSourceError>> GetPhotosAsync(CancellationToken ct)
    {
        if (!mtpConnection.IsConnected)
            return Result<IReadOnlyList<PhotoItem>, PhotoSourceError>.Fail(PhotoSourceError.Unreachable);

        try
        {
            var photos = await mtpConnection.RunAsync(ScanPhotos, ct);

            if (photos == null)
                return Result<IReadOnlyList<PhotoItem>, PhotoSourceError>.Fail(PhotoSourceError.Unreachable);

            return Result<IReadOnlyList<PhotoItem>, PhotoSourceError>.Ok(photos);
        }
        catch (Exception ex) when (MtpConnection.IsMtpException(ex))
        {
            logger.LogWarning(ex, "Failed to list photos over MTP");
            return Result<IReadOnlyList<PhotoItem>, PhotoSourceError>.Fail(PhotoSourceError.Unreachable);
        }
    }

    public async Task<BitmapImage?> GetThumbnailAsync(string photoId)
    {
        if (!mtpConnection.IsConnected) return null;

        try
        {
            return await mtpConnection.RunAsync(device =>
            {
                var thumbnail = TryReadThumbnail(device, photoId);
                return thumbnail;
            }, CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "Thumbnail failed for photo {PhotoId}", photoId);
            return null;
        }
    }

    public async Task<Result<Stream, PhotoSourceError>> GetFullPhotoAsync(string photoId, CancellationToken ct)
    {
        if (!mtpConnection.IsConnected)
            return Result<Stream, PhotoSourceError>.Fail(PhotoSourceError.Unreachable);

        try
        {
            var stream = await mtpConnection.RunAsync<MemoryStream?>(device =>
            {
                if (!device.FileExists(photoId)) return null;

                var buffer = new MemoryStream();
                device.DownloadFile(photoId, buffer);
                buffer.Position = 0;
                return buffer;
            }, ct);

            if (stream == null)
            {
                logger.LogWarning("Photo {PhotoId} not found on the MTP device", photoId);
                return Result<Stream, PhotoSourceError>.Fail(PhotoSourceError.NotFound);
            }

            return Result<Stream, PhotoSourceError>.Ok(stream);
        }

        catch (Exception ex) when (MtpConnection.IsMtpException(ex))
        {
            logger.LogWarning(ex, "MTP device lost while downloading photo {PhotoId}", photoId);
            return Result<Stream, PhotoSourceError>.Fail(PhotoSourceError.Unreachable);
        }
    }

    private BitmapImage? TryReadThumbnail(MediaDevice device, string photoId)
    {
        var file = device.GetFileInfo(photoId);

        using var source = file.OpenThumbnail();
        if (source == null) return null;

        using var buffer = new MemoryStream();
        source.CopyTo(buffer);
        if (buffer.Length == 0) return null;

        buffer.Position = 0;
        return DecodeBitmap(buffer);
    }

    private static BitmapImage DecodeBitmap(Stream stream)
    {
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.DecodePixelWidth = ThumbnailPixelWidth; 
        bitmap.StreamSource = stream;
        bitmap.EndInit();
        bitmap.Freeze(); 
        return bitmap;
    }

    private List<PhotoItem>? ScanPhotos(MediaDevice device)
    {
        var storages = device.GetRootDirectory().EnumerateDirectories().ToList();

        if (storages.Count == 0) return null;

        var photos = new List<PhotoItem>();

        foreach (var storage in storages)
            CollectPhotos(storage, photos);

        logger.LogInformation("Found {Count} photos over MTP", photos.Count);
        return photos;
    }

    private static void CollectPhotos(MediaDirectoryInfo directory, List<PhotoItem> result)
    {
        var files = directory.EnumerateFiles().ToList();

        if (files.Any(f => f.Name == ".nomedia")) return;

        foreach (var file in files)
        {
            if (ImageExtensions.Contains(Path.GetExtension(file.Name)))
                result.Add(ToPhotoItem(file));
        }

        foreach (var subDirectory in directory.EnumerateDirectories())
        {
            if (IsSkippedDirectory(subDirectory)) continue;

            CollectPhotos(subDirectory, result);
        }
    }

    private static bool IsSkippedDirectory(MediaDirectoryInfo directory)
    {
        if (directory.Name.StartsWith('.')) return true;

        var path = directory.FullName.TrimEnd('\\');
        return path.EndsWith(@"\Android\data", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(@"\Android\obb", StringComparison.OrdinalIgnoreCase);
    }

    private static PhotoItem ToPhotoItem(MediaFileInfo file)
    {
        DateTime? created = file.CreationTime;
        DateTime? modified = file.LastWriteTime;
        var date = created ?? modified ?? DateTime.MinValue;

        return new PhotoItem(file.FullName, file.Name, date.ToUniversalTime(), (long)file.Length);
    }
}