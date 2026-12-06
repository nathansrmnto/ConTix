# ConTix Project Workflow

This guide defines the ConTix repository structure, GitHub management procedures, and initial development workflow.

## 1. Project Management Approach

The team uses an Agile-inspired workflow with GitHub Issues for tasks, a GitHub Project board for progress, and Pull Requests for review and integration.

### Team Responsibilities

| Role | Primary responsibilities |
| --- | --- |
| Scrum Master | Maintain workflow, coordinate assignments, track deadlines and blockers, organize reviews and merges. |
| Developer | Lead the ASP.NET Core MVC application structure, authentication, EF Core, and feature development. |
| Business Analyst | Define functional requirements, user journeys, data entities, and acceptance criteria. |
| QA Tester | Prepare test cases, run functional and NUnit tests, document defects and retest fixes. |
| Documentation | Maintain the final report, architectural explanations, screenshots, and project evidence. |

These are coordination roles. Team members can assist with development and testing beyond their primary assignment.

## 2. Repository Structure

The repository begins with documentation and the Visual Studio `.gitignore`. The initial MVC project will be added by the team member assigned to project setup.

Expected layout after setup (actual solution filename and additional generated directories may vary):

~~~text
ConTix/                        # Git repository root
├── .gitignore
├── README.md
├── CONTRIBUTING.md
├── docs/
│   └── PROJECT_WORKFLOW.md
├── ConTix.sln or ConTix.slnx
└── ConTix/                    # ASP.NET Core MVC project
    ├── Controllers/
    ├── Data/
    ├── Models/
    ├── Views/
    ├── wwwroot/
    ├── Program.cs
    ├── appsettings.json
    └── ConTix.csproj
~~~

The team should keep a single Git repository and avoid generating a second nested `.git` directory.

## 3. Branch Strategy and Management

### Branches

- `main`: Stable, reviewed, integrated application.
- `feature/project-setup`: Initial MVC solution and project configuration.
- `feature/authentication`: Account registration, login, logout, and authorization.
- `feature/concert-crud`: Concert management.
- `feature/ticket-registration`: Ticket category selection and registrations.
- `test/nunit`: Automated tests.
- `docs/description`: Project documentation.
- `fix/description`: Corrections to existing behavior.

**Create feature branches when the work begins**, using the latest `main` as the starting point.

### Create a Branch on GitHub

1. Open the [ConTix repository](https://github.com/nathansrmnto/ConTix).
2. On the **Code** tab, select the branch menu currently showing `main`.
3. Type a new branch name, such as `feature/project-setup`.
4. Select **Create branch from main**.
5. Confirm that the branch is available in the repository's branch list.
6. Assign the branch to the contributor responsible for that feature.

### Branch and Pull Request Policy

1. No feature commits directly to `main`.
2. Contributors push commits to task-specific branches.
3. Each completed feature has a PR targeting `main`.
4. At least one other team member reviews the PR before merging.
5. Resolve conflicts and run relevant checks before merging.
6. Close or update related GitHub Issues after merging.

For contributor-specific Visual Studio instructions, see [CONTRIBUTING.md](../CONTRIBUTING.md).

## 4. Protect the Main Branch

The Scrum Master configures repository rules after at least one other member has accepted their collaborator invitation.

### Configure a Branch Ruleset

1. Open **ConTix → Settings**.
2. In the sidebar, open **Rules → Rulesets**.
3. Select **New ruleset → New branch ruleset**. If the interface uses classic protection instead, navigate to **Branches → Add classic branch protection rule**.
4. Set the name to `Protect main`.
5. Set **Enforcement status** to **Active**.
6. Under **Target branches**, include the default branch (`main`).
7. Enable **Require a pull request before merging**.
8. Set **Required approvals** to **1**.
9. Block force pushes; restrict deletion of the protected branch if available.
10. Do not require status checks until the team has configured working automated checks.
11. Save the ruleset, then verify its rules are active.

**Review responsibility:** A contributor cannot approve their own PR. Another teammate must review it. If GitHub displays unavailable controls, verify repository permissions and available GitHub plan features.

Reference: [GitHub repository rulesets](https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-rulesets/creating-rulesets-for-a-repository).

## 5. Organize Tasks Using GitHub Issues and Projects

### Create a Project Board

1. Open the repository owner's GitHub profile.
2. Select **Projects → New project**.
3. Choose a **Board** layout.
4. Name the project `ConTix – COMP 019 Final Project`.
5. Set the Status field to **To Do**, **In Progress**, **In Review**, and **Done**. Add or rename statuses if the board initially has fewer.
6. Add/link the ConTix repository when that setting is available.
7. Add Issues to the board and assign their current status.

### Create and Assign an Issue

1. Open [ConTix Issues](https://github.com/nathansrmnto/ConTix/issues).
2. Select **New issue**.
3. Enter a clear task title.
4. Describe the goal, expected changes, acceptance criteria, and dependencies.
5. Assign a responsible contributor.
6. Add a suitable label and project when available.
7. Create the Issue, then place it in **To Do** until work begins.

Issue template:

~~~markdown
## Goal
Describe the outcome.

## Tasks
- [ ] Task 1
- [ ] Task 2

## Acceptance Criteria
- [ ] Expected behavior works
- [ ] Relevant checks/tests pass
- [ ] Pull Request has been reviewed

## Dependencies or Notes
Identify related work or blockers.
~~~

### Initial Task Backlog

| Task | Lead role | Expected result |
| --- | --- | --- |
| Confirm system requirements and scope | Business Analyst | User roles, registration rules, and core features documented |
| Design the database ERD | Business Analyst | Concert, category, registration, and account relationships defined |
| Initialize the MVC application | Developer | Project builds locally and setup PR is merged |
| Configure Identity and SQL Server | Developer | Registration/login and database access verified |
| Implement concert CRUD | Developer + assigned contributor | Add, list, view, edit, and delete concert records |
| Implement ticket registration | Developer + assigned contributor | Ticket category and capacity rules verified |
| Create automated and functional tests | QA Tester | Documented test cases and verified NUnit results |
| Prepare the final project report | Documentation | Sections match actual code and include evidence |
| Perform final integration review | Scrum Master + all members | Reviewed application, repository, and report ready |

Assign actual owners and dates in GitHub. The backlog above describes planned work; it does not indicate completion.

### Status Definitions

- **To Do:** Assigned but not yet started.
- **In Progress:** Work is active.
- **In Review:** Changes are ready for teammate review.
- **Done:** Work is reviewed, merged, and verified.

The Scrum Master checks Issues and PRs regularly, helps resolve blockers, and records actual milestone progress for the final report.

Reference: [GitHub Projects quickstart](https://docs.github.com/en/issues/planning-and-tracking-with-projects/learning-about-projects/quickstart-for-projects).

## 6. Initialize the ASP.NET Core MVC Application

**One designated contributor creates the initial solution** to avoid duplicate application scaffolds and conflicting Git histories.

### A. Confirm the Development Environment

1. Check that all contributors have Visual Studio installed with **ASP.NET and web development**.
2. Agree on one supported .NET SDK and target framework that all members can use.
3. Confirm the team can use Microsoft SQL Server or LocalDB.
4. Assign the initial setup Issue and identify the contributor responsible.

### B. Clone ConTix

1. Open Visual Studio.
2. Choose **Clone a repository** from the start screen, or **Git → Clone Repository**.
3. Enter `https://github.com/nathansrmnto/ConTix.git`.
4. Choose a folder, such as `C:\Projects\ConTix`.
5. Clone the repository.
6. Check out or create `feature/project-setup` from the latest `main`.

### C. Generate the MVC Solution

1. In Visual Studio, select **File → New → Project**.
2. Search for **ASP.NET Core Web App (Model-View-Controller)** and select it.
3. Enter the project name `ConTix`.
4. Set the location **within the cloned ConTix repository**.
5. Inspect the proposed directories so the solution and project are not saved outside the repository or in unintended extra nested folders.
6. Select the team's agreed .NET version.
7. If available, choose **Authentication: Individual Accounts** to include ASP.NET Core Identity scaffolding.
8. Enable HTTPS and create the application.
9. Confirm the application files appear under the cloned repository and that the active Git branch is `feature/project-setup`.

Do not select **Create Git repository** again inside Visual Studio; the cloned folder already contains a `.git` directory.

### D. Build and Run

1. Select **Build → Build Solution**.
2. Confirm the project builds without errors.
3. Run the application with **F5** or the HTTPS launch profile.
4. Confirm the default MVC site loads.
5. Record any setup steps required by the group.

### E. Configure SQL Server and Identity

**SQL Server is required by the course.** The Identity template might use another provider by default, so do not assume it is already SQL Server-ready.

1. Inspect `Program.cs`, the data context, NuGet packages, and application configuration.
2. Add or verify the EF Core SQL Server provider package using a compatible version.
3. Configure `UseSqlServer` with a local SQL Server / LocalDB connection string.
4. Keep passwords and sensitive connection details out of committed files.
5. Create or update EF Core migrations after the data model and context are ready.
6. Apply migrations to a local database and confirm the expected tables are present.
7. Test account registration, login, and logout before calling authentication complete.

The initial scaffolding PR can be reviewed before all business features are added. Do not label SQL Server integration or login as complete until these checks pass.

### F. Commit and Merge Project Setup

1. Open **Git Changes** in Visual Studio.
2. Review files for generated artifacts or secrets.
3. Commit with `feat: initialize ConTix ASP.NET Core MVC application`.
4. Push `feature/project-setup` to GitHub.
5. Create a PR targeting `main`.
6. Request review from another teammate, resolve any feedback, and merge when ready.
7. Instruct contributors to switch to `main` and Pull before starting their own feature branches.

References:
- [Visual Studio Git integration](https://learn.microsoft.com/en-us/visualstudio/version-control/git-with-visual-studio)
- [ASP.NET Core MVC tutorial](https://learn.microsoft.com/en-us/aspnet/core/tutorials/first-mvc-app/start-mvc)
- [ASP.NET Core Identity](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity)
- [EF Core SQL Server provider](https://learn.microsoft.com/en-us/ef/core/providers/sql-server/)

## 7. Project Review and Submission

Before final submission, confirm:

- [ ] All contributors have repository access.
- [ ] `main` is protected and team branches follow the agreed policy.
- [ ] GitHub Issues and project statuses reflect actual progress.
- [ ] The MVC application builds and runs.
- [ ] Authentication and SQL Server connections work as intended.
- [ ] Required CRUD operations function.
- [ ] Relevant tests have been executed and results recorded.
- [ ] The project report describes actual implemented functionality with screenshots and code evidence.
- [ ] The public repository URL and final PDF are ready for submission.

**Course deadline:** December 15, 2026, 11:59 PM (Philippine time).
