# C# Greeting API

An ASP.NET Core API that returns a greeting. The React UI is maintained in its
own repository at `../csharp-app-ui`.

## Run the API locally

Start MySQL and initialize the database in one terminal from this directory:

```sh
docker run --name testapp1-mysql \
  --env MYSQL_ROOT_PASSWORD=local-only-root-password \
  --env MYSQL_DATABASE=testapp1 \
  --env MYSQL_USER=greeting_app \
  --env MYSQL_PASSWORD=local-only-password \
  --publish 3306:3306 \
  --volume testapp1-mysql-data:/var/lib/mysql \
  --volume "$PWD/k8s/mysql-init.sql:/docker-entrypoint-initdb.d/001-users.sql:ro" \
  --detach mysql:8.4
```

Then start the API in another terminal:

```sh
Database__User=greeting_app \
Database__Password=local-only-password \
dotnet run --urls http://localhost:18081
```

Call it directly:

```sh
curl "http://localhost:18081/api/greeting?name=Ada"
```

The API responds with JSON, for example `{"message":"Hello, Ada!"}`. If you
omit the name, it responds with `Hello, friend!`. A saved greeting for a
username in the `users` table is returned instead of the default. For example:

```sql
INSERT INTO users (username, greeting)
VALUES ('Ada', 'Welcome back, Ada!') AS new_row
ON DUPLICATE KEY UPDATE greeting = new_row.greeting;
```

The API readiness endpoint (`/readyz`) also checks its database connection.

To run the UI locally, open another terminal in `../csharp-app-ui`, run
`npm install`, then `npm run dev`. The development API settings allow requests
from the Vite address `http://localhost:5173`.

## Run it in the local KIND cluster

The steps below use Kubernetes context `kind-dev`. The KIND cluster name is
`dev` when using KIND commands.

1. Build and load the API image:

   ```sh
   docker build -t csharp-app:dev .
   kind load docker-image csharp-app:dev --name dev
   ```

2. Build and load the React UI image from its separate repository:

   ```sh
   cd ../csharp-app-ui
   docker build -t csharp-app-ui:dev --build-arg VITE_API_BASE_URL=http://localhost:18081 .
   kind load docker-image csharp-app-ui:dev --name dev
   ```

3. Create the database credentials as a Kubernetes Secret, then apply the
   API and MySQL configurations:

   ```sh
   kubectl --context kind-dev create namespace testapp1 --dry-run=client -o yaml | kubectl --context kind-dev apply -f -
   kubectl --context kind-dev -n testapp1 create secret generic greeting-db \
     --from-literal=mysql-root-password='<root-password>' \
     --from-literal=mysql-user='greeting_app' \
     --from-literal=mysql-password='<app-password>'
   kubectl --context kind-dev apply -k k8s
   kubectl --context kind-dev -n testapp1 rollout status statefulset/mysql
   kubectl --context kind-dev -n testapp1 rollout status deployment/testapp1-api
   kubectl --context kind-dev apply -f ../csharp-app-ui/k8s/ui.yaml
   kubectl --context kind-dev -n testapp1 rollout status deployment/testapp1-ui
   ```

4. In separate terminals, forward ports to the API and UI:

   ```sh
   kubectl --context kind-dev -n testapp1 port-forward service/testapp1-api 18081:80
   ```

   ```sh
   kubectl --context kind-dev -n testapp1 port-forward service/testapp1-ui 18080:80
   ```

5. Open <http://localhost:18080>.

To call the API directly, use
<http://localhost:18081/api/greeting?name=Ada>.

### Connect to MySQL interactively

After the MySQL StatefulSet is ready, open a MySQL shell in its pod:

```sh
kubectl --context kind-dev exec -it -n testapp1 mysql-0 -- \
  sh -c 'MYSQL_PWD="$MYSQL_PASSWORD" mysql --user="$MYSQL_USER" testapp1'
```

The database credentials are read from the pod's environment. From the MySQL
prompt, list saved greetings or add/update one:

```sql
SELECT username, greeting FROM users;

INSERT INTO users (username, greeting)
VALUES ('Ada', 'Welcome back, Ada!') AS new_row
ON DUPLICATE KEY UPDATE greeting = new_row.greeting;
```

After changing either project, rebuild and reload its image, then restart its
deployment so the pod uses the new image. For the API:

```sh
docker build -t csharp-app:dev .
kind load docker-image csharp-app:dev --name dev
kubectl --context kind-dev -n testapp1 rollout restart deployment/testapp1-api
kubectl --context kind-dev -n testapp1 rollout status deployment/testapp1-api
```

For the UI, run these commands from `../csharp-app-ui`:

```sh
docker build -t csharp-app-ui:dev --build-arg VITE_API_BASE_URL=http://localhost:18081 .
kind load docker-image csharp-app-ui:dev --name dev
kubectl --context kind-dev -n testapp1 rollout restart deployment/testapp1-ui
kubectl --context kind-dev -n testapp1 rollout status deployment/testapp1-ui
```

To remove the deployments, database, and namespace:

```sh
kubectl --context kind-dev delete namespace testapp1
```

The MySQL data is stored in a persistent volume claim. Saved greetings can be
added or changed with SQL in the `testapp1.users` table; each username is unique.
