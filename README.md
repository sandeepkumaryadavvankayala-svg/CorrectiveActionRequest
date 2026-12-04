# CorrectiveActionRequest
Corrective Action Request (CAR) is a structured process used to identify, investigate, correct, and prevent recurring problems within an organization.

## Modular monolith structure

- `src/CARManagement.Api`: ASP.NET Core Web API, controllers, middleware, filters and configuration.
- `src/CARManagement.Application`: application contracts, DTOs, commands, queries and module use cases.
- `src/CARManagement.Domain`: domain entities, enums and business rules for CAR, workflow and supporting modules.
- `src/CARManagement.Infrastructure`: EF Core, SQL Server persistence, Identity, file storage and notification infrastructure.
- `src/CARManagement.Notifications.Worker`: background worker for reliable transactional-outbox notification processing.
- `tests`: unit and integration test projects for each architectural layer.

The backend is organized around seven functional modules:
Authentication, User Management, CAR Management, Workflow Management,
Attachment Management, Audit Management and Dashboard.

## Frontend

The Angular client in `frontend/` contains signup, login, and a protected
dashboard connected to the authentication API. Start the API with
`dotnet run --project src\CARManagement.Api --launch-profile https`, then start
the client with `cd frontend` and `npm start`. Open <http://localhost:4200>.
See [frontend/README.md](frontend/README.md) for setup details.

## JWT signing key

In Development, the API generates a temporary signing key when `Jwt:SigningKey`
is not configured. Tokens stop working when the API restarts. To keep local
sessions valid across restarts, configure a persistent secret of at least 32
UTF-8 bytes:

```powershell
dotnet user-secrets init --project src\CARManagement.Api
dotnet user-secrets set "Jwt:SigningKey" "<random secret of at least 32 bytes>" --project src\CARManagement.Api
```

For production, set `Jwt__SigningKey` through a secure environment-specific
configuration provider. The API intentionally fails to start if the key is
missing or too short outside Development.
