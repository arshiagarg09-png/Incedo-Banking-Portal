\# Incedo WM Banking Portal



This is a demo banking and customer support portal built with ASP.NET Core MVC, C#, Razor, Bootstrap, ASP.NET Core Identity, Entity Framework Core, and SQLite. Use fictional accounts, tickets, and documents.



\## Run on Windows



Install the .NET 10 SDK. Open PowerShell in the project folder and run:



```powershell

dotnet restore

dotnet tool restore

$env:ASPNETCORE\_ENVIRONMENT = 'Development'

dotnet tool run dotnet-ef database update

dotnet run --no-launch-profile --urls http://localhost:5080

```



Open \[http://localhost:5080](http://localhost:5080). The database update command creates the SQLite tables on a fresh checkout.



\## Create the demo accounts



Register the three addresses below and use the on-screen confirmation link for each. Choose your own demo passwords. After confirming all three accounts, stop the app with Ctrl+C and start it again with the same run command. In Development mode, the app assigns roles to these demo addresses at startup. Sign in after restarting.



| Account | What to demonstrate |

|---|---|

| `customer@example.test` | Submit a savings or credit card application, upload a fake PNG, track decisions, and open a support ticket. |

| `agent@example.test` | Update a ticket’s status and estimated response time, analyze it, and edit and send a reply. |

| `admin@example.test` | Approve or reject a submitted application and use the staff support queue. |



\## Try the main workflows



1\. As the customer, submit an application and upload a fake PNG. Check that you can download it from your application page.

2\. As the admin, approve or reject that application. Refresh the customer’s Applications page to see the new status and notification.

3\. As the customer, open a ticket about a failed KYC upload. As the agent, analyze it and check the summary, suggested reply, sentiment, next action, and matching help article. Edit and send the reply, then check that the customer sees it.

4\. While signed in as the agent, try opening `/AdminApplications` and confirm that access is

