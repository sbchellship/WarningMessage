using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WarningMsg.Data;

namespace WarningMsg.Pages;

public class WarningMessagesModel(IWarningMessageRepository repository, ILogger<WarningMessagesModel> logger) : PageModel
{
    // Source list used by QryVsl dropdown in Section 1.
    private static readonly string[] ArrVsl =
    [
        "DARYA RAMA",
        "DARYA RAMA",
        "DARYA HEERA",
        "DARYA DIYA",
        "DARYA DIYA",
        "DARYA PRIYA",
        "DARYA NEETI",
        "DARYA VIDYA",
        "DARYA KOSHI",
        "DARYA NITYA",
        "DARYA SITA",
        "DARYA PREETI",
        "DARYA RAPTI",
        "DARYA RASHMI",
        "DARYA RUCHI",
        "DARYA KAVRI",
        "DARYA KRISHNA",
        "DARYA SINDHU",
        "DARYA MIRA",
        "DARYA MAHI",
        "DARYA TAPTI",
        "DARYA LACHMI",
        "DARYA GOMTI",
        "DARYA GOMTI",
        "DARYA SATYA",
        "DARYA JIYA"
    ];

    public IReadOnlyList<string> VesselOptions => ArrVsl;

    [BindProperty]
    public string QryVsl { get; set; } = ArrVsl[0];

    [BindProperty]
    public bool ChkLatestVoy { get; set; } = true;

    public IReadOnlyList<WarningMessageRecord> Records { get; private set; } = [];

    public void OnGet()
    {
        logger.LogDebug("WarningMessages page loaded.");
    }

    public async Task<IActionResult> OnPostQueryAsync(CancellationToken cancellationToken)
    {
        logger.LogDebug("Query requested. Vessel: {Vessel}, LatestVoyOnly: {LatestVoyOnly}", QryVsl, ChkLatestVoy);

        if (string.IsNullOrWhiteSpace(QryVsl))
        {
            logger.LogWarning("Query rejected: vessel was empty.");
            ModelState.AddModelError(nameof(QryVsl), "Please select a vessel.");
            return Page();
        }

        try
        {
            Records = await repository.QueryAsync(QryVsl, ChkLatestVoy, cancellationToken);
            logger.LogDebug("Query completed. Vessel: {Vessel}, ReturnedRows: {Count}", QryVsl, Records.Count);
            return Page();
        }
        catch (OperationCanceledException)
        {
            logger.LogWarning("Query cancelled by request pipeline.");
            throw;
        }
        catch (InvalidOperationException ex)
        {
            logger.LogError(ex, "Query failed due to configuration/provider issue.");
            ModelState.AddModelError(string.Empty, "Configuration error while querying database.");
            return Page();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected error while querying warning messages.");
            ModelState.AddModelError(string.Empty, "Unexpected database error while querying records.");
            return Page();
        }
    }

    public async Task<IActionResult> OnPostSaveAsync([FromBody] WarningMessageSaveRequest request, CancellationToken cancellationToken)
    {
        logger.LogDebug("Save requested. PayloadRecords: {Count}", request?.Updates?.Count ?? 0);

        if (request is null)
        {
            logger.LogWarning("Save rejected: request body was null.");
            return new JsonResult(new { success = false, message = "Invalid request payload." }) { StatusCode = 400 };
        }

        if (request.Updates.Count == 0)
        {
            logger.LogWarning("Save rejected: no update rows were provided.");
            return new JsonResult(new { success = false, message = "No records to update." }) { StatusCode = 400 };
        }

        foreach (var item in request.Updates)
        {
            if (item.WarningMessage.Length > 500)
            {
                logger.LogWarning("Save rejected: warning message exceeded max length. RecordId: {RecordId}", item.RecordId);
                return new JsonResult(new { success = false, message = "Warning message must be 500 characters or less." })
                {
                    StatusCode = 400
                };
            }
        }

        try
        {
            var updated = await repository.UpdateAsync(request.Updates, cancellationToken);
            logger.LogDebug("Save completed. InputRows: {InputRows}, DatabaseAffectedRows: {AffectedRows}", request.Updates.Count, updated);
            return new JsonResult(new { success = true, message = $"Updated {updated} record(s)." });
        }
        catch (OperationCanceledException)
        {
            logger.LogWarning("Save cancelled by request pipeline.");
            throw;
        }
        catch (InvalidOperationException ex)
        {
            logger.LogError(ex, "Save failed due to configuration/provider issue.");
            return new JsonResult(new { success = false, message = "Configuration error while saving records." }) { StatusCode = 500 };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to save warning message updates.");
            return new JsonResult(new { success = false, message = "Database update failed." }) { StatusCode = 500 };
        }
    }
}