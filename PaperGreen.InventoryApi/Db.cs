#nullable enable
using Microsoft.Extensions.Logging;
using Npgsql;
using NpgsqlTypes;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace PaperGreen.InventoryApi;

public static class Db
{
    public static DateOnly ParseBaseDate(string s)
    {
        if (!DateOnly.TryParseExact(
                s,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var d))
        {
            throw new ArgumentException("base_date must be yyyy-MM-dd");
        }

        return d;
    }

    public static async Task<List<InventorySnapshotRow>> QuerySnapshotRangeAsync(
        InventoryApiOptions options,
        DateOnly dateFrom,
        DateOnly dateTo,
        string? whCd,
        string? itemCode,
        ILogger? log,
        CancellationToken ct)
    {
        var rows = new List<InventorySnapshotRow>();
        var connString = BuildConnectionString(options);

        await using var conn = new NpgsqlConnection(connString);
        await conn.OpenAsync(ct);

        var sql = BuildInventoryQueryRangeSql(whCd, itemCode);

        await using var cmd = new NpgsqlCommand(sql, conn)
        {
            CommandTimeout = options.DbCommandTimeoutSeconds
        };

        cmd.Parameters.Add(new NpgsqlParameter("date_from", NpgsqlDbType.Date) { Value = dateFrom });
        cmd.Parameters.Add(new NpgsqlParameter("date_to", NpgsqlDbType.Date) { Value = dateTo });

        if (!string.IsNullOrWhiteSpace(whCd))
            cmd.Parameters.Add(new NpgsqlParameter("wh_cd", NpgsqlDbType.Text) { Value = whCd });

        if (!string.IsNullOrWhiteSpace(itemCode))
            cmd.Parameters.Add(new NpgsqlParameter("item_code", NpgsqlDbType.Text) { Value = itemCode });

        try
        {
            await using var reader = await cmd.ExecuteReaderAsync(ct);

            while (await reader.ReadAsync(ct))
            {
                rows.Add(new InventorySnapshotRow
                {
                    BaseDate = ReadBaseDate(reader, 0),
                    WhCd = reader.GetString(1),
                    ItemCode = reader.GetString(2),
                    Qty = reader.GetDecimal(3),
                    Version = reader.GetInt32(4),
                    SnapshotId = null,
                    IsManual = null,
                    Source = null,
                    Remark = null,
                    ManualLastBy = null,
                    ManualLastAt = null
                });
            }
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.QueryCanceled)
        {
            throw new TimeoutException(
                $"DB query timeout. statement exceeded {options.DbCommandTimeoutSeconds} seconds.",
                ex);
        }
        catch (NpgsqlException ex) when (ex.InnerException is TimeoutException)
        {
            throw new TimeoutException(
                "DB query timeout. connection or command exceeded configured timeout.",
                ex);
        }

        return rows;
    }

    public static async Task<InventoryCalculationSourceResponse> GetCalculationSourceAsync(
        InventoryApiOptions options,
        InventoryCalculationSourceRequest req,
        ILogger? log,
        CancellationToken ct)
    {
        var connString = BuildConnectionString(options);

        await using var conn = new NpgsqlConnection(connString);
        await conn.OpenAsync(ct);

        var baseDate = ParseBaseDate(req.BaseDate!);

        const string sql = """
select
  coalesce(sum(case when adjustment_type = 'ManualSaleDeduct' then abs(delta_qty) else 0 end), 0) as manual_sales_deduct_qty,
  coalesce(sum(case when adjustment_type = 'ManualStockAdjust' then delta_qty else 0 end), 0) as manual_stock_adjust_qty,
  (
    select a.actual_qty
      from public.actual_inventory_entry a
     where a.base_date = @base_date
       and a.wh_cd = @wh_cd
       and a.item_code = @item_code
     order by a.created_at desc, a.id desc
     limit 1
  ) as actual_stock_qty
from public.manual_inventory_adjustment m
where m.base_date = @base_date
  and m.wh_cd = @wh_cd
  and m.item_code = @item_code;
""";

        await using var cmd = new NpgsqlCommand(sql, conn)
        {
            CommandTimeout = options.DbCommandTimeoutSeconds
        };

        cmd.Parameters.Add(new NpgsqlParameter("base_date", NpgsqlDbType.Date) { Value = baseDate });
        cmd.Parameters.Add(new NpgsqlParameter("wh_cd", NpgsqlDbType.Text) { Value = req.WhCd! });
        cmd.Parameters.Add(new NpgsqlParameter("item_code", NpgsqlDbType.Text) { Value = req.ItemCode! });

        await using var reader = await cmd.ExecuteReaderAsync(ct);

        if (!await reader.ReadAsync(ct))
            return new InventoryCalculationSourceResponse();

        return new InventoryCalculationSourceResponse
        {
            ManualSalesDeductQty = reader.IsDBNull(0) ? 0m : reader.GetDecimal(0),
            ManualStockAdjustQty = reader.IsDBNull(1) ? 0m : reader.GetDecimal(1),
            ActualStockQty = reader.IsDBNull(2) ? null : reader.GetDecimal(2)
        };
    }

    public static async Task<ManualAdjustResponse> ManualAdjustAsync(
        InventoryApiOptions options,
        ManualAdjustRequest req,
        ILogger? log,
        CancellationToken ct)
    {
        var connString = BuildConnectionString(options);

        await using var conn = new NpgsqlConnection(connString);
        await conn.OpenAsync(ct);

        const string sql = """
select
  ok, duplicated, snapshot_id, qty, version
from public.pg_inventory_manual_adjust(
  p_request_id => @request_id,
  p_base_date => @base_date,
  p_wh_cd => @wh_cd,
  p_item_code => @item_code,
  p_delta_qty => @delta_qty,
  p_worker => @worker,
  p_expected_version => @expected_version,
  p_reason => @reason,
  p_note => @note,
  p_client_id => @client_id,
  p_adjustment_type => @adjustment_type
);
""";

        await using var cmd = new NpgsqlCommand(sql, conn)
        {
            CommandTimeout = options.DbCommandTimeoutSeconds
        };

        var baseDate = ParseBaseDate(req.BaseDate!);

        cmd.Parameters.Add(new NpgsqlParameter("request_id", NpgsqlDbType.Text) { Value = req.RequestId! });
        cmd.Parameters.Add(new NpgsqlParameter("base_date", NpgsqlDbType.Date) { Value = baseDate });
        cmd.Parameters.Add(new NpgsqlParameter("wh_cd", NpgsqlDbType.Text) { Value = req.WhCd! });
        cmd.Parameters.Add(new NpgsqlParameter("item_code", NpgsqlDbType.Text) { Value = req.ItemCode! });
        cmd.Parameters.Add(new NpgsqlParameter("delta_qty", NpgsqlDbType.Numeric) { Value = req.DeltaQty });
        cmd.Parameters.Add(new NpgsqlParameter("worker", NpgsqlDbType.Text) { Value = req.Worker! });
        cmd.Parameters.Add(new NpgsqlParameter("expected_version", NpgsqlDbType.Integer) { Value = (object?)req.ExpectedVersion ?? DBNull.Value });
        cmd.Parameters.Add(new NpgsqlParameter("reason", NpgsqlDbType.Text) { Value = (object?)req.Reason ?? DBNull.Value });
        cmd.Parameters.Add(new NpgsqlParameter("note", NpgsqlDbType.Text) { Value = (object?)req.Note ?? DBNull.Value });
        cmd.Parameters.Add(new NpgsqlParameter("client_id", NpgsqlDbType.Text) { Value = (object?)req.ClientId ?? DBNull.Value });
        cmd.Parameters.Add(new NpgsqlParameter("adjustment_type", NpgsqlDbType.Text) { Value = req.AdjustmentType! });

        try
        {
            await using var reader = await cmd.ExecuteReaderAsync(ct);

            if (!await reader.ReadAsync(ct))
                throw new InvalidOperationException("pg_inventory_manual_adjust returned no rows.");

            return new ManualAdjustResponse
            {
                Ok = reader.GetBoolean(0),
                Duplicated = reader.GetBoolean(1),
                SnapshotId = reader.IsDBNull(2) ? null : reader.GetString(2),
                Qty = reader.IsDBNull(3) ? null : reader.GetDecimal(3),
                Version = reader.IsDBNull(4) ? null : reader.GetInt32(4)
            };
        }
        catch (PostgresException pex)
        {
            log?.LogWarning(pex, "ManualAdjustAsync postgres exception occurred.");
            throw;
        }
    }

    public static async Task<ActualStockSaveResponse> SaveActualStockAsync(
        InventoryApiOptions options,
        ActualStockSaveRequest req,
        ILogger? log,
        CancellationToken ct)
    {
        var connString = BuildConnectionString(options);

        await using var conn = new NpgsqlConnection(connString);
        await conn.OpenAsync(ct);

        const string sql = """
select
  ok, duplicated, snapshot_id, qty, version
from public.pg_inventory_save_actual_stock(
  p_request_id => @request_id,
  p_base_date => @base_date,
  p_wh_cd => @wh_cd,
  p_item_code => @item_code,
  p_actual_qty => @actual_qty,
  p_worker => @worker,
  p_expected_version => @expected_version,
  p_note => @note,
  p_client_id => @client_id
);
""";

        await using var cmd = new NpgsqlCommand(sql, conn)
        {
            CommandTimeout = options.DbCommandTimeoutSeconds
        };

        var baseDate = ParseBaseDate(req.BaseDate!);

        cmd.Parameters.Add(new NpgsqlParameter("request_id", NpgsqlDbType.Text) { Value = req.RequestId! });
        cmd.Parameters.Add(new NpgsqlParameter("base_date", NpgsqlDbType.Date) { Value = baseDate });
        cmd.Parameters.Add(new NpgsqlParameter("wh_cd", NpgsqlDbType.Text) { Value = req.WhCd! });
        cmd.Parameters.Add(new NpgsqlParameter("item_code", NpgsqlDbType.Text) { Value = req.ItemCode! });
        cmd.Parameters.Add(new NpgsqlParameter("actual_qty", NpgsqlDbType.Numeric) { Value = req.ActualQty });
        cmd.Parameters.Add(new NpgsqlParameter("worker", NpgsqlDbType.Text) { Value = req.Worker! });
        cmd.Parameters.Add(new NpgsqlParameter("expected_version", NpgsqlDbType.Integer) { Value = (object?)req.ExpectedVersion ?? DBNull.Value });
        cmd.Parameters.Add(new NpgsqlParameter("note", NpgsqlDbType.Text) { Value = (object?)req.Note ?? DBNull.Value });
        cmd.Parameters.Add(new NpgsqlParameter("client_id", NpgsqlDbType.Text) { Value = (object?)req.ClientId ?? DBNull.Value });

        try
        {
            await using var reader = await cmd.ExecuteReaderAsync(ct);

            if (!await reader.ReadAsync(ct))
                throw new InvalidOperationException("pg_inventory_save_actual_stock returned no rows.");

            return new ActualStockSaveResponse
            {
                Ok = reader.GetBoolean(0),
                Duplicated = reader.GetBoolean(1),
                SnapshotId = reader.IsDBNull(2) ? null : reader.GetString(2),
                Qty = reader.IsDBNull(3) ? null : reader.GetDecimal(3),
                Version = reader.IsDBNull(4) ? null : reader.GetInt32(4)
            };
        }
        catch (PostgresException pex)
        {
            log?.LogWarning(pex, "SaveActualStockAsync postgres exception occurred.");
            throw;
        }
    }

    public static bool TryParseVersionConflict(PostgresException pex, out InventorySnapshotRow? current)
    {
        current = null;
        var msg = pex.MessageText ?? "";
        const string prefix = "VERSION_CONFLICT:";
        var i = msg.IndexOf(prefix, StringComparison.Ordinal);

        if (i < 0)
            return false;

        var json = msg[(i + prefix.Length)..].Trim();
        if (string.IsNullOrWhiteSpace(json))
            return true;

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            current = new InventorySnapshotRow
            {
                BaseDate = root.TryGetProperty("base_date", out var bd)
                    ? bd.GetDateTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                    : "",
                WhCd = root.TryGetProperty("wh_cd", out var wh) ? wh.GetString() ?? "" : "",
                ItemCode = root.TryGetProperty("item_code", out var it) ? it.GetString() ?? "" : "",
                Qty = root.TryGetProperty("qty", out var q) ? q.GetDecimal() : 0m,
                Version = root.TryGetProperty("version", out var v) ? v.GetInt32() : 0
            };

            return true;
        }
        catch
        {
            return true;
        }
    }

    private static string BuildInventoryQueryRangeSql(string? whCd, string? itemCode)
    {
        var sql = new StringBuilder(
            """
select
  base_date,
  wh_cd,
  item_code,
  qty,
  version
from public.inventory_snapshot
where base_date >= @date_from
  and base_date <= @date_to
""");

        if (!string.IsNullOrWhiteSpace(whCd))
            sql.AppendLine("  and wh_cd = @wh_cd");

        if (!string.IsNullOrWhiteSpace(itemCode))
            sql.AppendLine("  and item_code = @item_code");

        sql.AppendLine();
        sql.AppendLine("order by base_date, wh_cd, item_code;");

        return sql.ToString();
    }

    private static string ReadBaseDate(NpgsqlDataReader reader, int ordinal)
    {
        if (reader.GetFieldType(ordinal) == typeof(DateOnly))
        {
            return reader.GetFieldValue<DateOnly>(ordinal)
                .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        if (reader.GetFieldType(ordinal) == typeof(DateTime))
        {
            return reader.GetDateTime(ordinal)
                .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        return Convert.ToDateTime(reader.GetValue(ordinal), CultureInfo.InvariantCulture)
            .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    private static string BuildConnectionString(InventoryApiOptions options)
    {
        var csb = new NpgsqlConnectionStringBuilder(options.DbConn);

        if (csb.Timeout <= 0)
            csb.Timeout = options.DbConnectTimeoutSeconds;

        if (csb.CommandTimeout <= 0)
            csb.CommandTimeout = options.DbCommandTimeoutSeconds;

        csb.KeepAlive = Math.Max(csb.KeepAlive, 30);
        csb.Pooling = true;

        return csb.ConnectionString;
    }
}