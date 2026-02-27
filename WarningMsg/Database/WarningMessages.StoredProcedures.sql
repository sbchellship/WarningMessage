CREATE OR ALTER PROCEDURE dbo.usp_WarningMessages_Query
    @QryVsl NVARCHAR(30),
    @ChkLatestVoy BIT
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH BaseData AS
    (
        SELECT
            w.RecordId,
            w.Vessel,
            w.VoyageNumber,
            w.[Type],
            w.Charterer,
            w.PortName,
            w.PortType,
            w.Cargo,
            w.Qty,
            w.AtaEta,
            w.AtdEtd,
            w.Loadstamp,
            w.WarningMessage,
            w.QaChecked,
            w.QaApproved,
            ROW_NUMBER() OVER (PARTITION BY w.Vessel ORDER BY w.VoyageNumber DESC, w.Loadstamp DESC) AS rn
        FROM dbo.WarningMessageRecords w
        WHERE w.Vessel = @QryVsl
    )
    SELECT
        RecordId,
        Vessel,
        VoyageNumber,
        [Type],
        Charterer,
        PortName,
        PortType,
        Cargo,
        Qty,
        AtaEta,
        AtdEtd,
        Loadstamp,
        WarningMessage,
        QaChecked,
        QaApproved
    FROM BaseData
    WHERE (@ChkLatestVoy = 0 OR rn = 1)
    ORDER BY Vessel ASC, VoyageNumber DESC, Loadstamp DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_WarningMessages_Update
    @RecordId INT,
    @WarningMessage NVARCHAR(500),
    @QaChecked BIT,
    @QaApproved BIT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.WarningMessageRecords
    SET
        WarningMessage = LEFT(ISNULL(@WarningMessage, N''), 500),
        QaChecked = @QaChecked,
        QaApproved = @QaApproved
    WHERE RecordId = @RecordId;
END
GO