# NovaGear Store — Full-Stack + Mobile E-Commerce Platform

A production-style **Modular Monolith** e-commerce platform built with **.NET 11**, **Angular 22**, **Flutter 3.50**, **PostgreSQL 17**, **Redis 7**, **Hangfire**, and **Docker**.

---

## Architecture Overview

```mermaid
flowchart LR
    Web["Angular 22 Storefront & Console<br/>(HttpOnly Cookies)"] -->|HTTPS / REST| Api[".NET 11 Modular Monolith<br/>(Catalog • Identity • Orders)"]
    Mobile["Flutter 3.50 Mobile App<br/>(Bearer JWT + SecureStorage)"] -->|HTTPS / REST| Api
    Api -->|EF Core Write + Dapper Read| Pg[("PostgreSQL 17")]
    Api -->|Read-Through Cache| Redis[("Redis 7")]
    Api -->|Transactional Outbox| Hangfire["Hangfire Worker"]
```

---

## Key Engineering Highlights

### 1. Backend (`.NET 11` Modular Monolith)
- **Modular Structure:** Cleanly separated modules (`Catalog`, `Identity`, `Orders`) with `Api`, `Contracts`, `Domain`, `Data`, and `Validation` layers.
- **CQRS-lite Data Access:** **Entity Framework Core** for transactional writes and **Dapper** for fast SQL read queries.
- **Caching & Background Jobs:** **Redis** read-through caching with automatic invalidation on mutations, plus **Transactional Outbox** processed by **Hangfire**.
- **Security & Auth:**
  - Dual authentication: **`HttpOnly` Cookies** for Angular web and **`Bearer` JWT** (`X-Client-Type: mobile`) for Flutter.
  - **Refresh Token Rotation** with **Reuse Detection** (revokes all active sessions on token reuse).
  - **Google OAuth** (`Google:ClientId` via User Secrets / Environment Variables).
  - **Rate Limiting** (`auth`, `orders`, and global policies), **AdminOnly** Hangfire dashboard authorization, `FluentValidation`, `ProblemDetails`, and `Serilog`.

### 2. Web Frontend (`Angular 22`)
- **Dark Glassmorphic UI (`NovaGear Store`):** Storefront with featured product hero, category filters, search, and slide-over cart drawer.
- **Admin Console (`/console`):** RBAC-guarded catalog & order management, live PostgreSQL/Redis health indicators, and dev-only quick login (`isDevMode()`).

### 3. Mobile App (`Flutter 3.50` — `novagear_mobile`)
- **State & Networking:** `Riverpod` + `Dio` interceptor (auto-attaches `Bearer` token and refreshes on `401`) + `flutter_secure_storage`.
- **Features:** Storefront, product details, persistent local cart (`shared_preferences`), Google Sign-In, order placement, order details bottom sheet, and order cancellation.

### 4. DevOps & Testing
- Multi-stage **`Dockerfile`** + **`docker-compose.yml`** (PostgreSQL 17 + Redis 7 + Seq).
- **`GitHub Actions`** CI pipeline ([`.github/workflows/ci.yml`](.github/workflows/ci.yml)) building Angular, .NET 11, and running integration/unit tests.

---

## Project Structure

```text
AngularApp-freetrial/
├── AngularApp-freetrial.Server/   # .NET 11 Modular Monolith API + Hangfire + Outbox
├── AngularApp-freetrial.Tests/    # xUnit integration & security tests
├── angularapp-freetrial.client/   # Angular 22 Storefront & Admin Console
├── novagear_mobile/               # Flutter 3.50 Android/iOS mobile app
├── .github/workflows/ci.yml       # CI pipeline
├── docker-compose.yml             # PostgreSQL, Redis, and Seq
└── Dockerfile                     # Multi-stage production container
```

---

## Quick Start (Local Development)

### 1. Start Infrastructure (PostgreSQL & Redis)
```powershell
docker compose up -d
```

### 2. Run `.NET 11` Server
```powershell
cd AngularApp-freetrial.Server
dotnet run --launch-profile https
```

### 3. Run `Angular` Client
```powershell
cd angularapp-freetrial.client
npm install
npm start
```

### 4. Run `Flutter` Mobile App (Android via USB)
```powershell
adb reverse tcp:7161 tcp:7161
cd novagear_mobile
flutter run --dart-define=API_BASE_URL=https://localhost:7161
```

---

## Running Tests

```powershell
# .NET xUnit tests
dotnet test AngularApp-freetrial.Tests/AngularApp-freetrial.Tests.csproj

# Angular unit tests
cd angularapp-freetrial.client
npm test -- --watch=false

# Flutter analyze & tests
cd novagear_mobile
flutter analyze
flutter test
```
