# ConTix

**Concert Ticket Registration and Management System**

A group final project for COMP 019 – Applications Development and Emerging Technologies, built with **C#, ASP.NET Core MVC, Entity Framework Core, and Microsoft SQL Server**.

> **Project status:** Under development. Features listed below are planned, not a claim that they have been implemented.

## What ConTix will do

- Register and sign in attendees and administrators.
- Browse concert details and available ticket categories.
- Allow authenticated users to register for concert tickets and view their registrations.
- Allow authorised administrators to manage concert listings, categories, and registrations.
- Save application data using EF Core and SQL Server.

**Scope:** Registration and management only; no payment processing, physical ticket scanner, or live concert inventory.

## Start here, teammates! 👋

**Repository:** https://github.com/nathansrmnto/ConTix

1. Accept your invitation to collaborate on this repository.
2. Install **Visual Studio** with the **ASP.NET and web development** workload, the agreed .NET SDK, and the required SQL Server tools.
3. In Visual Studio, choose **Git → Clone Repository** (or **Clone a repository** on the start screen).
4. Paste `https://github.com/nathansrmnto/ConTix.git`, select a local folder, and choose **Clone**.
5. Open the ConTix solution (`.sln` or `.slnx`) **once the initial MVC application has been added**. If none exists yet, that is normal.
6. Before doing your assigned work, follow the branching and commit instructions in **[CONTRIBUTING.md](CONTRIBUTING.md)**.

### The most important rules

- **Do not push changes directly to `main`.**
- Start work on a task-specific branch created from the latest `main`.
- Commit and push your own branch, then open a **Pull Request** to `main`.
- Ask another teammate to review your Pull Request before merging.
- Do not upload passwords, secrets, local databases, or automatically generated `bin/`, `obj/`, or `.vs/` files.

## Git basics

| Term | Meaning |
| --- | --- |
| **Clone** | Download the shared repository to your computer |
| **Branch** | Separate place to work without changing `main` |
| **Commit** | Save a checkpoint of your changes locally |
| **Push** | Upload your commits to GitHub |
| **Pull** | Download and integrate the latest changes |
| **Pull Request (PR)** | Request review and approval before merging |

**Our workflow:** Issue assigned → Create branch → Code → Test → Commit → Push → Pull Request → Review → Merge → Close Issue.

## Our branch names

| Branch | Purpose |
| --- | --- |
| `main` | Reviewed, stable code |
| `feature/project-setup` | Initial MVC application |
| `feature/authentication` | Registration and login |
| `feature/concert-crud` | Concert management |
| `feature/ticket-registration` | Attendee ticket registration |
| `test/nunit` | Automated testing |
| `docs/...` | Documentation updates |

**Create branches when you begin work.** Do not create or work on the same feature branch independently of another teammate unless you coordinate first.

## Where to find work

- [Issues](https://github.com/nathansrmnto/ConTix/issues) — individual tasks and bug reports.
- [Pull Requests](https://github.com/nathansrmnto/ConTix/pulls) — code ready for review.
- [CONTRIBUTING.md](CONTRIBUTING.md) — the **complete beginner teammate guide**, including Visual Studio menus, commits, and pull requests.
- [Scrum Master Setup](docs/SCRUM_MASTER_SETUP.md) — repository rules, project board, and initial MVC setup instructions.

## Team responsibilities

| Role | Primary responsibility |
| --- | --- |
| Scrum Master | Organises issues, Git workflow, reviews, and sprint progress |
| Developer | Leads MVC, authentication, EF Core, and CRUD implementation |
| Business Analyst | Defines requirements, data entities, and workflows |
| QA Tester | Creates test cases, NUnit tests, and verifies fixes |
| Documentation | Maintains documentation and collects evidence |

Roles are **primary responsibilities**. Everyone can contribute code, review PRs, and help debug.

## Running the application

The steps below apply **after the starter MVC solution has been committed**:

1. Clone the repository or pull the latest changes.
2. Open the ConTix solution in Visual Studio.
3. Let NuGet restore packages. Confirm your installed SDK matches the project's target framework.
4. Configure your own SQL Server instance and local connection string **without sharing passwords**.
5. Apply the EF Core migrations to your own database as directed by the team.
6. Press **F5** (or select the HTTPS run profile) to run the app.

If the solution is not yet present, follow the developer setup section in [Scrum Master Setup](docs/SCRUM_MASTER_SETUP.md); don't create a second unrelated project.

## Course documentation

Our final submission will include the public GitHub URL and a PDF report based on our instructor's template. Each member should save real evidence of their completed work (commits, screenshots, migrations, test results, and PRs). Do not claim a feature is finished unless it has been built and tested.

## Important learning resources

- [GitHub: Pull request quickstart](https://docs.github.com/en/pull-requests/get-started/pull-request-quickstart)
- [Microsoft: Clone a repo in Visual Studio](https://learn.microsoft.com/en-us/visualstudio/version-control/git-clone-repository)
- [Microsoft: Get started with ASP.NET Core MVC](https://learn.microsoft.com/en-us/aspnet/core/tutorials/first-mvc-app/start-mvc)
- [Microsoft: ASP.NET Core Identity](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity)
