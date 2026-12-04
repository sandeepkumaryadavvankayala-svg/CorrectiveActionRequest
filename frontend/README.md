# CAR Management frontend

This Angular application provides signup, login, and an authenticated account
dashboard backed by `CARManagement.Api`.

## Run locally

Start the API in one terminal from the repository root:

```powershell
dotnet run --project src\CARManagement.Api --launch-profile https
```

In another terminal:

```powershell
cd frontend
npm install
npm start
```

Open <http://localhost:4200>. The API URL is configured in
`src/environments/environment.ts` and defaults to
`https://localhost:7249/api/auth`. The backend must have its database migration
applied and allow the Angular development origins `http://localhost:4200` and
`http://127.0.0.1:4200`.

The client stores the current token session in tab-scoped `sessionStorage`,
refreshes expired access tokens through the API, and revokes the active server
session when signing out.

## Build

```powershell
npm run build
```
