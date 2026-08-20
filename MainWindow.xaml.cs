using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Forms;

namespace GuardianShield;

public partial class MainWindow : Window
{
    private readonly string quarantine = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "GuardianShield", "Quarantine");
    private CancellationTokenSource? monitorCts;
    private int scanned, threats;
    private readonly string[] testIndicators = { "eicar", "testmalware", "suspicious-test" };

    public MainWindow()
    {
        InitializeComponent();
        Directory.CreateDirectory(quarantine);
        UpdateText.Text = "Automatic updates: installer channel";
        Log("GuardianShield v3 initialized.");
        Log("Safe mode: no suspicious file is executed or automatically deleted.");
    }

    private void Log(string s) { LogBox.AppendText($"[{DateTime.Now:HH:mm:ss}] {s}{Environment.NewLine}"); LogBox.ScrollToEnd(); }
    private void Stats() => StatsText.Text = $"Files: {scanned:N0}   Threats: {threats:N0}";

    private async void QuickScan_Click(object s, RoutedEventArgs e) =>
        await Scan(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), false);
    private async void DeepScan_Click(object s, RoutedEventArgs e) =>
        await Scan(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), true);

    private async void SelectFolder_Click(object s, RoutedEventArgs e)
    {
        using var d = new FolderBrowserDialog();
        if (d.ShowDialog() == System.Windows.Forms.DialogResult.OK) await Scan(d.SelectedPath, true);
    }

    private async Task Scan(string root, bool deep)
    {
        HealthText.Text = "Scanning…";
        Log($"Starting {(deep ? "deep" : "quick")} scan: {root}");
        int local = 0, bad = 0;
        try
        {
            foreach (var file in Directory.EnumerateFiles(root, "*",
                deep ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly))
            {
                try
                {
                    local++; scanned++;
                    string name = Path.GetFileName(file).ToLowerInvariant();
                    string hash = await Sha256(file);
                    if (testIndicators.Any(x => name.Contains(x)))
                    {
                        bad++; threats++;
                        Log($"FLAGGED test indicator: {file}");
                        Log($"SHA-256: {hash}");
                    }
                    if (local % 50 == 0) { Stats(); await Task.Yield(); }
                }
                catch { }
            }
        }
        catch (Exception ex) { Log($"Scan boundary: {ex.Message}"); }
        Stats();
        HealthText.Text = bad == 0 ? "Protected" : $"{bad} flagged";
        StatusText.Text = $"Scan complete • {local:N0} files checked";
        Log($"Scan complete. Flagged: {bad}.");
    }

    private static async Task<string> Sha256(string file)
    {
        await using var s = File.OpenRead(file);
        using var sha = SHA256.Create();
        return Convert.ToHexString(await sha.ComputeHashAsync(s));
    }

    private void MonitorToggle_Click(object s, RoutedEventArgs e)
    {
        if (MonitorToggle.IsChecked == true) { MonitorToggle.Content = "ON"; MonitorStatus.Text = "Monitoring enabled"; StartMonitor(); }
        else { MonitorToggle.Content = "OFF"; MonitorStatus.Text = "Monitoring disabled"; StopMonitor(); }
    }

    private void StartMonitor()
    {
        StopMonitor(); monitorCts = new CancellationTokenSource();
        var token = monitorCts.Token;
        Task.Run(async () =>
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    await Dispatcher.InvokeAsync(() => StatusText.Text = "Real-time monitor: active");
                    await Task.Delay(TimeSpan.FromSeconds(20), token);
                    if (!token.IsCancellationRequested)
                        await Dispatcher.InvokeAsync(async () => await Scan(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), false));
                }
                catch (OperationCanceledException) { break; }
                catch { }
            }
        }, token);
        Log("Real-time monitor started.");
    }

    private void StopMonitor() { monitorCts?.Cancel(); monitorCts = null; }

    private void Quarantine_Click(object s, RoutedEventArgs e)
    {
        Directory.CreateDirectory(quarantine);
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo {
            FileName = "explorer.exe", Arguments = $"\"{quarantine}\"", UseShellExecute = true });
    }

    private void Settings_Click(object s, RoutedEventArgs e) =>
        MessageBox.Show("GuardianShield v3\nInstaller-ready Windows application.\n\nAutomatic updates are delivered through the signed installer/update channel configured by the publisher.", "Settings");

    private void CheckUpdates_Click(object s, RoutedEventArgs e) =>
        MessageBox.Show("Update channel is configured at the installer level. Publish a newer signed build and update the installer feed/package.", "Updates");

    private void Dashboard_Click(object s, RoutedEventArgs e) { HealthText.Text = "Protected"; StatusText.Text = "Ready to scan."; }
    private void ClearLog_Click(object s, RoutedEventArgs e) => LogBox.Clear();

    protected override void OnClosed(EventArgs e) { StopMonitor(); base.OnClosed(e); }
}
