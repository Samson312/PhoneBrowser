namespace PhoneBrowser.Desktop.ViewModels;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using PhoneBrowser.Desktop.Errors;
using PhoneBrowser.Desktop.Services.Mtp;
using PhoneBrowser.Desktop.Services.Navigation;
using System;
using System.Windows.Threading;

public record InstructionStep(int Number, string Text);

public partial class UsbConnectionViewModel : ViewModelBase
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);

    private static readonly TimeSpan ErrorGracePeriod = TimeSpan.FromSeconds(15);

    private readonly MtpConnection mtpConnection;
    private readonly INavigationService navigation;
    private readonly ILogger<UsbConnectionViewModel> logger;

    private readonly CancellationTokenSource cts = new();
    private readonly DispatcherTimer pollTimer = new() { Interval = PollInterval };
    private readonly DateTime openedAtUtc = DateTime.UtcNow;

    private bool isChecking;

    public IReadOnlyList<InstructionStep> Steps { get; } =
    [
        new(1, "Podłącz kabel USB do komputera i do telefonu."),
        new(2, "Odblokuj ekran telefonu."),
        new(3, "Na telefonie dotknij powiadomienia o USB i wybierz „Przesyłanie plików”.")
    ];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPhoneReady), nameof(StatusText))]
    [NotifyCanExecuteChangedFor(nameof(NextCommand))]
    private string? phoneName;

    [ObservableProperty]
    private UserMessage? errorMessage = null;

    public bool IsPhoneReady => PhoneName != null;

    public string StatusText => IsPhoneReady ? $"✓ Telefon wykryty: {PhoneName}" : "Czekam na telefon…";

    public UsbConnectionViewModel(
        MtpConnection mtpConnection,
        INavigationService navigation,
        ILogger<UsbConnectionViewModel> logger)
    {
        this.mtpConnection = mtpConnection;
        this.navigation = navigation;
        this.logger = logger;

        pollTimer.Tick += OnPollTick;
        pollTimer.Start();

        _ = CheckPhoneAsync();
    }

    public override void Dispose()
    {
        pollTimer.Tick -= OnPollTick;
        pollTimer.Stop();
        cts.Cancel();
        cts.Dispose();

        _ = mtpConnection.DisconnectAsync();
    }

    private void OnPollTick(object? sender, EventArgs e) => _ = CheckPhoneAsync();

    private async Task CheckPhoneAsync()
    {
        if (isChecking) return;
        isChecking = true;

        try
        {
            var result = await mtpConnection.TryConnectAsync(cts.Token);

            if (result.IsSuccess)
            {
                PhoneName = result.Value;
                ErrorMessage = null;
                return;
            }

            PhoneName = null;

            var error = result.Error.Value;
            var withinGracePeriod = DateTime.UtcNow - openedAtUtc < ErrorGracePeriod;

            ErrorMessage = error != UsbConnectionError.Unknown && withinGracePeriod
                ? null
                : ErrorMessages.UsbConnection(error);
        }
        catch (OperationCanceledException) { }
        finally
        {
            isChecking = false;
        }
    }

    [RelayCommand]
    private void Back() => navigation.GoBack();

    [RelayCommand(CanExecute = nameof(IsPhoneReady))]
    private void Next()
    {
        pollTimer.Stop();
        navigation.NavigateTo<PhotoGalleryViewModel>();
    }
}