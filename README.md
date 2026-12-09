# Incedo WM Banking Portal

A banking onboarding and customer support web application built for the Incedo WM pre-joining assessment. Customers can apply for a savings account or credit card, submit a sample KYC document, and follow the application through review. Support staff can manage tickets and use an assistant to prepare responses.

The project uses fictional banking policies and synthetic data. It does not open real accounts, issue cards, verify identities, or process payments.

## Features

| Role | What they can do |
| --- | --- |
| **Customer** | Register, sign in, edit a banking profile, submit applications, upload and download their own KYC documents, view decision notifications, and open and track support tickets. |
| **Support agent** | Review tickets, update status and estimated response time, analyze tickets, and edit and send replies. |
| **Admin** | Review submitted applications, download sample KYC documents, approve or reject applications, and use the staff support queue. |

The support assistant displays a **ticket summary**, **suggested reply**, **sentiment**, and **recommended next action**. Staff review the draft before sending it.

## Technology stack

- **Web application** — ASP.NET Core MVC, C#, Razor views, and Bootstrap
- **Database** — Entity Framework Core and SQLite
- **Authentication and authorization** — ASP.NET Core Identity with Customer, Agent, and Admin roles
- **Document storage** — Private local storage by default, with an optional Amazon S3 provider
- **Support assistant** — Local Ollama embeddings and model generation with Qdrant cosine retrieval; a rule-based fallback and an optional Amazon Bedrock provider

## Run locally on Windows

### Prerequisites

Install the **.NET 10 SDK**. Open PowerShell in the folder containing `WmBankingPortal.csproj` and check that `dotnet --list-sdks` shows a `10.0` SDK.

### Set up the database and start the app

```powershell
dotnet restore
dotnet tool restore
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet tool run dotnet-ef database update
dotnet run --no-launch-profile --urls http://localhost:5080
```

For the complete local AI demo, start the prerequisites in the Local RAG section before analyzing a ticket. Open [http://localhost:5080](http://localhost:5080) after PowerShell shows **Now listening on**. The database update command creates the tables on a fresh copy. Keep PowerShell open while using the app.

### Set up the demo accounts

Register each address below, choose a demo password, and use the on-screen confirmation link.

| Role | Demo address |
| --- | --- |
| Customer | `customer@example.test` |
| Support agent | `agent@example.test` |
| Admin | `admin@example.test` |

A newly registered ordinary customer receives the Customer role automatically. The two reserved staff addresses are for local Development setup only. After confirming them, stop the app with **Ctrl+C**, restart it, and sign in to pick up the Agent or Admin role. Never expose this Development demo to a public network.

## Demo walkthrough

1. **Customer profile and application.** Sign in as the customer. Open **My Profile**, save a fictional name and city, and refresh to confirm the values persist. Submit a savings account or credit card application. Open it and upload a synthetic PNG up to 5 MB.
2. **KYC review and decision.** Sign in as admin in a separate browser profile or private window. Open **Review Applications → Review application**, download the sample document, then return to the queue and approve or reject the application. Refresh **Applications** as the customer to see the status and in-app notification.
3. **Support ticket and assistant.** As the customer, open a ticket titled **KYC upload failed**, with a message such as **“I’m frustrated because my demo PNG upload failed.”** As an agent, open **Support Queue** and select **Analyze ticket**. Check the four outputs and the retrieved KYC help article. Edit the draft, send it, and update the ticket status and estimated response time. Refresh the customer’s ticket to see the reply and changes.
4. **Access control.** While signed in as the agent, try opening `/AdminApplications` and confirm that access is denied. Open a customer KYC download link in a signed-out browser and confirm that it asks you to sign in.

## AWS integration and verification status

The default settings in `appsettings.json` are `Kyc:Provider = Local` and `Assistant:Provider = Rag`. **The local demo makes zero AWS calls and requires no AWS credentials.**

| Integration | What the code supports | Live verification |
| --- | --- | --- |
| Amazon S3 | List, upload, and download KYC objects in a private bucket. The application checks access before returning a file. | Verified application upload, list, and download; private bucket settings and AES-256 encryption confirmed. |
| Amazon Bedrock | Send a synthetic ticket and Qdrant-retrieved chunks to a model for the four assistant outputs. If the Bedrock request fails, the app displays the local rules. | Model invocation was denied, and the account console requested a paid-plan upgrade. Local RAG works. |

To enable S3 in an authorized AWS environment, supply `Kyc:Bucket` and `Kyc:Region`, then set `Kyc:Provider` to `S3`. To enable Bedrock, supply `Assistant:Region` and `Assistant:ModelId`, then set `Assistant:Provider` to `Bedrock`. The AWS identity needs permission for the relevant bucket operations or model invocation. Keep credentials outside the repository.

Both Bedrock and Rag modes use semantic retrieval from Qdrant. Rag uses local Ollama generation; Bedrock uses the configured AWS model. Local rules are retained as a clearly labeled fallback.

### Run with a private S3 bucket

Install AWS CLI v2, sign in using a named profile, and restore the NuGet dependencies (including AWSSDK.Signin). Use the actual bucket and region from your AWS project. For a temporary local cloud test:

```powershell
aws login --profile incedo-demo
$env:AWS_PROFILE = "incedo-demo"
$env:Kyc__Provider = "S3"
$env:Kyc__Bucket = "YOUR_PRIVATE_BUCKET"
$env:Kyc__Region = "YOUR_AWS_REGION"
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --no-launch-profile --urls http://localhost:5080
```

Alternatively, use the Windows launcher. It checks that the AWS account remains on the active Free plan with credits and that the bucket has all public-access blocks enabled before starting S3 mode:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Start-AwsDemo.ps1 -Bucket YOUR_PRIVATE_BUCKET -Region YOUR_AWS_REGION
```

If using a portable .NET SDK, supply its executable path with `-DotnetPath`. Keep Ollama and Qdrant running for the local RAG assistant.


Use a fresh application with a synthetic document when switching providers. Private local files remain in PrivateKyc; changing the provider does not migrate files between storage locations. Keep the AWS account on its confirmed Free plan and do not put credentials or the bucket configuration into Git.
## Data and security

- Identity handles account passwords and sign-in. Role checks protect staff pages, and ownership checks protect customer records and downloads.
- KYC files are stored outside the public web folder in Local mode. Uploads are checked for size, extension, and PNG signature.
- The repository includes the source code and database migrations. The local SQLite database (`app.db`), uploaded files (`PrivateKyc/`), passwords, and AWS credentials stay out of Git.
- The app is designed for a local assessment demo with synthetic data.

## Full local RAG setup (no AWS charges)

1. Install [Ollama for Windows](https://ollama.com/download/windows). Open a new PowerShell window and run:
   ```powershell
   ollama pull nomic-embed-text
   ollama pull qwen2.5:1.5b
   ollama list
   ```
   Keep Ollama running. Both models are local; cloud model tags are not needed.
2. In another PowerShell window, from the project folder, start Qdrant:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\scripts\Start-Qdrant.ps1
   ```
   This downloads the official Windows x64 release of Qdrant on the first run and keeps its data in the ignored LocalRagRuntime folder. The service is bound to 127.0.0.1:6333. Keep the terminal running. The native Windows binary may return 404 for the optional dashboard. Confirm the database by opening http://127.0.0.1:6333/collections instead. If Windows cannot start the executable, consult the Qdrant release notes or install the Microsoft Visual C++ Redistributable. [Qdrant releases](https://github.com/qdrant/qdrant/releases/tag/v1.18.3)
3. In the app terminal run the standard setup and start command. In the agent account, analyze a synthetic ticket. A successful result displays **Local RAG · Ollama + Qdrant (cosine similarity)** and the returned source chunks with similarity scores. If it displays **Local rules — RAG unavailable**, check that Ollama and Qdrant are running and both model downloads completed.

The full pipeline splits five mock policy documents at paragraph boundaries, embeds each chunk with nomic-embed-text, and upserts it into a content-versioned Qdrant collection using the Cosine distance metric. It embeds the ticket, retrieves up to three ranked chunks above a similarity threshold, and supplies those chunks to Qwen2.5 for structured JSON generation of the four assistant outputs. Only the mock policy chunks are persisted in Qdrant; ticket queries are transient. Existing business records remain in SQLite. The model draft remains editable and only a sent reply is saved.

## JWT bearer authentication

The MVC browser uses ASP.NET Core Identity cookies. Authenticated demo accounts can request a 15-minute RS256-signed JWT by POSTing to `/api/auth/token` with the Identity cookie and a valid anti-forgery form token. The signing key is generated in memory on application startup, so restart invalidates outstanding tokens. The protected API validates the signature, issuer, audience, expiry, current Identity security stamp and roles. Local HTTP is allowed only in Development on loopback; elsewhere HTTPS is required.

| Endpoint | Access |
| --- | --- |
| `POST /api/auth/token` | Confirmed signed-in Identity account with a valid anti-forgery token |
| `GET /api/me` | Valid JWT |
| `GET /api/applications` | Customer JWT; returns only the caller's applications |
| `GET /api/support/tickets` | Agent or Admin JWT |

For a technical check, sign into the portal, open the browser developer console, and run the following as one block (never copy a token into external tools or recordings):

```javascript
(async () => {
    const csrf = document.querySelector('input[name="__RequestVerificationToken"]').value;
    const response = await fetch('/api/auth/token', {
        method: 'POST',
        body: new URLSearchParams({ __RequestVerificationToken: csrf })
    });
    if (!response.ok) throw new Error('Token request failed: ' + response.status);
    const { accessToken } = await response.json();
    const headers = { Authorization: 'Bearer ' + accessToken };
    for (const path of ['/api/me', '/api/applications', '/api/support/tickets']) {
        const result = await fetch(path, { headers, credentials: 'omit' });
        console.log(path, result.status);
    }
    console.log('Missing token', (await fetch('/api/me', { credentials: 'omit' })).status);
})();
```

Expected responses are HTTP 200 for permitted endpoints, 403 for a valid token with an insufficient role, and 401 for missing or invalid tokens. In a production deployment, use an external OAuth/OIDC identity provider and managed signing keys.

## Verification status of upgraded features

The complete application builds with zero warnings or errors. Live Ollama/Qdrant verification retrieved relevant KYC policy chunks with real cosine scores and returned all four model-generated fields for a synthetic support ticket. The JWT signing service passed valid-token, tampered-token and wrong-key tests. The live JWT endpoint check passed against a fresh synthetic database: valid customer token returned HTTP 200, missing and invalid tokens returned HTTP 401, and a customer requesting staff tickets received HTTP 403.

## Automated local smoke test

With the application running in Development using a disposable demo database, open PowerShell 7 and run:

```powershell
./scripts/Test-Portal.ps1
```

This test registers two synthetic customers, checks automatic Customer roles, profile and application persistence, support-ticket creation, ownership restrictions, anti-forgery protection and JWT HTTP 200, 401 and 403 responses. It does not invoke AWS or generate real identity documents. It creates synthetic test records in the database of the running server. This smoke test passed on a fresh synthetic SQLite database. Separate end-to-end checks confirmed Agent/Admin role setup, application review and approval notification, agent denial from the admin queue, and staff replies appearing on the customer ticket.
