# Work with issues

Audience: Developers

Use this page when you report a problem, pick up work, open a pull request or write a commit message. Work that is not done
yet lives in GitHub Issues of [`thnhmai06/osuBasil`](https://github.com/thnhmai06/osuBasil), and never in the
documentation.

## Report an issue

Open an issue from one of the templates: bug report, feature request or documentation. A bug report names the Basil version
or commit, the operating system, how Basil was deployed, the steps to reproduce, the expected behaviour and the actual
behaviour. Add the relevant lines of the log from `Logs/`, and leave out unrelated or sensitive configuration.

Because Basil works fully offline, say which of the two observable sides you mean when the report involves an osu! client:
what the osu! client showed, or what the Basil HTTP API reported. The difference often locates a protocol or state-transition
bug. Before you propose a feature, check [What Basil is](../../explanation/servers/what-basil-is.md): an issue that asks for
something outside that scope is closed with a pointer to it.

## Use the tracker from the command line

Use the GitHub CLI, which infers the repository from the clone:

```bash
gh issue create --title "..." --body "..."
gh issue view <number> --comments
gh issue list --state open --label <label>
gh issue comment <number> --body "..."
gh issue edit <number> --add-label "..." --remove-label "..."
gh issue close <number> --comment "..."
```

An issue and a pull request share one number space, so a bare `#42` may be either: run `gh pr view 42` and fall back to
`gh issue view 42`. A pull request is not a triage surface. A feature request goes in an issue, not in a pull request.

When a task or a skill says "publish to the issue tracker", create an issue. When it says "fetch the ticket", run
`gh issue view <number> --comments`.

### Maps and tickets

A large body of work can be planned as a map: one issue labelled `wayfinder:map`, which holds the notes, the decisions so
far and the open questions, with a ticket per piece of work as a sub-issue. A ticket carries a label for its type
(`wayfinder:research`, `wayfinder:prototype`, `wayfinder:grilling` or `wayfinder:task`). Blocking uses the native issue
dependencies, and a ticket is unblocked when every blocker is closed. To take a ticket, assign it to yourself with
`gh issue edit <number> --add-assignee @me`. To finish it, comment the answer, close it, and add a pointer to the map's
decisions.

## Make a change

Read the pages for the area before you edit: [Architecture](../../explanation/development/architecture.md), the explanation
page of the module, [Write tests](write-tests.md) and [Write documentation](write-documentation.md). Then:

1. Branch from `main` and keep the change to one purpose. Unrelated changes go to another branch.
2. Build and test as [Write tests](write-tests.md#run-tests) describes, and update the documentation in the same change when
   behaviour, configuration, a privilege, a module boundary or the scope changes.
3. Commit with a Conventional Commits message.
4. Open a pull request from the template: a summary, the changes, how you tested it and whether the documentation is
   affected.

A coding agent follows the same steps, and its work is reviewed by a person against the design rules before it is accepted.
Run agents that write code in separate git worktrees, two at a time at most, and stage explicit paths and never the whole
tree.

## Commit messages

Basil uses [Conventional Commits](https://www.conventionalcommits.org/). The subject is `type(scope): imperative summary`,
in lowercase type, short, with an optional scope:

```text
feat(irc): gate JOIN on referee status
```

| Type | Use for |
| --- | --- |
| `feat` | a new feature |
| `fix` | a bug fix |
| `refactor` | a code change that keeps behaviour |
| `docs` | documentation |
| `test` | tests |
| `perf` | performance |
| `chore` | maintenance, tooling, dependencies |
| `build` | the build system or packaging |
| `ci` | the CI configuration |

Append `[skip ci]` to the subject only when the change needs no CI validation, such as a fixed typo in a document:

```text
chore: fix typos [skip ci]
```

## Pull requests

The title of a pull request is a natural sentence that says what the change does, such as `Add migration tests for the
PostgreSQL database`. It is not a commit subject: it has no `type(scope):` prefix and it is not the branch name.

A pull request has a focused purpose and is small enough to review with confidence. Before you open it, the Release build
succeeds, every affected test project passes, new behaviour has tests, the documentation is updated where it describes the
change, and the change respects the module graph and the scope. CI builds the solution in Release, checks the nginx
configurations and runs each test project one at a time on every push and pull request, so treat a failing check as a real
problem. A pull request that changes an authoritative topic updates that topic's page in the same change.

Participation in the project follows the [Code of Conduct](../../../CODE_OF_CONDUCT.md).

## Check

- The issue, branch, commits and pull request tell the same story, and the pull request closes or links its issue.
- The commit subject matches `type(scope): summary` with a type from the table.
- The pull request title is a natural sentence, not a commit subject.
- The pull request contains no unrelated change and no file that nobody asked for.
