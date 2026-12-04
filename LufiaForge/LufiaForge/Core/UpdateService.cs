using Velopack;
using Velopack.Sources;

namespace LufiaForge.Core;

// checks the github releases of the release-only repo for a newer version and installs it.
// beta builds (a version with a suffix, like 0.4.0-beta.2) take pre-releases too, stable builds only stable ones.
// only works in the installed app (Setup.exe), a dev build just says updates aren't available
public static class UpdateService
{
    public const string RepoUrl = "https://github.com/TequilaJosh/Lufia-Forge-Releases";

    // true for beta builds, their version has a pre-release suffix
    public static bool IsBeta =>
        (System.Reflection.CustomAttributeExtensions.GetCustomAttribute<System.Reflection.AssemblyInformationalVersionAttribute>(
            typeof(UpdateService).Assembly)?.InformationalVersion ?? "").Split('+')[0].Contains('-');

    private static UpdateManager CreateManager() =>
        new(new GithubSource(RepoUrl, accessToken: null, prerelease: IsBeta));

    public static string CurrentVersion =>
        CreateManager().CurrentVersion?.ToString()
        ?? typeof(UpdateService).Assembly.GetName().Version?.ToString(3)
        ?? "dev";

    // checks for an update and, if the user says yes, downloads it and restarts into the new version.
    // with silentIfNone (the startup check) nothing shows up unless there's an update.
    // the restart closes the app without asking about saving, so saveBeforeRestart saves the project first (after the
    // download, so edits made in the meantime are kept too). if it can't save, there's no restart
    public static async Task CheckAsync(bool silentIfNone, Func<bool>? hasUnsavedChanges = null, Func<Task<bool>>? saveBeforeRestart = null)
    {
        try
        {
            var manager = CreateManager();
            if (!manager.IsInstalled)
            {
                if (!silentIfNone)
                    MessageBox.Show("Automatic updates only work in the installed version of Lufia Forge " +
                                    "(installed with LufiaForge-win-Setup.exe from github.com/TequilaJosh/Lufia-Forge-Releases).",
                                    "Check for Updates", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var update = await manager.CheckForUpdatesAsync();
            if (update == null)
            {
                if (!silentIfNone)
                    MessageBox.Show($"You have the latest version ({manager.CurrentVersion}).",
                                    "Check for Updates", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            string newVersion = update.TargetFullRelease.Version.ToString();
            string prompt = $"Lufia Forge {newVersion} is available (you have {manager.CurrentVersion}).\n\n" +
                            "Download and install it now? Lufia Forge will restart.";
            if (hasUnsavedChanges?.Invoke() == true)
                prompt += "\n\nThe project has unsaved changes: it is saved before Lufia Forge restarts.";

            if (MessageBox.Show(prompt, "Update Available", MessageBoxButton.YesNo,
                                MessageBoxImage.Information) != MessageBoxResult.Yes)
                return;

            // from here on the user said yes, so problems get shown (even from the quiet startup check). the download
            // can be the whole app (about 200 MB) when the small update can't be used, so a window shows how far it is
            // (before, nothing showed and closing the app in the meantime lost the update without a word)
            var progress = ShowProgress(newVersion);
            try
            {
                await manager.DownloadUpdatesAsync(update, p => progress.Dispatcher.BeginInvoke(() => progress.Set(p)));
            }
            catch (Exception ex)
            {
                progress.Close();
                MessageBox.Show($"Lufia Forge {newVersion} couldn't be downloaded:\n{ex.Message}\n\nTry Help > Check for Updates again later, or download " +
                                "LufiaForge-win-Setup.exe from github.com/TequilaJosh/Lufia-Forge-Releases.", "Update", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            progress.Close();
            if (saveBeforeRestart != null && !await saveBeforeRestart())
            {
                MessageBox.Show($"Lufia Forge {newVersion} is downloaded, but the project couldn't be saved, so Lufia Forge didn't restart " +
                                "(the changes would have been lost).\n\nSave the project (or use Save Project As), then use Check for Updates " +
                                "again to install it.", "Update Available", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            try { manager.ApplyUpdatesAndRestart(update); }
            catch (Exception ex)
            {
                MessageBox.Show($"Lufia Forge {newVersion} is downloaded but couldn't be installed:\n{ex.Message}\n\nDownload LufiaForge-win-Setup.exe " +
                                "from github.com/TequilaJosh/Lufia-Forge-Releases to install it by hand.", "Update", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        catch (Exception ex)
        {
            // offline or github can't be reached, never block the app over an update check
            if (!silentIfNone)
                MessageBox.Show($"Could not check for updates:\n{ex.Message}", "Check for Updates",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    // a small window with the download's progress
    private sealed class ProgressWindow : System.Windows.Window
    {
        private readonly System.Windows.Controls.ProgressBar _bar = new() { Height = 18, Minimum = 0, Maximum = 100 };
        private readonly System.Windows.Controls.TextBlock _text = new() { Margin = new System.Windows.Thickness(0, 0, 0, 8) };
        private readonly string _version;

        public ProgressWindow(string version)
        {
            _version = version;
            Title = "Updating Lufia Forge";
            Width = 380; SizeToContent = System.Windows.SizeToContent.Height;
            ResizeMode = System.Windows.ResizeMode.NoResize;
            WindowStartupLocation = System.Windows.WindowStartupLocation.CenterOwner;
            var panel = new System.Windows.Controls.StackPanel { Margin = new System.Windows.Thickness(16) };
            panel.Children.Add(_text); panel.Children.Add(_bar);
            panel.Children.Add(new System.Windows.Controls.TextBlock { Text = "Lufia Forge restarts when it's done. Keep it open until then.", Margin = new System.Windows.Thickness(0, 8, 0, 0), Opacity = 0.7 });
            Content = panel;
            Set(0);
        }

        public void Set(int percent)
        {
            _bar.Value = percent;
            _text.Text = $"Downloading Lufia Forge {_version}... {percent}%";
        }
    }

    private static ProgressWindow ShowProgress(string version)
    {
        var window = new ProgressWindow(version);
        var owner = Application.Current?.MainWindow;
        if (owner != null && owner.IsVisible) window.Owner = owner;
        window.Show();
        return window;
    }
}
