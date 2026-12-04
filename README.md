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
