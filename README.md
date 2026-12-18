# PayLink

PayLink is a .NET 10 bill-payment and wallet backend. The repository contains Domain, Application, Infrastructure, API, and test projects, with PostgreSQL persistence and a Docker Compose development stack.

## Run the development stack

Prerequisite: Docker with the Compose plugin.

```sh
docker compose up --build -d
curl --fail http://localhost:8080/health/database
```

The first command starts the API, PostgreSQL, and the ElectroCo, AquaCo, and TopUpNet mock billers. The second checks API database connectivity. OpenAPI is available at `http://localhost:8080/openapi/v1.json` in Development; the checked-in specification is `docs/api/openapi.v1.json`. Stop the stack with `docker compose down`.

This is a local development stack with demo credentials and mock integrations. Do not use it with real customer data.

## Documentation

- [Requirements](docs/requirements.md) — current draft; team decisions and review remain.
- [Phase 2 grading map](docs/phase-2-grading-map.md) — rubric criteria, required evidence, and current gaps.
- [Phase 3 checklist](docs/phase-3-checklist.md)
- [Operations and notification setup](docs/operations-and-notifications.md)
- [Local deployment and rollback](docs/local-deployment.md)
- [Architecture decision records](docs/adr/)
- [Pattern catalogue](docs/pattern-catalogue.md)
- [Final report draft](docs/final-report.md)

## Build and tests

```sh
dotnet build PayLink.slnx --configuration Release
dotnet test PayLink.slnx --configuration Release
```

The CI workflow is in `.github/workflows/ci.yml`. It checks formatting, runs tests with Domain coverage collection, and builds the Compose images.
