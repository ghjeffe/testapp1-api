# Local Hello App

A small ASP.NET Core app for learning how a web page talks to a C# API. The
page and API are served by the same app, so no separate frontend setup is
needed.

## Run it on your computer

From this folder, run:

```sh
dotnet run
```

Open the local address printed in the terminal (usually `http://localhost:5000`
or `https://localhost:5001`). Enter a name to see the response from the API.
You can also call the API directly:

```sh
curl "http://localhost:5000/api/greeting?name=Ada"
```

The API responds with JSON, for example `{"message":"Hello, Ada!"}`. If you
omit the name, it responds with `Hello, friend!`.

## Run it in the local KIND cluster

The steps below use Kubernetes context `kind-dev`. The KIND cluster name is
`dev` when using KIND commands.

1. Build a container image:

   ```sh
   docker build -t csharp-app:dev .
   ```

2. Load the image into the KIND cluster:

   ```sh
   kind load docker-image csharp-app:dev --name dev
   ```

3. Create the app in its own namespace:

   ```sh
   kubectl --context kind-dev apply -f k8s/app.yaml
   kubectl --context kind-dev -n csharp-app rollout status deployment/csharp-app
   ```

4. Forward a local port to the app. Keep this command running in its own
   terminal:

   ```sh
   kubectl --context kind-dev -n csharp-app port-forward service/csharp-app 18080:80
   ```

5. Open <http://localhost:18080>.

To call the API directly, use
<http://localhost:18080/api/greeting?name=Ada>.

After changing the app, rebuild and reload the image, then restart the
deployment so the pod uses the new image:

```sh
docker build -t csharp-app:dev .
kind load docker-image csharp-app:dev --name dev
kubectl --context kind-dev -n csharp-app rollout restart deployment/csharp-app
kubectl --context kind-dev -n csharp-app rollout status deployment/csharp-app
```

To remove the app and its namespace:

```sh
kubectl --context kind-dev delete namespace csharp-app
```
