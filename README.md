# BankPal — Secure Banking Web Application

A full-stack banking web application built with **ASP.NET Core 10 + Blazor**, featuring customer-facing banking workflows and an **AI-powered support agent assistant**.

**Live URL:** [https://bankpal-gre8h2g8h4drdeg7.indiasouthcentral-01.azurewebsites.net/](https://bankpal-gre8h2g8h4drdeg7.indiasouthcentral-01.azurewebsites.net/)

> **Note:** The app is hosted on Azure App Service **Free tier (F1)**. It goes to sleep after 20 minutes of inactivity. If the page is slow to load, please wait **15–30 seconds** for the cold start — it will come up.

---

## Features

### Part A — Customer facing Web Application
- **Register & Profile** — Create an account and complete your banking profile
- **Product Applications** — Apply for Savings Accounts, Personal Loans, and Credit Cards
- **KYC Document Upload** — Securely upload identification documents (PDF, JPG, PNG)
- **Application Status Tracking** — Real-time status: Submitted → Under Review → KYC Verified → Approved/Rejected
- **In-App Notifications** — Get notified on every status change
- **Support Tickets** — Raise and track support requests with live messaging

### Part B — AI-Powered Agent Assistant
- **Ticket Summarization** — One-click AI analysis of support ticket conversations
- **Sentiment Detection** — Positive / Negative / Neutral / Frustrated classification
- **Suggested Reply Generation** — Agent reviews and edits before sending
- **Next-Best Actions** — Context-aware recommended actions for the agent
- **PII Masking** — All customer data is masked before being sent to the AI model

---

## Tech Stack

| Layer | Technology |
|---|---|
| Backend | ASP.NET Core 8, Blazor Web App (Server interactivity) |
| Auth | ASP.NET Core Identity with roles: Customer, Agent, Admin |
| Database | SQLite via EF Core (swap to Azure SQL: change one line in `Program.cs`) |
| File Storage | Local filesystem (dev) / Azure Blob Storage (prod), via `IFileStore` interface |
| AI | OpenRouter (OpenAI-compatible), `google/gemma-4-26b-a4b-it:free` |
| Hosting | Azure App Service (F1 Free Tier) |
| CI/CD | GitHub Actions → Azure Web App Deploy |

---

## Architecture Diagram

```
┌─────────────────────────────────────────────────────────┐
│                     Azure App Service                    │
│                                                          │
│  ┌────────────────────────────────────────────────────┐  │
│  │          Blazor Web App (Server-rendered)          │  │
│  │  ┌──────────┐  ┌──────────┐  ┌──────────────────┐ │  │
│  │  │ Customer │  │  Agent   │  │      Admin       │ │  │
│  │  │  Pages   │  │  Pages   │  │      Pages       │ │  │
│  │  └────┬─────┘  └────┬─────┘  └────────┬─────────┘ │  │
│  │       └─────────────┼──────────────────┘           │  │
│  │                     ▼                              │  │
│  │  ┌──────────────────────────────────────────────┐  │  │
│  │  │            ASP.NET Core Services             │  │  │
│  │  │  IFileStore  │  IAiAssistant  │  Identity    │  │  │
│  │  └──────┬───────┴───────┬────────┴──────────────┘  │  │
│  └─────────┼───────────────┼───────────────────────────┘  │
│            │               │                             │
│  ┌─────────▼─┐     ┌───────▼──────────────────────────┐ │
│  │  Azure    │     │          OpenRouter API           │ │
│  │  Blob     │     │   (google/gemma-4-26b-a4b:free)  │ │
│  │  Storage  │     └──────────────────────────────────┘ │
│  └───────────┘                                          │
│                                                          │
│  ┌─────────────────────────────────────────────────────┐ │
│  │  SQLite DB (dev) / Azure SQL (prod)                 │ │
│  └─────────────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────────────┘
```

---

## Application Status State Machine

```
Submitted ──(Admin)──> UnderReview ──(Admin)──> KycVerified ──(Admin)──> Approved
                            │                        │
                            └──────(Admin)───────────┴──> Rejected
```

---

## Local Setup

### Prerequisites
- .NET 8 SDK
- Git

### Run Locally

```bash
git clone https://github.com/khushigoyal05/bankpal.git
cd bankpal

# Set secrets (any OpenAI-compatible provider: Gemini, GitHub Models, Groq, OpenRouter...)
cd BankPal
dotnet user-secrets set "Ai:BaseUrl" "https://generativelanguage.googleapis.com/v1beta/openai/chat/completions"
dotnet user-secrets set "Ai:ApiKey" "YOUR_API_KEY"
dotnet user-secrets set "Ai:Model" "gemini-2.5-flash"

# Run
dotnet run
```

The app runs at `https://localhost:7xxx`. The database is auto-created on first run.

### Demo Accounts (seeded automatically)

| Role | Email | Password |
|---|---|---|
| Customer | customer@bankpal.demo | Demo@12345 |
| Agent | agent@bankpal.demo | Demo@12345 |
| Admin | admin@bankpal.demo | Demo@12345 |
| Customer (self-registered via the Register page) | khushi@bankpal.demo | Demo@12345 |

---

## Azure Deployment

### One-time setup

1. Create an Azure App Service (Free F1 tier, Linux, .NET 8)
2. In App Service → Configuration → Application Settings, add:
   - `Ai__BaseUrl` = your provider's chat/completions URL (OpenAI-compatible)
   - `Ai__ApiKey` = your key
   - `Ai__Model` = the model id for that provider
   - `AzureBlobStorage__ConnectionString` = your blob connection string
   - `AzureBlobStorage__ContainerName` = `kyc-documents`
3. Download the publish profile from App Service → Deployment Center
4. In GitHub → Settings → Secrets, add:
   - `AZURE_WEBAPP_NAME` = your app name
   - `AZURE_PUBLISH_PROFILE` = paste the downloaded publish profile

### CI/CD

Every push to `main` triggers GitHub Actions:  
`checkout → dotnet build → dotnet test → dotnet publish → azure deploy`

---

## Security Design

| Concern | Approach |
|---|---|
| Authentication | ASP.NET Core Identity, bcrypt-hashed passwords |
| Authorization | Role-based (`[Authorize(Roles = "...")]`) on every page |
| Data isolation | Every query filters by authenticated `userId` |
| File uploads | Extension + content-type + magic byte validation; max 5MB |
| File access | Never served directly; authorization checked at download endpoint |
| PII masking | Email, phone, PAN, Aadhaar masked before sending to AI |
| Audit log | KYC access and status changes logged to `AuditLog` table |
| Secrets | App Service Application Settings in prod; `dotnet user-secrets` locally |
| HTTPS | Enforced via `app.UseHttpsRedirection()` |
| Anti-forgery | Blazor server enforces CSRF protection built-in |
| SQL injection | EF Core parameterized queries throughout |

---

## How This Maps to AWS

| Azure | AWS Equivalent |
|---|---|
| App Service (F1) | Elastic Beanstalk (free tier) or ECS Fargate |
| Azure Blob Storage | S3 (private bucket + pre-signed URLs instead of SAS) |
| Azure SQL | RDS (or Aurora Serverless v2) |
| App Service App Settings | Elastic Beanstalk environment variables or Systems Manager Parameter Store |
| GitHub Actions deploy | Same GitHub Actions with `aws-actions/configure-aws-credentials` + Beanstalk deploy action |

The `IFileStore` and `IAiAssistant` interfaces mean the cloud provider is swappable with a one-line DI registration change.

---

## Design Decisions & Trade-offs

**Single project over clean architecture** — Saves setup time for a demo. For production, split into `Core`, `Infrastructure`, `Web` layers.

**SQLite over Azure SQL** — Zero cost, one-file DB, no provisioning. The EF provider swap is a one-liner. SQLite doesn't support multiple writer replicas, so it's unsuitable for scale-out.

**Blazor Server over React/Angular** — One language, one project, Identity pages scaffold automatically. Trade-off: requires a persistent SignalR connection; not suitable for high-concurrency serverless.

**OpenRouter free tier** — 50 requests/day without credits. Each ticket analysis is persisted so the AI is never called twice for the same ticket unless regenerated. If the app needed higher throughput, buying $10 of credits raises the limit to 1,000/day.

**AI human-in-the-loop** — The agent sees the suggested reply but must actively click "Copy to Reply" and can edit it before sending. The AI never sends messages autonomously.

---

## Running Tests

```bash
dotnet test
```

Tests cover:
- Application status state machine (valid & invalid transitions)  
- AI response parsing (JSON, markdown code fences, PII masking)
