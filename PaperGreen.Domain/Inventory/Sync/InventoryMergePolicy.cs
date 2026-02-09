#nullable enable
using System;
using System.Collections.Generic;

namespace PaperGreen.Domain.Inventory.Sync
{
    public static class InventoryMergePolicy
    {
        public static InventorySyncPlan BuildPlan(
            IReadOnlyCollection<InventoryRecord> existingLocal,
            IReadOnlyCollection<InventoryRecord> incomingErp)
        {
            if (existingLocal is null) throw new ArgumentNullException(nameof(existingLocal));
            if (incomingErp is null) throw new ArgumentNullException(nameof(incomingErp));

            var plan = new InventorySyncPlan();

            var localByKey = new Dictionary<InventoryMergeKey, InventoryRecord>();
            foreach (var local in existingLocal)
            {
                if (!localByKey.TryGetValue(local.Key, out var existing))
                {
                    localByKey[local.Key] = local;
                    continue;
                }

                if (existing.IsProtectedFromAutoOverwrite) continue;
                if (local.IsProtectedFromAutoOverwrite)
                    localByKey[local.Key] = local;
            }

            foreach (var erp in incomingErp)
            {
                plan.IncomingKeys.Add(erp.Key);

                if (!localByKey.TryGetValue(erp.Key, out var local))
                {
                    // 신규
                    plan.Apply.Add(new InventoryApplyItem(
                        Key: erp.Key,
                        Decision: InventoryMergeDecision.Add,
                        IncomingErp: erp,
                        ExistingLocal: null,
                        Diff: default,
                        Reason: "Local에 동일 키가 없어 신규로 추가"));
                    continue;
                }

                var diff = InventoryRecordDiff.Between(local, erp);

                if (!diff.HasAnyChange)
                {
                    // 유지
                    plan.Excluded.Add(new InventoryExcludedItem(
                        Key: erp.Key,
                        IncomingErp: erp,
                        ExistingLocal: local,
                        Diff: diff,
                        Reason: "ERP와 Local이 동일하여 유지(변경 없음)"));
                    continue;
                }

                if (local.IsProtectedFromAutoOverwrite)
                {
                    // 충돌
                    plan.Conflicts.Add(new InventoryConflictItem(
                        Key: erp.Key,
                        IncomingErp: erp,
                        ExistingLocal: local,
                        Diff: diff,
                        Reason: "Local이 수기/편집 데이터라 자동 덮어쓰기 금지 (충돌)"));
                    continue;
                }

                // 갱신
                plan.Apply.Add(new InventoryApplyItem(
                    Key: erp.Key,
                    Decision: InventoryMergeDecision.Update,
                    IncomingErp: erp,
                    ExistingLocal: local,
                    Diff: diff,
                    Reason: "Local이 ERP(비보호)이며 값이 달라 갱신"));
            }

            return plan;
        }
    }
}