using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Net;
using System.Net.Sockets;
using System.Text;
using VolumeActivationConsole.Models;

namespace VolumeActivationConsole.Services;

public sealed class WindowsActivationService
{
    private static readonly string SlmgrPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.Windows), "System32", "slmgr.vbs");

    public Task<ActivationSnapshot> GetSnapshotAsync() => Task.Run(GetSnapshot);

    private static ActivationSnapshot GetSnapshot()
    {
        var productName = "Windows";
        var editionId = "—";
        var displayVersion = "—";
        var build = Environment.OSVersion.Version.Build.ToString();

        using (var currentVersion = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
        {
            productName = ReadString(currentVersion, "ProductName", productName);
            editionId = ReadString(currentVersion, "EditionID", editionId);
            displayVersion = ReadString(currentVersion, "DisplayVersion", ReadString(currentVersion, "ReleaseId", displayVersion));
            var currentBuild = ReadString(currentVersion, "CurrentBuildNumber", build);
            var ubr = currentVersion?.GetValue("UBR")?.ToString();
            build = string.IsNullOrWhiteSpace(ubr) ? currentBuild : $"{currentBuild}.{ubr}";
        }

        var licenseStatusCode = 0;
        var productKeyChannel = "—";
        var partialProductKey = "—";
        var graceMinutes = 0;
        var activationId = "—";
        var discoveredHost = "—";
        var discoveredPort = 0;

        try
        {
            const string appId = "55c92734-d682-4d71-983e-d6ec3f16059f";
            using var searcher = new ManagementObjectSearcher(
                "root\\CIMV2",
                $"SELECT ID, Name, Description, LicenseStatus, GracePeriodRemaining, PartialProductKey, DiscoveredKeyManagementServiceMachineName, DiscoveredKeyManagementServiceMachinePort FROM SoftwareLicensingProduct WHERE ApplicationID='{appId}' AND PartialProductKey IS NOT NULL");

            var products = searcher.Get().Cast<ManagementObject>().ToList();
            var selected = products
                .OrderByDescending(p => Convert.ToInt32(p["LicenseStatus"] ?? 0) == 1)
                .ThenByDescending(p => Convert.ToInt32(p["LicenseStatus"] ?? 0))
                .FirstOrDefault();

            if (selected is not null)
            {
                licenseStatusCode = Convert.ToInt32(selected["LicenseStatus"] ?? 0);
                productKeyChannel = selected["Description"]?.ToString() ?? "—";
                partialProductKey = selected["PartialProductKey"]?.ToString() ?? "—";
                graceMinutes = Convert.ToInt32(selected["GracePeriodRemaining"] ?? 0);
                activationId = selected["ID"]?.ToString() ?? "—";
                discoveredHost = selected["DiscoveredKeyManagementServiceMachineName"]?.ToString() ?? "—";
                discoveredPort = Convert.ToInt32(selected["DiscoveredKeyManagementServiceMachinePort"] ?? 0);
            }
        }
        catch
        {
            // The UI still returns registry-derived information when WMI is unavailable.
        }

        var configuredHost = "自动发现 / 未设置";
        var configuredPort = 1688;
        using (var spp = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\SoftwareProtectionPlatform"))
        {
            configuredHost = ReadString(spp, "KeyManagementServiceName", configuredHost);
            configuredPort = ReadInt(spp, "KeyManagementServicePort", configuredPort);
        }

        return new ActivationSnapshot
        {
            ProductName = productName,
            EditionId = editionId,
            DisplayVersion = displayVersion,
            Build = build,
            LicenseStatusCode = licenseStatusCode,
            LicenseStatus = LicenseStatusText(licenseStatusCode),
            ProductKeyChannel = productKeyChannel,
            PartialProductKey = partialProductKey,
            GracePeriodRemainingMinutes = graceMinutes,
            ExpirationText = FormatGracePeriod(licenseStatusCode, graceMinutes),
            ConfiguredKmsHost = configuredHost,
            ConfiguredKmsPort = configuredPort,
            DiscoveredKmsHost = discoveredHost,
            DiscoveredKmsPort = discoveredPort,
            ActivationId = activationId,
            CollectedAt = DateTime.Now
        };
    }

    public async Task<CommandResult> SetKmsHostAsync(string host, int port)
        => await RunSlmgrAsync($"/skms {host}:{port}");

    public async Task<CommandResult> ResetKmsHostAsync()
        => await RunSlmgrAsync("/ckms");

    public async Task<CommandResult> ActivateAsync()
        => await RunSlmgrAsync("/ato");

    public async Task<CommandResult> GetDetailedLicenseAsync()
        => await RunSlmgrAsync("/dlv");

    public async Task<CommandResult> GetBasicLicenseAsync()
        => await RunSlmgrAsync("/dli");

    public async Task<CommandResult> GetExpirationAsync()
        => await RunSlmgrAsync("/xpr");

    public static async Task<(bool Success, string Message)> TestConnectionAsync(string host, int port, TimeSpan timeout)
    {
        if (!TryValidateHost(host, out var reason)) return (false, reason);
        if (port is < 1 or > 65535) return (false, "端口必须位于 1–65535。 ");

        try
        {
            using var client = new TcpClient();
            using var cancellation = new CancellationTokenSource(timeout);
            await client.ConnectAsync(host, port, cancellation.Token);
            var remote = client.Client.RemoteEndPoint?.ToString() ?? host;
            return (true, $"TCP 连接成功：{remote}");
        }
        catch (OperationCanceledException)
        {
            return (false, $"连接超时（{timeout.TotalSeconds:0} 秒）。");
        }
        catch (SocketException ex)
        {
            return (false, $"连接失败：{ex.SocketErrorCode}");
        }
        catch (Exception ex)
        {
            return (false, $"连接失败：{ex.Message}");
        }
    }

    public static bool TryValidateHost(string host, out string reason)
    {
        reason = string.Empty;
        host = host.Trim();
        if (string.IsNullOrWhiteSpace(host))
        {
            reason = "请输入企业 KMS 主机名或 IPv4 地址。";
            return false;
        }

        var kind = Uri.CheckHostName(host);
        if (kind == UriHostNameType.Unknown)
        {
            reason = "主机格式无效。请使用完整域名、计算机名或 IPv4 地址。";
            return false;
        }

        if (kind == UriHostNameType.IPv6 || IPAddress.TryParse(host, out var ip) && ip.AddressFamily == AddressFamily.InterNetworkV6)
        {
            reason = "当前版本不接受 IPv6；slmgr 对 IPv6 地址中的冒号解析存在限制。";
            return false;
        }

        return true;
    }

    private static async Task<CommandResult> RunSlmgrAsync(string arguments)
    {
        if (!File.Exists(SlmgrPath))
            return new CommandResult(-1, string.Empty, $"未找到系统脚本：{SlmgrPath}");

        var startInfo = new ProcessStartInfo
        {
            FileName = "cscript.exe",
            Arguments = $"//Nologo //U \"{SlmgrPath}\" {arguments}",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.Unicode,
            StandardErrorEncoding = Encoding.Unicode,
            WorkingDirectory = Environment.GetFolderPath(Environment.SpecialFolder.System)
        };

        using var process = new Process { StartInfo = startInfo };
        process.Start();
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return new CommandResult(process.ExitCode, await stdout, await stderr);
    }

    private static string ReadString(RegistryKey? key, string name, string fallback)
        => key?.GetValue(name)?.ToString() is { Length: > 0 } value ? value : fallback;

    private static int ReadInt(RegistryKey? key, string name, int fallback)
        => int.TryParse(key?.GetValue(name)?.ToString(), out var value) ? value : fallback;

    private static string LicenseStatusText(int status) => status switch
    {
        0 => "未授权",
        1 => "已授权",
        2 => "初始宽限期",
        3 => "附加宽限期",
        4 => "非正版宽限期",
        5 => "通知状态",
        6 => "延长宽限期",
        _ => "未知"
    };

    private static string FormatGracePeriod(int status, int minutes)
    {
        if (status == 1 && minutes <= 0) return "永久 / 非 KMS 期限";
        if (minutes <= 0) return "—";
        var remaining = TimeSpan.FromMinutes(minutes);
        return remaining.TotalDays >= 1
            ? $"约 {Math.Ceiling(remaining.TotalDays):0} 天"
            : $"约 {Math.Ceiling(remaining.TotalHours):0} 小时";
    }
}
