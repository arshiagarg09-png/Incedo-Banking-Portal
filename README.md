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
- **Support assistant** — Local keyword retrieval and rules by default, with an optional Amazon Bedrock provider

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

Open [http://localhost:5080](http://localhost:5080) after PowerShell shows **Now listening on**. The database update command creates the tables on a fresh copy. Keep PowerShell open while using the app.

### Set up the demo accounts

Register each address below, choose a demo password, and use the on-screen confirmation link.

| Role | Demo address |
| --- | --- |
| Customer | `customer@example.test` |
| Support agent | `agent@example.test` |
| Admin | `admin@example.test` |

After confirming the accounts, stop the app with **Ctrl+C** and run the same start command again. In Development mode, startup code assigns the roles to these demo addresses. Sign out and back in if a browser window was already signed in.

## Demo walkthrough

1. **Customer profile and application.** Sign in as the customer. Open **My Profile**, save a fictional name and city, and refresh to confirm the values persist. Submit a savings account or credit card application. Open it and upload a synthetic PNG up to 5 MB.
2. **KYC review and decision.** Sign in as admin in a separate browser profile or private window. Open **Review Applications → Review KYC**, download the sample document, then return to the queue and approve or reject the application. Refresh **Applications** as the customer to see the status and in-app notification.
3. **Support ticket and assistant.** As the customer, open a ticket titled **KYC upload failed**, with a message such as **“I’m frustrated because my demo PNG upload failed.”** As an agent, open **Support Queue** and select **Analyze ticket**. Check the four outputs and the retrieved KYC help article. Edit the draft, send it, and update the ticket status and estimated response time. Refresh the customer’s ticket to see the reply and changes.
4. **Access control.** While signed in as the agent, try opening `/AdminApplications` and confirm that access is denied. Open a customer KYC download link in a signed-out browser and confirm that it asks you to sign in.

## AWS integration and verification status

The default settings in `appsettings.json` are `Kyc:Provider = Local` and `Assistant:Provider = Local`. **The local demo makes zero AWS calls and requires no AWS credentials.**

| Integration | What the code supports | Live verification |
| --- | --- | --- |
| Amazon S3 | List, upload, and download KYC objects in a private bucket. The application checks access before returning a file. | Pending |
| Amazon Bedrock | Send a synthetic ticket and relevant mock help articles to a model for the four assistant outputs. If the Bedrock request fails, the app displays the local result. | Pending |

To enable S3 in an authorized AWS environment, supply `Kyc:Bucket` and `Kyc:Region`, then set `Kyc:Provider` to `S3`. To enable Bedrock, supply `Assistant:Region` and `Assistant:ModelId`, then set `Assistant:Provider` to `Bedrock`. The AWS identity needs permission for the relevant bucket operations or model invocation. Keep credentials outside the repository.

In Bedrock mode, the app first retrieves relevant articles from the mock banking knowledge base, then includes them in the model request. This is **retrieval-augmented generation (RAG)**. Local mode uses the same retrieval step and produces its outputs with rules.

## Data and security

- Identity handles account passwords and sign-in. Role checks protect staff pages, and ownership checks protect customer records and downloads.
- KYC files are stored outside the public web folder in Local mode. Uploads are checked for size, extension, and PNG signature.
- The repository includes the source code and database migrations. The local SQLite database (`app.db`), uploaded files (`PrivateKyc/`), passwords, and AWS credentials stay out of Git.
- The app is designed for a local assessment demo with synthetic data.
