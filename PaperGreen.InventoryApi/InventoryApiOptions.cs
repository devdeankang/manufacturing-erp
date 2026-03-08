#nullable enable

namespace PaperGreen.InventoryApi;

public sealed class InventoryApiOptions
{
    public string InternalToken { get; set; } = "";
    public string DbConn { get; set; } = "";
    public int DbConnectTimeoutSeconds { get; set; } = 15;
    public int DbCommandTimeoutSeconds { get; set; } = 30;
}