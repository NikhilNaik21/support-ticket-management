# Support Ticket Management System

Users raise support tickets, administrators manage them.

- **Backend:** ASP.NET Core 8 Web API, EF Core 8 (SQL Server), JWT authentication
- **Frontend:** React 18 (Vite), React Router 6, plain CSS 
- **Tests:** xUnit integration tests (in-memory API + SQLite)

```
SupportTicketManagement/
├── TicketSystem/
│   ├── TicketSystem/            # API project
│   │   ├── Controllers/         # HTTP only: Auth, Tickets
│   │   ├── Interfaces/          # IAuthService, ITicketService, ITokenService
│   │   ├── Services/            # business rules 
│   │   ├── Middleware/          # exception handling + request logging
│   │   ├── Data/                # AppDbContext + DbSeeder (migrate + seed admin)
│   │   ├── Models/ DTOs/ Enums/ Exceptions/
│   │   └── Migrations/          # EF Core migrations
│   ├── TicketSystem.Tests/      # automated tests
│   └── TicketSystem.sln
└── frontend/                    # React app
```

## Prerequisites

| Tool | Version |
|------|---------|
| .NET SDK | 8.0 |
| Node.js (includes npm) | 18 or newer (LTS recommended) |
| SQL Server | Any edition: SQL Server Express, or any SQL Server instance |

## 1. Configure secrets (one time)

Nothing sensitive is stored in the repository. `appsettings.json` and `appsettings.Development.json` have empty values for the connection string,
the JWT key and the admin password, so set them with **.NET user secrets** (stored on your machine, outside the repo).

**Option A: command line**

```bash
cd TicketSystem/TicketSystem
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\MSSQLLocalDB;Database=SupportTicketDb;Trusted_Connection=True;TrustServerCertificate=True"
dotnet user-secrets set "Jwt:Key" "replace-with-a-long-random-secret-key-of-at-least-32-characters"
dotnet user-secrets set "SeedAdmin:Password" "Admin@12345"
dotnet user-secrets list
```

**Option B: Visual Studio.** In Solution Explorer, right-click the `TicketSystem` project, choose **Manage User Secrets**, and paste:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=SupportTicketDb;Trusted_Connection=True;TrustServerCertificate=True"
  },
  "Jwt": {
    "Key": "replace-with-a-long-random-secret-key-of-at-least-32-characters"
  },
  "SeedAdmin": {
    "Password": "Admin@12345"
  }
}
```

- Use any SQL Server connection string you like (for example `Server=.\SQLEXPRESS;Database=SupportTickets;User ID=...;Password=...;TrustServerCertificate=True`).
- Choose any admin password you want. The Admin logs in with `admin@example.com` (change it with `SeedAdmin:Email` if you wish).
- `Jwt:Key` is the secret used to sign login tokens. Use any random text of **at least 32 characters**
  (the app refuses to start without it). Keep it private and do not commit it.

Check what is stored with `dotnet user-secrets list`.


## 2. Run the backend

```bash
cd TicketSystem/TicketSystem
dotnet restore
dotnet run --launch-profile http
```

- API: `http://localhost:5097`
- Swagger UI: `http://localhost:5097/swagger`. Log in through `POST /api/auth/login`, click **Authorize** and paste only the token.

On startup the app **applies the EF migrations (creating the database) and creates the Admin account if no Admin exists.**
No other command is needed. (Optional manual step: `dotnet ef database update`.)

### Admin account (demo login)

| Email | Password |
|-------|----------|
| `admin@example.com` | the value you set in `SeedAdmin:Password` (the example above uses `Admin@12345`) |

- The seeder runs on every start but only creates an admin when **no user with the Admin role exists**, so it never duplicates.
- If the app stops at startup with `Jwt:Key is missing or shorter than 32 characters`, the `Jwt:Key` secret was not set (or is too short). Check step 1.
- If the console shows `No Admin exists and SeedAdmin:Password is not set`, the password secret was not found. Check step 1.
- The password is only used the first time the admin is created. Changing the secret later does not change an existing admin.

## 3. Run the frontend

```bash
cd frontend
npm install
npm run dev
```

Open `http://localhost:5173` (keep the API running). The API address is in `frontend/.env`
(`VITE_API_URL`, default `http://localhost:5097/api`). The API allows CORS from `http://localhost:5173`
(`FrontendUrl` setting, which defaults to that address).

## 4. Run the tests

```bash
cd TicketSystem
dotnet test
```

(Stop the API first, because a running API can lock the build output.)

The tests start the whole API in memory (real middleware, JWT, controllers, services) and swap SQL Server for in-memory SQLite,
so **no database or secrets are needed**. The tests set their own JWT key and admin password.

| Required scenario | Test |
|---|---|
| Unauthenticated request blocked | `Unauthenticated_request_cannot_access_protected_ticket_endpoints` |
| User cannot read another user's ticket | `User_cannot_read_another_users_ticket` |
| User cannot edit another user's ticket | `User_cannot_edit_another_users_ticket` |
| User cannot change status | `User_cannot_change_ticket_status` |
| Admin can change status | `Admin_can_change_ticket_status` |
| User cannot edit own Closed ticket | `User_cannot_edit_their_own_closed_ticket` |

Two extra tests cover: registration ignoring a requested Admin role, Users see only their own tickets, with status filter and server-side paging.

## API summary

Swagger is available at `/swagger` in Development.

| Method | Path | Who | Description |
|---|---|---|---|
| POST | `/api/auth/register` | Public | Register (always role `User`) |
| POST | `/api/auth/login` | Public | Returns `{ token, expiresAt, user }` |
| GET | `/api/tickets/my?status=&pageNumber=&pageSize=` | Any logged-in | **Only my tickets** |
| GET | `/api/tickets?status=&pageNumber=&pageSize=` | Admin | **All tickets** |
| GET | `/api/tickets/{id}` | Owner or Admin | Ticket details (404 if missing or not yours) |
| POST | `/api/tickets` | Any logged-in | Create ticket (status `Open`, owner = logged-in user) |
| PUT | `/api/tickets/{id}` | Owner | Edit title/description while `Open` (404 if not yours, 409 if not Open) |
| PATCH | `/api/tickets/{id}/status` | Admin | Body `{ "status": "Open" \| "InProgress" \| "Closed" }` |

There is no endpoint that deletes tickets.
`pageNumber` starts at 1 (default 1), `pageSize` is 1 to 100 (default 10). Lists are newest first.
Both list endpoints return `{ pageNumber, pageSize, totalCount, tickets: [...] }`.



### Permission matrix (all enforced in the backend)

| Action | User | Admin |
|---|---|---|
| Create ticket | Yes (owner = JWT user) | Allowed by the API, not shown in the UI |
| List tickets | Own only (`/my`) | All (`/tickets`) |
| View details | Own only | Any |
| Edit title/description | Own, while Open | No (404 on others' tickets) |
| Change status | No (403) | Yes |
| Delete | No | No |

## Architecture decisions

Layered architecture: **Controllers → Services → EF Core (`AppDbContext`) → SQL Server.**

- **Thin controllers, services hold the rules.** Controllers read the request, call a service and return the result.
  Every service has an interface (`IAuthService`, `ITicketService`, `ITokenService`) and is injected with ASP.NET Core's built-in DI.
- **No repository layer.** Services use `AppDbContext` directly. EF Core's `DbSet` already acts as a repository,
  and an extra layer would add code without adding value.
- **Ownership comes from the JWT.** The user id is read from the validated token (`NameIdentifier` claim), never from the request body,
  so a client cannot create or edit tickets as someone else.
- **Role checks** use `[Authorize(Roles = "Admin")]` on the Admin-only actions. Public registration has no role field, so it always creates a `User`.
- **Expected errors are exceptions.** Services throw `NotFoundException` (404), `ConflictException` (409) or `UnauthorizedException` (401);
  `ExceptionHandlingMiddleware` converts them to JSON. Anything else becomes a generic 500, and the details go only to the server log.
- **One error format everywhere.** Validation errors (400) and JWT failures (401/403) are configured to return the same JSON shape.
- **Middleware order:** `RequestLoggingMiddleware` runs first so it records the final status code (including errors),
  then `ExceptionHandlingMiddleware`, then CORS, authentication and authorization. 
- **Filtering and paging happen in SQL.** The status filter, `COUNT`, `Skip` and `Take` are applied to the `IQueryable`
  before it runs, so only one page of rows is loaded.
- **Passwords** are hashed with BCrypt (`BCrypt.Net-Next`).
- **Enums are stored and sent as text** (`"Open"`, `"InProgress"`, `"Closed"`), which keeps the database and API readable.
- **Dates** are stored as `DateTimeOffset`, created with `DateTimeOffset.UtcNow`, and returned in UTC.
- **Seeder** (`DbSeeder`) runs at startup: it applies migrations, then creates the Admin only if no Admin exists, so it is safe to run repeatedly.


### Dependency injection lifetimes

| Service | Lifetime | Why |
|---|---|---|
| `AppDbContext` | Scoped (default of `AddDbContext`) | One context per request, and it is not thread-safe |
| `AuthService`, `TicketService` | Scoped | They use the scoped `AppDbContext`, so they cannot live longer than a request |
| `TokenService` | Singleton | Stateless: it only reads the JWT settings, so it is safe to share |
| Middleware | Created once by the pipeline |

## Frontend notes

- Login state (`token`, `user`) is kept in `localStorage`. **Logout clears it.** An expired token is ignored on page load,
  and a `401` from the API clears it and sends the user to the login page.
- Protected routes redirect to `/login`. Buttons (New ticket, Edit, status control) are shown by role, but the API enforces everything.
- Users see "My tickets" (`/tickets/my`). The Admin sees "All tickets" (`/tickets`) with a "Created by" column.
- No UI library: React, React Router and plain CSS only.

### Creating the frontend from scratch (how it was built)

```bash
npm create vite@latest frontend -- --template react     # choose React + JavaScript
cd frontend
npm install
npm install react-router-dom@6
```

Then delete the template's sample files, add the files under `src/` (`api.js`, `AuthContext.jsx`, `components/`, `pages/`),
and create `frontend/.env` with `VITE_API_URL=http://localhost:5097/api`.


## Time spent

Approximately **25-26 hours** in total.


## Known limitations

- No refresh tokens, email verification, password reset or external login (out of scope).
- No user management: public registration always creates a `User`, and the only Admin is the seeded account.
  Users cannot change their name, email or password, and roles cannot be changed through the API
  (another Admin would have to be added directly in the database).
- The JWT is stored in `localStorage` and sent as a Bearer header. This keeps the API stateless and avoids CSRF,
  but a successful XSS attack could read the token. React escapes rendered content by default and the token
  expires after 60 minutes, which limits the risk. A production app would prefer an httpOnly, Secure,
  SameSite cookie (plus CSRF protection) and short-lived tokens with refresh.
- Tests run on SQLite, not SQL Server, so provider-specific behaviour (such as collation) is not covered.
- An Admin cannot edit ticket text, and nobody can delete tickets (as specified).
- The Admin can create tickets through the API (allowed but not required by the spec); the React app does not show this option to Admins.
- Password rules are length only (8–100 characters, checked in `RegisterRequest` and in the React register form).
  There is no complexity rule (uppercase, lowercase, digit, special character) and no check against common or
  breached passwords. A production app would add these on the server, for example with a `[RegularExpression]`
  attribute or a custom validation attribute, and show the same rules in the form.
- The Admin account is created only at API startup, and only when no Admin exists. If the Admin is deleted
  directly in the database, it comes back on the next restart. If a normal user has already registered with
  the `SeedAdmin:Email` address, the seeder logs a warning and does not create the Admin. Remove that user
  or change `SeedAdmin:Email`, then restart.

