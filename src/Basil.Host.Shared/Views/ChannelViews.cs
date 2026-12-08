using Basil.Domain.Chat;
using Basil.Domain.Users;

namespace Basil.Host.Shared.Views;

/// <summary>A general chat channel and its settings.</summary>
/// <param name="Name">The name of the channel, starting with <c>#</c>.</param>
/// <param name="Topic">The topic of the channel; empty when it has none.</param>
/// <param name="ReadPrivileges">The privileges a user needs to read the channel; none means everyone can read.</param>
/// <param name="WritePrivileges">The privileges a user needs to write to the channel; none means everyone can write.</param>
/// <param name="AutoJoin">Whether users join the channel automatically when they sign in.</param>
/// <param name="Visible">Whether the channel is listed to those who may read it.</param>
public sealed record ChannelView(
	string Name,
	string Topic,
	UserPrivileges ReadPrivileges,
	UserPrivileges WritePrivileges,
	bool AutoJoin,
	bool Visible)
{
	public static ChannelView Of(GeneralChannelRecord record)
	{
		var value = record.Value;
		return new ChannelView(record.Name, value.Topic, value.ReadPrivileges, value.WritePrivileges,
			value.AutoJoin, value.Visible);
	}
}