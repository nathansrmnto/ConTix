# ConTix – Scrum Master Setup Guide

Use this guide for the repository setup after creating the GitHub repo and inviting collaborators.

## Step 3 — Agree on a branch strategy

**Rule:** `main` is stable. Everyone works on short-lived branches, then opens a PR.

1. Go to https://github.com/nathansrmnto/ConTix → **Code**.
2. Find the branch dropdown displaying `main`.
3. Type a new branch name such as `feature/project-setup`.
4. Select **Create branch from main**.
5. Tell the assigned member the exact branch name.
6. For later tasks, have members create branches from the *latest* main.

Suggested naming:
- `feature/project-setup`
- `feature/authentication`
- `feature/concert-crud`
- `feature/ticket-registration`
- `test/nunit`
- `docs/project-report`
- `fix/describe-problem`

Do not create all branches ahead of time. Create them as tasks begin.

## Step 4 — Protect main

1. Go to repository **Settings**.
2. Open **Rules → Rulesets** (some layouts offer **Branches → Add classic branch protection rule**).
3. Click **New ruleset → New branch ruleset**.
4. Name it `Protect main`.
5. Set enforcement to **Active**.
6. Under **Target branches**, include the **default branch** (main).
7. Enable **Require a pull request before merging**.
8. Set **Required approvals** to **1**.
9. Keep force pushes blocked; restrict branch deletion if available.
10. Do not require status checks before you have a configured working CI check.
11. Save the ruleset.

**Important:** Have at least two collaborators actively participating; a PR author cannot approve their own PR. If the owner opens a PR, another collaborator should review.

Official documentation: https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-rulesets/creating-rulesets-for-a-repository

## Step 5 — Create issues and a board

### A. Create a GitHub Project

1. From your GitHub profile, choose **Projects → New project**.
2. Choose **Board** under **Start from scratch**.
3. Name it `ConTix – COMP 019 Final Project`.
4. Set up the status field/columns: **To Do**, **In Progress**, **In Review**, **Done**. Some templates begin with Todo, In Progress and Done; add/rename statuses if needed.
5. Save the project.
6. Add the ConTix repository as its linked/default repository if the project interface offers this option.

### B. Create GitHub Issues

1. Go to https://github.com/nathansrmnto/ConTix/issues.
2. Select **New issue**.
3. Enter a title, e.g. `Set up the ConTix MVC application`.
4. Describe the purpose and acceptance criteria (how to know the issue is finished).
5. Assign the appropriate member and optionally set a label.
6. Save/submit the issue.
7. Add it to the ConTix project using the Issue sidebar **Projects** field, or add it from the project board.
8. Move the item across statuses as progress changes.

### Suggested initial issues

| Title | Suggested primary owner | Done when |
| --- | --- | --- |
| Define MVP and concert registration rules | Business Analyst | Requirements and flows are agreed |
| Draft entities and ERD | Business Analyst | Concert, category, registration, and user relationships documented |
| Set up MVC solution | Developer | Project builds and runs; PR merged |
| Add Individual Accounts / SQL Server | Developer | Login and registration verified using SQL Server |
| Concert CRUD | Developer + contributor | Create, list, details, edit and delete all work |
| Ticket category and registration | Developer + contributor | Capacity and user ownership checks verified |
| Write NUnit tests | QA Tester | Relevant automated tests pass |
| End-to-end verification and screenshots | QA Tester | Real test results and evidence captured |
| Complete final PDF report | Documentation member | All seven template sections match real implementation |
| Final integration review | Scrum Master + whole group | App builds; PRs reviewed; repo and PDF verified |

These are *proposed* tasks, not claims that work is completed.

### What each issue description should include

```markdown
## Goal
What should this task accomplish?

## Tasks
- [ ] First task
- [ ] Second task

## Acceptance criteria
- [ ] The expected feature works locally
- [ ] Relevant tests/checks pass
- [ ] Evidence or screenshot is available
- [ ] Pull request is reviewed

## Notes / dependencies
Who needs to finish a related task first?
```

Official docs: https://docs.github.com/en/issues/planning-and-tracking-with-projects/learning-about-projects/quickstart-for-projects

## Step 6 — Add initial ASP.NET Core MVC code

**Only one designated member should create the initial solution.**

1. Confirm all members can open the GitHub repository, and agree on the .NET version. **.NET 10 LTS + Visual Studio 2026** is a current supported option, provided everyone's installed SDK supports it. Older class examples use .NET 8, so check requirements before deciding.
2. The Developer opens Visual Studio and chooses **Git → Clone Repository**.
3. Clone `https://github.com/nathansrmnto/ConTix.git` into a local folder such as `C:\Projects\ConTix`.
4. Switch from `main` to `feature/project-setup` or create that branch from the newest `main`.
5. Choose **File → New → Project** and select **ASP.NET Core Web App (Model-View-Controller)** (not the Razor Pages-only template).
6. Enter project name `ConTix`. Set the **Location** to the cloned repository folder, and check the directory preview so the solution/project stay inside the cloned ConTix repo. Do **not** create or initialize a second Git repository.
7. Choose the agreed .NET target version. For the built-in registration/login UI, select **Authentication: Individual Accounts** if offered. Use HTTPS and leave container/Docker options disabled unless the team needs them.
8. Select **Create**.
9. Confirm Visual Studio added an MVC solution inside the cloned folder and that **Git Changes** lists its files on `feature/project-setup`.
10. Build → **Build Solution**, then **F5** to verify the starter app loads. Test login/register only after checking database setup and migrations.
11. **Important database check:** Identity templates can use SQLite depending on how the app was created. Your professor requires SQL Server. Inspect `Program.cs`, the EF provider package, and `appsettings.json`; configure EF Core **UseSqlServer**, a local SQL Server/LocalDB connection string, and migrations. Do not claim SQL Server is finished just because the login pages are visible.
12. Commit with `Set up ConTix ASP.NET Core MVC project`, then **Push** or **Publish Branch**.
13. On GitHub, open a PR from `feature/project-setup` to `main`. Ask a teammate to review it.
14. Once approved and tested, merge; tell everyone to pull the latest `main` before continuing.

### Expected structure (example; actual generated filenames can vary)

```text
ConTix/                    <- cloned GitHub repository
├── .gitignore
├── README.md
├── CONTRIBUTING.md
├── docs/
├── ConTix.sln or ConTix.slnx
└── ConTix/                <- ASP.NET Core MVC project
    ├── Controllers/
    ├── Models/
    ├── Views/
    ├── Data/              <- created with DB / Identity setup
    ├── wwwroot/
    ├── Program.cs
    ├── appsettings.json
    └── ConTix.csproj
```

Be careful not to accidentally save the solution **outside** the cloned repository or create several nested `ConTix` directories. Use File Explorer to confirm the paths before the first commit.

Official docs:
- https://learn.microsoft.com/en-us/visualstudio/version-control/git-clone-repository
- https://learn.microsoft.com/en-us/aspnet/core/tutorials/first-mvc-app/start-mvc?view=aspnetcore-10.0
- https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity?view=aspnetcore-10.0

## Final Scrum Master checklist

- [ ] Every member accepted the GitHub invitation.
- [ ] Branch rules protect `main`.
- [ ] The project board and Issues exist, with owners.
- [ ] The initial MVC application was pushed from a feature branch and reviewed in a PR.
- [ ] Group has selected one supported .NET target and SQL Server approach.
- [ ] Members know how to clone, pull, branch, commit, push, and open PRs.
- [ ] Sprint timeline statuses and final documentation use real progress only.
