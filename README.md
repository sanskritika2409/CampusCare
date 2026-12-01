# CampusCare 2.0

CampusCare is a campus complaint and maintenance portal built using ASP.NET Core 8, EF Core, SQLite (default) or SQL Server, JWT authentication, and a responsive HTML/CSS/JavaScript frontend.

## Roles and features
- **Student:** create complaints, upload photos, track status/history, and submit one 1–5 rating/comment after resolution.
- **Staff:** register with department/designation/employee ID; accounts remain pending until Admin approval; view and work on assigned complaints.
- **Admin:** complaint assignment, dashboard analytics, approve/reject staff applications, download complaint CSV, see overdue SLA complaints through API, and review feedback summary.
- Complaint SLA rules for overdue report: Urgent 4h, High 24h, Medium 48h, Low 72h.
- Complaint status history, filters, pagination, photo upload, Swagger, structured logging, error middleware, password hashing and role authorization.

## Run
1. Install .NET 8 SDK.
2. Open a terminal in this folder.
3. Run `dotnet restore`, then `dotnet run`.
4. Open the local URL shown in the terminal (usually http://localhost:5000 or https://localhost:5001). Swagger is available at `/swagger`.

The application uses SQLite by default and creates a database named `campuscare.db` on first run. Seeded demo credentials are listed in the login screen and DbSeeder. Change these before any real deployment.

### Existing database warning
The project currently initializes with `EnsureCreated()`, not migrations. If you have an old CampusCare database from before this upgrade, back it up and then remove/rename the old `campuscare.db` before running the upgraded project to create the new schema. This will reset local demo data. EF Core migrations should be adopted before production use.

### SQL Server
Edit `appsettings.json` and set `Database.Provider` to `SqlServer`, then use the configured SQL Server connection string or update it to your instance. This is intended for development/demo; configure secure secrets and a real database environment before deployment.

## Added APIs
- `POST /api/auth/register-staff` – staff self-registration (pending approval)
- `GET /api/admin/pending-staff` – pending staff list (Admin)
- `PUT /api/admin/staff/{id}/approve` – approve (Admin)
- `PUT /api/admin/staff/{id}/reject` – reject/remove pending account (Admin)
- `GET /api/reports/export.csv` – authenticated Admin complaint CSV download
- `GET /api/reports/sla-overdue` – Admin overdue complaints with priority-based SLA
- `POST /api/feedback/{complaintId}` – complaint owner rating/comment after resolution
- `GET /api/feedback/summary` – Admin feedback summary

## SQL learning examples
Run these in SQLite Browser's Execute SQL panel against `campuscare.db`:

```sql
SELECT * FROM Complaints ORDER BY CreatedAt DESC;
SELECT Status, COUNT(*) AS Total FROM Complaints GROUP BY Status;
SELECT Priority, COUNT(*) AS Total FROM Complaints GROUP BY Priority;
SELECT CategoryId, COUNT(*) AS Total FROM Complaints GROUP BY CategoryId ORDER BY Total DESC;
SELECT AssignedToId, COUNT(*) AS AssignedCount FROM Complaints WHERE AssignedToId IS NOT NULL GROUP BY AssignedToId;
SELECT * FROM Complaints WHERE Status NOT IN ('Resolved','Closed');
```

## Security & deployment note
This is a training/demo project, not a production-ready campus service. Use HTTPS, secret-managed JWT keys, hardened file-upload validation/storage, audit/security testing, migrations, backups, rate limiting, email verification, and appropriate privacy controls before real deployment.
