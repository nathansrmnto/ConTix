# ConTix

**Concert Ticket Registration and Management System**

ConTix is a web application for concert registration and ticket management. Attendees can explore concerts, select a ticket category, and manage their registrations. Administrators manage concert listings, ticket categories, and registration records.

This application is being developed for **COMP 019 – Applications Development and Emerging Technologies**.

## Project Scope

The planned core functionality includes:

- **User accounts:** User registration, sign-in, sign-out, and access controls.
- **Concert browsing:** Upcoming concerts, event details, dates, venues, and available categories.
- **Ticket registration:** Ticket category selection, availability checks, and registration confirmation.
- **My Registrations:** View and cancel eligible registrations.
- **Administration:** Manage concert information, categories, capacities, and registration records.
- **Data persistence:** Store and retrieve application records with Entity Framework Core and SQL Server.

The system focuses on **registration and management**. Online payments, physical gate scanning, and reserved seat maps are outside the initial scope. The features above describe the planned system; implementation progress is tracked in GitHub Issues.

## Technology Stack

| Component | Technology |
| --- | --- |
| Language | C# |
| Web framework | ASP.NET Core MVC |
| Interface | Razor Views, HTML, CSS, Bootstrap |
| Data access | Entity Framework Core (Code First) |
| Database | Microsoft SQL Server |
| Authentication | ASP.NET Core Identity |
| Testing | NUnit and functional testing |
| Development environment | Visual Studio |
| Collaboration | Git and GitHub |

The team will use the same agreed .NET SDK and package versions.

## Repository

- **Source code:** https://github.com/nathansrmnto/ConTix
- **Tasks and issues:** [GitHub Issues](https://github.com/nathansrmnto/ConTix/issues)
- **Code reviews:** [Pull Requests](https://github.com/nathansrmnto/ConTix/pulls)
- **Contribution guidelines:** [mini_guide.md](docs/mini_guide.md)
- **Project workflow and repository management:** [docs/PROJECT_WORKFLOW.md](docs/PROJECT_WORKFLOW.md)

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
- The .NET SDK version selected by the team.
- Microsoft SQL Server or LocalDB, plus SQL Server Management Studio when needed.

### Get the Source Code

1. In Visual Studio, select **Clone a repository**, or open **Git → Clone Repository**.
2. Enter `https://github.com/nathansrmnto/ConTix.git`.
3. Select a local folder and clone the repository.
4. Open the ConTix solution (`.sln` or `.slnx`) after the initial application has been added.
5. Restore NuGet packages and build the solution.
6. Configure the local SQL Server connection and apply the team's EF Core migrations.
7. Run the application with **F5** or the HTTPS launch profile.

The repository may contain project documentation before the MVC application is checked in. If the solution file is not yet available, follow [the application setup procedure](docs/PROJECT_WORKFLOW.md#6-initialize-the-aspnet-core-mvc-application). Only the assigned team member should create the initial MVC solution.

### Data and Configuration

- Store C# models, controllers, Razor Views, EF Core migrations, and project files in Git.
- Use a local connection string appropriate to each team member's SQL Server instance.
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
