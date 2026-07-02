# YetAnotherWww — Kanban Board App

## Overview
A multi-user Kanban board application with real-time collaboration, Google authentication, and board sharing.

## Tech Stack

### Frontend (`/frontend`)
- Vite + React 18 + TypeScript
- Material UI v6
- `@dnd-kit/core` + `@dnd-kit/sortable` — drag and drop
- `@microsoft/signalr` — real-time updates
- TanStack Query (React Query) — server state and caching
- React Router v6
- Axios — HTTP client

### Backend (`/backend`)
- ASP.NET Core 9 Web API
- Architecture: Controllers → Service layer → Repository pattern
- EF Core 9 + Npgsql — PostgreSQL ORM
- ASP.NET OAuth middleware (Google) → issues own JWT
- SignalR — real-time hub
- Target: locally first, then Azure (App Service + Static Web Apps + Azure Database for PostgreSQL)

### Infrastructure
- PostgreSQL (local via Docker, Azure Database for PostgreSQL in production)
- `docker-compose.yml` at repo root for local development

## Project Structure
```
YetAnotherWww/
├── CLAUDE.md
├── docker-compose.yml
├── frontend/
│   └── (Vite React TS app)
└── backend/
    └── (ASP.NET Core 9 Web API)
```

## Data Model
```
Users           — id, email, name, avatar_url, google_id
Boards          — id, name, description, owner_id, created_at
BoardMembers    — board_id, user_id, role (Owner | Editor | Viewer)
Columns         — id, board_id, name, order
Cards           — id, column_id, title, description, due_date, priority, order
CardAssignees   — card_id, user_id
Labels          — id, board_id, name, color
CardLabels      — card_id, label_id
```

## Authentication Flow
1. User clicks "Sign in with Google" → frontend redirects to `GET /api/auth/google/login`
2. Backend initiates Google OAuth dance
3. Google redirects to `/api/auth/google/callback`
4. Backend creates/finds user in DB, issues its own JWT
5. Backend redirects to `{FRONTEND_URL}/auth/callback?token=xxx`
6. Frontend stores token in `localStorage`, attaches as `Authorization: Bearer {token}` on all API requests

## API Endpoints
```
# Auth
GET  /api/auth/google/login
GET  /api/auth/google/callback
POST /api/auth/logout

# Boards
GET    /api/boards
POST   /api/boards
GET    /api/boards/{id}
PUT    /api/boards/{id}
DELETE /api/boards/{id}

# Board members
POST   /api/boards/{id}/members        — invite by email
PUT    /api/boards/{id}/members/{userId}  — update role
DELETE /api/boards/{id}/members/{userId}

# Columns
GET    /api/boards/{id}/columns
POST   /api/boards/{id}/columns
PUT    /api/columns/{id}
DELETE /api/columns/{id}

# Cards
GET    /api/columns/{id}/cards
POST   /api/columns/{id}/cards
PUT    /api/cards/{id}
DELETE /api/cards/{id}
POST   /api/cards/{id}/move            — change column and/or order
```

## SignalR Hub — `/hubs/kanban`
Client calls:
- `JoinBoard(boardId)`
- `LeaveBoard(boardId)`

Server broadcasts (to board group):
- `CardMoved`
- `CardCreated` / `CardUpdated` / `CardDeleted`
- `ColumnCreated` / `ColumnUpdated` / `ColumnDeleted`

## Build Order
1. Scaffold frontend (Vite) and backend (.NET) projects
2. Docker Compose for local PostgreSQL
3. EF Core models + migrations
4. Google OAuth + JWT auth end-to-end
5. Boards CRUD API + frontend boards list/create
6. Columns CRUD
7. Cards CRUD
8. Drag-and-drop (column reorder + card move)
9. SignalR real-time sync
10. Board sharing / member management
11. Labels, assignees, due dates, priority
12. Azure deployment config

## Local Development
```bash
# Start PostgreSQL
docker-compose up -d

# Backend
cd backend && dotnet run

# Frontend
cd frontend && npm run dev
```

## Environment Variables

### Backend (`appsettings.Development.json`)
```json
{
  "ConnectionStrings": {
    "Default": "Host=localhost;Port=5432;Database=kanban;Username=kanban;Password=kanban"
  },
  "Jwt": {
    "Secret": "<dev-secret-min-32-chars>",
    "Issuer": "kanban-api",
    "Audience": "kanban-app",
    "ExpiryMinutes": 60
  },
  "Google": {
    "ClientId": "<google-client-id>",
    "ClientSecret": "<google-client-secret>"
  },
  "Frontend": {
    "BaseUrl": "http://localhost:5173"
  }
}
```

### Frontend (`.env.local`)
```
VITE_API_BASE_URL=http://localhost:5000
VITE_SIGNALR_HUB_URL=http://localhost:5000/hubs/kanban
```
