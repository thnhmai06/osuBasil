# Manage staff privileges

Audience: Operators

Use this page to make the first Owner of a new server, and to give staff privileges to other accounts or take them away.
What each privilege allows is in [Privileges](../../reference/users/privileges.md), and why they work this way is in
[Accounts and staff](../../explanation/users/accounts-and-staff.md).

## Who may change what

Every account holds `Player`, and `Player` is never removed. A new account also holds `Supporter`. The four staff
privileges are `Moderator`, `Developer`, `Tournament` and `Owner`. A Moderator can grant and remove `Supporter`. Only an
Owner can grant or remove the four staff privileges, on any account, another Owner's included. Nobody gets a privilege
for being first or for creating the server: the console is what makes the first Owner.

The console skips every privilege check, because whoever sits at it owns the machine. If the last Owner loses `Owner`,
no account can grant it again, and the console is the only way back.

## Make the first Owner

On a server with no accounts, create one with every privilege. With Docker:

```bash
docker compose exec basil ./Basil users create --username admin --password <password> --admin
```

`--admin` gives the account every privilege, `Owner` among them. Choose a password of 8 to 128 characters. Sign in as
this account to do the rest, or keep working at the console.

## Change the privileges of an account

You set the whole list of privileges the account holds, not one privilege at a time. Name every privilege it keeps, and
always include `player`.

At the console, or in the command box of the dashboard:

```bash
docker compose exec basil ./Basil users 5 set --privileges player,supporter,tournament
```

Replace `5` with the account's id, or its name. The command above gives account 5 `Tournament` and leaves its other
privileges as they were. To take `Tournament` away again, run it without that name.

Through the HTTP API, call `PATCH /v1/users/{id}` as an Owner with the list as an array of names:

```json
{ "privileges": ["player", "supporter", "tournament"] }
```

In the dashboard, open the Users tab, select the account, press Enter, and choose the Privileges button. A dialog shows
the account's privileges for you to change, and runs the same command when you confirm.

To create an account that already holds a staff privilege, pass `--privileges` to `users create`, or the same field
to `POST /v1/users`. The creator needs `Moderator` and also `Owner`, and can hand over only privileges they hold.

## What happens to the account's sessions

An account that loses `Tournament` has its tourney client sessions closed at once, since the tourney client needs that
privilege. Changing a password or deleting the
account closes the sessions too, as [Help players connect](../sessions/help-players-connect.md) describes.

## Check

Show the account and read its privileges:

```bash
docker compose exec basil ./Basil users 5
```

The `Privileges` line lists the names you set. Through the API, `GET /v1/users/{id}` returns the same set in
`privileges`. If a change is refused with `privilegeDenied`, the account you act as lacks `Owner` or the privilege of the
action; the answer does not say which. `playerRequired` means the list left out `player`.
