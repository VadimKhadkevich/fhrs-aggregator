# FHRS Aggregator

A small demo application with a .NET 10 minimal API and a React frontend.

## Run locally

Start the API:

```powershell
dotnet run --project backend/FhrsAggregator.Api
```

In a second terminal, start the frontend:

```powershell
cd frontend
npm install
npm run dev
```

Open the URL printed by Vite. The frontend proxies `/api` requests to the API at
`http://localhost:5080`.

The API exposes `GET /api/hello`, which returns:

```json
{ "message": "Hello from the .NET 10 API!" }
```

Build the frontend with `npm run build` from `frontend`.

Check the API on its own with `curl http://localhost:5080/api/hello`.
