using System.Collections.Generic;

namespace PaperGreen.Wpf.ViewModels.Inventory
{
    public enum ConflictChoice
    {
        UseErp,      // Ecount 데이터로 덮어쓰기
        KeepManual,  // 수기 유지
        KeepEdited   // 편집 유지
    }

    public class SyncConflict
    {
        public string Key { get; set; } = "";
        public InventoryRow Erp { get; set; } = new();
        public InventoryRow Local { get; set; } = new();

        public ConflictChoice DefaultChoice =>
            Local.IsEdited ? ConflictChoice.KeepEdited :
            Local.IsManual ? ConflictChoice.KeepManual :
            ConflictChoice.UseErp;
    }

    public class ErpSyncPlan
    {
        public List<InventoryRow> IncomingErpRows { get; set; } = new();
        public HashSet<string> IncomingKeys { get; set; } = new();
        public List<SyncConflict> Conflicts { get; set; } = new();

        // UI 1차 정책을 위한 저장소
        public Dictionary<string, ConflictChoice> ForcedChoiceByKey { get; } = new();

        // 결과 요약
        public int AppliedErpCount { get; set; }
        public int ExcludedCount { get; set; }
    }
}