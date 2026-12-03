# Backend setup

## Password reset email

Password reset emails are sent through the Resend API. Create a Resend API key and verify a sender domain in Resend before using a sender address from that domain.

From the `Backend` directory, store the API key in .NET User Secrets rather than in `appsettings.json`:

```bash
read -rsp "Resend API key: " RESEND_API_KEY; echo
dotnet user-secrets set "Email:Resend:ApiKey" "$RESEND_API_KEY" --project MDMS.API/MDMS.API.csproj
unset RESEND_API_KEY
dotnet user-secrets set "Email:Resend:From" "MDMS <no-reply@your-verified-domain.com>" --project MDMS.API/MDMS.API.csproj
```

Replace the example sender with an address on your verified domain. In deployments, provide `Email__Resend__ApiKey`, `Email__Resend__From`, and `Auth__PasswordReset__ResetPageUrl` through the hosting platform's secret and environment-variable settings. The reset page URL must point to the public frontend's `/reset-password` route.

The reset link is valid for one hour. The frontend reads its token from `/reset-password/{token}` and the email address from the `email` query parameter.

## End-user API

The authenticated end-user API is under `/api/end-user` and requires the `End-user` role. It serves customer-owned data only; callers cannot select another user or customer in query parameters.

| Method | Route | Purpose |
| --- | --- | --- |
| `GET` | `/api/end-user/dashboard` | Account summary and billing/payment totals |
| `GET` | `/api/end-user/consumption?range=Day` | Current and previous period buckets (`Day`, `Week`, `Month`, or `Year`) |
| `GET` | `/api/end-user/meter-readings` | Date-filtered, newest-first paginated readings |
| `GET` | `/api/end-user/bills` | Paginated bills with optional `status` and `search` filters |
| `GET` | `/api/end-user/bills/{billId}` | A bill owned by the current account |
| `GET` | `/api/end-user/bills/{billId}/readings` | Daily readings and charges for a bill |
| `GET` | `/api/end-user/payments` | Paginated payment history |
| `GET` | `/api/end-user/notifications` | Paginated notifications; supports `unreadOnly=true` |
| `PUT` | `/api/end-user/notifications/{notificationId}/read` | Mark one owned notification as read |
| `POST` | `/api/end-user/notifications/read-all` | Mark all current-account notifications as read |

Dashboard, consumption, meter reading, bill, payment-history, notification, and profile responses are cached in API memory for five minutes. Cache keys include the signed-in user and query parameters; profile and notification caches are refreshed when their update endpoints succeed. This cache is local to each API instance and clears on restart.

The profile routes remain under `/api/end-user/profile`. End-user data is linked through one active `CustomerAccount` per Identity account; each account stores its IANA time-zone ID (default `Asia/Kolkata`) so date filters and consumption buckets follow the customer’s local day. Apply migrations before starting the API:

```bash
dotnet ef database update \
  --project Backend/MDMS.Infrastructure \
  --startup-project Backend/MDMS.API \
  -- --environment Development
```

In Development, configuring `Auth:DevelopmentUser` with the `End-user` role creates a demo account with a meter, readings, bills, a successful sample payment, and notifications. The seeder only creates this sample once for an account; it does not overwrite existing customer data.

Payment history is read-only in this API. There is deliberately no endpoint that records a successful payment or changes bill status; that requires a real provider and verified payment result before implementation.
