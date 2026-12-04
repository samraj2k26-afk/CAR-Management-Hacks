# 0002 – Stack choices
Status: Accepted

- **Sign-in:** local username + password, ASP.NET Core `PasswordHasher`, 5-failure / 5-minute lockout, JWT bearer (HS256, 60 min). Roles are stored in the database and read at login.
- **Database:** SQL Server on localhost, EF Core 10, rowversion concurrency, SQL SEQUENCE for CAR numbers (collision-checked against imported numbers).
- **Attachments:** local private folder (`%LOCALAPPDATA%/CarApp/attachments` by default) behind `IAttachmentStore`; keep it on an encrypted disk.
- **Notifications:** outbox + dispatcher + reminder job are real. The email and Teams senders are log-only adapters behind `IEmailSender` / `ITeamsNotifier` until ACS and the Agents SDK are provisioned.
- **Hosting:** Angular is built into `Car.Api/wwwroot` and served by the API over `https://localhost:7001` (one deployable).
