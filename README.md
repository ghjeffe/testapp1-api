# C# Greeting API

An ASP.NET Core API that returns a greeting. The React UI is maintained in its
own repository at `../testapp1-ui`.

## API DTO conventions

Define each API request or response DTO as an internal record in its own file
under `Models/`. Match the file name to the type name and use the
`LocalHelloApp.Models` namespace; for example,
`Models/GreetingResponse.cs` declares `internal sealed record GreetingResponse`.
Keep API DTOs separate from EF Core entities and domain models in distinct
types and files; do not use an EF entity as an API contract.

## Run the API locally

Start SQL Server in one terminal from this directory:

```sh
docker run --name testapp1-sqlserver \
  --env ACCEPT_EULA=Y \
  --env MSSQL_PID=Developer \
  --env MSSQL_SA_PASSWORD='<strong-password>' \
  --publish 1433:1433 \
  --volume testapp1-sqlserver-data:/var/opt/mssql \
  --detach mcr.microsoft.com/mssql/server:2022-latest
```

Wait until the SQL Server container reports that it is ready for client
connections. Then start the API in another terminal:

```sh
Database__Host=localhost \
Database__Port=1433 \
Database__Name=testapp1 \
Database__User=sa \
Database__Password='<strong-password>' \
dotnet run --urls http://localhost:18081
```

Replace `<strong-password>` with the same strong password in both commands.
These example commands use the SQL Server `sa` login for local development;
do not reuse this setup for production.

On startup, the API creates the `testapp1` database if needed and applies any
pending EF Core migrations, including the migration that creates `dbo.users`.

Call it directly:

```sh
curl "http://localhost:18081/api/greeting?name=Ada"
```

The API responds with JSON, for example `{"message":"Hello, Ada!"}`. If you
omit the name, it responds with `Hello, friend!`. A saved greeting for a
username in the `dbo.users` table is returned instead of the default. For
example:

```sql
UPDATE dbo.users
SET greeting = N'Welcome back, Ada!'
WHERE username = N'Ada';
IF @@ROWCOUNT = 0
    INSERT INTO dbo.users (username, greeting)
    VALUES (N'Ada', N'Welcome back, Ada!');
```

In Development, interactive API documentation is available at
<http://localhost:18081/swagger>, with the generated OpenAPI document at
<http://localhost:18081/openapi/v1.json>. These endpoints are not exposed
outside the Development environment. The health (`/healthz`) and readiness
(`/readyz`) endpoints report application health and database connectivity.

Run the API unit tests from the API directory:

```sh
dotnet test Tests/LocalHelloApp.Tests/LocalHelloApp.Tests.csproj
```

GitHub Actions runs the API build and unit tests on pushes and pull requests.

To run the UI locally, open another terminal in `../testapp1-ui`, run
`npm install`, then `npm run dev`. The development API settings allow requests
from the Vite address `http://localhost:5173`.

## Run it in the local KIND cluster

The steps below use Kubernetes context `kind-dev`. The KIND cluster name is
`dev` when using KIND commands.

1. Build and load the API image:

   ```sh
   docker build -t testapp1-api:dev .
   kind load docker-image testapp1-api:dev --name dev
   ```

2. Build and load the React UI image by following the instructions in
   `../testapp1-ui/README.md`.

3. Create the namespace and SQL Server credentials, deploy SQL Server, and
   wait until it is ready:

   ```sh
   kubectl --context kind-dev create namespace testapp1 --dry-run=client -o yaml | kubectl --context kind-dev apply -f -
   kubectl --context kind-dev -n testapp1 create secret generic sqlserver-credentials \
     --from-literal=sa-password='<strong-password>'
   kubectl --context kind-dev apply -f k8s/sqlserver.yaml
   kubectl --context kind-dev -n testapp1 rollout status statefulset/sqlserver
   ```

4. Apply the API configuration and wait for its migration/startup, then deploy
   the UI:

   ```sh
   kubectl --context kind-dev apply -k k8s
   kubectl --context kind-dev -n testapp1 rollout status deployment/testapp1-api
   kubectl --context kind-dev apply -f ../testapp1-ui/k8s/ui.yaml
   kubectl --context kind-dev -n testapp1 rollout status deployment/testapp1-ui
   ```

   Use a strong SQL Server password (at least eight characters with uppercase,
   lowercase, a digit, and a symbol). The SQL Server container needs at least
   2 GiB of memory. The API applies database migrations automatically when it
   starts.

5. In separate terminals, forward ports to the API and UI:

   ```sh
   kubectl --context kind-dev -n testapp1 port-forward service/testapp1-api 18081:80
   ```

   ```sh
   kubectl --context kind-dev -n testapp1 port-forward service/testapp1-ui 18080:80
   ```

6. Open <http://localhost:18080>.

To call the API directly, use
<http://localhost:18081/api/greeting?name=Ada>.

### Run the API locally against the KIND database

To run the API process on your computer while keeping SQL Server in KIND,
first forward SQL Server's port and leave this command running:

```sh
kubectl --context kind-dev -n testapp1 port-forward service/sqlserver 11433:1433
```

In another terminal, from the API directory, start the API using the password
stored in the Kubernetes Secret:

```sh
ASPNETCORE_ENVIRONMENT=Development \
Database__Host=127.0.0.1 \
Database__Port=11433 \
Database__Name=testapp1 \
Database__User=sa \
Database__Password="$(kubectl --context kind-dev -n testapp1 get secret sqlserver-credentials -o jsonpath='{.data.sa-password}' | base64 --decode)" \
dotnet run --no-launch-profile --urls http://localhost:18081
```

Start the port-forward before the API; the API applies database migrations
when it starts. This runs the API outside the cluster but connects it to the
KIND database. If you already have the API service forwarded to port `18081`,
stop that port-forward before starting the local API. Verify the database
connection at <http://localhost:18081/readyz>; the Development Swagger UI is
at <http://localhost:18081/swagger>.

### Connect to SQL Server interactively

After the SQL Server StatefulSet is ready, open `sqlcmd` in its pod:

```sh
kubectl --context kind-dev exec -it -n testapp1 sqlserver-0 -- \
  bash -c '/opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -d testapp1'
```

The password is read from the pod's environment. At the `sqlcmd` prompt, end
each SQL batch with `GO`:

```sql
SELECT username, greeting FROM dbo.users;
GO

UPDATE dbo.users
SET greeting = N'Welcome back, Ada!'
WHERE username = N'Ada';
IF @@ROWCOUNT = 0
    INSERT INTO dbo.users (username, greeting)
    VALUES (N'Ada', N'Welcome back, Ada!');
GO
```

The SQL Server login used here is `sa` for this local/KIND example. Use a
least-privilege SQL login rather than `sa` for production deployments.

### Connect from a desktop SQL client

Forward SQL Server's port to your computer and leave this command running:

```sh
kubectl --context kind-dev -n testapp1 port-forward service/sqlserver 11433:1433
```

In the MSSQL VS Code extension or another SQL Server client, connect with:

- Server: `127.0.0.1,11433` (use a comma before the port)
- Authentication: SQL Login
- User: `sa`
- Password: the `sa-password` value from the `sqlserver-credentials` Secret
- Database: `testapp1`
- Trust server certificate: enabled

To display the Secret's current password:

```sh
kubectl --context kind-dev -n testapp1 get secret sqlserver-credentials \
  -o jsonpath='{.data.sa-password}' | base64 --decode
echo
```

The command prints the password in your terminal; keep it private. Updating
the Secret does not change the password of an already initialized SQL Server.

EF Core migration files are committed in `Migrations/`. To scaffold a new
migration, install the EF CLI once, then set the database environment variables
and run from the API directory:

```sh
dotnet tool install --global dotnet-ef --version 10.0.16

Database__User=sa \
Database__Password='<strong-password>' \
dotnet ef migrations add DescribeYourChange
```

The design-time context uses those variables but does not connect to the
database when scaffolding a migration.

After changing either project, rebuild and reload its image, then restart its
deployment so the pod uses the new image. For the API:

```sh
docker build -t testapp1-api:dev .
kind load docker-image testapp1-api:dev --name dev
kubectl --context kind-dev -n testapp1 rollout restart deployment/testapp1-api
kubectl --context kind-dev -n testapp1 rollout status deployment/testapp1-api
```

For the UI image, follow the rebuild/load instructions in
`../testapp1-ui/README.md`, then restart its deployment:

```sh
kubectl --context kind-dev -n testapp1 rollout restart deployment/testapp1-ui
kubectl --context kind-dev -n testapp1 rollout status deployment/testapp1-ui
```

To remove the deployments, database, and namespace:

```sh
kubectl --context kind-dev delete namespace testapp1
```

SQL Server data is stored in a persistent volume claim. Saved greetings can be
added or changed in `testapp1.dbo.users`; each username is unique. Replacing
MySQL with SQL Server does not copy existing MySQL rows; export and import any
data that needs to be retained.
