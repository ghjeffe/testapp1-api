# C# Greeting API

An ASP.NET Core API that returns a greeting. The React UI is maintained in its
own repository at `../csharp-app-ui`.

## Run the API locally

Start the API in one terminal:

```sh
dotnet run --urls http://localhost:18081
```

Call it directly:

```sh
curl "http://localhost:18081/api/greeting?name=Ada"
```

The API responds with JSON, for example `{"message":"Hello, Ada!"}`. If you
omit the name, it responds with `Hello, friend!`.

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

3. Apply both Kubernetes configurations:

   ```sh
   cd ../csharp_app
   kubectl --context kind-dev apply -f k8s/app.yaml
   kubectl --context kind-dev -n csharp-app rollout status deployment/csharp-app
   kubectl --context kind-dev apply -f ../csharp-app-ui/k8s/ui.yaml
   kubectl --context kind-dev -n csharp-app rollout status deployment/csharp-app-ui
   ```

4. In separate terminals, forward ports to the API and UI:

   ```sh
   kubectl --context kind-dev -n csharp-app port-forward service/csharp-app 18081:80
   ```

   ```sh
   kubectl --context kind-dev -n csharp-app port-forward service/csharp-app-ui 18080:80
   ```

5. Open <http://localhost:18080>.

To call the API directly, use
<http://localhost:18081/api/greeting?name=Ada>.

After changing either project, rebuild and reload its image, then restart its
deployment so the pod uses the new image. For the API:

```sh
docker build -t csharp-app:dev .
kind load docker-image csharp-app:dev --name dev
kubectl --context kind-dev -n csharp-app rollout restart deployment/csharp-app
kubectl --context kind-dev -n csharp-app rollout status deployment/csharp-app
```

For the UI, run these commands from `../csharp-app-ui`:

```sh
docker build -t csharp-app-ui:dev --build-arg VITE_API_BASE_URL=http://localhost:18081 .
kind load docker-image csharp-app-ui:dev --name dev
kubectl --context kind-dev -n csharp-app rollout restart deployment/csharp-app-ui
kubectl --context kind-dev -n csharp-app rollout status deployment/csharp-app-ui
```

To remove both deployments and the namespace:

```sh
kubectl --context kind-dev delete namespace csharp-app
```
