# Make your first change

Audience: Developers

In this tutorial you clone Basil, build it, run the server on your machine, sign in to its API, and make one small change
that goes through the layers: you reword the summary of a BasilBot command and see the new text in the generated reference.
You then run the tests, so that you know the loop you will use for every later change.

## What you need

- Git.
- The [.NET 11 SDK](https://dotnet.microsoft.com/en-us/download/dotnet). `dotnet --version` prints a version that starts
  with `11.`.
- A PostgreSQL server that you can reach. The simplest is a container, so Docker helps. Basil keeps its records in
  PostgreSQL and stops at start without one.
- `curl`.
- To run the whole stack from your code: Docker Engine with the Compose plugin on Linux, or Docker Desktop.

## Steps

1. Clone the repository and build it.

   ```bash
   git clone https://github.com/thnhmai06/osuBasil.git
   cd osuBasil
   dotnet restore
   dotnet build Basil.slnx -c Release --nologo -v q
   ```

   You should see `0 Error(s)`. The build prints a few warnings, which are not yours.

2. Run the tests of one project.

   ```bash
   dotnet test tests/Domain -c Release --no-build --nologo -v q
   ```

   You should see a summary with `failed: 0`. Tests run one project at a time, and you never pass the solution to
   `dotnet test`. [Write tests](../../how-to/development/write-tests.md) explains why.

3. Start a PostgreSQL server and tell Basil how to reach it.

   ```bash
   docker run -d --name basil-pg -e POSTGRES_USER=basil -e POSTGRES_PASSWORD=basil -e POSTGRES_DB=basil \
     -p 5432:5432 postgres:17-alpine
   export ConnectionStrings__Write="Host=localhost;Port=5432;Database=basil;Username=basil;Password=basil"
   ```

   The shipped settings hold no secret and no database address, so the connection string always comes from the
   environment. Without it the server stops at start with a single line that says so.

4. Create the first account. Basil never creates one by itself, and the console command runs against the database without
   starting the server.

   ```bash
   dotnet run --project src/Basil -- users create --username admin --password change-me --admin
   ```

   You should see the new account reported. The first run also created the folders `Data/`, `Cache/`, `Logs/` and `Temp/`
   beside the build output, under `src/Basil/bin/Debug/net11.0/`. Basil applied its database migrations at the same time.

5. Start the server.

   ```bash
   dotnet run --project src/Basil -- --console 0
   ```

   You should see log lines that end with the server listening on `http://0.0.0.0:8080`. The option `--console 0` keeps the
   terminal dashboard off. The server speaks plain HTTP here, because nginx ends TLS in a deployment.

6. In a second terminal, call the API. The server picks the sub-domain from the `Host` header, so send the one you want.

   ```bash
   curl -s -H "Host: api.basil.local" http://127.0.0.1:8080/health
   TOKEN=$(curl -s -H "Host: api.basil.local" -H "Content-Type: application/json" \
     -d '{"username":"admin","password":"change-me"}' http://127.0.0.1:8080/v1/auth/login \
     | python3 -c 'import json,sys; print(json.load(sys.stdin)["data"]["token"])')
   curl -s -H "Host: api.basil.local" -H "Authorization: Bearer $TOKEN" http://127.0.0.1:8080/v1/channels
   ```

   The first call answers an envelope whose data is `healthy`. The last call lists the general channels. A request to a
   `/v1` route without a token answers `401`.

7. See the text you are about to change. Open `http://127.0.0.1:8080/docs/bot/` with the header, or print it:

   ```bash
   curl -s -H "Host: api.basil.local" http://127.0.0.1:8080/docs/bot/ | grep "roll"
   ```

   You should see the row of `!roll [max]` with the text `roll a random number from 0 to max (default 100)`.

8. Change the text. A BasilBot command is listed in `src/Basil.Application.Bot/Commands/CommandCatalog.cs` with a `BotReply`
   member as its summary, and the member declares its default wording. Open `src/Basil.Application.Bot/Replies/BotReply.cs`,
   find `BotHelpRoll`, and change the text in its `[Reply(...)]` attribute:

   ```csharp
   [Reply("roll a random number from 0 up to max, which is 100 when you leave it out")]
   BotHelpRoll,
   ```

   Every user-visible chat text is a member of a reply enum like this one, so you changed the single place that owns the
   wording. Changing a wording is a contract change, and a test that pins it would reference the member and not the text.

9. Build again, restart the server, and look at the page.

   Stop the server with Ctrl+C, then:

   ```bash
   dotnet build Basil.slnx -c Release --nologo -v q
   dotnet run --project src/Basil -- --console 0
   ```

   Fetch `/docs/bot/` again as in step 7. You should now see your new sentence in the row of `!roll [max]`. `!help` in the
   osu! client or in a private message to BasilBot shows the same text, because the catalog feeds both.

10. Run the tests once more and read your diff.

    ```bash
    dotnet test tests/Domain -c Release --no-build --nologo -v q
    git diff
    ```

    The tests still pass, and the diff shows one changed line. A change that touches only the text of a reply needs no new
    logic, so it needs no new test.

11. Stop the server and remove the database container.

    ```bash
    docker rm -f basil-pg
    ```

## Run the stack from your code

Compose builds the image from your checkout and starts it with nginx and PostgreSQL, which is what an osu! stable client
or an IRC client needs. Prepare `.env` and the `docker-data/` folders as steps 3 and 4 of
[Run your first server](../servers/run-your-first-server.md) describe, then run:

```bash
docker compose up --build -d
```

`docker compose ps` shows `basil` as `healthy`. Run the same command again after a change to rebuild the server, and
`docker compose down` to stop the stack.

## What you have now

You built Basil, ran it against PostgreSQL, called its API with a token, found where a piece of user-visible text lives, and
changed it with the rest of the system following. You also know the loop: build the solution in Release, run the test
projects that the change affects one at a time, run the real executable when the change touches a host, the shutdown or the
configuration, and read the diff.

## Next

- [Architecture](../../explanation/development/architecture.md) explains the layers you just walked through.
- [Design application code](../../how-to/development/design-application-code.md) says where a new type goes.
- [Write tests](../../how-to/development/write-tests.md) says what a test must pin.
- [Add an endpoint](../../how-to/development/add-an-endpoint.md) and
  [Add a bot command](../../how-to/bot/add-a-bot-command.md) are the next two changes to try.
- [Work with issues](../../how-to/development/work-with-issues.md) covers commits and pull requests.
- [Connect the osu! client](../servers/connect-osu-client.md) to try it against the stack you built.
