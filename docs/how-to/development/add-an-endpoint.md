# Add an endpoint

Audience: Developers

Use this page when you add or change a route on the `api.` host, a packet of the osu! stable client or an IRC command. All
three follow one pattern: the host translates the wire into a message, a handler in the owning module answers it, and the
rule lives in the object. First check that the feature is in scope in
[What Basil is](../../explanation/servers/what-basil-is.md), because an API surface is not in scope merely because bancho.py
has one. The reasons for the pattern are in
[Hosts](../../explanation/servers/hosts.md) and the envelope is in
[Response envelope](../../reference/servers/response-envelope.md).

## Add the message and its handler

1. Add the rule to the object that owns it, in Domain when it touches only that object (see
   [Design application code](design-application-code.md)). A missing rule never goes into the host.
2. Add a message as a `record` in `src/Basil.Application.<Module>/Messages/` that implements `IRequest<TResponse>` and carries
   the caller's `Session` as its first member, `Actor`. A message names an account by `int TargetId` and a stored thing by
   its id, so that the answer to "does it exist" comes only after the module has checked the caller's privileges. A read of
   public data carries no actor.
3. Add the handler in `src/Basil.Infrastructure.<Module>/Handlers/`, one `internal` class per message type, that scopes the
   object to `request.Actor` and calls its behaviour. A handler returns the object's outcome enum, plus the data when the
   operation returns data. It holds no rule.
4. If the answer shows data that the console shows too, put the response model in `src/Basil.Host.Shared/Views`, not in the
   Rest host.

## Add the route

Routes live in `src/Basil.Host.Rest/Routes/` as an extension on the route group, registered in `MapRest`. Every route except
sign-in is mapped on the group that requires a token, so a request without a valid token is answered `401` before any
message exists.

1. Map the route and read the actor from the request (`context.Session()`). Read a body with
   `context.ReadBodyAsync<TRequest>()` and check only that the wire is well formed: a required field is present, a number
   is a number. A host checks nothing else.
2. Send the message through `ISender` and answer with the helpers of `Api`: `Api.Ok`, `Api.Created`, `Api.Done`, `Api.Paged`
   for a page, and `result.Refusal()` or `result.Answer(...)` to turn an outcome into the error of its kind. Never write the
   envelope by hand.
3. Declare every answer in code with the route builder: `Returns<T>`, `ReturnsList<T>`, `ReturnsFile`, `Redirects`,
   `Takes<TBody>`, `Refuses(...)` for the outcome members the route can return, `Fails(...)` for an API error, and
   `Throws<TException>()` for a business error. The generated reference shows what the code declares, and it must describe
   what the runtime returns.
4. When you add an outcome enum member, add its row to `OutcomeErrors` in `src/Basil.Host.Shared/Errors`, so that it maps to a
   code and a kind. Declare the new refusal on the routes that return it in the same change. A business error is mapped in
   the same project by its exception type. `Api` and the schema transformation that describes the envelope change together.
5. Declare the admission policy. The root group declares `Interactive`, and a route that is another kind of work says so with
   `.Admitted(WorkClass.X)`: `Listing` for lists and searches, `Upload` for uploads, `Live` for streams, `Asset` for files
   served as assets, `Poll` for a client's own recurring request and `Scores` for score work. A route that declares nothing
   is `Interactive`. [Gateway](../../explanation/servers/gateway.md) explains each class.
6. Write the summary and the description for the public contract.

A live resource has one stream route, the route of the resource itself, with no `/live` twin and no content negotiation
between JSON and a stream. [Server-Sent Events](../../explanation/servers/sse.md) explains how to feed it.

### Summary and description

The summary is `{Verb} {Resource}` in Title Case without a final period, with the same verb for the same action everywhere
(`List`, `Search`, `Get`, `Create`, `Update`, `Replace`, `Delete`, `Add`, `Remove`, `Upload`, `Download`, `Stream`, `Start`,
`Abort`, `Close`, and a domain verb such as `Kick Room Player`). The description adds the business context that the rest of
the operation cannot show, under the bold labels that apply (**Preconditions**, **Business Rules**, **Behavior**,
**Side Effects**, **Constraints**, **Special Cases**), and never names storage, the cache, middleware or an internal type.
[Write documentation](write-documentation.md#http-route-summaries-and-descriptions) has the full rules and the table of
verbs. The example below is from the channel routes:

```csharp
channels.MapPost("/", CreateAsync).Takes<CreateChannelRequest>().Returns<ChannelView>(201)
    .Refuses(ServerActionResult.Denied, ServerActionResult.NameTaken)
    .WithSummary("Create Channel")
    .WithDescription("""
                     Creates a general channel.

                     **Preconditions**

                     - The caller has the Moderator privilege.
                     """);
```

## Add a packet or an IRC command

For an osu! stable packet, add the packet type and its reader to `Basil.Protocol.Game.Stable` with a test of the bytes, add
the case to the Stable host's packet dispatcher, and let the dispatcher send the message. The handler of the message takes
the actor from the connection and never from the packet. A reaction that must reach clients is a notification handler in the
host's `Delivery/` folder that queues the packet in the connection's outbox. Preserve the order of the packets of one
connection and never assume another player receives a packet within the current request.

For an IRC command, add the command to the IRC host, which reads the line with `Basil.Protocol.Irc`, sends the message and
turns the outcome into the numeric the client expects. A reaction is a delivery handler per event type. A packet layout is a
wire contract, so a change to encoding or decoding is a protocol change with a protocol test. See
[osu! stable wire](../../reference/servers/osu-stable-wire.md) and [IRC wire](../../reference/servers/irc-wire.md).

A reaction that is not a wire translation is a notification handler in the owning module's `Handlers/` folder.

## Check

- Build the solution and start the server. Open `/docs/api/` on the `api.` host: the route shows its summary, its
  description, its parameters and every refusal and error that you declared.
- Call the route without a token, with a token that lacks the privilege, and with a valid one. The first answers `401`, the
  second answers the `Denied` error of the outcome, and the third answers the envelope.
- A test through the Rest host checks the status, the envelope shape and the error code, and a test of the object checks
  `Denied` for the caller without the privilege and its absence for the caller with it (see
  [Write tests](write-tests.md)).
- No JSON was written by hand, no `204` was returned, and no content negotiation was added.
