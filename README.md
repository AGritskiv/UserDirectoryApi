# User Directory API

A lightweight RESTful user management service built with **ASP.NET Core Minimal APIs** and **GitHub Copilot**.

## Key Features
- **Full CRUD Operations**: Manage user profiles via `/api/users` (`GET`, `POST`, `PUT`, `DELETE`), including optional department filtering.
- **Input Validation & Integrity**: Enforces minimum name length, valid email formatting, and prevents duplicate email registrations (`409 Conflict`).
- **Copilot-Assisted Debugging**: Refactored with GitHub Copilot to safely handle edge cases, null lookups (`404 Not Found`), malformed payloads (`400 Bad Request`), and unhandled runtime exceptions.
- **Custom Middleware Pipeline**:
  - **Exception Handler**: Catches unexpected errors and returns clean JSON responses.
  - **Audit & Performance Logger**: Logs HTTP methods, routes, status codes, and execution time in milliseconds.
  - **API Key Guard**: Protects state-changing endpoints (`POST`, `PUT`, `DELETE`) using the `X-Api-Key: 11-47-2026` header.

## Running Locally
1. Run `dotnet run` in the root folder.
2. Open `api-requests.http` in VS Code (with the REST Client extension) to test all endpoints.
