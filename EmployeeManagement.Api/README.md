# Employee Management API

A beginner-friendly ASP.NET Core Web API targeting .NET 10, using SQL Server and EF Core Code First migrations.

## Project structure

```text
EmployeeManagement.Api/
  Controllers/       HTTP endpoints and authorization
  Data/              EF Core context and startup database initialization
  Interfaces/        Small service/repository contracts
  Middleware/        Safe API exception handling
  Migrations/        EF Core Code First migrations
  Models/
    Dtos/            Validated API request/response types
    Entities/        SQL Server entities
  Repositories/      Employee data queries
  Scripts/           SQL Server database creation script
  Services/          Authentication, password hashing and JWT services
```

## Prerequisites

- .NET 10 SDK
- SQL Server Express (or another SQL Server configured through the connection string)
- The project-local `dotnet-ef` tool (restore it with `dotnet tool restore`)

## Database setup

The current default connection string uses SQL Server Express at `DESKTOP-8J40AMB\SQLEXPRESS` and database `Kritika_EmployeeManagement`, matching `appsettings.json`. To create the database explicitly, run `Scripts/CreateDatabase.sql` in SQL Server Management Studio. For another server or LocalDB, replace `ConnectionStrings:DefaultConnection` in app settings or set `ConnectionStrings__DefaultConnection` as an environment variable.

Restore the project-local EF command-line tool and apply the Code First migrations from the project directory:

```powershell
dotnet tool restore
dotnet ef database update
```

The API also applies migrations on startup. All tables and SQL constraints/indexes use the `Kritika_` prefix.

## Configure secrets and start

The project is configured for .NET user-secrets. From this project directory, create a private JWT signing key and set the first Admin credentials. User-secrets are stored outside the project and are not committed:

```powershell
$bytes = New-Object byte[] 48
$rng = [Security.Cryptography.RandomNumberGenerator]::Create()
$rng.GetBytes($bytes)
dotnet user-secrets set "Jwt:SigningKey" ([Convert]::ToBase64String($bytes))
$rng.Dispose()
dotnet user-secrets set "AdminBootstrap:Email" "admin@example.com"
dotnet user-secrets set "AdminBootstrap:Password" "Choose-a-unique-password-123!"
dotnet run
```

The signing key is required; the application rejects a missing key or one shorter than 32 bytes. The configured bootstrap Admin is created once if the account does not already exist. If no Admin credentials are configured, no default account is created. Production deployments should provide secrets via a secret manager, use a production SQL connection with encrypted transport, and configure `Cors:AllowedOrigins` for exact trusted origins.

Open the HTTPS Swagger UI at `/swagger`. The development launch profile provides the exact URL when running `dotnet run`. If the local HTTPS certificate is not trusted yet, run `dotnet dev-certs https --trust`.

## Authentication and authorization

- `POST /api/auth/register` creates an Employee account only.
- `POST /api/auth/login` issues a 15-minute JWT access token and a 7-day refresh token.
- `POST /api/auth/refresh` rotates refresh tokens; old tokens cannot be reused.
- `POST /api/auth/revoke` revokes the authenticated user's refresh token.
- Five consecutive failed login attempts trigger a 15-minute account lockout.
- JWTs validate signature, issuer, audience and expiration. They contain `userId` and `role` claims.
- Passwords use ASP.NET Core's PBKDF2-based password hasher. Refresh tokens are stored as SHA-256 hashes.

Use the Swagger **Authorize** button with the access token returned by Login. Enter the token only (Swagger supplies the `Bearer` prefix).

| Role | API permissions |
|---|---|
| Admin | View, create, update and delete employees; list roles and change any user's role |
| Manager | View employees, create employee accounts and update employee records |
| Employee | Read only their own profile through `/api/employees/me` |

To try all roles in Swagger: first configure the bootstrap Admin and log in; register or create an Employee; copy the `userId` from the Register response (or the employee list response); use the Admin-only `PUT /api/roles/users/{userId}` endpoint to promote a test account to Manager; log in again to get a token with the new role. The role assignment endpoint returns a success message and the updated user ID/role. Role changes revoke refresh tokens, and a fresh login is required because existing access tokens retain their original role until expiry. Admin/Manager employee creation accepts a temporary password and always creates an Employee role account.

Each user gets a GUID `Id` when its `AppUser` entity is created. EF Core saves this as the primary key in `Kritika_Users.Id`; the matching employee profile stores the same GUID in `Kritika_Employees.UserId` as its foreign key. Register returns this `userId` in its response, so copy that value into the `{userId}` path field when assigning a role.

Unauthenticated protected requests return 401; authenticated requests with insufficient role return 403 and a JSON explanation. For example, a Manager attempting to delete an employee receives a message that their role does not allow the action. Employees cannot supply an employee/user ID to the profile endpoint; it uses the signed JWT `userId` claim.

## Security and API behavior

- IP-based fixed-window rate limits: Login 5/minute, Register 3/minute and other API endpoints 30/minute.
- HTTPS redirection, exact-origin CORS allow-list, security response headers and a 1 MiB request body limit.
- DTO validation is enabled by `[ApiController]`; employee list supports `page` and `pageSize` (maximum 100).
- EF Core LINQ queries are parameterized. Errors return safe messages and trace IDs; unexpected exceptions are logged server-side without exposing stack traces.
- Swagger is enabled in the Development environment.

## Main endpoints

| Method | Route | Access |
|---|---|---|
| POST | `/api/auth/register` | Public, Employee account only |
| POST | `/api/auth/login` | Public |
| POST | `/api/auth/refresh` | Public, valid refresh token |
| POST | `/api/auth/revoke` | Authenticated |
| GET | `/api/employees?page=1&pageSize=20` | Admin, Manager |
| GET | `/api/employees/{id}` | Admin, Manager |
| GET | `/api/employees/me` | Employee |
| POST | `/api/employees` | Admin, Manager |
| PUT | `/api/employees/{id}` | Admin, Manager |
| DELETE | `/api/employees/{id}` | Admin |
| GET | `/api/roles` | Admin |
| PUT | `/api/roles/users/{userId}` | Admin |
