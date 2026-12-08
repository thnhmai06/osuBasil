# Write documentation

Audience: Developers

Use this page when you add or change a Markdown page, an XML doc comment, the summary or description of an HTTP
route, or a reply that a user reads in chat. It holds every documentation rule of the repository; `AGENTS.md` and
`CONTRIBUTING.md` only point here.

## Where a page goes

The documentation has three kinds of text, each with its own job. XML doc comments are the reference for one member
of the code. The summaries and descriptions of the `api.` routes are the public contract of each route, and the
server turns them into the generated HTTP reference. Markdown pages under `docs/` explain how to run, use and change
Basil and why it is built the way it is.

Every Markdown page sits at `docs/<type>/<module>/<page>.md`. The type comes first and follows
[Diátaxis](https://diataxis.fr/):

| Type | The reader wants to | Example |
| --- | --- | --- |
| `tutorials/` | learn by doing, from nothing to a working result | run a first server |
| `how-to/` | reach one goal they already have, or follow the rules of a task | deploy with Docker; write tests |
| `reference/` | look something up | configuration keys; privilege flags |
| `explanation/` | understand why and how a part works | multiplayer; architecture |

The second level is the module the page is about, named after the module in the code: `users`, `sessions`,
`anticheat`, `beatmaps`, `scores`, `multiplayer`, `chat`, `diagnostics`, `servers`, `bot`. Two more folders hold what
belongs to no single module: `servers` also takes deployment, configuration, the console, the edge, the Gateway, the
hosts and the wire protocols, and `development` takes the architecture and the rules for writing code, tests and
documentation. A type only has the module folders it needs.

File names are kebab-case and name the topic (`deploy-with-docker.md`, `multiplayer.md`). A how-to or tutorial name
starts with a verb. One page covers one topic, and one topic has one page: when another page needs the information,
link to the page that owns it. Before you write a new page, check [`docs/index.md`](../../index.md), which lists every
page; add yours there in the same change. There is no other table of contents.

## Who the page is for

Each page is written for one of two readers, and says so on the line under its title.

**Developers** change Basil: they read the code, add features and fix bugs. Coding agents are developers and read the
same pages. A developer page is sourced from the code: before you write a sentence about behaviour, find the code
that does it.

**Operators** run a Basil server and support the people who connect to it: players on the osu! stable client, IRC
users, the authors of tools that call the HTTP API or follow its streams, and the users of BasilBot. An operator page
never requires reading the source. It is sourced from the specification of the system, that is the behaviour the
explanation pages state, and from the configuration and console that the operator touches.

```markdown
# Deploy with Docker

Audience: Operators
```

A page that both readers need says `Audience: Operators, Developers`. Keep these rare: when the two readers need
different depth, write two pages.

## The skeleton of each type

Every page follows the skeleton of its type. Leave out a section only when it would be empty.

**Tutorial.** The goal in one paragraph (what the reader will have at the end); *What you need*; numbered steps, each
ending with what the reader should see; *What you have now*; *Next*, with links to the how-tos and explanations
that follow. A tutorial takes one path and makes no detours to alternatives.

**How-to.** When to use it, in one or two sentences; the steps in order, or the rules of the task; *Check*, saying how
the reader confirms it worked. A how-to assumes the reader knows what they want and does not teach the background:
it links to the explanation.

**Reference.** One short paragraph saying what the page lists and where the values come from; then tables or
entries, in a fixed order (alphabetical, or the order of the code). No reasoning and no instructions: those belong to
the explanation and the how-to it links to.

**Explanation.** Why the part exists and the problem it solves; what it is, as the contract a caller, client or
operator can rely on; how it works, in a *Design* section kept apart from the contract; *Invariants*, the rules that
must hold; *Related code*, with links to the source files. An explanation may carry the specification of its module:
the roles, the permission tables and the rules of each operation.

## Writing

Write clear, concise English in the active voice. Make concrete statements, without filler, history or marketing
language. Follow the [Microsoft Writing Style Guide](https://learn.microsoft.com/style-guide/welcome/) for what this
page does not cover.

Explain in prose, one idea per paragraph, with an argument that runs from one point to the next. Use a list or a
table only for data that is a list or a table by nature: the steps of a procedure, a set of names, values with their
meaning. A page of bold labels followed by fragments is an outline, not documentation.

Describe the system as it runs today. A page carries no dates of decisions, no "since the redesign", no "(target)"
and no plans; work that is not done yet lives in GitHub Issues. When the code changes, the page changes with it and
the old text goes.

Apply the **Implementation Test** to every sentence of a contract: if the implementation were replaced and the
behaviour stayed the same, would the sentence have to change? If yes, it is implementation detail. Remove it from XML
and API docs, and in a Markdown page move it to the *Design* section. The exception is a mechanism that is itself part
of the contract ("the response is streamed using Server-Sent Events").

State invariants explicitly: which component is the source of truth, what is idempotent, which identifiers are
stable, what is deliberately unsupported. When the design applies a known pattern, name it and link to its
description.

When a page talks about what the system answers, say what the answer means for the reader ("the client is told to try
again later"), give at most one short example, and link to the generated reference for the full list.

Use the established terms of [`terminology.md`](../../reference/development/terminology.md) and the exact identifiers
of the code: configuration keys (`Basil:Server:Domain`), routes, file, type and member names, all as inline code.

## Formatting

- ATX headings (`#`, `##`, `###`) in sentence case; one `#` per page.
- Fenced code blocks with a language (`bash`, `csharp`, `json`, `text`).
- Relative links between pages; link to source files with a relative path from the page.
- Short, current examples. No large pasted source: link to the file.
- A diagram for a flow of several steps (Mermaid or a `text` block).
- Screenshots only when text cannot convey the information, never of code or configuration.

## Generated references

The HTTP API (`/docs/api/`, Scalar), the BasilBot commands (`/docs/bot/`) and the IRC server (`/docs/irc/`) write
their own reference from the running server, on its `api.` host and on the
[published site](https://thnhmai06.github.io/osuBasil/). Markdown never copies them: no page lists routes, request
schemas, per-route status codes, bot commands or IRC commands. Link to the reference and explain only why the surface
exists and how it fits together. The introduction of the HTTP reference is
[`ApiOverview.md`](../../../src/Basil.Host.Rest/Http/ApiOverview.md). The routes the osu! stable client calls have no
generated reference; [`osu-stable-wire.md`](../../reference/servers/osu-stable-wire.md) describes them.

## HTTP route summaries and descriptions

Every `.WithSummary` and `.WithDescription` of an `api.` route describes the public contract, never the
implementation.

The **summary** is the operation's title: `{Verb} {Resource}`, Title Case, no final period, no HTTP method, no
articles and no filler (`API`, `Endpoint`, `Data`). The same action uses the same verb everywhere:

| Action | Verb | Example |
| --- | --- | --- |
| Read a collection | `List` | `List Rooms` |
| Read a collection by a query | `Search` | `Search Beatmapsets` |
| Read one resource | `Get` | `Get User` |
| Make a resource | `Create` | `Create Channel` |
| Change part of a resource (`PATCH`, `POST` command) | `Update` | `Update Room Name` |
| Replace a whole resource (`PUT`) | `Replace` | `Replace FAQ Entry` |
| Remove a resource | `Delete` | `Delete Screenshot` |
| Put an item in or take it out of a relation | `Add` / `Remove` | `Add User Friend` |
| Send or receive a file | `Upload` / `Download` | `Download Score Replay` |
| Follow a live resource (Server-Sent Events) | `Stream` | `Stream Room` |
| Begin or end a process | `Start` / `Abort` / `Close` | `Start Room Round` |

A domain action with its own word keeps it (`Sign In`, `Kick Room Player`, `Silence User`). A collection is never
`Get`.

The **description** adds the business context the rest of the operation cannot show, in short Markdown. Say what the
operation is for and how it behaves in business terms; never repeat what the summary, parameters, schemas, responses
and security already show. When there is more than one point, use the bold labels that apply: **Preconditions**,
**Business Rules**, **Behavior**, **Side Effects**, **Constraints**, **Special Cases**. Write only what the
implementation guarantees, use the terms of the rest of the API, and use a raw string for several paragraphs. With
nothing to add, keep one sentence or leave it out. Parameters and schema properties carry their own descriptions.

```csharp
.WithSummary("Kick Room Player")
.WithDescription("""
                 Removes a player from a tournament room.

                 **Business Rules**
                 - Only the creator and the referees can kick; a user with the Tournament privilege can in every tournament room.
                 - The creator and the referees cannot be kicked.

                 **Side Effects**
                 - The player leaves the room and their slot opens.
                 """)
```

Never name PostgreSQL, the cache, dependency injection, middleware, background services, cache keys, file paths or
internal types in a summary or description.

## XML doc comments

Every public type and member has a `///` comment in English, including properties, record parameters and enum
members. The `<summary>` is one sentence that says what the member is and what it does, without restating its name;
an XML summary uses the third person (`Gets the room.`). `<remarks>` holds only further behaviour a caller can see.
`<param>` and `<returns>` give the meaning of the value, including what `null` or empty means, not how it is made.
Use `<see cref>` when it helps the reader navigate, and `<inheritdoc />` on implementations of a documented contract.

Never document locks, temporary files, cache keys, dictionaries, reflection, framework internals, dependency
injection, internal collaborators or history, unless the member exists for backward compatibility.

## Replies users read

The text a user reads in chat is public behaviour. Each chat surface owns its replies: BasilBot and the IRC server
declare each reply as a member of a reply enum with its default wording (`BotReply`, `IrcReply`; `MpReplies` maps an
`!mp` outcome onto a `BotReply`), read through `IReplies<TReply>` from `Data/Localizations/<surface>.json` so an
operator can reword it. The texts of the osu! client are constants (`StableReplies`, `OsuWebReplies`). Never write a
user-visible string inside a handler. Changing a reply's wording is a contract change: update the enum member or
constant and its tests on purpose. Logs and internal diagnostics are not covered by this rule.

## When to update

Update the documentation in the same change as the code, configuration or behaviour it describes. A new
configuration option, a changed privilege, a new module boundary or a feature added to or removed from the scope
changes the page that owns it, in the same pull request.

## Check

- The page has its `Audience:` line and the skeleton of its type.
- Every relative link resolves, and the page is listed in [`docs/index.md`](../../index.md).
- No sentence of the page is already on another page.
- No dates of decisions, no `(target)`, no plans.
- Developer statements were checked against the code they describe.
