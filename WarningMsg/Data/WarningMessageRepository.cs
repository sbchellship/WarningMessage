using System.Data;
using System.Data.Common;

namespace WarningMsg.Data;

public interface IWarningMessageRepository
{
    Task<IReadOnlyList<WarningMessageRecord>> QueryAsync(string vessel, bool latestVoyOnly, CancellationToken cancellationToken);
    Task<int> UpdateAsync(IReadOnlyList<WarningMessageUpdate> updates, CancellationToken cancellationToken);
}

public sealed class WarningMessageRepository(IConfiguration configuration, ILogger<WarningMessageRepository> logger) : IWarningMessageRepository
{
    private readonly string _connectionString = configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");

    public async Task<IReadOnlyList<WarningMessageRecord>> QueryAsync(string vessel, bool latestVoyOnly, CancellationToken cancellationToken)
    {
        // Query records using stored procedure and return full row set for the selected vessel.
        var result = new List<WarningMessageRecord>();

        logger.LogDebug("Starting DB query. Vessel: {Vessel}, LatestVoyOnly: {LatestVoyOnly}", vessel, latestVoyOnly);

        try
        {
            await using var connection = CreateConnection();
            await connection.OpenAsync(cancellationToken);

            await using var command = connection.CreateCommand();
            command.CommandText = "dbo.usp_WarningMessages_Query";
            command.CommandType = CommandType.StoredProcedure;
            AddParameter(command, "@QryVsl", DbType.String, vessel);
            AddParameter(command, "@ChkLatestVoy", DbType.Boolean, latestVoyOnly);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);

            while (await reader.ReadAsync(cancellationToken))
            {
                var record = new WarningMessageRecord
                {
                    RecordId = reader.GetInt32(reader.GetOrdinal("RecordId")),
                    Vessel = reader.GetString(reader.GetOrdinal("Vessel")),
                    VoyageNumber = reader.GetString(reader.GetOrdinal("VoyageNumber")),
                    Type = reader.GetString(reader.GetOrdinal("Type")),
                    Charterer = reader.GetString(reader.GetOrdinal("Charterer")),
                    PortName = reader.GetString(reader.GetOrdinal("PortName")),
                    PortType = reader.GetString(reader.GetOrdinal("PortType")),
                    Cargo = reader.GetString(reader.GetOrdinal("Cargo")),
                    Qty = reader.GetDecimal(reader.GetOrdinal("Qty")),
                    AtaEta = reader.IsDBNull(reader.GetOrdinal("AtaEta"))
                        ? null
                        : reader.GetDateTime(reader.GetOrdinal("AtaEta")),
                    AtdEtd = reader.IsDBNull(reader.GetOrdinal("AtdEtd"))
                        ? null
                        : reader.GetDateTime(reader.GetOrdinal("AtdEtd")),
                    Loadstamp = reader.GetDateTime(reader.GetOrdinal("Loadstamp")),
                    WarningMessage = reader.IsDBNull(reader.GetOrdinal("WarningMessage"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("WarningMessage")),
                    QaChecked = reader.GetBoolean(reader.GetOrdinal("QaChecked")),
                    QaApproved = reader.GetBoolean(reader.GetOrdinal("QaApproved"))
                };

                result.Add(record);
            }

            logger.LogDebug("DB query completed. Vessel: {Vessel}, ReturnedRows: {Count}", vessel, result.Count);
            return result;
        }
        catch (OperationCanceledException)
        {
            logger.LogWarning("DB query was cancelled. Vessel: {Vessel}", vessel);
            throw;
        }
        catch (DbException ex)
        {
            logger.LogError(ex, "DB query failed for vessel {Vessel}.", vessel);
            throw;
        }
        catch (InvalidOperationException ex)
        {
            logger.LogError(ex, "Provider/connection setup failed while querying vessel {Vessel}.", vessel);
            throw;
        }
    }

    public async Task<int> UpdateAsync(IReadOnlyList<WarningMessageUpdate> updates, CancellationToken cancellationToken)
    {
        if (updates.Count == 0)
        {
            logger.LogDebug("Update skipped because no rows were provided.");
            return 0;
        }

        logger.LogDebug("Starting DB update for {Count} row(s).", updates.Count);

        try
        {
            await using var connection = CreateConnection();
            await connection.OpenAsync(cancellationToken);

            var affected = 0;
            foreach (var update in updates)
            {
                // Update operation is intentionally restricted to editable fields only.
                await using var command = connection.CreateCommand();
                command.CommandText = "dbo.usp_WarningMessages_Update";
                command.CommandType = CommandType.StoredProcedure;

                AddParameter(command, "@RecordId", DbType.Int32, update.RecordId);
                AddParameter(command, "@WarningMessage", DbType.String, update.WarningMessage ?? string.Empty);
                AddParameter(command, "@QaChecked", DbType.Boolean, update.QaChecked);
                AddParameter(command, "@QaApproved", DbType.Boolean, update.QaApproved);

                affected += await command.ExecuteNonQueryAsync(cancellationToken);
            }

            logger.LogDebug("DB update completed. InputRows: {InputRows}, AffectedRows: {AffectedRows}", updates.Count, affected);
            return affected;
        }
        catch (OperationCanceledException)
        {
            logger.LogWarning("DB update was cancelled.");
            throw;
        }
        catch (DbException ex)
        {
            logger.LogError(ex, "DB update failed for {Count} row(s).", updates.Count);
            throw;
        }
        catch (InvalidOperationException ex)
        {
            logger.LogError(ex, "Provider/connection setup failed during update.");
            throw;
        }
    }

    private DbConnection CreateConnection()
    {
        var factory = GetFactory();
        var connection = factory.CreateConnection() ?? throw new InvalidOperationException("Failed to create database connection.");
        connection.ConnectionString = _connectionString;
        return connection;
    }

    private static DbProviderFactory GetFactory()
    {
        try
        {
            // Prefer Microsoft provider where available.
            return DbProviderFactories.GetFactory("Microsoft.Data.SqlClient");
        }
        catch (ArgumentException)
        {
            // Fallback to System provider for environments without extra package restore.
            return DbProviderFactories.GetFactory("System.Data.SqlClient");
        }
    }

    private static void AddParameter(DbCommand command, string name, DbType dbType, object? value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.DbType = dbType;
        parameter.Value = value ?? DBNull.Value;
        command.Parameters.Add(parameter);
    }
}