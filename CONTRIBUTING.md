# ConTix Contribution Guidelines

This document defines how the ConTix team collaborates on source code, reviews changes, and maintains a stable application.

## 1. Repository Access and Tools

Every contributor must have:

- A GitHub account with an accepted invitation to `nathansrmnto/ConTix`.
- Visual Studio with the **ASP.NET and web development** workload.
- The agreed .NET SDK.
- SQL Server / LocalDB for database-related work.
- Access to the team's GitHub Issues and project board.

**Repository URL:** https://github.com/nathansrmnto/ConTix

## 2. Git Terms

| Term | Meaning |
| --- | --- |
| Repository | Shared project files and their change history. |
| Clone | Download the repository to your computer for the first time. |
| Branch | An independent line of changes for a specific task. |
| Commit | Save a checkpoint of changes in your local repository. |
| Push | Upload local commits to GitHub. |
| Fetch | Check for new remote commits and branches without merging them. |
| Pull | Download and integrate updates into the current local branch. |
| Pull Request (PR) | Request review before changes are merged into another branch. |
| Merge | Combine approved changes into the target branch. |

## 3. Clone the Repository

Clone the repository **once per computer**. On subsequent workdays, use Pull or Fetch instead of cloning again.

1. Open https://github.com/nathansrmnto/ConTix.
2. Select the green **Code** button.
3. Under **HTTPS**, copy `https://github.com/nathansrmnto/ConTix.git`.
4. Open Visual Studio.
5. On its start screen, select **Clone a repository**. If a project is already open, use **Git → Clone Repository**.
6. Paste the URL into **Repository location**.
7. Choose a local parent folder and select **Clone**.
8. Sign in to GitHub if Visual Studio requests authentication.
9. Open the ConTix solution (`.sln` or `.slnx`) when it is available.

If the solution has not been committed yet, you will see repository documentation only. Do not create an unrelated copy of the project.

## 4. Select an Assigned Issue

1. Open [ConTix Issues](https://github.com/nathansrmnto/ConTix/issues).
2. Select an Issue assigned to you.
3. Read the goal, tasks, acceptance criteria, and dependencies.
4. Post questions or blockers in the Issue comments so the team can track them.
5. Move the task to **In Progress** on the project board when work begins.

A task should have a clear outcome before code changes begin.

## 5. Create a Branch From the Latest Main

**Never start a new feature by editing `main` directly.**

### Visual Studio

1. Commit or save any outstanding work on your current branch.
2. Open **Git → Manage Branches**, or select the branch name in Visual Studio.
3. Check out `main`.
4. Select **Git → Pull** to download the latest merged changes.
5. Open **Git → New Branch**.
6. Enter your task branch, such as `feature/concert-crud`.
7. Select `main` as the base and enable checkout of the new branch.
8. Confirm the selected branch is your task branch.

### Git command-line alternative

Open a terminal in the cloned repository:

~~~bash
git switch main
git pull origin main
git switch -c feature/concert-crud
~~~

If another contributor already published the branch you were assigned, **fetch and check out that existing branch** rather than creating a competing branch.

### Branch Naming Convention

| Pattern | Example | Use |
| --- | --- | --- |
| `feature/description` | `feature/authentication` | New functionality |
| `fix/description` | `fix/registration-validation` | Bug fixes |
| `test/description` | `test/nunit` | Automated tests |
| `docs/description` | `docs/project-workflow` | Documentation |

Use lowercase letters and hyphens. Branches should be limited to a specific task.

## 6. Implement and Check Changes

1. Edit only the files needed for your assigned task.
2. Save your changes.
3. Select **Build → Build Solution** in Visual Studio.
4. Run the app with **F5** for changes that affect the website.
5. Verify expected behavior and invalid input handling.
6. Run relevant automated NUnit tests when available.
7. Check that no secrets, local database files, or generated folders have been added.

For database changes, commit model classes, configuration changes that contain **no secrets**, and EF Core migration files. Each teammate applies those migrations to their own local database.

## 7. Commit Changes

1. In Visual Studio, open **View → Git Changes**, or select the **Git Changes** tab.
2. Inspect all listed files before committing.
3. Write a short commit message that describes the result.
4. Select **Commit All**, or stage selected files and commit.
5. Confirm the commit appears in local history.

Examples:

- `feat: add concert creation form`
- `feat: implement attendee registration`
- `fix: reject registrations when a category is full`
- `test: add ticket registration validation tests`
- `docs: document database relationships`

A commit is saved **locally** until it is pushed to GitHub.

### Command-line alternative

~~~bash
git status
git add .
git commit -m "feat: add concert creation form"
~~~

Use `git add .` only after checking `git status` and confirming the staged files are appropriate.

## 8. Push Your Branch

1. In Visual Studio, select **Git → Push**, or **Publish Branch** for a new branch.
2. Authenticate to GitHub if prompted.
3. Open the [ConTix Branches](https://github.com/nathansrmnto/ConTix/branches) page.
4. Confirm that your branch and latest commit appear.

For a branch's first push from the terminal:

~~~bash
git push -u origin feature/concert-crud
~~~

After the upstream has been set, `git push` is usually sufficient.

## 9. Open a Pull Request

1. Open the repository on GitHub.
2. Select **Pull requests → New pull request** or **Compare & pull request**.
3. Set **base** to `main` and **compare** to your task branch.
4. Enter a title describing the completed work.
5. Summarize what changed and how you verified it.
6. Link the relevant Issue. Use `Closes #NUMBER` only when the PR fully resolves it.
7. Add screenshots for visible UI changes where helpful.
8. Create the PR and request review from another team member.

### Pull Request Description

~~~markdown
## Summary
- 

## Testing
- 

## Screenshots (if applicable)
- 

## Related issue
Closes #NUMBER

## Known issues
- None reported.
~~~

**Do not merge your own unreviewed changes.** The reviewer should inspect the changes, test the affected feature where practical, and leave feedback or approval.

If changes are requested, commit the fixes to the **same feature branch** and push. The PR will update automatically.

## 10. After a Pull Request Is Merged

1. Confirm the PR shows **Merged** on GitHub.
2. Switch back to `main` in Visual Studio.
3. Pull the updated `main`.
4. Confirm the linked Issue has been closed and moved to **Done**.
5. Start the next task on a new branch created from the updated `main`.

Terminal alternative:

~~~bash
git switch main
git pull origin main
~~~

A merged feature branch can be deleted once the team no longer needs it.

## 11. Collaboration and Security Rules

- Keep `main` stable and submit changes through reviewed PRs.
- Coordinate ownership before editing a teammate's active feature.
- Make small, task-focused commits and describe changes clearly.
- Do not commit passwords, database credentials, API keys, or other secrets.
- Do not commit local SQL Server database files.
- Do not commit Visual Studio caches or build results such as `.vs/`, `bin/`, or `obj/`.
- The repository's `.gitignore` applies to **untracked** matching files. It does not automatically remove previously tracked files.
- Do not force-push, overwrite branches, or delete team work without coordinating with the Scrum Master.
- Record bugs, decisions, and blockers in GitHub Issues.

## 12. Troubleshooting

| Situation | Recommended action |
| --- | --- |
| Changes were accidentally made on `main` | Do not push. Create or switch to a task branch first; ask the Scrum Master before moving complex uncommitted changes. |
| A teammate's changes are missing | Pull the latest `main`, or fetch the relevant feature branch. |
| GitHub rejected a push | Confirm you are on your assigned branch and check whether the remote branch changed. Never solve this with a force push without team coordination. |
| A merge conflict appears | Review both versions, coordinate with the teammate involved, resolve carefully, then build and test again. |
| SQL Server cannot connect | Verify your local server name, connection settings, and migrations. Do not share credentials in an Issue. |
| A PR cannot be merged | Check required reviews, conflicts, branch rules, and test results. |
| A secret was committed | Notify the Scrum Master immediately and rotate/revoke the secret; removing it from a later commit does not erase its exposure. |

## 13. Contributor Checklist

- [ ] I am working on my assigned Issue.
- [ ] I pulled the latest `main` before creating the task branch.
- [ ] The current branch is not `main`.
- [ ] The application builds and my changes were checked.
- [ ] I reviewed changed files for secrets and unrelated content.
- [ ] I committed and pushed my changes.
- [ ] I opened a PR describing the changes and tests.
- [ ] A teammate reviewed the PR before it was merged.
- [ ] The Issue and project board reflect the current status.

## References

- [Visual Studio Git integration](https://learn.microsoft.com/en-us/visualstudio/version-control/git-with-visual-studio)
- [Cloning Git repositories in Visual Studio](https://learn.microsoft.com/en-us/visualstudio/version-control/git-clone-repository)
- [GitHub Pull Request guide](https://docs.github.com/en/pull-requests/get-started/quickstart)
