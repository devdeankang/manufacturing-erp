#nullable enable

namespace PaperGreen.Infrastructure.InventoryApi
{
    public sealed class InventoryApiOptions
    {
        public string BaseUrl { get; set; } = "";
        public string InternalToken { get; set; } = "";
        public int TimeoutSeconds { get; set; } = 20;
    }
}