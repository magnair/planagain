# Plan: Continuous Deployment (Frontend → GitHub Pages, Backend → Azure)

Deliverable: a CD plan doc at `docs/work/todo/continuous-deployment-plan.md` plus the concrete
next-step artifacts (Bicep infra, 3 GitHub Actions workflows, prod-readiness code tweaks).

## Target architecture
- Frontend: Vite React static site → GitHub Pages (project site at https://magnair.github.io/planagain/)
- Backend: ASP.NET Core 9 → Azure App Service (Linux, B1)
- DB: Azure Database for PostgreSQL Flexible Server (Burstable Standard_B1ms), SSL required
- Auth to Azure from GitHub: OIDC federated credentials (no stored publish profile secret)
- Secrets: GitHub Actions secrets → Bicep secure params → App Service app settings (Key Vault optional later)
- User manually: creates resource group, configures GitHub settings, updates Google OAuth console

## Phases

### Phase 0 — Prereqs (manual, user)
- Create Azure resource group (user does this)
- Register Entra app / enable OIDC federated credentials for the repo (subject: repo:magnair/planagain:ref:refs/heads/master + environment)
- Assign Contributor on the RG to that identity
- GitHub repo secrets: AZURE_CLIENT_ID, AZURE_TENANT_ID, AZURE_SUBSCRIPTION_ID, PG_ADMIN_PASSWORD, JWT_SECRET, GOOGLE_CLIENT_ID, GOOGLE_CLIENT_SECRET
- GitHub repo variables: AZURE_RG, AZURE_LOCATION, APP_NAME, FRONTEND_BASE_URL, VITE_API_BASE_URL, VITE_SIGNALR_HUB_URL
- Enable GitHub Pages (source: GitHub Actions)

### Phase 1 — Backend prod-readiness (code)
- Program.cs: run `db.Database.Migrate()` for Production too (guarded), currently dev-only
- Program.cs: allow multiple CORS origins (Frontend:BaseUrl may be comma list) for pages URL
- Add UseForwardedHeaders (App Service reverse proxy) so OAuth redirect_uri uses https
- Ensure Npgsql connection string uses SSL Mode=Require in prod (via app setting)
- Confirm WebSockets enabled for SignalR (App Service setting webSocketsEnabled=true in Bicep)

### Phase 2 — Bicep infra (infra/ folder)
- infra/main.bicep (targetScope resourceGroup) + params file infra/main.bicepparam
- Modules: appServicePlan (Linux B1), webApp (.NET 9, appSettings, webSockets, healthCheck),
  postgres (flexible server + database + firewall allow Azure services)
- Web app appSettings: ConnectionStrings__Default, Jwt__*, Google__*, Frontend__BaseUrl, ASPNETCORE_ENVIRONMENT=Production
- Secure params: pgAdminPassword, jwtSecret, googleClientId, googleClientSecret
- Output: webApp default hostname

### Phase 3 — Infra deploy workflow (.github/workflows/infra.yml)
- Manual dispatch (workflow_dispatch) + optional push on infra/**
- azure/login@v2 (OIDC) → az deployment group create against user's RG, passing secrets as params

### Phase 4 — Backend CD (.github/workflows/backend-deploy.yml)
- Trigger: push to master on backend/** (after backend CI passes) or workflow_dispatch
- dotnet publish -c Release → azure/webapps-deploy@v3 using OIDC (azure/login) to App Service
- Environment "production" for approval gate (optional)

### Phase 5 — Frontend prod-readiness (code)
- vite.config.ts: set base '/planagain/'
- Add SPA fallback for Pages: copy dist/index.html → dist/404.html in build step (or postbuild)
- Ensure React Router basename matches base ('/planagain')
- Env: VITE_API_BASE_URL + VITE_SIGNALR_HUB_URL injected at build from repo vars

### Phase 6 — Frontend CD (.github/workflows/frontend-deploy.yml)
- Trigger: push to master on frontend/**
- Build with env vars → actions/upload-pages-artifact → actions/deploy-pages (permissions: pages write, id-token write)

### Phase 7 — Post-deploy manual config
- Google Cloud Console: add prod authorized redirect URI https://<app>.azurewebsites.net/signin-google and JS origin
- Set Frontend__BaseUrl app setting to Pages URL; set VITE_* vars to App Service URL
- Smoke test end-to-end (login, board CRUD, SignalR)

## Verification
- infra.yml run succeeds; RG shows plan, web app, postgres
- backend health endpoint returns 200; Swagger disabled in prod
- Google login round-trips to Pages /auth/callback
- Frontend loads at Pages URL, API calls hit App Service, SignalR connects (WS)

## Key decisions (recommended, user can override)
- OIDC over publish profile (no long-lived secret)
- App settings for secrets now, Key Vault later
- Startup migrations (single instance) vs separate migrate step — recommend startup
- Project site base path /planagain/ (vs custom domain)
