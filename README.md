# WarningMsg

ASP.NET Core Razor Pages application for querying and updating warning message records by vessel.

## Features

- Query criteria section:
  - `QryVsl` dropdown from predefined `arrVsl`
  - `ChkLatestVoy` checkbox (default: `true`)
- Results section:
  - Tree/expand-collapse by vessel
  - Rows sorted by voyage and loadstamp descending
  - Read-only fields except:
    - `Warningmessage`
    - `QA checked`
    - `QA approved`
- AJAX submit for update-only saves
- Clear button restores last queried/saved values

## Project Structure

- `WarningMsg/Pages/WarningMessages.cshtml` - UI and client-side AJAX logic
- `WarningMsg/Pages/WarningMessages.cshtml.cs` - page handlers (`Query`, `Save`)
- `WarningMsg/Data/WarningMessageRepository.cs` - database query/update access
- `WarningMsg/Database/WarningMessages.StoredProcedures.sql` - required SQL objects

## Requirements

### Runtime / SDK

- .NET SDK 10.0+ for build/publish
- ASP.NET Core Runtime 10.0+ on host machine

### Database

- Microsoft SQL Server (or compatible endpoint that supports stored procedures)
- Existing table: `dbo.WarningMessageRecords`
- Required columns expected by app/procedures:
  - `RecordId` (INT, key)
  - `Vessel` (NVARCHAR(30))
  - `VoyageNumber` (NVARCHAR(2))
  - `Type` (NVARCHAR(5))
  - `Charterer` (NVARCHAR(100))
  - `PortName` (NVARCHAR(100))
  - `PortType` (NVARCHAR(30))
  - `Cargo` (NVARCHAR(30))
  - `Qty` (DECIMAL)
  - `AtaEta` (DATE/DATETIME, nullable)
  - `AtdEtd` (DATE/DATETIME, nullable)
  - `Loadstamp` (DATE/DATETIME)
  - `WarningMessage` (NVARCHAR(500), nullable)
  - `QaChecked` (BIT)
  - `QaApproved` (BIT)

## Database Setup

1. Connect to your SQL Server database.
2. Run script:
   - `WarningMsg/Database/WarningMessages.StoredProcedures.sql`
3. Ensure user account used by app has:
   - `EXECUTE` on procedures
   - `SELECT` and `UPDATE` permissions on `dbo.WarningMessageRecords`
4. No insert/delete permissions are required.

## Configuration

Set connection string in one of:

- `WarningMsg/appsettings.json`
- `WarningMsg/appsettings.Development.json`
- Environment variable override (recommended for production)

Connection key:

- `ConnectionStrings:DefaultConnection`

Example:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=YOUR_SERVER;Database=YOUR_DATABASE;Trusted_Connection=True;TrustServerCertificate=True"
  }
}
```

## Run Locally

From workspace root:

```powershell
dotnet restore .\WarningMsg\WarningMsg.csproj
dotnet build .\WarningMsg\WarningMsg.csproj
dotnet run --project .\WarningMsg\WarningMsg.csproj
```

Open the URL shown in terminal and navigate to `/WarningMessages`.

## Publish and Host (IIS)

### 1) Publish

```powershell
dotnet publish .\WarningMsg\WarningMsg.csproj -c Release -o .\publish
```

### 2) Server prerequisites

- Install **.NET Hosting Bundle** matching target runtime
- IIS role with ASP.NET Core module support

### 3) Deploy

- Copy published output from `publish` folder to server path
- Create IIS Application Pool:
  - `No Managed Code`
- Create IIS Site or Application pointing to publish folder
- Set environment variable for connection string (recommended)
- Grant file permissions for IIS app pool identity to read app files

### 4) Verify

- Browse site root and `/WarningMessages`
- Confirm query and save operations
- Check server logs/Event Viewer if startup fails

## Debug and Logging

- Server-side debug/error logs were added in:
  - query flow
  - save flow
  - database repository operations
- Client-side debug/error logs are available in browser console for AJAX save/clear actions.

## Security Notes

- App only performs query and update operations.
- No insert or delete handlers are implemented.
- Anti-forgery token is included in form and sent in AJAX save request.

## Troubleshooting

- **Connection string missing**
  - Ensure `ConnectionStrings:DefaultConnection` is configured.
- **DB provider error**
  - Verify SQL provider availability on host and DB connectivity.
- **Stored procedure not found**
  - Re-run `WarningMessages.StoredProcedures.sql` in target database.
- **Save returns 500**
  - Check app logs and SQL permissions (`EXECUTE`, `UPDATE`).
