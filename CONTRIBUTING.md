# Contributing to Basil

<img src="./assets/github-banner.png" alt="Basil banner" width="727">

Thank you for considering a contribution. A fixed typo, a better page, a bug fix and a new feature are all welcome. This
page is the short path from an idea to a merged pull request; the rules themselves live in the documentation.

## Before you start

Read [What Basil is](docs/explanation/servers/what-basil-is.md) first. Basil is deliberately smaller than bancho.py,
and a feature that bancho.py has is not missing from Basil by accident. For anything larger than a small fix, open an
issue and agree on the change before you write the code.

Then set up a working copy with [Make your first change](docs/tutorials/development/make-your-first-change.md) and read
[Architecture](docs/explanation/development/architecture.md). [`docs/index.md`](docs/index.md) lists every other page.

## Make the change

1. Open or pick an issue ([Work with issues](docs/how-to/development/work-with-issues.md)).
2. Branch from `main` and keep the change to one purpose.
3. Follow the rules for [C#](docs/how-to/development/write-csharp.md), [application code](docs/how-to/development/design-application-code.md),
   [tests](docs/how-to/development/write-tests.md) and [documentation](docs/how-to/development/write-documentation.md).
   Formatting and analyzers come from [`.editorconfig`](.editorconfig).
4. Update the page that describes the behaviour you changed, in the same pull request.
5. Commit with [Conventional Commits](https://www.conventionalcommits.org/): `type(scope): imperative summary`.

## Open the pull request

Fill in the [pull request template](.github/pull_request_template.md) and check that:

- [ ] `dotnet build Basil.slnx -c Release` succeeds.
- [ ] Every affected test project passes, each run on its own.
- [ ] New behaviour has tests, and a bug fix has a regression test.
- [ ] The documentation matches the change.
- [ ] The change stays inside Basil's scope and architecture.
- [ ] Nothing unrelated is in the diff.

CI builds the solution and runs every test project on each push; treat a red check as a real problem.

## Report a bug

Use the matching [issue template](.github/ISSUE_TEMPLATE). Give the Basil version or commit, the steps to reproduce,
what you expected and what happened, and the relevant lines from `Logs/`. For a problem with an osu! client, say what the
client showed and what the server answered. Do not paste secrets or unrelated configuration.

## Code of Conduct

By taking part you agree to follow the [Code of Conduct](CODE_OF_CONDUCT.md).
