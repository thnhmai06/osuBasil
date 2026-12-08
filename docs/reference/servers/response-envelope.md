# Response envelope

Audience: Developers

This page lists the shape of every JSON answer of the `api.` host, the answers the pipeline gives when no route does,
and how the outcome of an Application object becomes an error code and a status. The values come from `Api`,
`RestPipeline`, `RestErrors` and `OutcomeErrors`. Clients read the per-route contract in the generated reference at
`/docs/api/`, whose introduction is [`ApiOverview.md`](../../../src/Basil.Host.Rest/Http/ApiOverview.md); to add a route, see
[Add an endpoint](../../how-to/development/add-an-endpoint.md).

## The envelope

Every JSON answer of the `api.` host is an `Envelope<T>`:

| Field | Type | Meaning |
| --- | --- | --- |
| `success` | boolean | `true` for a status below 400 |
| `code` | number | the HTTP status |
| `message` | string | a short text for the answer |
| `data` | `T` or `null` | the result; `null` when there is none and on every error |
| `meta` | object or `null` | `{ offset, limit, hasNext }` for a page, otherwise `null` |
| `errors` | object or `null` | `{ code }` on a failure, where `code` is a stable camelCase string |
| `timestamp` | date-time | when the server answered |

A route builds the envelope only through the `Api` results: `Ok`, `Created`, `Accepted` and `Done` for success (`Done`
answers `200` with `data: null`), `Paged` for a page with `meta`, and `Error`, `NotFound`, `Invalid`, `Unauthorized` or the
`Refusal()` and `Answer()` of an outcome for a failure. A route never writes JSON of its own.

JSON is camelCase. An enum is written as its camelCase name, a set of flags as an array of the camelCase names of the flags
that are set, and a number is always a number and never a string.

## What is not enveloped

| Answer | Form |
| --- | --- |
| a file or an image | the bytes, with their own headers |
| a live stream | `text/event-stream`, see [Server-Sent Events](../../explanation/servers/sse.md) |
| `204 No Content` | used only for the reconnection to an ended match stream; JSON operations answer `200` with `data: null` |

Only the `api.` host has an envelope. The other hosts keep their own answer forms, which for the osu! client are in
[osu! stable wire](osu-stable-wire.md).

## Answers no route gives

The pipeline of the `api.` host keeps the envelope for requests that no handler answers:

| Case | Status and code |
| --- | --- |
| no route matches | `404` `notFound` |
| a number in the path does not fit an `int` | `422` `invalid` |
| a missing or invalid bearer token on a route that needs one | `401` `unauthorized` |
| a malformed body or parameter | `400` `invalid`, or `413` `tooLarge` when the body is too large |
| an unhandled exception, before the response started | `500` `internalError`; the exception is logged and the answer carries no stack |
| the server is stopping | `503` `shuttingDown` with `Retry-After: 5` |
| over an allowance | `429` `rateLimited` with `Retry-After` |
| the server is overloaded or the kind of work is full | `503` `busy` with `Retry-After` |

A cancelled request is not an error and is not mapped. `GET /health` is a normal route: it answers `200` with the state
`healthy` or `shedding` in `data` and is never refused by the [Gateway](../../explanation/servers/gateway.md).

## Outcomes and errors

An Application operation that can be refused returns the outcome enum of the object that owns it. Every outcome enum has
`Denied = 0` and `Ok = 1`. The host turns an outcome into an error with `OutcomeErrors`: the code is the camelCase name
of the member, `Denied` is the `privilegeDenied` code, and the kind of the member decides the status.

| Kind | Status |
| --- | --- |
| privilege denied, forbidden, wrong password | `403` |
| not found | `404` |
| conflict, locked, system account | `409` |
| gone | `410` |
| invalid | `422` |

A business error, which is an exception defined in the Domain or Application, is caught by the pipeline and answered
`422` with the code its type is mapped to in `BusinessErrors`, or `invalid` for a type with no code of its own. A
member of an outcome enum with no mapping in `OutcomeErrors` gets the default kind of its enum, so a new member needs a
row there. The text of each answer comes from `OutcomeTexts` and `RestErrors`, and a route declares every refusal it can
give so that the generated reference lists it.

## Embedded references

A response embeds a small reference to a resource it mentions and not only its id. A user is a `UserRef` (`id` and
`name`), and a beatmapset and its difficulties are a `SetView` and `BeatmapView`. A response has one representation of a
user reference. The references are resolved from the in-memory state of the objects that own them, so building a
response issues no query per reference.

## Invariants

- Every JSON answer of the `api.` host is an envelope, and the generated reference describes the same shape that runs.
- A new refusal a route can give is declared on the route in the same change as the code that gives it.
- An error code is stable: a client may branch on `errors.code`.

## Related code

- [`Api.cs`](../../../src/Basil.Host.Rest/Http/Api.cs): the envelope and its results
- [`RestPipeline.cs`](../../../src/Basil.Host.Rest/Http/RestPipeline.cs), [`RestAdmission.cs`](../../../src/Basil.Host.Rest/Http/RestAdmission.cs): exceptions, shutdown and admission as envelopes
- [`RestErrors.cs`](../../../src/Basil.Host.Rest/Http/RestErrors.cs), [`OutcomeResults.cs`](../../../src/Basil.Host.Rest/Http/OutcomeResults.cs): host refusals and the status of each kind
- [`OutcomeErrors.cs`](../../../src/Basil.Host.Shared/Errors/OutcomeErrors.cs), [`OutcomeTexts.cs`](../../../src/Basil.Host.Shared/Errors/OutcomeTexts.cs): outcome to code, kind and text
- [`ApiJson.cs`](../../../src/Basil.Host.Shared/Json/ApiJson.cs): the JSON options
- [`OpenApiSetup.cs`](../../../src/Basil.Host.Rest/Http/OpenApiSetup.cs), [`EnvelopeSchemas.cs`](../../../src/Basil.Host.Rest/Http/EnvelopeSchemas.cs): the generated reference
- [`UserViews.cs`](../../../src/Basil.Host.Shared/Views/UserViews.cs), [`BeatmapViews.cs`](../../../src/Basil.Host.Shared/Views/BeatmapViews.cs): the embedded references
