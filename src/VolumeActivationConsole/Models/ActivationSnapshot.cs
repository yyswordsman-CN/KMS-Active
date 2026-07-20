namespace VolumeActivationConsole.Models;

public sealed class ActivationSnapshot
{
    public string ProductName { get; init; } = "未知 Windows 版本";
    public string EditionId { get; init; } = "—";
    public string DisplayVersion { get; init; } = "—";
    public string Build { get; init; } = "—";
    public int LicenseStatusCode { get; init; }
    public string LicenseStatus { get; init; } = "未知";
    public string ProductKeyChannel { get; init; } = "—";
    public string PartialProductKey { get; init; } = "—";
    public int GracePeriodRemainingMinutes { get; init; }
    public string ExpirationText { get; init; } = "—";
    public string ConfiguredKmsHost { get; init; } = "自动发现 / 未设置";
    public int ConfiguredKmsPort { get; init; } = 1688;
    public string DiscoveredKmsHost { get; init; } = "—";
    public int DiscoveredKmsPort { get; init; }
    public string ActivationId { get; init; } = "—";
    public DateTime CollectedAt { get; init; } = DateTime.Now;

    public bool IsLicensed => LicenseStatusCode == 1;
    public bool IsKmsClient => ProductKeyChannel.Contains("KMS", StringComparison.OrdinalIgnoreCase);
}
