# SiteForge — Drag & Drop Website Builder (.NET 8 DDD + gRPC + WebSocket + Kafka + Elasticsearch + React + SQL Server + Redis)

A full-stack, visual drag-and-drop website builder built with **C# / .NET 8** using **Domain-Driven Design (DDD)**, **CQRS (MediatR)**, **REST + Swagger/OpenAPI**, **gRPC (HTTP/2 + Reflection + HealthChecks)**, **WebSockets (Live Collaboration + Redis Pub/Sub)**, **Apache Kafka (KRaft Event Streaming + Kafka UI)**, **Elasticsearch 8 (Full-Text Fuzzy Search Read Model)**, **SQL Server (EF Core 8)**, **Redis**, **React 18 + TypeScript + Tailwind CSS**, **Docker**, **Kubernetes**, and **GitHub Actions CI/CD**.

---

## Architecture Overview

```mermaid
flowchart LR
    User["Creator / Visitor Browser"] --> Nginx["Nginx Gateway / React SPA (:3000)"]
    GrpcClient["gRPC Client / Microservice"] -->|"HTTP/2 gRPC (:5090)"| Api
    Nginx -->|"/api, /swagger & /ws (WebSocket)"| Api[".NET 8 Web API + Swagger + gRPC + WS (:5080 / :5090)"]
    subgraph DDD["DDD Backend (.NET 8)"]
        Api --> App["Application Layer (CQRS / MediatR / FluentValidation)"]
        App --> Domain["Domain Layer (Aggregates, Value Objects, Domain Events)"]
        App --> Infra["Infrastructure Layer (EF Core, Redis, Kafka, Elasticsearch, JWT)"]
    end
    Infra --> Sql[("SQL Server 2022")]
    Infra <--> Redis[("Redis 7 Cache + Pub/Sub")]
    Infra <--> Kafka[("Apache Kafka KRaft (:9092)")]
    Infra <--> ES[("Elasticsearch 8 (:9200)")]
    Kafka --> KafkaUI["Kafka UI (:8085)"]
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
| **gRPC Endpoint (HTTP/2 + Reflection)** | `localhost:5090` (`websitebuilder.v1.WebsiteBuilderGrpc`) |
| **WebSocket Live Collaboration** | `ws://localhost:5080/ws/websites/{websiteId}?access_token=<JWT>` |
| **Apache Kafka Broker (KRaft)** | `localhost:9092` (internal `kafka:29092`) |
| **Kafka UI (Topics & Messages Explorer)** | http://localhost:8085 |
| **Elasticsearch 8 Search Engine** | http://localhost:9200 (`siteforge-websites` index) |
| **Live Published Demo Site (HTML)** | http://localhost:5080/api/public/sites/siteforge-demo/render |
| **Live Published Demo Site (JSON + Redis `X-Cache`)** | http://localhost:5080/api/public/sites/siteforge-demo |
| **Readiness Health Check (SQL + Redis + Kafka + ES)** | http://localhost:5080/health/ready |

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
| **Elasticsearch Search** | `GET /api/search/websites?q=...` | Full-text fuzzy search across your websites & page block copy |
| | `GET /api/search/public?q=...` | Public full-text search across published websites |
| | `POST /api/search/reindex` | Bulk reindex websites into Elasticsearch |
| **Kafka Events** | `GET /api/events/topics` | List configured Kafka topics & broker metadata |
| | `GET /api/events/recent` | Inspect recent domain events consumed from Kafka |
| **Health** | `GET /health` & `GET /health/ready` | Liveness & SQL Server + Redis + Kafka + Elasticsearch readiness probes |

---

## gRPC API (`websitebuilder.v1.WebsiteBuilderGrpc`)

Proto contract: `src/WebsiteBuilder.Api/Protos/website_builder.proto`  
Supports **gRPC Server Reflection**, standard **`grpc.health.v1.Health`**, **JWT Bearer metadata auth**, **server-streaming snapshots**, and canonical DDD-to-gRPC `StatusCode` mapping via `GrpcExceptionInterceptor`.

| RPC | Auth | Description |
|---|---|---|
| `GetPublishedSite` | Public | Fetch Redis-cached published website schema & blocks |
| `RenderPublishedHtml` | Public | Compile and return HTML5 for a published page |
| `ListTemplates` | Public | List starter templates (optional category filter) |
| `StreamPublishedSiteSnapshot` | Public (Server Stream) | Stream live version & cache status updates for a subdomain |
| `GetUserWebsites` | JWT Bearer | List authenticated user's websites |
| `GetWebsiteById` | JWT Bearer | Get website aggregate with pages & block JSON |
| `CreateWebsite` | JWT Bearer | Create a new website |
| `UpdatePageLayout` | JWT Bearer | Save drag-and-drop `blocks_json` for a page |
| `PublishWebsite` | JWT Bearer | Publish snapshot & refresh Redis cache |

### Example `grpcurl` Commands

```bash
# List services via gRPC Server Reflection
grpcurl -plaintext localhost:5090 list

# Fetch Redis-cached published demo website
grpcurl -plaintext -d '{"subdomain":"siteforge-demo"}' \
  localhost:5090 websitebuilder.v1.WebsiteBuilderGrpc/GetPublishedSite

# Stream live snapshot updates (Server-Streaming RPC)
grpcurl -plaintext -d '{"subdomain":"siteforge-demo"}' \
  localhost:5090 websitebuilder.v1.WebsiteBuilderGrpc/StreamPublishedSiteSnapshot

# Call an authenticated gRPC endpoint using JWT from /api/auth/login
grpcurl -plaintext -H "authorization: Bearer <YOUR_JWT_TOKEN>" \
  localhost:5090 websitebuilder.v1.WebsiteBuilderGrpc/GetUserWebsites

# gRPC Health Check
grpcurl -plaintext localhost:5090 grpc.health.v1.Health/Check
```

---

## WebSocket Live Collaboration (`/ws/websites/{websiteId}`)

Native ASP.NET Core WebSockets backed by a **Redis Pub/Sub backplane** (`wb:ws:broadcast`) so live collaboration scales cleanly across multiple API replicas in Docker or Kubernetes.

- **Auth:** Pass JWT via `?access_token=<JWT>` query string (for browser `WebSocket`) or `Authorization: Bearer <JWT>` header.
- **Client → Server Messages:**
  - `{"type":"ping"}` → replies `{"type":"pong"}`
  - `{"type":"cursor.select","blockId":"hero-1"}` → broadcasts collaborator selection badge to other editors
  - `{"type":"layout.draft","pageId":"<guid>","blocks":[...]}` → real-time drag-and-drop canvas sync across tabs/users
  - `{"type":"theme.draft","theme":{...}}` → live theme synchronization
- **Server → Client Events (including DDD Domain Events):**
  - `connected`, `presence.updated`, `layout.draft`, `theme.draft`, `layout.saved`, `website.published`, `website.unpublished`, `website.updated`

```bash
# Test WebSocket endpoint with wscat
npx wscat -c "ws://localhost:5080/ws/websites/<WEBSITE_ID>?access_token=<JWT_TOKEN>"
> {"type":"ping"}
< {"type":"pong","timestampUtc":"..."}
```

---

## Apache Kafka Event Streaming (KRaft Mode)

Every DDD Domain Event is automatically published as a versioned JSON `IntegrationEventEnvelope` via `Confluent.Kafka` (`Acks=All`, idempotence enabled, Snappy compression) and consumed by `KafkaDomainEventConsumerService` with manual offset commit:

| Kafka Topic | Partition Key | Events |
|---|---|---|
| `siteforge.users.events` | `UserId` | `user.registered` |
| `siteforge.websites.events` | `WebsiteId` | `website.created`, `website.updated`, `website.published`, `website.unpublished` |
| `siteforge.pages.events` | `WebsiteId` | `page.layout.updated` |

- Inspect topics & live payloads visually at **http://localhost:8085** (**Kafka UI**) or via Swagger at **`GET /api/events/recent`**.
- Deploy in Kubernetes with `kubectl apply -f deploy/k8s/kafka.yaml`.

---

## Elasticsearch 8 Full-Text Search (`siteforge-websites`)

Uses the official **`Elastic.Clients.Elasticsearch` 8.x** SDK as a CQRS search read model kept in sync automatically via DDD Domain Events (`WebsiteSearchSyncHandler`):

- Indexes website metadata (`name^3`, `subdomain^2.5`, `pageTitles^2`, `description^1.5`) plus **recursively extracted text from every drag-and-drop block** (`hero`, `features`, `pricing`, `testimonials`, `text`, etc.).
- Supports `AUTO` fuzziness multi-match queries, strict per-owner & published-only filtering, bulk reindexing (`POST /api/search/reindex`), and a built-in search bar on the React Dashboard.
- Deploy in Kubernetes with `kubectl apply -f deploy/k8s/elasticsearch.yaml`.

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
