#nullable enable
namespace PaperGreen.Infrastructure.ECount;

public sealed class ECountOptions
{
    public required string CompanyNo { get; init; }
    public required string UserId { get; init; }
    public required string ApiCertKey { get; init; }
    public string LanType { get; init; } = "ko-KR";

    public string? ZoneOverride { get; init; }
}