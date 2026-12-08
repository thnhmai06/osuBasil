using Basil.Domain.Users;

namespace Basil.Gateway.Admission;

internal readonly record struct AdmissionSubject(string Key, string SessionKey, UserPrivileges Privileges);