# Local Compose deployment and rollback

The `deploy-local-main` CI job starts the complete Compose stack on its runner after the build, tests, coverage gate, and image build pass. It checks `http://localhost:8080/health/database`. If the check fails, the job prints Compose logs and runs `docker compose down`; its final cleanup also stops the ephemeral stack after a successful health check. The workflow deployment is a smoke deployment on the runner, not a persistent production environment.

For a persistent team-machine deployment, check out the approved `main` revision and run:

```sh
docker compose up --build -d
curl --fail http://localhost:8080/health/database
```

To roll back a local deployment, first keep any local work safe, replace `LAST_GOOD_COMMIT` below with the approved revision, then recreate the services:

```sh
git switch --detach LAST_GOOD_COMMIT
docker compose up --build -d
curl --fail http://localhost:8080/health/database
```

If the health check still fails, inspect `docker compose logs`, then stop the broken stack with `docker compose down`. The database volume is retained by `docker compose down`; database schema rollback is not automatic, so use a database backup and an explicit migration rollback plan before applying destructive schema changes.
