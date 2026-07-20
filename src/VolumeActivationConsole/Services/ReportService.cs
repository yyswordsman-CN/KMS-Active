using System.IO;
using System.Text;
using System.Text.Json;
using VolumeActivationConsole.Models;

namespace VolumeActivationConsole.Services;

public static class ReportService
{
    public static async Task ExportAsync(string filePath, ActivationSnapshot snapshot, string diagnostics)
    {
        var extension = Path.GetExtension(filePath).ToLowerInvariant();
        if (extension == ".json")
        {
            var payload = new
            {
                generatedAt = DateTimeOffset.Now,
                computer = Environment.MachineName,
                snapshot,
                diagnostics
            };
            var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(filePath, json, new UTF8Encoding(false));
            return;
        }

        var text = new StringBuilder()
            .AppendLine("Volume Activation Console - 诊断报告")
            .AppendLine(new string('=', 48))
            .AppendLine($"生成时间：{DateTime.Now:yyyy-MM-dd HH:mm:ss}")
            .AppendLine($"计算机：{Environment.MachineName}")
            .AppendLine($"系统：{snapshot.ProductName}")
            .AppendLine($"版本：{snapshot.DisplayVersion} / Build {snapshot.Build}")
            .AppendLine($"授权状态：{snapshot.LicenseStatus}")
            .AppendLine($"授权通道：{snapshot.ProductKeyChannel}")
            .AppendLine($"部分密钥：{snapshot.PartialProductKey}")
            .AppendLine($"剩余期限：{snapshot.ExpirationText}")
            .AppendLine($"配置 KMS：{snapshot.ConfiguredKmsHost}:{snapshot.ConfiguredKmsPort}")
            .AppendLine($"发现 KMS：{snapshot.DiscoveredKmsHost}:{snapshot.DiscoveredKmsPort}")
            .AppendLine()
            .AppendLine("原始诊断输出")
            .AppendLine(new string('-', 48))
            .AppendLine(diagnostics)
            .ToString();

        await File.WriteAllTextAsync(filePath, text, new UTF8Encoding(false));
    }
}
