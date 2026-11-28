using Velopack;

namespace LufiaForge;

public static class Program
{
    // a project file the app was started with (double clicked in explorer), opened once the window is up
    public static string? StartProject { get; private set; }

    [STAThread]
    public static void Main(string[] args)
    {
        // has to run first, it handles velopack's install / update / uninstall hooks (and exits for them)
        // the installer's hooks also make .lfproj files open here on a double click (and take that off on uninstall)
        VelopackApp.Build()
            .OnAfterInstallFastCallback(_ => { if (Core.FileAssociation.RunningExe is { } exe) Core.FileAssociation.Register(exe); })
            .OnAfterUpdateFastCallback(_ => { if (Core.FileAssociation.RunningExe is { } exe) Core.FileAssociation.Register(exe); })
            .OnBeforeUninstallFastCallback(_ => Core.FileAssociation.Unregister())
            .Run();
        Core.FileAssociation.Repair();
        StartProject = Core.FileAssociation.ProjectFromArgs(args);

        var app = new App();
        app.InitializeComponent();
        app.Run();
    }
}
