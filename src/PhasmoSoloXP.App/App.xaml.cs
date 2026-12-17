namespace PhasmoSoloXP.App;

public partial class App : System.Windows.Application
{
    protected override void OnStartup(System.Windows.StartupEventArgs e)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            LogUnhandled(args.ExceptionObject as Exception);
        DispatcherUnhandledException += (_, args) =>
        {
            LogUnhandled(args.Exception);
            args.Handled = true;
        };
        base.OnStartup(e);
    }

    private static void LogUnhandled(Exception? exception)
    {
        if (exception is null)
            return;
        AppData.Log(exception);
    }
}
