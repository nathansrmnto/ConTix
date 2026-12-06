# ConTix – Beginner Guide for Teammates

Welcome! This guide assumes you're new to GitHub and Visual Studio collaboration.

## 1. Before you start

You need:
- A GitHub account with an **accepted invitation** to `nathansrmnto/ConTix`.
- Visual Studio with **ASP.NET and web development** installed.
- The .NET SDK/framework agreed by the group.
- SQL Server / LocalDB and SSMS when your assigned feature uses the database.

**Important:** Everyone must use the **same shared repository** and the **same agreed .NET target**. Do not create your own separate ConTix GitHub repo.

## 2. Clone ConTix (do this once per computer)

1. Go to https://github.com/nathansrmnto/ConTix and choose the green **Code** button.
2. Select **HTTPS** and copy `https://github.com/nathansrmnto/ConTix.git`.
3. Open Visual Studio and choose **Clone a repository** (or **Git → Clone Repository**).
4. Paste the URL into **Repository location**.
5. Choose a local folder. Visual Studio will create/download the ConTix repository there.
6. Select **Clone**. If prompted, sign in to GitHub.
7. After the initial project is committed, open the ConTix solution file (`.sln` or `.slnx`). Before that, you may only see the README and documentation.

> **Clone vs. Pull:** Clone happens once. On later days, pull the latest changes instead of cloning repeatedly.

## 3. Find your task

1. Open [ConTix Issues](https://github.com/nathansrmnto/ConTix/issues).
2. Look for a task assigned to your GitHub username.
3. Read the description and expected result; ask in the Issue if anything is unclear.
4. Move the Issue to **In Progress** on the project board if the board has been created.
5. Agree on one branch for your task. Example: `feature/concert-crud`.

### Example issue

**Title:** Build concert create/edit/list/delete pages

**Description:**
- Admin can create, view, edit and delete concerts.
- Concert includes title, venue, date/time and capacity.
- User input is validated.
- Changes are saved through EF Core.

**Done when:** The feature runs locally, passes relevant tests, has a Pull Request, and a teammate has reviewed it.

## 4. Start from the newest main

**Visual Studio method:**

1. Finish or save any uncommitted work first.
2. Open the **Git** menu and choose **Manage Branches** (or use the branch selector).
3. Switch/check out `main`.
4. Select **Git → Pull** to get the latest `main`.
5. Choose **Git → New Branch**.
6. Enter your branch name, for example `feature/concert-crud`.
7. Make sure `main` is the base and choose **Create Branch** with checkout enabled.
8. Confirm the selected branch is your feature branch, **not** `main`.

**Optional command-line alternative** in a terminal opened at the repository folder:

```bash
git switch main
git pull origin main
git switch -c feature/concert-crud
```

If a teammate already created the shared branch on GitHub, **fetch it and check it out instead of creating a second branch**. Ask the Scrum Master if you're unsure.

## 5. Make changes and test locally

1. Work on your assigned files in the cloned ConTix project.
2. Save your changes.
3. Build your project (**Build → Build Solution**).
4. Run the application (**F5**) if your change affects the website.
5. Perform the relevant manual checks and NUnit tests.
6. Keep your changes focused on the task. Avoid modifying unrelated files.

For database changes, include EF Core model and migration files as needed, but **not** actual local database files.

## 6. Commit your work

1. Open **View → Git Changes** (or find the Git Changes tab).
2. Review the list of modified files. Make sure there are no secrets or unnecessary files.
3. Enter a short, specific commit message such as `Add concert list and create pages`.
4. Select **Commit All** (or stage selected changes and commit).
5. A commit saves changes **locally only**. Your group won't see them on GitHub until you push.

Optional terminal equivalent:

```bash
git add .
git commit -m "Add concert list and create pages"
```

Use `git add .` only after checking `git status` and ensuring you are not about to include secrets or unrelated files.

## 7. Push your branch to GitHub

1. In Visual Studio, use **Git → Push** (or **Publish Branch** if this is a new branch).
2. Sign in if prompted.
3. Open the [Branches](https://github.com/nathansrmnto/ConTix/branches) page and check that your branch appears.

Optional terminal for a branch's **first** push:

```bash
git push -u origin feature/concert-crud
```

Later pushes to this branch can use `git push`.

## 8. Create a Pull Request (PR)

1. Visit the ConTix repository on GitHub.
2. Select **Pull requests → New pull request** (or **Compare & pull request** if prompted).
3. Check the **base** is `main` and the **compare/head** is your feature branch.
4. Use a title such as `Add concert CRUD pages`.
5. In the description, write:
   - **What changed**
   - **How you tested it**
   - **Any known issues**
   - **Related issue** (e.g. `Closes #3` only if your PR fully completes Issue #3)
6. Create the PR and request review from a teammate who did not author it.
7. Respond to reviewer comments and push fixes to the **same branch**.

### Pull request template you can copy

```markdown
## What changed?
- 

## How did I test it?
- 

## Screenshots (if UI changed)
- 

## Related issue
Closes #<number>

## Notes or known issues
- 
```

**PRs are reviews, not automatic merges.** Wait for the agreed approval and any required checks.

## 9. After your PR is merged

1. In Visual Studio, switch to `main`.
2. Use **Git → Pull** to download the merged version.
3. Check the related Issue is closed and marked **Done**.
4. Create a fresh feature branch from updated `main` for your next task.

Optional terminal:

```bash
git switch main
git pull origin main
```

You can delete the old *local* feature branch later once you're sure it has been merged.

## 10. Everyday checklist

- [ ] My Issue is assigned to me.
- [ ] I am on my own feature branch, not `main`.
- [ ] I started from the latest `main`.
- [ ] The app builds and my changes were tested.
- [ ] I checked Git Changes for secrets and unrelated files.
- [ ] I committed and pushed the feature branch.
- [ ] I opened a PR and described how to test it.
- [ ] My Issue status matches my progress.

## 11. Avoid these common problems

| Problem | What to do |
| --- | --- |
| I accidentally changed files on `main`. | **Don't push.** Ask the Scrum Master to help move the changes to a new branch. |
| I cannot see my teammate's latest changes. | Switch to `main` and pull; or fetch their branch if you specifically need it. |
| My push was rejected. | Check you're pushing your feature branch, not protected `main`; fetch/pull changes and ask for help before forcing. |
| Git reports a merge conflict. | Don't delete your teammate's code. Ask for a pair review; inspect both versions and test after resolving. |
| My app cannot connect to SQL Server. | Check your local connection string, installed database instance and migrations. Never paste passwords in an Issue. |
| I can't approve my own PR. | Correct—ask another teammate to review. |
| `bin/`, `obj/`, or `.vs/` appears. | They are generated locally and should normally be ignored by the repository's `.gitignore`. |

## 12. Security and collaboration rules

- Never commit passwords, API keys, database credentials or private connection strings.
- Never add local SQL Server database files to Git as a shortcut to sharing data.
- Keep tracked EF Core migrations and C# source code in Git.
- `.gitignore` does not untrack files already committed. If a secret was committed, tell the Scrum Master immediately and rotate it.
- Don't use force push unless the Scrum Master explicitly coordinates it.
- Don't delete or rename core project files without telling your teammates.

## 13. Need help?

Put the relevant non-sensitive error message in your GitHub Issue, plus:
- What you were trying to do
- What you expected
- What actually happened
- A screenshot if helpful

For GitHub questions, contact the Scrum Master. For coding questions, tag the Developer and the teammate responsible for the feature.

**Official references:**
- [GitHub pull requests](https://docs.github.com/en/pull-requests/get-started/pull-request-quickstart)
- [Visual Studio Git features](https://learn.microsoft.com/en-us/visualstudio/version-control/git-with-visual-studio)
- [Visual Studio clone tutorial](https://learn.microsoft.com/en-us/visualstudio/version-control/git-clone-repository)
