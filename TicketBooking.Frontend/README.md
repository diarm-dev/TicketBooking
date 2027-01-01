# TicketBooking.Frontend

React frontend for the TicketBooking REST API. It is a separate presentation layer: it talks to
`TicketBooking.Bootstrap` only over HTTP and contains no booking, discount or refund calculations.

This is an optional demo, not part of the official project plan. It has no login, every payment is simulated and
the QR codes are not checked anywhere. Do not use it with real customer data.

## Run everything (Windows)

From the repository root:

```powershell
powershell -ExecutionPolicy Bypass -File .\Start-TicketBooking.ps1
```

- Frontend: http://localhost:5173
- Backend and Swagger: http://localhost:5265/swagger
- Stop: the same command with `-Stop`

The bypass applies only to that one command. The script uses its own database, `demo-data/ticketbooking-demo.db`,
and adds nine demo events through the API. Running it again adds nothing twice.

## Run by hand

Requirements: .NET SDK 10 and Node.js 22 or newer. In two terminals:

```powershell
dotnet run --project TicketBooking.Bootstrap --launch-profile http
```

```powershell
cd TicketBooking.Frontend
npm install
npm run dev
```

`npm run seed` fills the running backend with the demo events.

## Configuration

Copy `.env.example` to `.env` only if the defaults do not fit.

| Variable | Meaning |
| --- | --- |
| `API_PROXY_TARGET` | Backend address the Vite proxy forwards `/api` to. Default `http://localhost:5265`. |
| `VITE_API_BASE_URL` | Calls the API directly instead of through the proxy. The backend then has to allow CORS. |

## Checks

| Command | What it does |
| --- | --- |
| `npm run build` | Type check and production build |
| `npm run lint` | ESLint |
| `npm run test` | Unit and component tests. Only the network is replaced. |
| `npm run test:e2e` | Browser tests in Edge against a real backend with a temporary database |

## Structure

| Folder | Content |
| --- | --- |
| `src/api` | The only place that calls `fetch`; one typed function per endpoint |
| `src/types` | Request and response types that mirror the REST DTOs |
| `src/hooks` | Data loading and changes (TanStack Query). Changes are never retried automatically. |
| `src/services` | Demo session (ids only, in `localStorage`) and the PDF ticket |
| `src/i18n` | Albanian and English texts, translation of API errors |
| `src/utils` | Dates, money, filters and the illustrative seat layout |
| `src/components`, `src/pages` | User interface |
| `e2e`, `src/tests` | Tests |

## Limits that come from the API

- There is no login. The "demo customer" only selects which customer this browser uses.
- Bookings are listed only for the browser that made them, because no endpoint returns the bookings of a customer.
- Events have no description, picture, rows or seat coordinates. Photos and the seat plan are illustrative.
- The seat limits and refund tables on screen are copies of the domain policies. The backend always decides.

Photo sources and licences are in `src/assets/photo-credits.json` and on the `/credits` page.

The code and tests were written with the help of Claude (AI) under the direction of Rinor Kabashi.
