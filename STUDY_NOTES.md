# Study notes (for the presentation and Q&A)

Read this once before the demo. Everything in the project maps to a module in the HCL syllabus.

## 1. The 60-second explanation

"CampusCare lets students raise hostel or campus complaints. An admin assigns each complaint to
a staff member, the staff member works on it and marks it resolved, and the student confirms and
closes it. Every status change is stored in a history table, so we have a full audit trail. The
admin dashboard uses LINQ queries to show complaints by category, average resolution time and
staff workload. It is an ASP.NET Core Web API with EF Core and JWT, and a simple Bootstrap front end."

## 2. What happens when a student clicks "Submit complaint"

1. `app.js` sends `POST /api/complaints` with the JWT in the `Authorization` header (fetch API).
2. `UseAuthentication` reads the token and builds the user (id and role claims).
3. `ComplaintsController.Create` is allowed only for the Student role, and data annotations on
   `ComplaintRequest` validate the body. A bad body returns 400 in our JSON error format.
4. The controller calls `ComplaintService.CreateAsync`, which checks the category exists, creates
   the `Complaint` with status Raised and adds the first `StatusHistory` row.
5. `SaveChangesAsync` writes both rows in one transaction.
6. The API returns 201 Created with the complaint, and the UI refreshes the list.

This is the "Form to HTTP service to Controller to Service to EF Core to DB to Response to UI" flow
from the Full-Stack Integration module.

## 3. Where each syllabus topic is used

| Syllabus topic | Where to point in the code |
|----------------|----------------------------|
| OOP, interfaces | `IComplaintService` and `ComplaintService`, `AppException` extends `Exception` |
| Records | `DTOs/*.cs` (`ComplaintDetail`, `PagedResult`, `ApiError`) |
| Collections | `NextStep` dictionary in `ComplaintService` holds the workflow |
| Generics | `PagedResult<T>` |
| LINQ | `ReportService` (GroupBy, Count, Average, Select), filters in `GetAllAsync` |
| async/await | every service and controller method, plus photo upload (`CopyToAsync`) |
| Exception handling | `AppException` plus `ExceptionMiddleware` |
| File handling | `SavePhotoAsync` |
| Configuration | `appsettings.json`, provider switch in `Program.cs` |
| SQL and constraints | `Database/schema.sql` (PK, FK, UNIQUE, CHECK, indexes) |
| EF Core | `AppDbContext` (relationships, enum conversion, indexes), `Include` and `ThenInclude` |
| REST and status codes | 200, 201, 400, 401, 403, 404, 409, 500 |
| Validation | data annotations in `DTOs`, custom model-state response in `Program.cs` |
| Swagger / OpenAPI | `AddSwaggerGen` with a Bearer security scheme |
| JWT and roles | `TokenService`, `AddJwtBearer`, `[Authorize(Roles = ...)]` |
| CORS | `AddCors` policy in `Program.cs` |
| Logging (Serilog) | `UseSerilog` in `Program.cs`, `_logger.LogInformation` in services |
| Dependency injection | `AddScoped` / `AddSingleton` in `Program.cs`, constructor injection everywhere |
| SOLID | controllers only route (SRP), services depend on interfaces (DIP) |
| Bootstrap / JS / fetch | `wwwroot/` |

## 4. Likely questions and short answers

**Why do you have DTOs instead of returning the entities?**
Entities have things the client should never see (like the password hash) and circular references
between objects. DTOs expose only what the UI needs.

**How do you stop a student from opening another student's complaint?**
The list query filters by `CreatedById`, and `GetByIdAsync` checks ownership and throws a 403.
The check is in the service, so it is enforced no matter which controller calls it.

**How do you stop someone from skipping the workflow, for example Raised to Closed?**
`NextStep` is a dictionary of the only legal next status. If the requested status is not the
next one, the service throws a 400.

**What is the difference between authentication and authorization?**
Authentication is proving who you are (login and JWT). Authorization is what you are allowed to do
(roles and ownership checks).

**What is in the JWT?**
User id, name and role, plus issuer, audience and expiry, signed with an HMAC-SHA256 key. The server
validates the signature on every request, so the client cannot change its role.

**Why BCrypt and not SHA-256?**
BCrypt is deliberately slow and adds a random salt per password, which makes brute-force attacks
much harder.

**Why async/await?**
The thread is released while the database or disk is working, so the server can handle more
requests with the same threads.

**How is pagination done?**
`Skip((page - 1) * pageSize).Take(pageSize)` after the filters, and a separate `CountAsync` for the
total so the UI can show page numbers.

**What does `AsNoTracking` do?**
For read-only queries EF does not keep track of the entities, which is faster and uses less memory.

**Why `DeleteBehavior.Restrict`?**
Deleting a user or category must never silently delete complaints. The audit history is the only
thing that cascades, and only when its own complaint is deleted.

**What would you improve?**
Migrations, unit tests for the workflow, notifications, refresh tokens, and moving the JWT key
to a secret store.

## 5. Quick demo script (about 4 minutes)

1. Open the app and log in as **Aman (student)**. Click New complaint, fill it in, add a photo, submit.
2. Open it and show the status bar and the history (only "Raised" so far).
3. Log out, log in as **Admin**. Open the new complaint and assign **Ravi**.
4. Show the Dashboard: charts, overdue count, staff workload.
5. Log in as **Ravi (staff)**. He sees only his jobs. Start work, then mark resolved with a note.
6. Back as **Aman**, open the complaint, confirm and close. Show the full history.
7. Open `/swagger`, authorize with a token, and try an illegal move (for example Closed again) to show the 400.
8. Mention the search, filters and pagination on the list.

## 6. Manual test checklist (for the "Testing" slot)

- [ ] Register a new student, and registering the same email again gives a 409.
- [ ] Login with a wrong password gives 401 with a generic message.
- [ ] Student cannot see another student's complaint (403).
- [ ] Student calling the assign endpoint gets 403.
- [ ] Raised straight to Resolved gives 400.
- [ ] Marking Resolved without a note gives 400.
- [ ] Uploading a `.exe` or a file larger than 2 MB is rejected.
- [ ] Search, status filter, and Next / Previous page work.
- [ ] Dashboard numbers change after closing a complaint.
