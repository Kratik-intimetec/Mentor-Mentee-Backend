# Mentor Mentee Platform API

ASP.NET Core 9 Web API with JWT authentication and SQL Server persistence.

## Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download)
- SQL Server (LocalDB or Express)

## Configuration

### Database

Update `MentorMenteePlatform.API/appsettings.Development.json` with your SQL Server connection string (`ConnectionStrings:DefaultConnection`).

### JWT signing key (required)

**Do not commit `Jwt:Key`.** Issuer, audience, and expiry remain in `appsettings.json` / `appsettings.Development.json`.

For local development, store the HMAC secret in [.NET User Secrets](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets):

```bash
cd MentorMenteePlatform.API
dotnet user-secrets set "Jwt:Key" "<your-secret-at-least-32-bytes>"
```

Use a **new** random secret (rotate any key that was ever committed to git). You can also set `Jwt__Key` as an environment variable instead of User Secrets.

If the key is missing or too short, the API fails at startup with instructions.

### Gemini API key (mentor certificate verification)

**Do not commit `Gemini:ApiKey`.** Store it in User Secrets (or set `Gemini__ApiKey`):

```bash
cd MentorMenteePlatform.API
dotnet user-secrets set "Gemini:ApiKey" "<your-gemini-api-key>"
```

Model name and timeout live under `Gemini` in `appsettings.json` (default `gemini-3.5-flash-lite`). Rotate any key that was pasted into chat or committed.

### CORS

Allowed browser origins are listed in `Cors:AllowedOrigins` in `appsettings.json` (default `http://localhost:4200`). Add more URLs for other local front-end ports or hosts without changing `Program.cs`.

## Run

```bash
dotnet run --project MentorMenteePlatform.API/MentorMenteePlatform.API.csproj --launch-profile http
```

- API: `http://localhost:5203`
- Swagger: `http://localhost:5203/swagger`

The default **`http`** launch profile binds HTTP only. HTTPS redirection is **not** enabled in that mode, so the Angular app (`http://localhost:4200`), `MentorMenteePlatform.API.http`, and Swagger work against `http://localhost:5203` without being redirected. Use the **`https`** launch profile (or any configuration that includes an `https://` endpoint) when you want HTTPS redirection.

Development seeding creates **Roles**, **MenteeSkills**, and **MentorSkills**. Create accounts via **Sign Up** (`POST /api/auth/register`) or your own local user data.

## Auth endpoints

| Method | Path | Auth | Description |
|--------|------|------|-------------|
| `POST` | `/api/auth/register` | None | Mentee: `{ name, email, password, role, skillIds }`. Mentor: also `skills`, `yearsOfExperience`, `certificateUploadIds` |
| `POST` | `/api/auth/login` | None | `{ "email", "password" }` → token + profile |
| `GET` | `/api/auth/me` | Bearer JWT | Current user profile |
| `GET` | `/api/skills` | None | Skill catalog for mentee signup |
| `GET` | `/api/mentor-skills` | None | Skill catalog for mentor signup (UI adds Other) |
| `POST` | `/api/mentor-certificates/verify` | None (rate limited) | Multipart `file` + `skillName` → `{ uploadId, verified }` |
| `POST` | `/api/mentor-quiz` | Quiz JWT | Create or return open mentor skill quiz (no correct answers) |
| `POST` | `/api/mentor-quiz/submit` | Quiz JWT | Score once; pass → Active + access JWT; fail → Failed |
| `DELETE` | `/api/mentor-quiz/registration` | Quiz JWT | Close after fail: delete user, certs, quiz rows |

## Tests

```bash
dotnet test MentorMenteePlatform.Test/MentorMenteePlatform.Test.csproj
```

Unit tests use an in-memory test JWT key (`TestJwtSettings`); they do not read User Secrets.

Integration tests (`AuthApiIntegrationTests`) host the API with `WebApplicationFactory` and an in-memory database. They cover HTTP behavior end-to-end: login validation **400**, `/me` without bearer **401**, login token accepted by `/me` **200**, and expired or tampered JWTs rejected by `/me` **401**.