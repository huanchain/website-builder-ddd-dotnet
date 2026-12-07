# SiteForge — Drag & Drop Website Builder (.NET 8 DDD + React + SQL Server + Redis)

A full-stack, visual drag-and-drop website builder built with **C# / .NET 8** using **Domain-Driven Design (DDD)**, **CQRS (MediatR)**, **SQL Server (EF Core 8)**, **Redis**, **Swagger / OpenAPI**, **React 18 + TypeScript + Tailwind CSS**, **Docker**, **Kubernetes**, and **GitHub Actions CI/CD**.

---

## Architecture Overview

```mermaid
flowchart LR
    User["Creator / Visitor Browser"] --> Nginx["Nginx Gateway / React SPA (:3000)"]
    Nginx -->|/api & /swagger| Api[".NET 8 Web API + Swagger (:5080)"]
    subgraph DDD["DDD Backend (.NET 8)"]
        Api --> App["Application Layer (CQRS / MediatR / FluentValidation)"]
        App --> Domain["Domain Layer (Aggregates, Value Objects, Domain Events)"]
        App --> Infra["Infrastructure Layer (EF Core, Redis, JWT, HTML Compiler)"]
    end
    Infra --> Sql[("SQL Server 2022")]
    Infra <--> Redis[("Redis 7 Cache")]
```

### Key Features
- **Clean DDD Layers**
  - **`WebsiteBuilder.Domain`**: Pure domain model with zero framework coupling — `User`, `Website`, `Page`, `WebsiteTemplate` aggregates/entities, `Email`, `Subdomain`, `PageSlug`, `ThemeSettings`, `SeoMetadata`, `BlockNode` value objects, invariants, and domain events (`WebsiteCreatedEvent`, `WebsitePublishedEvent`, `PageLayoutUpdatedEvent`, etc.).
  - **`WebsiteBuilder.Application`**: CQRS commands & queries via `MediatR`, pipeline behaviors for `FluentValidation` and performance logging, automated **Redis cache invalidation** on domain events.
  - **`WebsiteBuilder.Infrastructure`**: EF Core 8 with **SQL Server** resilient retry execution strategy & migrations, **StackExchange.Redis** distributed caching, PBKDF2-SHA256 password hashing + JWT Bearer auth, and XSS-safe **HTML5 + CSS compiler**.
  - **`WebsiteBuilder.Api`**: REST API, RFC 7807 `ProblemDetails` global exception handling, **Swagger / OpenAPI 3.0** with JWT Authorize dialog, and SQL Server + Redis health checks (`/health`, `/health/ready`).
- **Interactive React Drag-and-Drop Website Builder (`frontend/`)**
  - Drag blocks from a 12-component palette (`Navbar`, `Hero`, `Heading`, `Text`, `Image`, `Button`, `Features`, `Pricing`, `Testimonials`, `Contact Form`, `Divider`, `Footer`) directly onto the canvas and reorder with `@dnd-kit`.
  - Live **Property Inspector**, **Theme Studio** (colors, typography, border radius), **Multi-Page Manager**, **Responsive Viewports** (Desktop / Tablet / Mobile), **Undo / Redo**, **Live HTML5 Export & Download**, and **One-Click Publish** to Redis-cached public endpoints.
  - Includes a **Local Sandbox Mode** to explore the drag-and-drop studio immediately even without a running backend.
- **Full Containerization & Deployment**
  - Multi-stage Dockerfiles for `.NET 8` API and React/Nginx frontend.
  - `docker-compose.yml` (local stack) & `docker-compose.prod.yml` (production + Nginx gateway).
  - Kubernetes manifests (`deploy/k8s/`) with SQL Server `StatefulSet`, Redis, API `Deployment` + `HPA`, Web `Deployment`, and Nginx `Ingress`.
  - GitHub Actions CI (`.github/workflows/ci.yml`) and CD to GHCR + SSH production deploy (`.github/workflows/deploy.yml`).

---

## Quick Start with Docker (Recommended)

```bash
cp .env.example .env
docker compose up --build -d
```

Once healthy (SQL Server migrations and demo seed data run automatically on startup):

| Service | URL |
|---|---|
| **React Website Builder UI** | http://localhost:3000 |
| **Swagger / OpenAPI Docs** | http://localhost:5080/swagger (or http://localhost:3000/swagger) |
| **Live Published Demo Site (HTML)** | http://localhost:5080/api/public/sites/siteforge-demo/render |
| **Live Published Demo Site (JSON + Redis `X-Cache`)** | http://localhost:5080/api/public/sites/siteforge-demo |
| **Readiness Health Check (SQL Server + Redis)** | http://localhost:5080/health/ready |

### Seeded Demo Credentials
- **Email:** `demo@siteforge.dev`
- **Password:** `Demo@12345`

---

## Local Development (Without Full Docker Stack)

### 1. Start SQL Server & Redis
```bash
docker compose up -d sqlserver redis
```

### 2. Run .NET 8 Backend API
```bash
dotnet restore WebsiteBuilder.sln
dotnet build WebsiteBuilder.sln
dotnet test WebsiteBuilder.sln
dotnet run --project src/WebsiteBuilder.Api --urls http://localhost:5080
```
Open Swagger UI at **http://localhost:5080/swagger**.

### 3. Run React Frontend
```bash
cd frontend
npm install
npm run dev
```
Open **http://localhost:5173** (Vite proxies `/api` and `/swagger` automatically to `http://localhost:5080`).

---

## REST API & Swagger Endpoints

| Group | Method & Route | Description |
|---|---|---|
| **Auth (IAM)** | `POST /api/auth/register` | Register a new creator account |
| | `POST /api/auth/login` | Authenticate and obtain a JWT Bearer token |
| | `GET /api/auth/me` | Get authenticated user profile |
| **Websites** | `GET /api/websites` | List current user's websites *(Redis cached)* |
| | `GET /api/websites/{id}` | Get full website aggregate with pages & blocks *(Redis cached)* |
| | `POST /api/websites` | Create a new website |
| | `PUT /api/websites/{id}` | Update website name, subdomain & description |
| | `PUT /api/websites/{id}/theme` | Update website theme palette, font & radius |
| | `POST /api/websites/{id}/publish` | Publish immutable snapshot & refresh Redis cache |
| | `POST /api/websites/{id}/unpublish` | Unpublish website & invalidate Redis cache |
| | `GET /api/websites/{id}/export-html` | Compile & export standalone HTML5 + CSS |
| | `DELETE /api/websites/{id}` | Permanently delete website |
| **Pages & DnD Layout** | `POST /api/websites/{id}/pages` | Add a new page |
| | `PUT /api/websites/{id}/pages/{pageId}/layout` | Save drag-and-drop block tree JSON |
| | `PUT /api/websites/{id}/pages/{pageId}` | Update page title, slug, homepage & SEO |
| | `PUT /api/websites/{id}/pages/reorder` | Reorder pages |
| | `DELETE /api/websites/{id}/pages/{pageId}` | Remove page |
| **Templates** | `GET /api/templates` | List starter templates *(Redis cached)* |
| | `POST /api/templates/{id}/create-website` | Clone a template into a new website |
| **Public Edge Delivery** | `GET /api/public/sites/{subdomain}` | Fetch published website JSON (`X-Cache: HIT/MISS`) |
| | `GET /api/public/sites/{subdomain}/render` | Render published website page as live HTML5 |
| **Health** | `GET /health` & `GET /health/ready` | Liveness & SQL Server + Redis readiness probes |

---

## Production Deployment

### Option A: Production Docker Compose + Nginx Gateway
```bash
cp .env.example .env
# Edit .env with strong SQL Server, Redis, and JWT secrets
chmod +x deploy/scripts/deploy.sh
./deploy/scripts/deploy.sh
```

### Option B: Kubernetes
```bash
cp deploy/k8s/secret.example.yaml deploy/k8s/secret.yaml
# Edit deploy/k8s/secret.yaml with production secrets
kubectl apply -f deploy/k8s/namespace.yaml
kubectl apply -f deploy/k8s/configmap.yaml
kubectl apply -f deploy/k8s/secret.yaml
kubectl apply -f deploy/k8s/sqlserver.yaml
kubectl apply -f deploy/k8s/redis.yaml
kubectl apply -f deploy/k8s/api.yaml
kubectl apply -f deploy/k8s/web-and-ingress.yaml
```

### Option C: Automated CI/CD (GitHub Actions)
- Push to `main` runs `.NET 8` build + unit tests, React TypeScript + Vite build, and Docker image verification.
- On `main` or version tags (`v*`), images are pushed to **GitHub Container Registry (GHCR)**.
- Configure optional repository secrets `DEPLOY_HOST`, `DEPLOY_USER`, `DEPLOY_SSH_KEY`, and `DEPLOY_PATH` to enable zero-touch SSH deployments.

---

## Project Structure

```text
├── WebsiteBuilder.sln
├── docker-compose.yml
├── docker-compose.prod.yml
├── .github/workflows/
│   ├── ci.yml
│   └── deploy.yml
├── deploy/
│   ├── nginx/nginx.prod.conf
│   ├── k8s/
│   └── scripts/deploy.sh
├── src/
│   ├── WebsiteBuilder.Domain/
│   ├── WebsiteBuilder.Application/
│   ├── WebsiteBuilder.Infrastructure/
│   └── WebsiteBuilder.Api/
├── tests/
│   ├── WebsiteBuilder.Domain.UnitTests/
│   └── WebsiteBuilder.Application.UnitTests/
└── frontend/
    ├── Dockerfile
    ├── nginx.conf
    └── src/
```
