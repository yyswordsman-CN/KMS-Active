using Microsoft.Win32;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using VolumeActivationConsole.Models;
using VolumeActivationConsole.Services;

namespace VolumeActivationConsole;

public partial class MainWindow : Window
{
    private readonly WindowsActivationService _service = new();
    private ActivationSnapshot _snapshot = new();
    private bool _busy;

    public MainWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => SystemBackdrop.Apply(this);
        Loaded += async (_, _) => await RefreshSnapshotAsync();
    }

    private async Task RefreshSnapshotAsync()
    {
        await RunBusyAsync("正在读取 Windows 授权状态…", async () =>
        {
            _snapshot = await _service.GetSnapshotAsync();
            RenderSnapshot(_snapshot);
        });
    }

    private void RenderSnapshot(ActivationSnapshot snapshot)
    {
        StatusHeadline.Text = snapshot.IsLicensed ? "Windows 已授权" : $"Windows {snapshot.LicenseStatus}";
        StatusBadgeText.Text = snapshot.LicenseStatus;
        StatusDescription.Text = snapshot.IsKmsClient
            ? "当前设备使用批量许可/KMS 客户端通道。"
            : "当前设备未显示为 KMS 客户端通道。";
        LastCheckedText.Text = snapshot.CollectedAt.ToString("HH:mm:ss");

        EditionText.Text = snapshot.ProductName;
        BuildText.Text = $"{snapshot.DisplayVersion} · Build {snapshot.Build}";
        ChannelText.Text = FriendlyChannel(snapshot.ProductKeyChannel);
        PartialKeyText.Text = $"密钥尾号 {snapshot.PartialProductKey}";
        ExpirationText.Text = snapshot.ExpirationText;
        KmsHostText.Text = snapshot.ConfiguredKmsHost;
        KmsPortText.Text = $"端口 {snapshot.ConfiguredKmsPort}";

        var green = (SolidColorBrush)new BrushConverter().ConvertFrom("#15803D")!;
        var greenBg = (SolidColorBrush)new BrushConverter().ConvertFrom("#DCFCE7")!;
        var red = (SolidColorBrush)new BrushConverter().ConvertFrom("#B91C1C")!;
        var redBg = (SolidColorBrush)new BrushConverter().ConvertFrom("#FEE2E2")!;
        StatusIcon.Foreground = snapshot.IsLicensed ? green : red;
        StatusIconBox.Background = snapshot.IsLicensed ? greenBg : redBg;
        StatusBadge.Background = snapshot.IsLicensed ? greenBg : redBg;
        StatusBadgeText.Foreground = snapshot.IsLicensed ? green : red;
        StatusIcon.Text = snapshot.IsLicensed ? "\uE73E" : "\uEA39";

        RecommendationText.Text = snapshot.IsLicensed
            ? snapshot.IsKmsClient
                ? "系统当前已授权且属于 KMS/批量许可通道。请确保配置的主机是组织内网服务器，并由 IT 管理员负责许可与可用性。"
                : "系统当前已授权。除非组织 IT 明确要求，否则不要改为 KMS 通道；零售版或 OEM 设备通常应保留原授权方式。"
            : "系统当前未处于已授权状态。优先打开 Windows 激活设置核对数字许可证、产品版本和组织授权，不要使用来源不明的公网 KMS 地址。";

        if (KmsHostInput.Text.Length == 0 && snapshot.ConfiguredKmsHost != "自动发现 / 未设置")
            KmsHostInput.Text = snapshot.ConfiguredKmsHost;
        KmsPortInput.Text = snapshot.ConfiguredKmsPort.ToString();
    }

    private static string FriendlyChannel(string channel)
    {
        if (channel.Contains("VOLUME_KMSCLIENT", StringComparison.OrdinalIgnoreCase)) return "批量许可 · KMS 客户端";
        if (channel.Contains("VOLUME_MAK", StringComparison.OrdinalIgnoreCase)) return "批量许可 · MAK";
        if (channel.Contains("OEM", StringComparison.OrdinalIgnoreCase)) return "OEM 数字许可证";
        if (channel.Contains("RETAIL", StringComparison.OrdinalIgnoreCase)) return "零售授权";
        return channel;
    }

    private async Task RunBusyAsync(string status, Func<Task> action)
    {
        if (_busy) return;
        _busy = true;
        SetControlsEnabled(false);
        FooterStatus.Text = status;
        System.Windows.Input.Mouse.OverrideCursor = System.Windows.Input.Cursors.Wait;
        try
        {
            await action();
            FooterStatus.Text = "操作完成";
        }
        catch (Exception ex)
        {
            FooterStatus.Text = "操作失败";
            MessageBox.Show(ex.Message, "操作失败", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            System.Windows.Input.Mouse.OverrideCursor = null;
            SetControlsEnabled(true);
            _busy = false;
        }
    }

    private void SetControlsEnabled(bool enabled)
    {
        RefreshButton.IsEnabled = enabled;
        TestConnectionButton.IsEnabled = enabled;
        SetKmsButton.IsEnabled = enabled;
        ResetKmsButton.IsEnabled = enabled;
        ActivateButton.IsEnabled = enabled;
    }

    private void Navigation_Checked(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        OverviewPage.Visibility = sender == NavOverview ? Visibility.Visible : Visibility.Collapsed;
        KmsPage.Visibility = sender == NavKms ? Visibility.Visible : Visibility.Collapsed;
        DiagnosticsPage.Visibility = sender == NavDiagnostics ? Visibility.Visible : Visibility.Collapsed;
        AboutPage.Visibility = sender == NavAbout ? Visibility.Visible : Visibility.Collapsed;

        if (sender == NavOverview)
        {
            PageTitle.Text = "授权概览";
            PageSubtitle.Text = "查看当前 Windows 授权通道、期限与 KMS 配置。";
            RefreshButton.Visibility = Visibility.Visible;
        }
        else if (sender == NavKms)
        {
            PageTitle.Text = "企业 KMS";
            PageSubtitle.Text = "配置组织授权的内网 KMS 主机，不使用公共服务器。";
            RefreshButton.Visibility = Visibility.Visible;
        }
        else if (sender == NavDiagnostics)
        {
            PageTitle.Text = "诊断工具";
            PageSubtitle.Text = "运行 Windows 自带的授权诊断命令并导出报告。";
            RefreshButton.Visibility = Visibility.Collapsed;
        }
        else
        {
            PageTitle.Text = "关于";
            PageSubtitle.Text = "设计目标、隐私边界与使用范围。";
            RefreshButton.Visibility = Visibility.Collapsed;
        }
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e) => await RefreshSnapshotAsync();

    private async void TestConnectionButton_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetKmsInput(out var host, out var port)) return;
        await RunBusyAsync("正在测试 TCP 连通性…", async () =>
        {
            var result = await WindowsActivationService.TestConnectionAsync(host, port, TimeSpan.FromSeconds(4));
            ConnectionResultText.Text = result.Message;
            ConnectionResultText.Foreground = (Brush)new BrushConverter().ConvertFrom(result.Success ? "#15803D" : "#B91C1C")!;
            ConnectionResultBox.Background = (Brush)new BrushConverter().ConvertFrom(result.Success ? "#F0FDF4" : "#FEF2F2")!;
        });
    }

    private async void SetKmsButton_Click(object sender, RoutedEventArgs e)
    {
        if (!AuthorizationCheck.IsChecked.GetValueOrDefault())
        {
            MessageBox.Show("必须先确认该主机属于你的组织并具有有效批量许可。", "需要合规确认", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (!TryGetKmsInput(out var host, out var port)) return;

        var confirmation = MessageBox.Show(
            $"将把本机 KMS 主机设置为：\n\n{host}:{port}\n\n这会覆盖 KMS 自动发现配置。继续吗？",
            "确认修改授权配置", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (confirmation != MessageBoxResult.Yes) return;

        await RunBusyAsync("正在保存 KMS 主机…", async () =>
        {
            var result = await _service.SetKmsHostAsync(host, port);
            ShowCommandResult("设置 KMS 主机", result);
            if (result.Success) await RefreshSnapshotAsyncInternal();
        });
    }

    private async void ResetKmsButton_Click(object sender, RoutedEventArgs e)
    {
        var confirmation = MessageBox.Show(
            "将删除手工指定的 KMS 主机并恢复 DNS 自动发现。继续吗？",
            "恢复自动发现", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirmation != MessageBoxResult.Yes) return;

        await RunBusyAsync("正在恢复 KMS 自动发现…", async () =>
        {
            var result = await _service.ResetKmsHostAsync();
            ShowCommandResult("恢复自动发现", result);
            if (result.Success) await RefreshSnapshotAsyncInternal();
        });
    }

    private async void ActivateButton_Click(object sender, RoutedEventArgs e)
    {
        if (!AuthorizationCheck.IsChecked.GetValueOrDefault())
        {
            MessageBox.Show("请求激活前，请先确认设备与当前授权源均属于合法的组织批量许可环境。", "需要合规确认", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        await RunBusyAsync("正在请求 Windows 激活…", async () =>
        {
            var result = await _service.ActivateAsync();
            ShowCommandResult("Windows 激活请求", result);
            await RefreshSnapshotAsyncInternal();
        });
    }

    private bool TryGetKmsInput(out string host, out int port)
    {
        host = KmsHostInput.Text.Trim();
        port = 0;
        if (!WindowsActivationService.TryValidateHost(host, out var reason))
        {
            MessageBox.Show(reason, "主机格式无效", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
        if (!int.TryParse(KmsPortInput.Text.Trim(), out port) || port is < 1 or > 65535)
        {
            MessageBox.Show("端口必须是 1–65535 之间的整数。", "端口无效", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
        return true;
    }

    private async Task RefreshSnapshotAsyncInternal()
    {
        _snapshot = await _service.GetSnapshotAsync();
        RenderSnapshot(_snapshot);
    }

    private static void ShowCommandResult(string title, CommandResult result)
    {
        var body = string.IsNullOrWhiteSpace(result.CombinedOutput)
            ? (result.Success ? "命令已成功执行。" : $"命令失败，退出码 {result.ExitCode}。")
            : result.CombinedOutput;
        MessageBox.Show(body, title, MessageBoxButton.OK, result.Success ? MessageBoxImage.Information : MessageBoxImage.Error);
    }

    private async Task RunDiagnosticAsync(string label, Func<Task<CommandResult>> action)
    {
        await RunBusyAsync($"正在运行 {label}…", async () =>
        {
            var result = await action();
            DiagnosticsOutput.Text = string.IsNullOrWhiteSpace(result.CombinedOutput)
                ? $"{label}\r\n\r\n退出码：{result.ExitCode}\r\n（命令没有返回文本输出）"
                : result.CombinedOutput;
            DiagnosticsTimestamp.Text = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        });
    }

    private async void RunDliButton_Click(object sender, RoutedEventArgs e) => await RunDiagnosticAsync("slmgr /dli", _service.GetBasicLicenseAsync);
    private async void RunDlvButton_Click(object sender, RoutedEventArgs e) => await RunDiagnosticAsync("slmgr /dlv", _service.GetDetailedLicenseAsync);
    private async void RunXprButton_Click(object sender, RoutedEventArgs e) => await RunDiagnosticAsync("slmgr /xpr", _service.GetExpirationAsync);

    private async void RunXprFromOverview_Click(object sender, RoutedEventArgs e)
    {
        NavDiagnostics.IsChecked = true;
        await RunDiagnosticAsync("slmgr /xpr", _service.GetExpirationAsync);
    }

    private void GoToDiagnostics_Click(object sender, RoutedEventArgs e) => NavDiagnostics.IsChecked = true;

    private void CopyDiagnosticsButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(DiagnosticsOutput.Text)) return;
        Clipboard.SetText(DiagnosticsOutput.Text);
        FooterStatus.Text = "诊断内容已复制";
    }

    private async void ExportDiagnosticsButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Title = "导出授权诊断报告",
            Filter = "文本报告 (*.txt)|*.txt|JSON 报告 (*.json)|*.json",
            FileName = $"activation-report-{Environment.MachineName}-{DateTime.Now:yyyyMMdd-HHmm}.txt",
            AddExtension = true
        };
        if (dialog.ShowDialog(this) != true) return;

        await RunBusyAsync("正在导出报告…", async () =>
        {
            await ReportService.ExportAsync(dialog.FileName, _snapshot, DiagnosticsOutput.Text);
            FooterStatus.Text = $"报告已保存：{dialog.FileName}";
        });
    }

    private static void OpenUri(string uri)
    {
        Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });
    }

    private void OpenActivationSettings_Click(object sender, RoutedEventArgs e) => OpenUri("ms-settings:activation");
    private void OpenMicrosoftDocs_Click(object sender, RoutedEventArgs e) => OpenUri("https://learn.microsoft.com/windows/deployment/volume-activation/");
}
