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

Swagger UI is at `http://localhost:5080/swagger`. The data endpoints read from MongoDB
(`MONGODB_CONNECTION_STRING`, default `mongodb://localhost:27017`):

| Endpoint | Notes |
| --- | --- |
| `GET /api/regions`, `/api/authorities`, `/api/countries`, `/api/businessTypes` | Full lists |
| `GET /api/scoreDescriptors?establishmentId={id}` | 404 if the establishment is unknown |
| `GET /api/establishments` | `pageNumber` (default 1), `pageSize` (default 20, max 200), `countryId`, `localAuthorityId`, `businessTypeId` |
| `GET /api/establishments/{id}` | 404 if unknown |

To call `POST /api/establishments/populate` from Swagger UI, select **Authorize**, paste the
`PopulateEndpoint:Secret` value, and Swagger UI sends it as the `X-Populate-Secret` header.

Invalid integers return a 400 problem response. Run the tests with `dotnet test`.

Build the frontend with `npm run build` from `frontend`.

Check the API on its own with `curl http://localhost:5080/api/hello`.
