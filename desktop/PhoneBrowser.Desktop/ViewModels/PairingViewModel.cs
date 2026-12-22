namespace PhoneBrowser.Desktop.ViewModels;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using PhoneBrowser.Desktop.Errors;
using PhoneBrowser.Desktop.Models;
using PhoneBrowser.Desktop.Services.Connection;
using PhoneBrowser.Desktop.Services.Discovery;
using PhoneBrowser.Desktop.Services.Navigation;
using PhoneBrowser.Desktop.Services.Pairing;
using PhoneBrowser.Desktop.Storage;
using System;
using System.Net;
using System.Windows.Threading;

public partial class PairingViewModel : ViewModelBase
{
    // Time for other saved phones to answer (about two discovery broadcasts)
    private static readonly TimeSpan SelectionDelay = TimeSpan.FromSeconds(4);

    private static readonly TimeSpan NotFoundHintDelay = TimeSpan.FromSeconds(10);

    private readonly IUdpDiscoveryService discoveryService;
    private readonly IPairingService pairingService;
    private readonly IConnectionService connectionService;
    private readonly INavigationService navigation;
    private readonly ILocalStore store;
    private readonly ILogger<PairingViewModel> logger;
    private readonly PairedDevice pairedDevice;

    private readonly CancellationTokenSource cts = new();
    // Stored separately, because cts.Token cannot be read after cts is disposed
    private readonly CancellationToken lifetimeToken;
    private CancellationTokenSource? pairingCts;
    private readonly DispatcherTimer availabilityTimer = new() { Interval = TimeSpan.FromSeconds(1) };

    private DateTime searchStartedUtc;
    private bool isSearching;
    private bool autoConnectStarted;
    // After any manual action the app must not override the user's choice
    private bool isManualMode;

    public DeviceListViewModel DeviceList { get; }

    public IReadOnlyList<InstructionStep> Steps { get; } =
    [
        new(1, "Otwórz aplikację PhoneBrowser na telefonie."),
        new(2, "Połącz telefon i komputer z tą samą siecią Wi-Fi."),
        new(3, "Jeśli telefon nie połączy się sam, kliknij „Połącz” przy jego nazwie."),
    ];

    public bool IsWaitingForPhone => WaitingDeviceName != null;

    public bool IsConnected => pairedDevice.IsPaired;

    public string NextButtonText => pairedDevice.IsPaired
        ? "Dalej"
        : "Połącz się z telefonem, aby przejść dalej";

    public string StatusText
    {
        get
        {
            if (pairedDevice.IsPaired) return $"✓ Połączono z: {pairedDevice.CurrentDevice.DeviceName}";
            if (ConnectingDeviceName != null) return $"Łączę z: {ConnectingDeviceName}…";
            if (IsWaitingForOtherPhones) return "Sprawdzam, które telefony są dostępne…";
            if (HasVisiblePhone) return "Wybierz telefon z listy i kliknij „Połącz”.";

            return "Szukam telefonu…";
        }
    }

    public bool IsNewDevicesListVisible =>
    DeviceList.NewDevices.Count > 0;

    public bool IsKnownDevicesListVisible
    {
        get
        {
            var availableCount = DeviceList.KnownDevices.Count(d => d.Status == KnownDeviceStatus.Available);

            // A single phone is hidden only as long as the app can still connect to it by itself
            return pairedDevice.IsPaired || availableCount > 1 || (isManualMode && availableCount == 1);
        }
    }

    private bool HasVisiblePhone => DeviceList.NewDevices.Count > 0
        || DeviceList.KnownDevices.Any(d => d.Status == KnownDeviceStatus.Available);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsWaitingForPhone))]
    private string? waitingDeviceName;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    private string? connectingDeviceName;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    private bool isWaitingForOtherPhones;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PairCommand), nameof(ConnectCommand), nameof(DisconnectCommand))]
    private bool isBusy;

    [ObservableProperty]
    private UserMessage? errorMessage = null;

    [ObservableProperty]
    private UserMessage? searchHint = null;

    public PairingViewModel(
        IUdpDiscoveryService discoveryService,
        IPairingService pairingService,
        IConnectionService connectionService,
        INavigationService navigation,
        ILocalStore store,
        ILogger<PairingViewModel> logger,
        PairedDevice pairedDevice)
    {
        this.discoveryService = discoveryService;
        this.pairingService = pairingService;
        this.connectionService = connectionService;
        this.navigation = navigation;
        this.store = store;
        this.logger = logger;
        this.pairedDevice = pairedDevice;

        lifetimeToken = cts.Token;
        DeviceList = new DeviceListViewModel(store, pairedDevice.CurrentDevice?.DeviceId);

        availabilityTimer.Tick += OnAvailabilityTick;
        discoveryService.DeviceDiscovered += OnDeviceDiscovered;

        StartSearching();
    }

    public override void Dispose()
    {
        availabilityTimer.Tick -= OnAvailabilityTick;
        availabilityTimer.Stop();
        discoveryService.DeviceDiscovered -= OnDeviceDiscovered;
        cts.Cancel();
        discoveryService.Dispose();
        cts.Dispose();
    }

    private bool CanGoNext => pairedDevice.IsPaired;

    private bool CanOperate => !pairedDevice.IsPaired && !IsBusy;

    private bool CanDisconnect => pairedDevice.IsPaired && !IsBusy;

    private void RefreshState()
    {
        OnPropertyChanged(nameof(IsConnected));
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(NextButtonText));
        OnPropertyChanged(nameof(IsNewDevicesListVisible));
        OnPropertyChanged(nameof(IsKnownDevicesListVisible));
        NextCommand.NotifyCanExecuteChanged();
    }

    private void EnableManualMode()
    {
        isManualMode = true;
        RefreshState();
    }

    private void StartSearching()
    {
        if (isSearching || lifetimeToken.IsCancellationRequested) return;

        isSearching = true;
        searchStartedUtc = DateTime.UtcNow;
        availabilityTimer.Start();

        _ = StartDiscoveryAsync();
    }

    private async Task StartDiscoveryAsync()
    {
        try
        {
            await discoveryService.StartAsync(lifetimeToken);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            logger.LogError(ex, "Discovery service failed to start on pairing screen");
        }
    }

    private void OnAvailabilityTick(object? sender, EventArgs e)
    {
        DeviceList.RefreshAvailability(sender, e);
        RefreshState();

        var nothingFound = !pairedDevice.IsPaired && !HasVisiblePhone;
        var waitedLongEnough = DateTime.UtcNow - searchStartedUtc > NotFoundHintDelay;

        SearchHint = nothingFound && waitedLongEnough
            ? ErrorMessages.Pairing(PairingError.NotFound)
            : null;

        OnPropertyChanged(nameof(StatusText));
    }

    private void OnDeviceDiscovered(DiscoveredDevice device)
    {
        DeviceList.OnDeviceDiscovered(device);
        RefreshState();

        var trustedDevice = DeviceList.GetTrustedDevice(device.DeviceId);

        if (trustedDevice == null) return;

        var updatedDevice = trustedDevice with
        {
            DeviceName = device.DeviceName,
            LastKnownIpAddress = device.IpAddress.ToString(),
            LastKnownPort = device.HttpPort
        };

        if (updatedDevice != trustedDevice) PersistAndRefresh(updatedDevice);

        // Called after the update, so the connection uses the current IP address
        _ = AutoConnectAsync();
    }

    private async Task AutoConnectAsync()
    {
        if (autoConnectStarted || isManualMode || pairedDevice.IsPaired || IsBusy) return;

        var available = DeviceList.KnownDevices
            .FirstOrDefault(d => d.Status == KnownDeviceStatus.Available);

        if (available == null) return;

        // Only one automatic attempt per screen instance
        autoConnectStarted = true;

        try
        {
            // With a single saved phone there is nothing to choose from, so there is no delay
            if (DeviceList.KnownDevices.Count > 1)
            {
                IsWaitingForOtherPhones = true;
                await Task.Delay(SelectionDelay, lifetimeToken);
                IsWaitingForOtherPhones = false;

                if (isManualMode || pairedDevice.IsPaired || IsBusy) return;

                var candidates = DeviceList.KnownDevices
                    .Where(d => d.Status == KnownDeviceStatus.Available)
                    .ToList();

                if (candidates.Count != 1)
                {
                    EnableManualMode();
                    return;
                }

                available = candidates[0];
            }

            IsBusy = true;

            try
            {
                var result = await TryConnectAsync(available.Device);

                if (result != ConnectError.None) EnableManualMode();
            }
            finally
            {
                IsBusy = false;
            }
        }
        catch (OperationCanceledException) { }
    }

    private TrustedDevice? AddTrustedDevice(DiscoveredDevice device, string token)
    {
        var trustedDevice = new TrustedDevice
        {
            DeviceId = device.DeviceId,
            DeviceName = device.DeviceName,
            AuthToken = token,
            LastKnownIpAddress = device.IpAddress.ToString(),
            LastKnownPort = device.HttpPort,
            LastConnectedAt = DateTime.UtcNow
        };

        try
        {
            store.SaveTrustedDevice(trustedDevice);
            logger.LogInformation("Paired with device {DeviceName} ({DeviceId})", device.DeviceName, device.DeviceId);
            return trustedDevice;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to persist trusted device {DeviceId} after successful pairing", device.DeviceId);
            return null;
        }
    }

    private void UpdateLastConnected(TrustedDevice device)
    {
        var updatedDevice = device with
        {
            LastConnectedAt = DateTime.UtcNow
        };

        PersistAndRefresh(updatedDevice);
    }

    private void PersistAndRefresh(TrustedDevice updatedDevice)
    {
        try
        {
            if (!store.UpdateTrustedDevice(updatedDevice))
            {
                logger.LogWarning("Device not found {DeviceId}", updatedDevice.DeviceId);
            }
            else
            {
                DeviceList.UpdateList(updatedDevice);
                RefreshState();
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to update device: {DeviceId}", updatedDevice.DeviceId);
        }
    }

    private async Task<ConnectError> TryConnectAsync(TrustedDevice device)
    {
        ErrorMessage = null;
        ConnectingDeviceName = device.DeviceName;

        try
        {
            var result = await connectionService.ConnectAsync(device, lifetimeToken);

            if (result == ConnectError.None)
            {
                UpdateLastConnected(device);
                DeviceList.SetConnected(device);
                SearchHint = null;
                RefreshState();
            }
            else
            {
                ErrorMessage = ErrorMessages.Connection(result);
            }

            return result;
        }
        finally
        {
            ConnectingDeviceName = null;
        }
    }

    private async Task PairAndConnectAsync(DiscoveredDevice device)
    {
        try
        {
            ErrorMessage = null;
            WaitingDeviceName = device.DeviceName;

            pairingCts = CancellationTokenSource.CreateLinkedTokenSource(lifetimeToken);

            var result = await pairingService.PairAsync(device, pairingCts.Token);

            if (!result.IsSuccess)
            {
                ErrorMessage = ErrorMessages.Pairing(result.Error.Value);
                return;
            }

            var trustedDevice = AddTrustedDevice(device, result.Value);
            if (trustedDevice == null) return;

            DeviceList.UpdateList(trustedDevice);
            RefreshState();

            await TryConnectAsync(trustedDevice);
        }
        finally
        {
            WaitingDeviceName = null;
            pairingCts?.Dispose();
            pairingCts = null;
        }
    }

    [RelayCommand(CanExecute = nameof(CanOperate))]
    private async Task PairAsync(DiscoveredDevice device)
    {
        if (pairedDevice.IsPaired) return;

        isManualMode = true;

        try
        {
            IsBusy = true;
            await PairAndConnectAsync(device);
        }
        catch (OperationCanceledException) { }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void CancelPairing() => pairingCts?.Cancel();

    [RelayCommand(CanExecute = nameof(CanOperate))]
    private async Task ConnectAsync(TrustedDevice device)
    {
        if (pairedDevice.IsPaired) return;

        isManualMode = true;

        try
        {
            IsBusy = true;

            var result = await TryConnectAsync(device);

            // The phone no longer accepts the saved token, so pair again
            if (result == ConnectError.Unauthorized)
            {
                var discovered = new DiscoveredDevice(
                    device.DeviceId,
                    device.DeviceName,
                    IPAddress.Parse(device.LastKnownIpAddress),
                    device.LastKnownPort);

                await PairAndConnectAsync(discovered);
            }
        }
        catch (OperationCanceledException) { }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanDisconnect))]
    private async Task DisconnectAsync(TrustedDevice device)
    {
        if (pairedDevice.CurrentDevice?.DeviceId != device.DeviceId) return;

        isManualMode = true;

        try
        {
            IsBusy = true;
            await connectionService.DisconnectAsync(device, lifetimeToken);
            DeviceList.SetDisconnected(device);
            // Discovery is stopped after "Dalej", so it has to be restarted after coming back
            StartSearching();
            RefreshState();
        }
        catch (OperationCanceledException) { }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void Back() => navigation.GoBack();

    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private void Next()
    {
        discoveryService.Stop();
        availabilityTimer.Stop();
        isSearching = false;
        navigation.NavigateTo<PhotoGalleryViewModel>();
    }
}