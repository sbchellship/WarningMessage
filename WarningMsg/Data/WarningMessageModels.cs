using System.ComponentModel.DataAnnotations;

namespace WarningMsg.Data;

public sealed class WarningMessageRecord
{
    public int RecordId { get; set; }
    public string Vessel { get; set; } = string.Empty;
    public string VoyageNumber { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Charterer { get; set; } = string.Empty;
    public string PortName { get; set; } = string.Empty;
    public string PortType { get; set; } = string.Empty;
    public string Cargo { get; set; } = string.Empty;
    public decimal Qty { get; set; }
    public DateTime? AtaEta { get; set; }
    public DateTime? AtdEtd { get; set; }
    public DateTime Loadstamp { get; set; }

    [StringLength(500)]
    public string WarningMessage { get; set; } = string.Empty;
    public bool QaChecked { get; set; }
    public bool QaApproved { get; set; }
}

public sealed class WarningMessageUpdate
{
    public int RecordId { get; set; }

    [StringLength(500)]
    public string WarningMessage { get; set; } = string.Empty;
    public bool QaChecked { get; set; }
    public bool QaApproved { get; set; }
}

public sealed class WarningMessageSaveRequest
{
    public List<WarningMessageUpdate> Updates { get; set; } = [];
}