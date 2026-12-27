# YuviAI Chat

A full-stack AI chatbot web app built with **ASP.NET Core (.NET 10)**, **MySQL 8.4**, **React (Vite)**, and the **Google Gemini API**. Designed around Clean Architecture with real-time token streaming over Server-Sent Events (SSE), secure JWT + rotating refresh-cookie authentication, file Q&A, projects, a developer prompt library, shareable snapshots, and PDF export.

---

## Features

### Core Chat & Auth
- **Authentication:** Register, login, logout, silent refresh token rotation with reuse detection, CSRF double-submit + `Origin` protection, and protected routes.
- **Guest Mode:** Visitors can try live chat right on the home page before signing up (rate-limited, nothing stored in the database).
- **Conversations:** Create, rename, pin/unpin, soft-delete, paginate, and search across titles and message contents.
- **Real-Time Streaming:** Replies stream token by token over `fetch` `POST` SSE with **Stop generating**, **Regenerate reply**, and **Edit last message**.
- **Conversation Memory:** Sends recent chat history within a configurable token budget (`Gemini:MaxContextTokens`).
- **Rich Output:** Styled Markdown rendering (`remark-gfm` + `rehype-sanitize` to strip raw HTML), crisp Prism code highlighting with one-click copy, and **Read Aloud** (`speechSynthesis`).
- **Personalization:** Profile page, password change (revokes active sessions), and custom AI instructions applied across chats.
- **Responsive UI:** Dark/light warm yellow & charcoal themes, collapsible ChatGPT-style sidebar, mobile drawer, and keyboard-accessible composer (`Enter` sends, `Shift+Enter` adds a new line).

### Workspace & Productivity
- **File Uploads & Q&A:** Upload images (`PNG`, `JPG`, `WebP`, `GIF`), PDFs (text extracted with PdfPig), and text/CSV/JSON/code files (`.txt`, `.md`, `.csv`, `.json`, `.cs`, `.js`, `.py`, `.sql`, etc.) via the `+` menu, drag-and-drop, or clipboard paste (`Ctrl+V`). Validated by size (5 MB), extension allow-list, and magic-byte signatures.
- **Voice Input:** Browser dictation using the Web Speech API.
- **Projects:** Create color-coded project folders with project-specific instructions, start chats inside a project, and move chats between projects. *(Stored per user in browser `localStorage`.)*
- **Prompt Library:** Built-in developer templates (debugging, code review, unit tests, SQL tuning, interview prep) plus saving your own reusable prompts.
- **Share & Export:** Inside any chat header — generate read-only share links (`/shared#...`), copy text/Markdown, share to WhatsApp, or **Export PDF** with full Unicode support.
- **Feedback & Admin Dashboard:** Thumbs up/down on replies and a role-based `/admin` dashboard showing users, conversations, messages, token usage, 7-day trend, and usage by model.

---

## Architecture

```mermaid
flowchart LR
    UI["frontend (React + Vite)"] -->|REST + SSE /api/v1| Api["YuviAI.Api"]
    Api --> App["YuviAI.Application"]
    Api --> Infra["YuviAI.Infrastructure"]
    Infra --> App
    Infra --> Domain["YuviAI.Domain"]
    App --> Domain
    Infra --> MySQL[("MySQL 8.4 (EF Core 10)")]
    Infra --> Gemini["Google Gemini API / MockAiProvider"]
```

```text
├── backend/
│   ├── YuviAI.Domain/          # Entities, enums, base types
│   ├── YuviAI.Application/     # DTOs, interfaces, FluentValidation, options
│   ├── YuviAI.Infrastructure/  # EF Core (MySql.EntityFrameworkCore), Identity, Gemini/Mock AI, storage
│   ├── YuviAI.Api/             # Versioned controllers (/api/v1), SSE endpoints, middleware, Swagger
│   └── YuviAI.Tests/           # xUnit unit & integration tests (SQLite in-memory)
├── frontend/
│   └── src/
│       ├── api/                # apiClient (in-memory JWT + silent refresh), sseClient
│       ├── components/         # Sidebar, Composer, MessageItem, MarkdownRenderer, CodeBlock, modals
│       ├── context/            # AuthContext, ChatContext, ThemeContext, WorkspaceContext
│       ├── hooks/              # useSpeechInput
│       ├── pages/              # HomePage, ChatPage, LoginPage, RegisterPage, ProfilePage, AdminPage, SharedChatPage
│       ├── styles/             # CSS variables & CSS Modules
│       └── utils/              # exportPdf, exportMarkdown, shareChat, formatFileSize
├── docker-compose.yml          # MySQL 8.4, API, and frontend (nginx)
├── start-backend.ps1           # One-step interactive local setup helper
└── .env.example
```

---

## Tech Stack

- **Backend:** ASP.NET Core Web API (.NET 10), C#, EF Core 10 with `MySql.EntityFrameworkCore` (Oracle), ASP.NET Core Identity, JWT Bearer + rotating HttpOnly refresh cookies, FluentValidation, Serilog, Swagger/OpenAPI, PdfPig
- **Database:** MySQL 8.4 (`utf8mb4`, `datetime(6)` timestamps, soft delete query filters, EF Core migrations)
- **Frontend:** React 19, Vite, React Router, Context API, CSS Modules, `react-markdown`, `remark-gfm`, `rehype-sanitize`, `react-syntax-highlighter`, `lucide-react`
- **AI:** Google Gemini REST API (`streamGenerateContent?alt=sse`, model configured via `Gemini:Model`, currently `gemini-3.1-flash-lite`) with `MockAiProvider` fallback when no key is configured
- **Testing & DevOps:** xUnit, `WebApplicationFactory`, Vitest, React Testing Library, Docker Compose, Nginx

---

## Local Setup

### Prerequisites
- .NET SDK 10+ (or 11 with .NET 10 runtime)
- Node.js 20+
- MySQL 8.0 / 8.4 (or Docker Desktop)

### 1. Backend Setup
Copy secrets into `dotnet user-secrets` (never commit keys or passwords):

```powershell
cd backend/YuviAI.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=yuviai_chat;User=root;Password=YOUR_MYSQL_PASSWORD;"
dotnet user-secrets set "Database:AutoMigrate" "true"
dotnet user-secrets set "Jwt:SecretKey" "REPLACE_WITH_A_RANDOM_32_PLUS_CHAR_SECRET"
dotnet user-secrets set "AdminSeed:Email" "admin@yuviai.local"
dotnet user-secrets set "AdminSeed:Password" "StrongAdmin1!"
# Optional: omit to run in demo mode (MockAiProvider)
dotnet user-secrets set "Gemini:ApiKey" "YOUR_GOOGLE_AI_STUDIO_KEY"

dotnet run --launch-profile https
```
*(Or run `.\start-backend.ps1` from the project root for guided setup.)*

- API: `http://localhost:5080` and `https://localhost:7080`
- Swagger UI: `http://localhost:5080/swagger`
- Health check: `http://localhost:5080/api/v1/health`

### 2. Frontend Setup
```powershell
cd frontend
npm install
npm run dev
```
Open `http://localhost:5173`.

---

## Run with Docker Compose

```powershell
Copy-Item .env.example .env
# Edit .env with your passwords, Jwt__SecretKey, AdminSeed__Password, and optional Gemini__ApiKey

docker compose up --build -d
```

- App (Nginx + React): `http://localhost:8080`
- API Health: `http://localhost:5080/api/v1/health`
- MySQL 8.4 (host port): `3307` *(avoids clashing with a local MySQL on `3306`)*

Stop with `docker compose down`.

---

## API Overview (`/api/v1`)

| Group | Endpoints |
| :--- | :--- |
| Health | `GET /health` |
| Auth | `GET /auth/csrf`, `POST /auth/register`, `POST /auth/login`, `POST /auth/refresh`, `POST /auth/logout` |
| Public Guest Chat | `POST /public/chat` *(SSE, rate-limited, no DB persistence)* |
| Conversations | `GET /conversations`, `POST /conversations`, `GET /conversations/{id}`, `PATCH /conversations/{id}`, `DELETE /conversations/{id}` |
| Messages | `GET /conversations/{id}/messages`, `POST /conversations/{id}/messages` *(SSE)*, `POST /conversations/{id}/messages/regenerate` *(SSE)*, `PUT /conversations/{id}/messages/{messageId}` *(SSE)* |
| Attachments | `POST /attachments` |
| Feedback | `PUT /messages/{id}/feedback`, `DELETE /messages/{id}/feedback` |
| Users | `GET /users/me`, `PATCH /users/me`, `POST /users/me/password` |
| Admin | `GET /admin/stats` *(`Admin` role only)* |

---

## Security Highlights
- Gemini API key, JWT secret, and DB credentials live only on the backend (`user-secrets` or env vars).
- Access token kept in JavaScript memory; refresh token hashed (SHA-256) in MySQL and stored in an `HttpOnly; Secure; SameSite=Strict` cookie with rotation and reuse detection.
- CSRF double-submit cookie + `Origin` allow-list checks on cookie-authenticated endpoints.
- Strict per-user ownership checks on every conversation, message, attachment, and feedback query.
- Rate limiting on auth, guest AI, authenticated AI, and general API routes (`ProblemDetails` responses on `429`).
- File upload limits, extension allow-list, and magic-byte signature validation.
- Rendered Markdown sanitized with `rehype-sanitize` to block raw HTML/script injection.

---

## Testing

```powershell
# Backend unit & integration tests
dotnet test backend/YuviAI.Tests/YuviAI.Tests.csproj

# Frontend tests & production build
cd frontend
npm test
npm run build
```

---

## Screenshots
<img width="1920" height="1020" alt="image" src="https://github.com/user-attachments/assets/b3bcdac6-8339-47a2-b5a2-134312a38a16" />
<img width="1920" height="1020" alt="image" src="https://github.com/user-attachments/assets/b5aabbd3-e3a4-424a-9ace-4de352c84288" />
<img width="1920" height="1020" alt="image" src="https://github.com/user-attachments/assets/1234ed3b-05ae-4bc0-8deb-52a8b5c13592" />
<img width="1920" height="1020" alt="image" src="https://github.com/user-attachments/assets/207179e8-9f47-478d-b65b-750ebeb410fe" />
<img width="1920" height="1020" alt="image" src="https://github.com/user-attachments/assets/58ce2b07-5471-4a4a-a4d6-e3d7d24d571b" />





<!-- Add your screenshots manually here -->
- Home page & Guest Chat
- Chat workspace (Dark / Light theme)
- Projects & Prompt Library
- File upload & code highlighting
- Admin dashboard
