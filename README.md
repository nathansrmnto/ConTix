# ConTix

**Concert Ticketing and Management System**

ConTix is an ASP.NET Core MVC application for browsing concerts, managing ticket inventory, and purchasing ticket categories through a simulated checkout.

This application is being developed for **COMP 019 – Applications Development and Emerging Technologies**.

## Implemented Features

- Browse, search, and filter upcoming concerts; view ticket categories, prices, sales windows, and availability.
- Create customer accounts and use role-separated customer and administrator sign-in.
- Manage concerts and ticket categories, including event details, sales windows, inventory, and status.
- Add ticket categories to a customer cart and checkout with an atomic inventory check.
- Simulate payment approval without collecting card details; confirmed orders include unique ticket codes and a status history.
- View and filter customer order history; administrators can manage orders, mark completed events, or cancel/refund simulated orders.
- Customer profiles and password changes; administrators can search and block customer accounts.
- Store identity, concerts, ticket categories, registrations, carts, orders, payments, and tickets in SQL Server through EF Core migrations.
- Seed a sample concert with General Admission, VIP Experience, and Balcony categories in Development when the database has no concerts.

Payments are simulated only; no real payment processing or card information is handled. Reserved seat maps and gate scanning are not included. Direct registrations from the initial MVP remain viewable as historical records; new purchases use the cart and order flow.

## Technology Stack

| Component | Technology |
| --- | --- |
| Language / framework | C# / .NET 10 |
| Web framework | ASP.NET Core MVC |
| Interface | Razor Views, HTML, CSS, Bootstrap |
| Data access | Entity Framework Core (Code First) |
| Database | Microsoft SQL Server |
| Authentication | ASP.NET Core Identity |
| Testing | NUnit workflow tests and functional testing |
| Development environment | Visual Studio |
| Collaboration | Git and GitHub |

The team will use the same agreed .NET SDK and package versions.

## Repository

- **Source code:** https://github.com/nathansrmnto/ConTix
- **Downloads:** [GitHub Releases](https://github.com/nathansrmnto/ConTix/releases)
- **Tasks and issues:** [GitHub Issues](https://github.com/nathansrmnto/ConTix/issues)
- **Code reviews:** [Pull Requests](https://github.com/nathansrmnto/ConTix/pulls)
- **Contribution guidelines:** [mini_guide.md](docs/mini_guide.md)
- **Project workflow and repository management:** [docs/PROJECT_WORKFLOW.md](docs/PROJECT_WORKFLOW.md)
- **Windows release installation:** [docs/RELEASE_INSTALLATION.md](docs/RELEASE_INSTALLATION.md)

The Windows x64 release is a self-contained ZIP installer. It includes a setup script, a Start Menu launcher, and the SQL migration script; it still requires a separately installed SQL Server or LocalDB. See the installation guide for setup steps and limitations.

### Collaboration Workflow

1. Select an assigned GitHub Issue.
2. Create a task-specific branch from the updated `main` branch.
3. Implement and test the change locally.
4. Commit and push the branch.
5. Open a Pull Request targeting `main`.
6. Address review feedback, obtain approval, and merge.
7. Update the Issue and project board.

**Do not push feature changes directly to `main`.** See [mini_guide.md](docs/mini_guide.md) for detailed instructions.

## Development Setup

### Prerequisites

- GitHub access to this repository.
- Visual Studio with the **ASP.NET and web development** workload.
- .NET 10 SDK.
- Microsoft SQL Server or LocalDB, plus SQL Server Management Studio when needed.

### Get the Source Code

1. In Visual Studio, select **Clone a repository**, or open **Git → Clone Repository**.
2. Enter `https://github.com/nathansrmnto/ConTix.git`.
3. Select a local folder and clone the repository.
4. Open `ConTix.sln`.
5. Restore NuGet packages and build the solution.
6. Configure the local SQL Server connection and apply the team's EF Core migrations.
7. Run `dotnet test` from the repository root.
8. Run the application with **F5** or the HTTPS launch profile.

Only the designated project-setup contributor should create or change the initial MVC solution. Follow the repository's feature-branch and PR workflow.

### Data and Configuration

From the project directory (`ConTix`), configure a local SQL Server connection and optional administrator through User Secrets:

```powershell
cd ConTix
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=YOUR_SQL_SERVER;Database=ConTix;Trusted_Connection=True;TrustServerCertificate=True;"
dotnet user-secrets set "SeedAdmin:Email" "admin@example.test"
dotnet user-secrets set "SeedAdmin:Password" "Use-A-Unique-Strong-Password!"
dotnet user-secrets set "SeedAdmin:FullName" "ConTix Administrator"
dotnet restore
dotnet build
dotnet run
```

In Development, startup applies pending migrations and adds a sample event when the database is empty. Configure both administrator email and password to seed an admin account; there is no built-in default account. Public registration creates Customer-role accounts only.

Customer sign-in: `/Account/Login`. Administrator sign-in: `/Admin/Login`. Customer routes include `/Dashboard`, `/Cart`, `/Orders`, and `/Account/Profile`. Administrator routes include `/Admin`, `/Concerts/Manage`, `/Orders`, and `/Admin/Customers`. Use separate accounts and log out before switching portals in the same browser session.

The test project uses an in-memory SQLite database and does not require a SQL Server instance. The web application itself requires SQL Server as configured above.

- Store C# models, controllers, Razor Views, EF Core migrations, and project files in Git.
- Do not commit passwords, API keys, private configuration, or local database files.
- The included `.gitignore` excludes Visual Studio caches and build outputs; it does not replace proper secret management.

## Team Responsibilities

| Role | Responsibilities |
| --- | --- |
| Scrum Master | Coordinate tasks, branches, pull requests, and sprint progress. |
| Developer | Lead application architecture and feature implementation. |
| Business Analyst | Define requirements, workflows, and database relationships. |
| QA Tester | Prepare test cases, NUnit tests, and verification evidence. |
| Documentation | Maintain technical documentation and final project evidence. |

Team members may contribute to multiple work areas. Assignment and progress details are maintained in GitHub Issues.

## Project Documentation

The final submission includes this public repository and a separate project report documenting the development process, MVC architecture, OOP/SOLID principles, EF Core database design, version control, and testing. The report will describe actual implemented functionality and verified test results.

## References

- [ASP.NET Core MVC documentation](https://learn.microsoft.com/en-us/aspnet/core/mvc/overview)
- [ASP.NET Core Identity documentation](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity)
- [Entity Framework Core documentation](https://learn.microsoft.com/en-us/ef/core/)
- [GitHub Pull Requests](https://docs.github.com/en/pull-requests)
