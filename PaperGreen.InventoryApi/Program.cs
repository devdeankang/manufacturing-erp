#nullable enable
using Microsoft.AspNetCore.Http.Json;
using PaperGreen.InventoryApi;
using System.Globalization;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<JsonOptions>(opt =>
{
    opt.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
    opt.SerializerOptions.DictionaryKeyPolicy = JsonNamingPolicy.SnakeCaseLower;
    opt.SerializerOptions.PropertyNameCaseInsensitive = true;
});

static string Env(string key) => (Environment.GetEnvironmentVariable(key) ?? "").Trim();

static int EnvInt(string key, int fallback)
{
    var raw = Env(key);
    return int.TryParse(raw, out var value) && value > 0 ? value : fallback;
}

var options = new InventoryApiOptions
{
    InternalToken = Env("PG_INTERNAL_TOKEN"),
    DbConn = Env("PG_DB_CONN"),
    DbConnectTimeoutSeconds = EnvInt("PG_DB_CONNECT_TIMEOUT_SECONDS", 15),
    DbCommandTimeoutSeconds = EnvInt("PG_DB_COMMAND_TIMEOUT_SECONDS", 30)
};

if (string.IsNullOrWhiteSpace(options.InternalToken))
    throw new InvalidOperationException("PG_INTERNAL_TOKEN is required.");

if (string.IsNullOrWhiteSpace(options.DbConn))
    throw new InvalidOperationException("PG_DB_CONN is required.");

var app = builder.Build();

app.Use(async (ctx, next) =>
{
    if (ctx.Request.Path.StartsWithSegments("/health"))
    {
        await next();
        return;
    }

    if (!ctx.Request.Headers.TryGetValue("x-pg-token", out var token) ||
        token.Count == 0 ||
        token[0] != options.InternalToken)
    {
        ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        await ctx.Response.WriteAsJsonAsync(new { ok = false, error = "unauthorized" });
        return;
    }

    await next();
});

app.MapGet("/health", () => Results.Ok(new
{
    ok = true,
    db_connect_timeout_seconds = options.DbConnectTimeoutSeconds,
    db_command_timeout_seconds = options.DbCommandTimeoutSeconds
}));

app.MapPost("/inventory/query", async (InventoryQueryRequest req, ILoggerFactory loggerFactory, CancellationToken ct) =>
{
    var log = loggerFactory.CreateLogger("InventoryQueryEndpoint");

    try
    {
        if (string.IsNullOrWhiteSpace(req.DateFrom))
            return Results.BadRequest(new { ok = false, error = "date_from is required" });

        if (string.IsNullOrWhiteSpace(req.DateTo))
            return Results.BadRequest(new { ok = false, error = "date_to is required" });

        if (!DateOnly.TryParseExact(req.DateFrom, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dateFrom))
            return Results.BadRequest(new { ok = false, error = "date_from format must be yyyy-MM-dd" });

        if (!DateOnly.TryParseExact(req.DateTo, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dateTo))
            return Results.BadRequest(new { ok = false, error = "date_to format must be yyyy-MM-dd" });

        if (dateFrom > dateTo)
            return Results.BadRequest(new { ok = false, error = "date_from must be less than or equal to date_to" });

        var wh = string.IsNullOrWhiteSpace(req.WhCd) ? null : req.WhCd.Trim();
        var item = string.IsNullOrWhiteSpace(req.ItemCode) ? null : req.ItemCode.Trim();

        var rows = await Db.QuerySnapshotRangeAsync(
            options,
            dateFrom,
            dateTo,
            wh,
            item,
            log,
            ct);

        return Results.Ok(new InventoryQueryResponse
        {
            Ok = true,
            Rows = rows
        });
    }
    catch (TimeoutException tex)
    {
        log.LogError(tex, "POST /inventory/query timeout");
        return Results.Problem(
            detail: tex.Message,
            statusCode: StatusCodes.Status504GatewayTimeout,
            title: "inventory/query timeout");
    }
    catch (Exception ex)
    {
        log.LogError(ex, "POST /inventory/query failed");
        return Results.Problem(ex.ToString(), statusCode: 500);
    }
});

app.MapPost("/inventory/calculation-source", async (InventoryCalculationSourceRequest req, ILoggerFactory loggerFactory, CancellationToken ct) =>
{
    var log = loggerFactory.CreateLogger("InventoryCalculationSourceEndpoint");

    if (string.IsNullOrWhiteSpace(req.BaseDate))
        return Results.BadRequest(new { ok = false, error = "base_date is required" });

    if (!DateOnly.TryParseExact(req.BaseDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
        return Results.BadRequest(new { ok = false, error = "base_date format must be yyyy-MM-dd" });

    if (string.IsNullOrWhiteSpace(req.WhCd))
        return Results.BadRequest(new { ok = false, error = "wh_cd is required" });

    if (string.IsNullOrWhiteSpace(req.ItemCode))
        return Results.BadRequest(new { ok = false, error = "item_code is required" });

    req.WhCd = req.WhCd.Trim();
    req.ItemCode = req.ItemCode.Trim();

    try
    {
        var res = await Db.GetCalculationSourceAsync(options, req, log, ct);
        return Results.Ok(res);
    }
    catch (Exception ex)
    {
        log.LogError(ex, "POST /inventory/calculation-source failed");
        return Results.Problem(ex.ToString(), statusCode: 500);
    }
});

app.MapPost("/inventory/manual-adjust", async (ManualAdjustRequest req, ILoggerFactory loggerFactory, CancellationToken ct) =>
{
    var log = loggerFactory.CreateLogger("InventoryManualAdjustEndpoint");

    if (string.IsNullOrWhiteSpace(req.RequestId))
        return Results.BadRequest(new { ok = false, error = "request_id is required" });

    if (string.IsNullOrWhiteSpace(req.BaseDate))
        return Results.BadRequest(new { ok = false, error = "base_date is required" });

    if (!DateOnly.TryParseExact(req.BaseDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
        return Results.BadRequest(new { ok = false, error = "base_date format must be yyyy-MM-dd" });

    if (string.IsNullOrWhiteSpace(req.WhCd))
        return Results.BadRequest(new { ok = false, error = "wh_cd is required" });

    if (string.IsNullOrWhiteSpace(req.ItemCode))
        return Results.BadRequest(new { ok = false, error = "item_code is required" });

    if (string.IsNullOrWhiteSpace(req.Worker))
        return Results.BadRequest(new { ok = false, error = "worker is required" });

    if (req.DeltaQty == 0)
        return Results.BadRequest(new { ok = false, error = "delta_qty must not be 0" });

    req.RequestId = req.RequestId.Trim();
    req.WhCd = req.WhCd.Trim();
    req.ItemCode = req.ItemCode.Trim();
    req.Worker = req.Worker.Trim();
    req.ItemName = string.IsNullOrWhiteSpace(req.ItemName) ? null : req.ItemName.Trim();
    req.ClientId = string.IsNullOrWhiteSpace(req.ClientId) ? null : req.ClientId.Trim();
    req.Reason = string.IsNullOrWhiteSpace(req.Reason) ? null : req.Reason.Trim();
    req.Note = string.IsNullOrWhiteSpace(req.Note) ? null : req.Note.Trim();
    req.AdjustmentType = string.IsNullOrWhiteSpace(req.AdjustmentType) ? "ManualSaleDeduct" : req.AdjustmentType.Trim();

    try
    {
        var res = await Db.ManualAdjustAsync(options, req, log, ct);
        return Results.Ok(res);
    }
    catch (Exception ex)
    {
        log.LogError(ex, "POST /inventory/manual-adjust failed");
        return Results.Problem(ex.ToString(), statusCode: 500);
    }
});

app.MapPost("/inventory/actual-stock/save", async (ActualStockSaveRequest req, ILoggerFactory loggerFactory, CancellationToken ct) =>
{
    var log = loggerFactory.CreateLogger("InventoryActualStockSaveEndpoint");

    if (string.IsNullOrWhiteSpace(req.RequestId))
        return Results.BadRequest(new { ok = false, error = "request_id is required" });

    if (string.IsNullOrWhiteSpace(req.BaseDate))
        return Results.BadRequest(new { ok = false, error = "base_date is required" });

    if (!DateOnly.TryParseExact(req.BaseDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
        return Results.BadRequest(new { ok = false, error = "base_date format must be yyyy-MM-dd" });

    if (string.IsNullOrWhiteSpace(req.WhCd))
        return Results.BadRequest(new { ok = false, error = "wh_cd is required" });

    if (string.IsNullOrWhiteSpace(req.ItemCode))
        return Results.BadRequest(new { ok = false, error = "item_code is required" });

    if (string.IsNullOrWhiteSpace(req.Worker))
        return Results.BadRequest(new { ok = false, error = "worker is required" });

    if (req.ActualQty < 0)
        return Results.BadRequest(new { ok = false, error = "actual_qty must be >= 0" });

    req.RequestId = req.RequestId.Trim();
    req.WhCd = req.WhCd.Trim();
    req.ItemCode = req.ItemCode.Trim();
    req.Worker = req.Worker.Trim();
    req.ItemName = string.IsNullOrWhiteSpace(req.ItemName) ? null : req.ItemName.Trim();
    req.ClientId = string.IsNullOrWhiteSpace(req.ClientId) ? null : req.ClientId.Trim();
    req.Note = string.IsNullOrWhiteSpace(req.Note) ? null : req.Note.Trim();

    try
    {
        var res = await Db.SaveActualStockAsync(options, req, log, ct);
        return Results.Ok(res);
    }
    catch (Exception ex)
    {
        log.LogError(ex, "POST /inventory/actual-stock/save failed");
        return Results.Problem(ex.ToString(), statusCode: 500);
    }
});

app.Run();