namespace PhoneBrowser.Desktop.Services.Mtp;

using MediaDevices;
using Microsoft.Extensions.Logging;
using PhoneBrowser.Desktop.Errors;
using PhoneBrowser.Desktop.Extensions;
using System.Runtime.InteropServices;

public class MtpConnection
{
    private readonly ILogger<MtpConnection> logger;

    public bool IsConnected => device != null;
    private readonly SemaphoreSlim gate = new(1, 1);
    private MediaDevice? device;

    public MtpConnection(ILogger<MtpConnection> logger)
    {
        this.logger = logger;
    }

    public static bool IsMtpException(Exception ex) => ex switch
    {
        MediaDeviceException => true,
        COMException => true,

        AggregateException aggregate =>
            aggregate.Flatten()
                .InnerExceptions
                .Any(IsMtpException),

        _ => false
    };

    public async Task<Result<string, UsbConnectionError>> TryConnectAsync(CancellationToken ct)
    {
        await gate.WaitAsync(ct);
        try
        {
            return await Task.Run(() => TryConnect(), ct);
        }
        catch (Exception ex) when (IsMtpException(ex))
        {
            logger.LogWarning(ex, "MTP device query failed");
            DropDevice();
            return Result<string, UsbConnectionError>.Fail(UsbConnectionError.Unknown);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task DisconnectAsync()
    {
        await gate.WaitAsync();
        try
        {
            DropDevice();
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<T> RunAsync<T>(Func<MediaDevice, T> action, CancellationToken ct)
    {
        await gate.WaitAsync(ct);
        try
        {
            var current = device ?? throw new InvalidOperationException("No MTP device connected.");

            return await Task.Run(() => action(current), ct);
        }
        finally
        {
            gate.Release();
        }
    }

    private Result<string, UsbConnectionError> TryConnect()
    {
        var deviceManager = MediaDeviceManager.Instance;

        var devices = deviceManager.GetDevices()?.ToList() ?? [];

        if (device != null)
        {
            var stillPlugged = devices.Any(d => d.DeviceId == device.DeviceId);
            devices.ForEach(d => d.Dispose());

            if (stillPlugged)
                return Result<string, UsbConnectionError>.Ok(GetDisplayName(device));

            logger.LogInformation("MTP device {DeviceName} is no longer plugged in", GetDisplayName(device));
            DropDevice();
            return Result<string, UsbConnectionError>.Fail(UsbConnectionError.NotDetected);
        }

        var candidate = devices.FirstOrDefault();
        devices.Skip(1).ToList().ForEach(d => d.Dispose());

        if (candidate == null)
            return Result<string, UsbConnectionError>.Fail(UsbConnectionError.NotDetected);

        try
        {
            candidate.Connect();

            var hasStorage = candidate.GetRootDirectory().EnumerateDirectories().Any();

            if (!hasStorage)
            {
                candidate.Dispose();
                return Result<string, UsbConnectionError>.Fail(UsbConnectionError.NoAccess);
            }
        }
        catch
        {
            candidate.Dispose(); 
            throw;
        }

        device = candidate;
        logger.LogInformation("Connected to MTP device {DeviceName}", GetDisplayName(candidate));
        return Result<string, UsbConnectionError>.Ok(GetDisplayName(candidate));
    }

    private void DropDevice()
    {
        try
        {
            device?.Dispose();
        }
        catch (COMException ex)
        {
            logger.LogDebug(ex, "Failed to dispose MTP device, it was probably unplugged");
        }
        finally
        {
            device = null;
        }
    }

    private static string GetDisplayName(MediaDevice d)
    {
        var manufacturer = string.IsNullOrWhiteSpace(d.Manufacturer) ? "" : d.Manufacturer.ToUpperFirst();
        var friendlyName = string.IsNullOrWhiteSpace(d.FriendlyName) ? "" : d.FriendlyName;

        return $"{manufacturer} {friendlyName}".Trim();
    }   
}