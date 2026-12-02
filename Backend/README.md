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
