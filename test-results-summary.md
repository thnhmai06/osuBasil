# Test results per project (TRX)

| Project | Total | Passed | Failed | Skipped |
|---|--:|--:|--:|--:|
| Basil.Domain.Tests | 409 | 407 | 2 | 0 |
| Basil.Host.Rest.Tests | 41 | 41 | 0 | 0 |
| Basil.Infrastructure.Persistence.Tests | 12 | 12 | 0 | 0 |
| Basil.Infrastructure.Servers.Tests | 10 | 10 | 0 | 0 |
| Basil.Protocol.Game.Stable.Tests | 224 | 222 | 2 | 0 |
| Basil.Protocol.Irc.Tests | 174 | 170 | 4 | 0 |
| Basil.Shared.Tests | 152 | 145 | 7 | 0 |
| Basil.Tests | 170 | 167 | 3 | 0 |

## Failed tests

- Basil.Domain.Tests: `Basil.Domain.Tests.Game.GameModsTests.BB_165_UndefinedBitOutsideEnum_IsInvalid`
- Basil.Domain.Tests: `Basil.Domain.Tests.Game.GameModsTests.BB_147_DoubleTimeNightcoreHalfTime_ResolvesToNightcoreOnly`
- Basil.Protocol.Game.Stable.Tests: `Basil.Protocol.Game.Stable.Tests.PacketWriterTests.BP_67_UserStats_PpAboveTheU16Cap_IsSentAsRankedScoreWithZeroPp(pp: 65536)`
- Basil.Protocol.Game.Stable.Tests: `Basil.Protocol.Game.Stable.Tests.PacketWriterTests.BP_67_UserStats_PpAboveTheU16Cap_IsSentAsRankedScoreWithZeroPp(pp: 70000)`
- Basil.Protocol.Irc.Tests: `Basil.Protocol.Irc.Tests.IrcLinesTests.BB_07_ReadAsync_LineTotal8704WireBytesIncludingCrLf_ReturnsNullOverflow`
- Basil.Protocol.Irc.Tests: `Basil.Protocol.Irc.Tests.IrcTextTests.BB_20_Pack_EntriesTotal401WithSeparatingSpace_SplitsIntoTwoLines`
- Basil.Protocol.Irc.Tests: `Basil.Protocol.Irc.Tests.IrcCapabilitiesTests.TryDecodePlain_MismatchedAuthorizationIdentity_RejectsDelegation`
- Basil.Protocol.Irc.Tests: `Basil.Protocol.Irc.Tests.IrcTextTests.BB_19_Limit_SurrogatePairAtBoundary450_DoesNotLeaveUnpairedHighSurrogate`
- Basil.Shared.Tests: `Basil.Shared.Tests.PathValidationTests.BB_86_WindowsSuperscriptDeviceNames_ReturnFalse(caseId: "BB-86", input: "LPT².osz")`
- Basil.Shared.Tests: `Basil.Shared.Tests.ConcurrentSetTests.SymmetricExceptWith_DuplicateElementsInOther_AreIgnored`
- Basil.Shared.Tests: `Basil.Shared.Tests.PathValidationTests.BB_86_WindowsSuperscriptDeviceNames_ReturnFalse(caseId: "BB-86", input: "LPT¹")`
- Basil.Shared.Tests: `Basil.Shared.Tests.PathValidationTests.BB_86_WindowsSuperscriptDeviceNames_ReturnFalse(caseId: "BB-86", input: "COM¹")`
- Basil.Shared.Tests: `Basil.Shared.Tests.PathValidationTests.BB_86_WindowsSuperscriptDeviceNames_ReturnFalse(caseId: "BB-86", input: "COM³")`
- Basil.Shared.Tests: `Basil.Shared.Tests.PathValidationTests.BB_86_WindowsSuperscriptDeviceNames_ReturnFalse(caseId: "BB-86", input: "COM².txt")`
- Basil.Shared.Tests: `Basil.Shared.Tests.PathValidationTests.BB_86_WindowsSuperscriptDeviceNames_ReturnFalse(caseId: "BB-86", input: "LPT³")`
- Basil.Tests: `Basil.Tests.Stories.UserAuthorityTests.USR_10_Owner_Without_Moderator_Grants_And_Removes_Staff_Privileges(actorPrivileges: Player | Owner, targetPrivileges: Player | Owner, requested: ["player"], refusal: null)`
- Basil.Tests: `Basil.Tests.Stories.UserAuthorityTests.USR_10_Owner_Without_Moderator_Grants_And_Removes_Staff_Privileges(actorPrivileges: Player | Owner, targetPrivileges: Player | Supporter, requested: ["supporter", "moderator"], refusal: "playerRequired")`
- Basil.Tests: `Basil.Tests.Stories.UserAuthorityTests.USR_10_Owner_Without_Moderator_Grants_And_Removes_Staff_Privileges(actorPrivileges: Player | Owner, targetPrivileges: Player | Supporter, requested: ["player", "supporter", "moderator", "tournament"], refusal: null)`