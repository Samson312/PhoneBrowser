namespace PhoneBrowser.Desktop;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PhoneBrowser.Desktop.Services.Discovery;
using PhoneBrowser.Desktop.Services.Navigation;
using PhoneBrowser.Desktop.Services.Pairing;
using PhoneBrowser.Desktop.Services.Photo;
using PhoneBrowser.Desktop.Services.Network;
using PhoneBrowser.Desktop.Storage;
using PhoneBrowser.Desktop.ViewModels;
using PhoneBrowser.Desktop.Views;
using Serilog;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Markup;
using PhoneBrowser.Desktop.Models;
using PhoneBrowser.Desktop.Services.Connection;
using PhoneBrowser.Desktop.Services.Appearance;
using PhoneBrowser.Desktop.Services.Mtp;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var logPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PhoneBrowser", "logs", "log-.txt");

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.Debug()                     
            .WriteTo.File(
                logPath,
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 14,       
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}")
            .Enrich.FromLogContext()
            .CreateLogger();


        var culture = new CultureInfo("pl-PL");
        Thread.CurrentThread.CurrentCulture = culture;
        Thread.CurrentThread.CurrentUICulture = culture;


        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(
                XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.IetfLanguageTag)));


        var services = new ServiceCollection();

        services.AddLogging(builder =>
        {
            builder.ClearProviders();
            builder.AddSerilog(dispose: true); 
        });

        services.AddSingleton<ILocalStore, LiteDbLocalStore>();
        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<IAppearanceService, AppearanceService>();
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<PairedDevice>();
        services.AddSingleton<MtpConnection>();
        services.AddSingleton<PhotoSourceFactory>();
        services.AddSingleton<TransferDraft>();
        services.AddSingleton<INetworkService, NetworkService>();
        services.AddHttpClient();

        services.AddTransient<IUdpDiscoveryService, UdpDiscoveryService>();
        services.AddTransient<IPairingService, PairingService>();
        services.AddTransient<IConnectionService, ConnectionService>();
        services.AddTransient<HttpPhotoSourceService>();
        services.AddTransient<MtpPhotoSourceService>();

        services.AddTransient<InitialConfigurationViewModel>();
        services.AddTransient<SettingsViewModel>();
        services.AddTransient<HomeViewModel>();
        services.AddTransient<UsbConnectionViewModel>();
        services.AddTransient<PairingViewModel>();
        services.AddTransient<PhotoGalleryViewModel>();
        services.AddTransient<SaveLocationViewModel>();
        services.AddTransient<TransferViewModel>();

        Services = services.BuildServiceProvider();

        var store = Services.GetRequiredService<ILocalStore>();

        var startupSettings = store.HasSettingsProfile()
            ? store.GetSettingsProfile()
            : new SettingsProfile();

        Services.GetRequiredService<IAppearanceService>().ApplyAll(startupSettings);

        var window = new MainWindow
        {
            DataContext = Services.GetRequiredService<MainViewModel>()
        };
        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Log.CloseAndFlush();  
        base.OnExit(e);
    }
}

