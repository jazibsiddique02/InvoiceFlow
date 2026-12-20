# InvoiceFlow

**A cloud-native e-invoicing platform built with ASP.NET Core and Microsoft Azure.**

Invoices are created through a secure REST API, queued on Azure Service Bus, and processed in the background by Azure Functions, which generate a UBL 2.1 XML invoice, a ZATCA-style TLV QR code and a printable PDF. Users see the status change live in the browser through Azure SignalR Service. No passwords or keys are stored anywhere: every service-to-service connection uses Managed Identity.

![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet)
![Azure](https://img.shields.io/badge/Microsoft%20Azure-Cloud-0078D4?logo=microsoftazure)
![Tests](https://img.shields.io/badge/tests-xUnit-green)
![CI/CD](https://img.shields.io/badge/CI%2FCD-GitHub%20Actions-2088FF?logo=githubactions)

---

## Live demo

|                                   | Link                                                                                         |
| --------------------------------- | -------------------------------------------------------------------------------------------- |
| API reference (try the endpoints) | `https://invoiceflow-api-jazib-hnb5gpc4achbgtgd.centralindia-01.azurewebsites.net/scalar`    |
| Live status page                  | `https://invoiceflow-api-jazib-hnb5gpc4achbgtgd.centralindia-01.azurewebsites.net/live.html` |

> Register a user with `POST /api/auth/register`, log in on the live page, and click **Create test invoice** to watch it move from **Pending → Processing → Processed** in real time.
>
> The demo runs on free tiers, so the first request after a quiet period can take 20–40 seconds while the app and database wake up.

---

## Screenshots

| Live status updates                                   | Generated PDF invoice                            |
| ----------------------------------------------------- | ------------------------------------------------ |
| ![Live status page](docs/screenshots/live-status.png) | ![PDF invoice](docs/screenshots/invoice-pdf.png) |

| API reference (Scalar)                               | Service Bus messages in and out                          |
| ---------------------------------------------------- | -------------------------------------------------------- |
| ![Scalar API reference](docs/screenshots/scalar.png) | ![Service Bus metrics](docs/screenshots/service-bus.png) |

---

## Architecture

```mermaid
flowchart LR
    User([User / Browser])

    subgraph Azure
        API[ASP.NET Core API<br/>App Service]
        SB[(Service Bus<br/>queue)]
        FN[Azure Function<br/>invoice processor]
        SQL[(Azure SQL)]
        BLOB[(Blob Storage<br/>attachments, XML, PDF)]
        KV[Key Vault<br/>JWT signing key]
        SR[Azure SignalR Service<br/>serverless]
    end

    User -- "JWT · REST" --> API
    User <-. "live status" .-> SR
    API --> SQL
    API --> BLOB
    API -- "ProcessInvoice message" --> SB
    API -. "negotiate ticket" .-> SR
    KV -. "Key Vault reference" .-> API
    SB -- "trigger" --> FN
    FN --> SQL
    FN -- "XML + PDF" --> BLOB
    FN -- "status changed" --> SR
```

### How an invoice flows through the system

1. The user sends an invoice to `POST /api/invoices` with a JWT.
2. The API validates the input, **calculates all totals and VAT on the server**, saves the invoice as **Pending** and returns `201 Created` immediately.
3. The API puts a small message (`{ "InvoiceId": "..." }`) on the **Service Bus** queue.
4. An **Azure Function** is triggered by the message. It sets the status to **Processing**, then builds the **UBL 2.1 XML**, the **TLV QR code** and the **PDF**, and stores the files in **Blob Storage**.
5. The invoice becomes **Processed**. If anything fails, it becomes **Failed** with the reason saved, and the user can call the reprocess endpoint.
6. Every status change is pushed to that user's browser through **Azure SignalR Service**.

---

## Features

- **Invoice API:** create, list (with status filter) and view invoices, with B2B and B2C support.
- **Server-side VAT calculation:** clients can't send totals. Rounding uses `MidpointRounding.AwayFromZero` (34.125 → 34.13).
- **Duplicate protection:** an application check plus a unique database index, which also covers two requests at the same moment.
- **JWT authentication:** register and login with hashed passwords (ASP.NET Core `PasswordHasher`). Each user only sees their own invoices.
- **Attachments:** upload PDF, PNG or JPG files (max 5 MB) to an invoice, stored privately in Blob Storage.
- **Background processing:** Service Bus queue + Azure Function, with idempotent processing (a duplicate message does nothing).
- **Documents:** UBL 2.1 XML, ZATCA-style TLV QR code (Base64) and a PDF with the QR image (QuestPDF + QRCoder).
- **Failure handling:** Pending → Processing → Processed / Failed with a saved reason, and a reprocess endpoint (`202 Accepted`).
- **Live updates:** Azure SignalR Service in serverless mode, with per-user messages.
- **Automated tests and CI/CD:** xUnit tests run in GitHub Actions before every deployment.

---

## Tech stack

| Area                   | Technology                                                                                    |
| ---------------------- | --------------------------------------------------------------------------------------------- |
| Language and framework | C#, .NET 10, ASP.NET Core Web API (controllers)                                               |
| Data                   | Entity Framework Core 10, Azure SQL Database (free offer), SQL Server LocalDB for development |
| Background processing  | Azure Service Bus (Basic), Azure Functions (isolated worker, Consumption plan)                |
| Files                  | Azure Blob Storage                                                                            |
| Real-time              | Azure SignalR Service (serverless mode), `@microsoft/signalr` client                          |
| Security               | JWT bearer authentication, Managed Identity, Azure Key Vault, Azure RBAC                      |
| Documents              | UBL 2.1 XML (`System.Xml.Linq`), QuestPDF, QRCoder                                            |
| Hosting                | Azure App Service (Linux, F1), Azure Function App (Windows)                                   |
| Testing                | xUnit                                                                                         |
| CI/CD                  | GitHub Actions (separate workflows for the API and the Function)                              |
| API docs               | OpenAPI + Scalar                                                                              |

---

## Security

- **No keys or passwords in code or configuration.** The API and the Function reach Azure SQL, Blob Storage, Service Bus and SignalR with **Managed Identity**. Key access is disabled on the storage account and Service Bus.
- **Least privilege.** Each identity gets only the role it needs (for example, the API can only _send_ to Service Bus, and the Function can only _receive_).
- **Secrets:** the JWT signing key lives in **Azure Key Vault** in production and in **User Secrets** locally.
- **Data isolation:** every query filters by the user ID from the JWT. Another user's invoice returns `404`, not `403`, so its existence isn't revealed.
- **File uploads:** size and type checks, server-chosen content types, and blob names that never use the user's file name.

---

## Project structure

```
InvoiceFlow
├── InvoiceFlow.Core            # Business entities and rules (no database, no Azure)
│   ├── Entities                # Invoice, InvoiceLine, InvoiceAttachment, User
│   ├── Documents               # UBL XML builder, TLV QR generator, SellerInfo
│   ├── Interfaces              # IFileStorage, IInvoiceProcessingQueue, IInvoicePdfGenerator, ...
│   └── Messages                # ProcessInvoiceMessage
├── InvoiceFlow.Infrastructure  # EF Core, Blob Storage, Service Bus, SignalR, QuestPDF
├── InvoiceFlow.Api             # Controllers, DTOs, services, JWT, live status page
├── InvoiceFlow.Functions       # Service Bus–triggered invoice processor
└── InvoiceFlow.Tests           # xUnit tests for the business rules
```

The API and the Function share **Core** and **Infrastructure** through one `AddInfrastructure(...)` call, so both use the same database model, storage and messaging code.

---

## API endpoints

All endpoints except register and login need `Authorization: Bearer <token>`.

| Method | Endpoint                                        | Description                                 |
| ------ | ----------------------------------------------- | ------------------------------------------- |
| POST   | `/api/auth/register`                            | Create an account                           |
| POST   | `/api/auth/login`                               | Get a JWT                                   |
| POST   | `/api/invoices`                                 | Create an invoice (`201`, status `Pending`) |
| GET    | `/api/invoices?status=Processed`                | List your invoices                          |
| GET    | `/api/invoices/{id}`                            | Invoice details, lines and QR code          |
| POST   | `/api/invoices/{id}/reprocess`                  | Retry a Pending or Failed invoice (`202`)   |
| GET    | `/api/invoices/{id}/xml`                        | Download the UBL 2.1 XML                    |
| GET    | `/api/invoices/{id}/pdf`                        | Download the PDF                            |
| POST   | `/api/invoices/{id}/attachments`                | Upload an attachment                        |
| GET    | `/api/invoices/{id}/attachments`                | List attachments                            |
| GET    | `/api/invoices/{id}/attachments/{attachmentId}` | Download an attachment                      |
| DELETE | `/api/invoices/{id}/attachments/{attachmentId}` | Delete an attachment                        |
| POST   | `/api/realtime/negotiate`                       | Get a SignalR connection ticket             |

### Example request

```json
{
  "invoiceNumber": "INV-2026-0101",
  "customerName": "Al Noor Trading Est.",
  "customerVatNumber": "310123456700003",
  "issueDate": "2026-12-12",
  "currency": "SAR",
  "lines": [
    {
      "description": "Dell Latitude 5450 Laptop",
      "quantity": 2,
      "unitPrice": 4250.0,
      "vatRate": 0.15
    },
    {
      "description": "Wireless Mouse",
      "quantity": 5,
      "unitPrice": 45.5,
      "vatRate": 0.15
    },
    {
      "description": "Installation Service",
      "quantity": 1,
      "unitPrice": 350.0,
      "vatRate": 0.15
    }
  ]
}
```

Result: subtotal **9,077.50**, VAT **1,361.63**, total **10,439.13 SAR**.

---

## Running locally

### Prerequisites

- .NET 10 SDK and Visual Studio 2022/2026 (with the Azure development workload)
- SQL Server LocalDB (installed with Visual Studio)
- An Azure subscription with Blob Storage, Service Bus and SignalR Service, and your account assigned the matching data roles (the API uses your Visual Studio login through `VisualStudioCredential`)

### Steps

1. Clone the repository.
2. Add the JWT key to User Secrets for `InvoiceFlow.Api`:
   ```json
   { "Jwt": { "Key": "a-random-string-of-at-least-32-characters" } }
   ```
3. Set `Azure:TenantId` in `appsettings.Development.json`, and the Azure resource addresses in `appsettings.json` (`Storage`, `ServiceBus`, `SignalR`).
4. Create the local database:
   ```
   Update-Database   (Package Manager Console, default project: InvoiceFlow.Infrastructure)
   ```
5. Run `InvoiceFlow.Api` and open `https://localhost:<port>/scalar`.

The Function is tested in Azure (it uses identity-based Service Bus and SQL connections).

### Run the tests

```bash
dotnet test
```

---

## CI/CD

| Workflow | Runs when                                                     | Steps                                              |
| -------- | ------------------------------------------------------------- | -------------------------------------------------- |
| API      | Any push to `main`, except Function-only and Markdown changes | build → **test** → publish → deploy to App Service |
| Function | Changes in Functions, Core or Infrastructure                  | **test** → publish → deploy to the Function App    |

If a test fails, nothing is deployed. Database changes are applied with idempotent EF Core migration scripts (`Script-Migration -Idempotent`).

---

## Design decisions

- **Why a queue?** Creating documents is slow and can fail. The queue keeps the API fast and makes sure no invoice is lost while the worker is down.
- **Why only the invoice ID in the message?** Small messages, and the Function always reads the latest data from the database.
- **Why save "Failed" instead of letting Service Bus retry?** Most failures here are data problems that retrying won't fix, so the reason is saved and shown to the user, who can reprocess after the fix.
- **Why Clean Architecture?** The business rules (VAT, XML, QR) have no dependencies, which makes them easy to unit-test and lets the API and the Function share them.

### Known limitations and next steps

- Documents are **not digitally signed** and are not submitted to the ZATCA (Fatoora) APIs, because that requires real certificates. The XML is a simplified UBL 2.1 structure for demonstration.
- Saving the invoice and sending the queue message are two separate steps. The next improvement would be the **Outbox pattern**.
- Temporary errors are treated like permanent ones. A next step is to let Service Bus retry temporary failures and only mark data errors as Failed.
- Infrastructure is created in the Azure portal. Bicep templates would make it repeatable.

---

## Author

**Raja Jazib Siddique** · .NET and SAP Business One Developer
[LinkedIn](https://www.linkedin.com/in/rajajazibsiddique/) · [GitHub](https://github.com/jazibsiddique02)
