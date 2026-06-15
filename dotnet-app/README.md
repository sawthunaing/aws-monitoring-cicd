# LabApp — .NET 8 Web API (CI/CD demo)

Minimal ASP.NET Core Web API backed by MySQL via EF Core (Pomelo provider).
Deployed to an EC2 app server with Kestrel + systemd by GitLab CI → Ansible.

## Endpoints
- GET  /            → health JSON
- GET  /health      → "healthy"
- GET  /api/notes   → list weather notes
- POST /api/notes   → add a note {city, temperatureC} - 1

## How it ships
1. GitLab CI builds + publishes (linux-x64) and creates an EF migrations bundle.
2. Ansible copies the publish output to the app server, runs the migration
   bundle against MySQL, writes the connection string, and (re)starts Kestrel.

The app listens on http://0.0.0.0:5000.
