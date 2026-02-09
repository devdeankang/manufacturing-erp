#nullable enable
namespace PaperGreen.Domain.Inventory.Sync
{
    // 병합(Upsert) 결정
    public enum InventoryMergeDecision
    {
        Add = 0,        // 신규
        Update = 1,     // 갱신
        Keep = 2,       // 유지
        Conflict = 3,   // 충돌
        Excluded = 4    // 정책상 제외
    }
}