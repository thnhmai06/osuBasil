using System.Globalization;
using Basil.Application.Shared.Exceptions;
using Basil.Application.Shared.Paging;
using Basil.Application.Users;
using Basil.Application.Users.Persistence;
using Basil.Domain.Game;
using Basil.Domain.Users;
using Basil.Infrastructure.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Basil.Infrastructure.Users.Persistence;

internal sealed class EfUserRepository(DatabaseSession database) : IUserRepository
{
	public async Task<UserRecord> CreateAsync(UserData data)
	{
		var row = ToRow(0, data);
		try
		{
			await database.WriteAsync(async (UsersDbContext context) =>
			{
				row.Id = (int)await IdCounters.NextAsync(context, "user");
				context.Users.Add(row);
			});
		}
		catch (AlreadyExistsException)
		{
			throw AlreadyNamed(data.Name);
		}

		return new UserRecord { Id = row.Id, Value = data };
	}

	public async Task<UserRecord> ReplaceAsync(int id, UserData data)
	{
		var row = ToRow(id, data);
		try
		{
			await database.WriteAsync((UsersDbContext context) =>
				context.UpsertAsync(row, stored => stored.Id == id));
		}
		catch (AlreadyExistsException)
		{
			throw AlreadyNamed(data.Name);
		}

		return new UserRecord { Id = id, Value = data };
	}

	public Task UpdateAsync(UserRecord user)
	{
		var id = user.Id;
		var country = (int)user.Value.Country;
		var privileges = (int)user.Value.Privileges;
		var ranks = user.Value.Ranks;
		var silencedUntil = user.Value.SilencedEnd?.ToUniversalTime();
		var deletedAt = user.Value.DeletedAt?.ToUniversalTime();
		// A deletion is permanent: a record that does not know it must not take it back.
		return database.WriteAsync((UsersDbContext context) => context.Users
			.Where(row => row.Id == id)
			.ExecuteUpdateAsync(set => set
				.SetProperty(row => row.Country, country)
				.SetProperty(row => row.Privileges, privileges)
				.SetProperty(row => row.RankStandard, ranks.Standard)
				.SetProperty(row => row.RankTaiko, ranks.Taiko)
				.SetProperty(row => row.RankCatch, ranks.Catch)
				.SetProperty(row => row.RankMania, ranks.Mania)
				.SetProperty(row => row.SilencedUntil, silencedUntil)
				.SetProperty(row => row.DeletedAt, row => row.DeletedAt ?? deletedAt)
				.SetProperty(row => row.ActiveName,
					row => row.DeletedAt == null && deletedAt == null ? row.NormalizedName : null)));
	}

	public Task DiscardAsync(UserRecord user)
	{
		var id = user.Id;
		return database.WriteAsync((UsersDbContext context) => context.Users
			.Where(row => row.Id == id)
			.ExecuteDeleteAsync());
	}

	public async Task<bool> RenameAsync(UserRecord user, string name)
	{
		var id = user.Id;
		// Assigning the name applies the rules for user names; the record takes it once it is committed.
		var normalized = new UserData { Name = name }.NormalizedName;

		// Whether the name is free is the database's to say, so the record takes the name only once it is committed.
		try
		{
			await database.WriteAsync((UsersDbContext context) => context.Users
				.Where(row => row.Id == id)
				.ExecuteUpdateAsync(set => set
					.SetProperty(row => row.Name, name)
					.SetProperty(row => row.NormalizedName, normalized)
					.SetProperty(row => row.ActiveName, row => row.DeletedAt == null ? normalized : null)));
		}
		catch (AlreadyExistsException)
		{
			return false;
		}

		user.Value.Name = name;
		return true;
	}

	public async ValueTask<UserRecord?> GetAsync(int id, CancellationToken ct = default)
	{
		var row = await database.ReadAsync((UsersDbContext context) => context.Users
			.Where(candidate => candidate.Id == id)
			.FirstOrDefaultAsync(ct), ct);
		return row is null ? null : ToUser(row);
	}

	public async Task<IReadOnlyList<UserRecord>> GetManyAsync(IReadOnlyCollection<int> ids,
		CancellationToken ct = default)
	{
		var wanted = ids.ToArray();
		var rows = await database.ReadAsync((UsersDbContext context) => context.Users
			.Where(candidate => wanted.Contains(candidate.Id))
			.OrderBy(candidate => candidate.Id)
			.Take(ListLimits.Ceiling)
			.ToListAsync(ct), ct);
		return [.. rows.Select(ToUser)];
	}

	public async ValueTask<UserRecord?> GetByNameAsync(string name, CancellationToken ct = default)
	{
		var normalized = UserData.TryNormalize(name);
		if (normalized is null) return null;
		var row = await database.ReadAsync((UsersDbContext context) => context.Users
			.Where(candidate => candidate.NormalizedName == normalized && candidate.DeletedAt == null)
			.FirstOrDefaultAsync(ct), ct);
		return row is null ? null : ToUser(row);
	}

	public async Task<Page<UserRecord>> ListAsync(UserQuery query, PageRequest page,
		CancellationToken ct = default)
	{
		var fetched = await database.ReadAsync((UsersDbContext context) => Filter(context.Users, query)
			.OrderBy(row => row.Id).Skip(page.Offset).Take(page.Fetch)
			.ToListAsync(ct), ct);

		var (rows, hasNext) = page.Slice(fetched);
		return new Page<UserRecord>([.. rows.Select(ToUser)], hasNext);
	}

	private static IQueryable<UserRow> Filter(IQueryable<UserRow> users, UserQuery query)
	{
		if (query.Deleted is { } deleted)
			users = deleted ? users.Where(row => row.DeletedAt != null) : users.Where(row => row.DeletedAt == null);

		if (query.Countries is { Count: > 0 } countries)
		{
			var codes = countries.Select(country => (int)country).ToList();
			users = users.Where(row => codes.Contains(row.Country));
		}

		if (query.Privileges is { } privileges)
		{
			var mask = (int)privileges;
			users = users.Where(row => (row.Privileges & mask) == mask);
		}

		if (query.Rank is { } rank)
		{
			var column = query.Mode switch
			{
				GameMode.Taiko => nameof(UserRow.RankTaiko),
				GameMode.Catch => nameof(UserRow.RankCatch),
				GameMode.Mania => nameof(UserRow.RankMania),
				_ => nameof(UserRow.RankStandard)
			};
			if (rank.Min is { } min)
				users = rank.MinInclusive
					? users.Where(row => EF.Property<int>(row, column) >= min)
					: users.Where(row => EF.Property<int>(row, column) > min);
			if (rank.Max is { } max)
				users = rank.MaxInclusive
					? users.Where(row => EF.Property<int>(row, column) <= max)
					: users.Where(row => EF.Property<int>(row, column) < max);
		}

		if (query.Text is { } text)
		{
			var pattern = LikePattern.Containing(text.ToLowerInvariant().Replace(' ', '_'));
			users = int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id)
				? users.Where(row => row.Id == id || EF.Functions.Like(row.NormalizedName, pattern, LikePattern.Escape))
				: users.Where(row => EF.Functions.Like(row.NormalizedName, pattern, LikePattern.Escape));
		}

		return users;
	}

	private static UserRow ToRow(int id, UserData data)
	{
		return new UserRow
		{
			Id = id,
			Name = data.Name,
			NormalizedName = data.NormalizedName,
			ActiveName = data.DeletedAt is null ? data.NormalizedName : null,
			Country = (int)data.Country,
			Privileges = (int)data.Privileges,
			RankStandard = data.Ranks.Standard,
			RankTaiko = data.Ranks.Taiko,
			RankCatch = data.Ranks.Catch,
			RankMania = data.Ranks.Mania,
			SilencedUntil = data.SilencedEnd?.ToUniversalTime(),
			DeletedAt = data.DeletedAt?.ToUniversalTime()
		};
	}

	private static AlreadyExistsException AlreadyNamed(string name)
	{
		return new AlreadyExistsException($"A user is already named {name}.");
	}

	internal static UserRecord ToUser(UserRow row)
	{
		return new UserRecord
		{
			Id = row.Id,
			Value = new UserData
			{
				Name = row.Name,
				Country = (Country)row.Country,
				Privileges = (UserPrivileges)row.Privileges,
				Ranks = new UserRanks
				{
					Standard = row.RankStandard,
					Taiko = row.RankTaiko,
					Catch = row.RankCatch,
					Mania = row.RankMania
				},
				SilencedEnd = row.SilencedUntil,
				DeletedAt = row.DeletedAt
			}
		};
	}
}