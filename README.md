# Masareefy

**A complete Windows desktop application for personal expenses and monthly budgets**

Course project for **Modern Development Tools (CS312)** at **Misr University for Science & Technology**, built with **C#, Windows Forms and .NET 8**.

**Project status: complete within the defined academic scope.** The application integrates ADO.NET data access, account isolation, GDI+ reports, background CSV export and a working TCP server with multiple clients in one application.

**Submission materials:** [Illustrated documentation (PDF)](Documentation%20and%20Presentation/Masareefy-Documentation.pdf) · [Presentation (PowerPoint)](Documentation%20and%20Presentation/Masareefy-Presentation.pptx)

[Features](#features) · [Getting started](#getting-started) · [Architecture](#architecture) · [Database](#database) · [Background work and networking](#background-work-and-networking) · [Verification](#verification) · [Documentation](#documentation)

![Dashboard with synthetic presentation data](docs/screenshots/dashboard-en-final.jpg)

## Features

| Area | Implemented functionality |
|---|---|
| Accounts | Registration, sign-in, sign-out and password reset using a recovery code |
| Account isolation | Separate expenses, categories, budgets and reports for every account |
| Expenses | Create, read, update and delete records with amount, category and description validation |
| Search and filters | Keyword, date-range and category filters with result count and total |
| Categories and budgets | Category names, colors and monthly budgets with warning and exceeded indicators |
| Dashboard | Current-month total, leading category, budget usage, alerts and charts |
| Reports and GDI+ | Period selection, spending distribution, monthly totals and budget comparisons |
| CSV export | Filtered results exported in the background with progress and cancellation |
| TCP communication | Persistent connections, multiple simultaneous clients, messaging and server broadcasts |
| Expense notifications | A general notification after a successful expense addition when the application is connected |
| Localization | English and Arabic interfaces with LTR and RTL layouts |
| Status and diagnostics | Database connection status, account/device details, recovery actions and local error logging |
| Legacy data | Backup before migration, preservation of records and relationships, and explicit handling of ambiguous ownership |

## Technology

| Component | Implementation |
|---|---|
| Desktop | C#, .NET 8, Windows Forms |
| Financial data | SQL Server Express LocalDB and `Microsoft.Data.SqlClient` |
| Accounts | SQLite and `Microsoft.Data.Sqlite` |
| Data access | ADO.NET, typed parameters and explicit SQL transactions |
| Graphics | GDI+ through `System.Drawing` and custom `OnPaint` implementations |
| Background work | `Task.Run`, `async/await`, `Progress<int>` and `CancellationToken` |
| Networking | `TcpListener`, `TcpClient`, `NetworkStream` and UTF-8 messages |
| Synchronization | `lock`, `SemaphoreSlim`, `InvokeRequired` and `BeginInvoke` |
| Credential protection | Salted PBKDF2-SHA256 hashes and Windows DPAPI for the displayable recovery-code copy |

## Getting started

### Requirements

- Windows 10 or Windows 11.
- **To build:** .NET 8 SDK, or Visual Studio with the **.NET desktop development** workload and support for `net8.0-windows`.
- **For a framework-dependent application:** .NET 8 Windows Desktop Runtime.
- SQL Server Express LocalDB with the `MSSQLLocalDB` instance.
- Internet access to restore NuGet packages on the first build.

### Clone, build and run

```powershell
git clone https://github.com/Moooooooo22/Masareefy.git
cd Masareefy
sqllocaldb start MSSQLLocalDB
dotnet restore Masareefy.sln
dotnet build Masareefy.sln -c Release
dotnet run --project src/Masareefy -c Release
```

Alternatively, open `Masareefy.sln` in Visual Studio, set **Masareefy** as the startup project if needed, and press **F5**. The application initializes missing database structures automatically. Manual SQL setup is optional.

### First use

1. Choose the interface language on the sign-in screen.
2. Register with a username of 3–32 characters and a password of 8–128 characters. Keep the recovery code.
3. Create a category, choose its color and monthly budget, then add an expense.
4. Review the dashboard and reports, or filter and export the expense list.

New accounts start with an empty private ledger. The dashboard shows the current month, while reports support a selected period. Changing the interface language preserves user-entered category names, descriptions and notes.

## Architecture

```mermaid
flowchart TD
    Entry[Program] --> Login[LoginForm]
    Login --> Accounts[UserAccountStore]
    Accounts --> SQLite[(SQLite: Users)]
    Login --> Session[Session: UserId]
    Session --> Main[MainForm]
    Main --> Views[Views and Dialogs]
    Views --> Data[DatabaseService]
    Data --> SQL[(SQL Server LocalDB)]
    Views --> CSV[CsvExportService]
    CSV --> File[CSV File]
    Views --> Network[AppNetwork and TCP Services]
    Network <--> Clients[TCP Clients]
    Views --> Graphics[GDI+ Controls]
```

The application separates input dialogs and views from models, data access, export and networking services. Pages inherit from `BaseView`, custom controls override `OnPaint`, and owners release resources during cleanup. Views call static services directly, keeping the design appropriate for the project's size.

```text
Masareefy.sln
src/Masareefy/
  Program.cs           Startup and authentication lifecycle
  Forms/               Authentication, main window and data-entry dialogs
  Views/               Dashboard, Expenses, Categories, Reports and Server
  Models/              Expense, Category and chart data
  Helpers/             Database, accounts, session, localization and logging
  Controls/            Custom Windows Forms controls and GDI+ graphics
  Multithreading/      Background CSV export and safe UI dispatch
  Networking/          TCP framing, server, clients and notifications
database/              Schema, migrations, setup and inspection queries
docs/                  Technical documentation, validation and screenshots
Documentation and Presentation/
  Masareefy-Documentation.pdf  Illustrated application reference
  Masareefy-Presentation.pptx  10-slide presentation with transitions
tests/
  Masareefy.Checks/       Account isolation, migration, CRUD and UI checks
  Masareefy.Phase3Checks/ CSV, networking and responsive GUI checks
```

The **Masareefy** project contains the actual **Multithreading** and **Networking** source folders. Each file appears once in its project folder. The **Database** solution folder exposes the SQL scripts outside the C# project. **Documentation and Presentation** contains only the final PDF and PowerPoint, both available in the matching Visual Studio solution group. UI event handlers remain in `Views`.

See the [architecture reference](ARCH_EXPLAIN.md) for responsibilities, execution flows and OOP examples.

## Database

Financial records use **MasareefyDb** on SQL Server LocalDB. Accounts use a separate SQLite file. A persistent account GUID links the identities in both stores.

```text
Server=(localdb)\MSSQLLocalDB;Database=MasareefyDb;Integrated Security=True;TrustServerCertificate=True;Connect Timeout=3;
```

| Table | Purpose and constraints |
|---|---|
| `FinancialUsers` | Account GUID and username in SQL Server, without passwords |
| `Categories` | Owner, name, color and budget; unique name per owner and nonnegative budget |
| `Expenses` | Owner, date, description, category, amount and notes; positive amount and an owner-scoped relationship |
| `MonthlySummaries` | Monthly totals with a composite key of account, year and month |
| SQLite `Users` | Account identity and password/recovery verification data |

```mermaid
erDiagram
    FinancialUsers ||--o{ Categories : owns
    FinancialUsers ||--o{ Expenses : owns
    FinancialUsers ||--o{ MonthlySummaries : owns
    Categories ||--o{ Expenses : contains
```

Data access derives ownership from `Session.UserId`. Updates and deletes require both the record ID and its owner. The composite foreign key `(CategoryId, UserId)` prevents an expense from referencing another account's category. The `(UserId, Name)` constraint permits the same category name in different accounts.

Expenses remain the source of financial truth. Expense mutations rebuild that account's summaries within the same transaction. Monetary columns use `DECIMAL(18,2)` with explicitly configured command parameter precision and scale.

### ADO.NET and CRUD

| API | Actual use |
|---|---|
| `SqlConnection`, `SqlCommand` | SQL Server connections and commands |
| `ExecuteNonQuery` | Schema creation, inserts, updates and deletes |
| `ExecuteScalar` | A single total or value |
| `SqlDataReader` | Categories and statistical rows |
| `SqlDataAdapter`, `DataTable` | Loading expenses into memory |
| `SqlTransaction` | Consistent expense and summary updates |
| `SqliteConnection`, `SqliteCommand` | Local account operations |

Commands pass input through typed parameters. `using` statements release connections, commands and readers. Financial CRUD lives in `Helpers/DatabaseService.cs`, while `Helpers/UserAccountStore.cs` manages authentication.

### SQL files and migration

| File in `database/` | Responsibility |
|---|---|
| `Schema.sql` | Current tables for new installations |
| `AccountIsolation.sql` | Legacy schema migration and account ownership constraints |
| `AssignLegacyOwner.sql` | Reviewed assignment of unowned legacy records |
| `MasareefyDb.sql` | Optional manual setup using SQLCMD |
| `Users.SQLite.sql` | SQLite account schema reference |
| `StudyQueries.sql` | Read and consistency queries |
| `LiveDemo.sql` | An isolated test-database change inside a transaction ending with `ROLLBACK` |

Before legacy migration, the application backs up SQL Server and SQLite. It preserves record IDs, values, dates and relationships, and retains the previous summary snapshot in `LegacyMonthlySummaries`. Ambiguous legacy ownership stays preserved and hidden from new accounts until reviewed and assigned explicitly.

Optional manual setup, from the repository root:

```powershell
Push-Location database
sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -i MasareefyDb.sql
Pop-Location
```

This script needs `sqlcmd` or SQLCMD Mode for `:r` includes. The application embeds `Schema.sql` and `AccountIsolation.sql` without `GO` separators. Changing a `CREATE TABLE` statement alone does not migrate an existing table. See the [database reference](docs/DATABASE.md) for setup and migration details.

## Background work and networking

### CSV export

The expense view copies the filtered values into an independent snapshot on the UI thread, then calls `CsvExportService.ExportAsync`. The worker uses `Task.Run`, reports progress through `Progress<int>` and checks a `CancellationToken`, without accessing controls or sharing a SQL connection.

The CSV uses UTF-8 with a BOM, correct quoting for commas, quotes and line breaks, culture-independent numbers, and formula-prefix protection for text. The service publishes a completed temporary file only after success. Cancellation or failure removes the temporary file and preserves an existing destination. A cancellable 30 ms delay per distinct progress percentage adds approximately three seconds to a 100-row export for demonstrating cancellation; the pacing does not grow with every row in a larger export.

### TCP server and multiple clients

The server awaits `AcceptTcpClientAsync` and starts an independent handler for each connection. Receive loops remain active throughout the session. Incoming messages broadcast to connected clients, and the server can also send an unsolicited broadcast.

- One UTF-8 line per message, limited to **4096 characters**.
- A `lock` protects the client collection. Network I/O uses a snapshot outside the lock.
- `SemaphoreSlim` serializes writes on each connection.
- `UiDispatch.Post` and `BeginInvoke` marshal background events to the UI thread.
- Stop and shutdown cancel operations, close sockets and await the running tasks.

When connected, the application's client sends `EXPENSE_ADDED` after a successful expense addition. The notification contains the username and a general event description, without the amount, category or record ID. Financial ledgers remain private. A notification failure does not undo a saved expense.

### Run a two-client demonstration

1. Open **Server** and start the listener on port `5050`.
2. Choose **Open client window** twice. Connect both windows to `127.0.0.1` and the same port.
3. Send from each client and inspect the server log and both client histories.
4. Try **Server broadcast**, then disconnect one client while the other continues.
5. Select **Connect application**, add an expense in the expense page, and observe its notification.
6. Stop and restart the server, then reconnect the clients.

For a second computer on a trusted private LAN, enable LAN before starting the server and use the server computer's IPv4 address instead of `127.0.0.1`. Network and firewall settings must allow the connection. Each computer retains its own databases.

See the [background work and networking reference](docs/PHASE3.md) for the file map, protocol and synchronization details.

## Verification

| Verification group | Recorded result |
|---|---|
| Account isolation, migrations and fresh setup | **96 passing checks** on isolated databases |
| Regression after integration | **69 core checks rerun and passed** for two accounts, CRUD, migration and UI |
| CSV, networking and asynchronous GUI | **35 passing checks**, including actual client/server buttons in English and Arabic |
| Build and publish | Debug, Release and publish completed without warnings or errors in the recorded verification |

The 69 regression checks repeat part of the earlier suite. They are not an additional set of independent cases. Networking checks use real local TCP connections, two simultaneous clients, 100 concurrent messages, broadcasts, disconnects, reconnection and port/server error cases. CSV checks cover cancellation, preservation of the previous file, and a responsive Windows Forms window while exporting **500000 synthetic records**.

Run phase-three checks from the repository root:

```powershell
dotnet run --project tests/Masareefy.Phase3Checks -c Release
```

Run account checks with a new SQL database and SQLite path for each execution:

```powershell
$runId = Get-Date -Format 'yyyyMMddHHmmssfff'
$env:MASAREEFY_DATABASE = "MasareefyCheckValidation$runId"
$env:MASAREEFY_USERS_PATH = Join-Path $env:TEMP "Masareefy-check-users-$runId.db"
$env:MASAREEFY_BACKUP_DIR = Join-Path $env:TEMP "Masareefy-check-backups-$runId"
try {
    dotnet run --project tests/Masareefy.Checks -c Release
}
finally {
    Remove-Item Env:MASAREEFY_DATABASE
    Remove-Item Env:MASAREEFY_USERS_PATH
    Remove-Item Env:MASAREEFY_BACKUP_DIR
}
```

Account checks accept only database names beginning with `MasareefyCheck`. For the other scenarios, append `-- --ambiguous`, `-- --no-owner` or `-- --fresh` after configuring fresh paths. UI checks open windows, and test databases remain available for inspection.

Records: [data checks](docs/CHECK_RESULTS.txt), [CSV and network checks](docs/PHASE3_CHECK_RESULTS.txt), and [validation scope](docs/VALIDATION.md).

## Local storage and credential protection

| Location | Content |
|---|---|
| `%LOCALAPPDATA%\Masareefy\users.db` | SQLite accounts |
| `%LOCALAPPDATA%\Masareefy\language.txt` | Interface language preference |
| `%LOCALAPPDATA%\Masareefy\Backups` | Local migration backups |
| `%LOCALAPPDATA%\Masareefy\Logs\errors.log` | Handled runtime errors |

Password verification uses **PBKDF2-SHA256**, random salts and **600000 iterations**. Recovery codes have derived verification hashes. Windows DPAPI protects the displayable recovery-code copy for the current Windows account. The repository excludes actual account databases and personal expense records.

## Application screenshots

All screenshots below use synthetic demonstration data.

**Expense management**

![Expense management in English](docs/screenshots/expenses-en-final.jpg)

**Reports and custom GDI+ graphics**

![Reports and GDI+ graphics in English](docs/screenshots/reports-en-final.jpg)

**Connected TCP clients and notifications**

![TCP server and notification history in English](docs/screenshots/server-en-final.jpg)

## Publish

Framework-dependent output:

```powershell
dotnet publish src/Masareefy -c Release -o publish
```

Self-contained Windows x64 output:

```powershell
dotnet publish src/Masareefy -c Release -r win-x64 --self-contained true -o publish-win-x64
```

Both options require SQL Server LocalDB. Keep all publish-folder files together.

## Operating scope

This release completes the defined academic functionality. TCP communication targets the same computer or a trusted private LAN. It does not provide TLS, authenticated sender identities, financial replication or notification replay. Recorded network verification is local, without a physical two-computer LAN test.

Database operations and password derivation remain synchronous. CSV processing and asynchronous network waits leave the GUI responsive. Application account isolation does not restrict a local Windows administrator's direct access to LocalDB. Administrative roles and an end-user backup restore screen are outside the current scope. Production loads require separate evaluation.

## Documentation

| Reference | Content |
|---|---|
| [Project documentation (PDF)](Documentation%20and%20Presentation/Masareefy-Documentation.pdf) | Illustrated features, architecture, database, GDI+, CSV, TCP, setup and demonstration |
| [Presentation (PowerPoint)](Documentation%20and%20Presentation/Masareefy-Presentation.pptx) | 10 slides with application screenshots and native slide transitions |
| [Architecture](ARCH_EXPLAIN.md) | Responsibilities, execution flows and OOP |
| [Database](docs/DATABASE.md) | Storage, relationships, ADO.NET, transactions and migration |
| [Background work and networking](docs/PHASE3.md) | Implementation files, progress, cancellation, TCP and demonstrations |
| [Validation](docs/VALIDATION.md) | Test scenarios, recorded results and coverage |

The README is in English. Linked technical references retain their existing language.
