# Roslyn branch-coverage report

Branch points found syntactically by Roslyn (`if`, `?:`, `&&`, `||`, `??`, `?.`, loops, `case`, switch arms, `catch`); cyclomatic V(G) = branch points + 1. Runtime hits/branches come from Cobertura (coverlet) joined to each member by file and line.

## Per project

| Project | Members | Σ V(G) | Roslyn branch points | Lines hit / instrumented | Line % | Branches covered / total (coverlet) | Branch % |
|---|--:|--:|--:|--:|--:|--:|--:|
| Basil | 82 | 258 | 176 | 395 / 680 | 58.1 | 66 / 362 | 18.2 |
| Basil.Application.Beatmaps | 87 | 231 | 144 | 403 / 596 | 67.6 | 137 / 320 | 42.8 |
| Basil.Application.Bot | 29 | 120 | 91 | 34 / 157 | 21.7 | 15 / 117 | 12.8 |
| Basil.Application.Chat | 81 | 167 | 86 | 272 / 298 | 91.3 | 137 / 202 | 67.8 |
| Basil.Application.Diagnostics | 14 | 26 | 12 | 31 / 33 | 93.9 | 16 / 22 | 72.7 |
| Basil.Application.Multiplayer | 221 | 543 | 322 | 743 / 910 | 81.6 | 373 / 658 | 56.7 |
| Basil.Application.Rulesets | 4 | 4 | 0 | 10 / 10 | 100.0 | 0 / 0 | n/a |
| Basil.Application.Scores | 26 | 72 | 46 | 127 / 190 | 66.8 | 36 / 92 | 39.1 |
| Basil.Application.Servers | 117 | 189 | 72 | 329 / 386 | 85.2 | 77 / 140 | 55.0 |
| Basil.Application.Sessions | 146 | 340 | 194 | 533 / 637 | 83.7 | 273 / 407 | 67.1 |
| Basil.Application.Shared | 77 | 182 | 105 | 94 / 252 | 37.3 | 44 / 192 | 22.9 |
| Basil.Application.Users | 101 | 216 | 115 | 352 / 421 | 83.6 | 138 / 246 | 56.1 |
| Basil.Domain | 372 | 984 | 612 | 1038 / 1313 | 79.1 | 865 / 1240 | 69.8 |
| Basil.Gateway | 46 | 114 | 68 | 170 / 190 | 89.5 | 113 / 128 | 88.3 |
| Basil.Host.Cli | 708 | 2295 | 1587 | 937 / 5907 | 15.9 | 236 / 3177 | 7.4 |
| Basil.Host.Irc | 103 | 356 | 253 | 406 / 787 | 51.6 | 233 / 519 | 44.9 |
| Basil.Host.Rest | 275 | 734 | 459 | 2430 / 2665 | 91.2 | 655 / 915 | 71.6 |
| Basil.Host.Shared | 85 | 248 | 163 | 294 / 371 | 79.2 | 218 / 311 | 70.1 |
| Basil.Host.Stable | 149 | 471 | 322 | 873 / 1100 | 79.4 | 400 / 621 | 64.4 |
| Basil.Infrastructure.Anticheat | 3 | 4 | 1 | 5 / 7 | 71.4 | 1 / 2 | 50.0 |
| Basil.Infrastructure.Beatmaps | 159 | 493 | 334 | 843 / 1286 | 65.6 | 306 / 628 | 48.7 |
| Basil.Infrastructure.Bot | 116 | 456 | 340 | 674 / 1051 | 64.1 | 331 / 712 | 46.5 |
| Basil.Infrastructure.Chat | 36 | 71 | 35 | 128 / 137 | 93.4 | 48 / 70 | 68.6 |
| Basil.Infrastructure.Content | 55 | 100 | 45 | 204 / 248 | 82.3 | 37 / 78 | 47.4 |
| Basil.Infrastructure.Diagnostics | 21 | 57 | 36 | 166 / 172 | 96.5 | 49 / 68 | 72.1 |
| Basil.Infrastructure.Multiplayer | 102 | 177 | 75 | 404 / 527 | 76.7 | 107 / 154 | 69.5 |
| Basil.Infrastructure.Persistence | 9 | 9 | 0 | 0 / 14 | 0.0 | 0 / 0 | n/a |
| Basil.Infrastructure.Rulesets | 54 | 126 | 72 | 205 / 310 | 66.1 | 47 / 105 | 44.8 |
| Basil.Infrastructure.Scores | 80 | 152 | 72 | 386 / 501 | 77.0 | 55 / 121 | 45.5 |
| Basil.Infrastructure.Servers | 31 | 40 | 9 | 77 / 82 | 93.9 | 7 / 16 | 43.8 |
| Basil.Infrastructure.Sessions | 61 | 102 | 41 | 267 / 325 | 82.2 | 57 / 74 | 77.0 |
| Basil.Infrastructure.Shared | 135 | 273 | 138 | 594 / 745 | 79.7 | 138 / 230 | 60.0 |
| Basil.Infrastructure.Users | 62 | 97 | 35 | 257 / 353 | 72.8 | 26 / 62 | 41.9 |
| Basil.Protocol.Game.Stable | 117 | 198 | 81 | 548 / 551 | 99.5 | 148 / 152 | 97.4 |
| Basil.Protocol.Irc | 51 | 162 | 111 | 250 / 250 | 100.0 | 216 / 216 | 100.0 |
| Basil.Shared | 38 | 79 | 41 | 97 / 105 | 92.4 | 67 / 86 | 77.9 |

## Members with branches not fully covered (worst first, top 200)

| Project | Member | File:line | V(G) | Branch % | Uncovered branch lines |
|---|---|---|--:|--:|---|
| Basil | `LineFormatter.Area` | src/Basil/Logging/LineFormatter.cs:154 | 20 | 0.0 | 157, 159, 160, 161, 162, 163, 164, 165, 167, 171, 172, 173, 174, 175, 176, 179 |
| Basil.Host.Cli | `AsciiText.Of` | src/Basil.Host.Cli/Dashboard/Shell/AsciiText.cs:8 | 26 | 0.0 | 10, 13, 14, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37 |
| Basil.Infrastructure.Bot | `MpCommands.PeopleAsync` | src/Basil.Infrastructure.Bot/Handlers/Commands/Mp/MpCommands.Players.cs:16 | 33 | 36.1 | 20, 23, 39, 48, 54, 58, 69, 76, 78, 79, 81, 84, 85, 86, 88, 95, 98, 99, 100, 101, 104, 105, 106 |
| Basil.Host.Irc | `IrcCommands.RegisteredAsync` | src/Basil.Host.Irc/Commands/IrcCommands.cs:215 | 17 | 15.6 | 218, 262 |
| Basil.Infrastructure.Bot | `MpCommands.RunInRoomAsync` | src/Basil.Infrastructure.Bot/Handlers/Commands/Mp/MpCommands.cs:108 | 13 | 41.3 | 113, 120, 121, 122, 127 |
| Basil.Host.Cli | `CommandSuggestions.Suggest` | src/Basil.Host.Cli/Commands/CommandSuggestions.cs:97 | 17 | 0.0 | 100, 101, 102, 103, 110, 116, 122, 124 |
| Basil.Host.Cli | `ListPage.OnListKey` | src/Basil.Host.Cli/Dashboard/Shell/ListPage.cs:258 | 10 | 0.0 | 260, 263, 268, 274, 280, 282 |
| Basil.Host.Cli | `LobbySource.LoadAsync` | src/Basil.Host.Cli/Dashboard/Tabs/LobbyTab.cs:43 | 18 | 0.0 | 50, 52, 53, 55, 56, 58, 66, 77, 87, 90 |
| Basil.Host.Cli | `CommandCatalog.Parse` | src/Basil.Host.Cli/Commands/CommandCatalog.cs:74 | 26 | 48.3 | 77, 81, 85, 99, 104, 113, 116, 117, 122, 123, 125, 139 |
| Basil.Host.Cli | `GroupedList.OnKeyDown` | src/Basil.Host.Cli/Dashboard/Shell/GroupedList.cs:248 | 15 | 0.0 | 250, 257, 259, 260, 261, 262, 263, 264, 265, 267, 269, 270, 271, 275 |
| Basil.Host.Cli | `RoomDetails.Of` | src/Basil.Host.Cli/Dashboard/Tabs/RoomDetails.cs:13 | 16 | 0.0 | 16, 22, 24, 26, 28, 30, 31, 38, 41, 42, 45, 49, 51, 53, 54 |
| Basil.Host.Cli | `SettingsTab.Flatten` | src/Basil.Host.Cli/Dashboard/Tabs/SettingsTab.cs:613 | 15 | 0.0 | 616, 619, 621, 626, 631, 633, 634, 635, 638 |
| Basil.Application.Bot | `MpReplies.Of` | src/Basil.Application.Bot/Commands/MpReplies.cs:111 | 27 | 0.0 | 113, 115, 116, 117, 118, 119, 120, 121, 122, 123, 124, 125, 126, 127, 128, 129, 130, 131, 132, 133, 134, 135, 136, 137, 138, 139, 140 |
| Basil.Host.Cli | `MetricList.OnKeyDown` | src/Basil.Host.Cli/Dashboard/Shell/MetricList.cs:178 | 14 | 0.0 | 181, 183, 184, 185, 186, 187, 188, 189, 191, 192, 193, 197 |
| Basil.Host.Cli | `ChatTab.Arrange` | src/Basil.Host.Cli/Dashboard/Tabs/ChatTab.cs:402 | 15 | 0.0 | 405, 407, 408, 410, 422, 423, 424, 425, 427, 428 |
| Basil.Host.Cli | `MonitorTab.Lines` | src/Basil.Host.Cli/Dashboard/Tabs/MonitorTab.cs:245 | 14 | 0.0 | 248, 250, 253, 256, 268, 269, 272, 273, 276, 279, 280, 283, 286, 290 |
| Basil.Application.Multiplayer | `RoomTargetResults.Of` | src/Basil.Application.Multiplayer/Objects/RoomTargetResult.cs:49 | 17 | 7.1 | 51, 54, 55, 56, 57, 58, 59, 60, 61, 62, 63, 64, 65, 67, 68 |
| Basil.Host.Cli | `ContentCommands.Flatten` | src/Basil.Host.Cli/Commands/ContentCommands.cs:308 | 12 | 0.0 | 310, 313, 316, 317, 322, 327 |
| Basil.Host.Cli | `ChatTab.Tick` | src/Basil.Host.Cli/Dashboard/Tabs/ChatTab.cs:224 | 14 | 0.0 | 232, 238, 241, 242, 245, 247, 248, 253, 257, 260, 264 |
| Basil.Host.Irc | `IrcLog.Redacted` | src/Basil.Host.Irc/Support/IrcLog.cs:28 | 9 | 0.0 | 32, 33, 37, 39, 40, 44 |
| Basil.Application.Shared | `SearchSyntax.NarrowDate` | src/Basil.Application.Shared/Paging/SearchSyntax.cs:68 | 16 | 0.0 | 70, 73, 74, 75, 76, 78, 85, 98 |
| Basil.Host.Cli | `CommandSuggestions.DescribeWord` | src/Basil.Host.Cli/Commands/CommandSuggestions.cs:141 | 13 | 0.0 | 143, 144, 147, 148, 155, 156, 158 |
| Basil.Host.Cli | `CanvasSurface.StyleOf` | src/Basil.Host.Cli/Dashboard/Shell/CanvasSurface.cs:22 | 17 | 0.0 | 24, 25, 27, 28, 29, 30, 31, 32, 33, 34, 35 |
| Basil.Host.Cli | `GroupedList.DrawItem` | src/Basil.Host.Cli/Dashboard/Shell/GroupedList.cs:420 | 14 | 0.0 | 423, 424, 425, 426, 427, 428, 429, 432, 435 |
| Basil.Application.Multiplayer | `RoomQuery.Includes` | src/Basil.Application.Multiplayer/Registry/RoomQuery.cs:67 | 17 | 28.1 | 71, 74 |
| Basil.Application.Sessions | `SessionRegistry.ResumeAsync` | src/Basil.Application.Sessions/Registry/SessionRegistry.cs:191 | 14 | 26.7 | 200, 203, 207, 209, 211, 221, 223, 226, 230 |
| Basil.Host.Cli | `CommandCatalog.Split` | src/Basil.Host.Cli/Commands/CommandCatalog.cs:17 | 11 | 0.0 | 23, 26, 31, 36, 38, 51 |
| Basil.Host.Cli | `MonitorMetrics.Generic` | src/Basil.Host.Cli/Dashboard/Data/MonitorMetrics.cs:256 | 4 | 0.0 | 260, 261, 267 |
| Basil.Host.Cli | `DetailPanel.OnKey` | src/Basil.Host.Cli/Dashboard/Shell/DetailPanel.cs:256 | 8 | 0.0 | 258, 262, 263, 266, 267 |
| Basil.Host.Cli | `GroupedList.RenderOverride` | src/Basil.Host.Cli/Dashboard/Shell/GroupedList.cs:196 | 12 | 0.0 | 199, 203, 204, 210, 213, 221, 228, 233, 238 |
| Basil.Host.Cli | `InkStyles.Of` | src/Basil.Host.Cli/Dashboard/Shell/InkStyles.cs:8 | 16 | 0.0 | 11, 12, 14, 15, 16, 19, 21, 22, 23, 24, 25, 26, 27, 28, 30 |
| Basil.Host.Cli | `ChatTab.ListKey` | src/Basil.Host.Cli/Dashboard/Tabs/ChatTab.cs:360 | 9 | 0.0 | 362, 365, 366, 370, 372 |
| Basil.Host.Cli | `ChatTab.Members` | src/Basil.Host.Cli/Dashboard/Tabs/ChatTab.cs:453 | 12 | 0.0 | 459, 462, 467, 470, 472, 473, 477, 499 |
| Basil.Host.Cli | `ConsoleTab.Highlight` | src/Basil.Host.Cli/Dashboard/Tabs/ConsoleTab.cs:409 | 15 | 0.0 | 412, 414, 416, 418, 419, 420, 421, 422, 423 |
| Basil.Host.Cli | `ScoresSource.LoadAsync` | src/Basil.Host.Cli/Dashboard/Tabs/ScoresTab.cs:34 | 11 | 0.0 | 37, 40, 45, 49, 52, 53, 57, 60 |
| Basil.Host.Cli | `UsersSource.Item` | src/Basil.Host.Cli/Dashboard/Tabs/UsersTab.cs:68 | 13 | 0.0 | 71, 72, 76, 80, 82, 85, 86 |
| Basil.Infrastructure.Users | `EfUserRepository.Filter` | src/Basil.Infrastructure.Users/Persistence/EfUserRepository.cs:148 | 16 | 21.4 | 150, 151, 153, 159, 165, 167, 169, 170, 171, 172, 174, 175, 178, 179, 184, 187 |
| Basil | `LineFormatter.Module` | src/Basil/Logging/LineFormatter.cs:182 | 12 | 0.0 | 184, 186, 187, 188, 189, 190, 191, 192, 193, 194, 195, 196 |
| Basil.Application.Beatmaps | `BeatmapsetScanner.ClassifyAsync` | src/Basil.Application.Beatmaps/Logic/BeatmapsetScanner.cs:62 | 11 | 12.5 | 71, 81, 91, 94, 102 |
| Basil.Host.Cli | `GroupedList.SetSections` | src/Basil.Host.Cli/Dashboard/Shell/GroupedList.cs:108 | 11 | 0.0 | 110, 111, 112, 120, 121, 123, 124 |
| Basil.Host.Cli | `ListPage.Tick` | src/Basil.Host.Cli/Dashboard/Shell/ListPage.cs:126 | 11 | 0.0 | 129, 130, 136, 139, 144, 151 |
| Basil.Host.Cli | `InkTable.Basic` | src/Basil.Host.Cli/Dashboard/Shell/Palette.cs:64 | 11 | 0.0 | 66, 68, 69, 70, 71, 72, 73, 74, 75, 76, 77 |
| Basil.Host.Cli | `MonitorTab.Update` | src/Basil.Host.Cli/Dashboard/Tabs/MonitorTab.cs:175 | 10 | 0.0 | 178, 180, 181, 185, 189, 192, 195, 199 |
| Basil.Host.Cli | `SettingsTab.Tick` | src/Basil.Host.Cli/Dashboard/Tabs/SettingsTab.cs:155 | 11 | 0.0 | 158, 161, 169, 172, 179, 188, 196 |
| Basil.Host.Cli | `SettingsTab.Save` | src/Basil.Host.Cli/Dashboard/Tabs/SettingsTab.cs:519 | 13 | 0.0 | 521, 523, 524, 525, 527, 530, 533, 534, 536, 537, 538, 548 |
| Basil.Application.Scores | `ScoreQueries.SearchAsync` | src/Basil.Application.Scores/Logic/ScoreQueries.cs:62 | 9 | 0.0 | 65, 67, 72, 76, 80, 82, 85 |
| Basil.Application.Shared | `SearchSyntax.Narrow` | src/Basil.Application.Shared/Paging/SearchSyntax.cs:30 | 13 | 0.0 | 33, 34, 35, 36 |
| Basil.Host.Cli | `CommandLineArguments.Unknown` | src/Basil.Host.Cli/CommandLineArguments.cs:21 | 10 | 0.0 | 25, 27, 29, 40, 41 |
| Basil.Host.Cli | `CommandSuggestions.AddWordSuggestions` | src/Basil.Host.Cli/Commands/CommandSuggestions.cs:161 | 8 | 0.0 | 163, 166, 171, 173, 174, 178 |
| Basil.Host.Cli | `ContentCommands.InUnits` | src/Basil.Host.Cli/Commands/ContentCommands.cs:399 | 10 | 0.0 | 402, 403, 405, 408 |
| Basil.Host.Cli | `MonitorMetrics.Show` | src/Basil.Host.Cli/Dashboard/Data/MonitorMetrics.cs:214 | 13 | 0.0 | 216, 220, 222, 223, 224, 225, 226, 227, 228 |
| Basil.Host.Cli | `ConfigurationRows.Of` | src/Basil.Host.Cli/Dashboard/Tabs/ConfigurationRows.cs:18 | 9 | 0.0 | 22, 24, 30, 33, 35, 36, 37, 42, 46 |
| Basil.Host.Cli | `MonitorTab.Arrange` | src/Basil.Host.Cli/Dashboard/Tabs/MonitorTab.cs:140 | 5 | 0.0 | 143, 149, 162, 168 |
| Basil.Host.Cli | `UserDetails.Of` | src/Basil.Host.Cli/Dashboard/Tabs/UserDetails.cs:50 | 10 | 0.0 | 52, 53, 56, 60, 61, 64, 74, 77, 81, 89 |
| Basil.Infrastructure.Beatmaps | `FileBeatmapsetEntryReader.EntryOf` | src/Basil.Infrastructure.Beatmaps/Storage/FileBeatmapsetEntryReader.cs:15 | 11 | 0.0 | 22, 23, 26, 29, 34, 36, 41 |
| Basil.Application.Bot | `MpReplies.Of` | src/Basil.Application.Bot/Commands/MpReplies.cs:87 | 18 | 0.0 | 89, 91, 92, 93, 94, 95, 96, 97, 98, 99, 100, 101, 102, 103, 104, 105, 106, 107 |
| Basil.Host.Rest | `SampleRooms.GradeOf` | src/Basil.Host.Rest/Http/Samples/SampleRooms.cs:84 | 16 | 43.3 | 90, 91, 92, 93, 94 |
| Basil.Infrastructure.Rulesets | `OsuBeatmapAnalyser.BuildObjectCounts` | src/Basil.Infrastructure.Rulesets/Adapters/OsuBeatmapAnalyser.cs:71 | 17 | 41.4 | 78, 79, 83, 84, 98, 101, 102, 117, 132, 135, 136 |
| Basil.Host.Cli | `CommandSuggestions.Fits` | src/Basil.Host.Cli/Commands/CommandSuggestions.cs:216 | 9 | 0.0 | 219, 221, 222, 225, 227, 231 |
| Basil.Host.Cli | `ContentCommands.SetSettingsAsync` | src/Basil.Host.Cli/Commands/ContentCommands.cs:364 | 8 | 0.0 | 367, 368, 371, 376, 380, 381, 383, 392 |
| Basil.Host.Cli | `Units.TryParseDuration` | src/Basil.Host.Cli/Commands/Units.cs:52 | 9 | 0.0 | 56, 61, 63, 64, 65, 66, 67 |
| Basil.Host.Cli | `BrailleGraph.Draw` | src/Basil.Host.Cli/Dashboard/Graphs/BrailleGraph.cs:12 | 9 | 0.0 | 14, 21, 23, 29, 35, 36, 39 |
| Basil.Host.Cli | `DetailPanel.Fill` | src/Basil.Host.Cli/Dashboard/Shell/DetailPanel.cs:185 | 8 | 0.0 | 190, 192, 200, 202, 207, 208, 210, 212 |
| Basil.Host.Cli | `Dialogs.Settle` | src/Basil.Host.Cli/Dashboard/Shell/Dialogs.cs:45 | 9 | 0.0 | 48, 49, 53, 55, 57 |
| Basil.Host.Cli | `MetricList.RenderOverride` | src/Basil.Host.Cli/Dashboard/Shell/MetricList.cs:99 | 9 | 0.0 | 102, 106, 107, 111, 114 |
| Basil.Host.Cli | `Palette.Tag` | src/Basil.Host.Cli/Dashboard/Shell/Palette.cs:103 | 13 | 0.0 | 106, 107, 109, 110, 111, 114, 116, 117, 118, 119, 120, 121, 122, 123 |
| Basil.Host.Cli | `ToastTray.Line` | src/Basil.Host.Cli/Dashboard/Shell/Toasts/ToastTray.cs:93 | 10 | 0.0 | 96, 99, 101, 102, 103, 105, 106, 109, 110, 111 |
| Basil.Host.Cli | `ShutdownController.Apply` | src/Basil.Host.Cli/Shutdown/ShutdownController.cs:53 | 13 | 15.8 | 58, 61, 62, 65, 69, 73 |
| Basil.Host.Rest | `ApiSamples.Parameter` | src/Basil.Host.Rest/Http/Samples/ApiSamples.cs:210 | 44 | 82.0 | 213, 216, 228, 243, 251, 253, 255 |
| Basil | `LineFormatter.Spans` | src/Basil/Logging/LineFormatter.cs:40 | 11 | 0.0 | 42, 44, 45, 46, 47, 48, 49, 51, 64, 68 |
| Basil.Host.Cli | `SettingsTab.ToJson` | src/Basil.Host.Cli/Dashboard/Tabs/SettingsTab.cs:568 | 10 | 0.0 | 570, 575, 579, 581, 589 |
| Basil.Infrastructure.Bot | `ChannelCommands.TryParse` | src/Basil.Infrastructure.Bot/Handlers/Commands/ChannelCommands.cs:120 | 8 | 25.0 | 128, 133, 136, 139, 142 |
| Basil.Application.Beatmaps | `BeatmapsetScanner.ScanFolderAsync` | src/Basil.Application.Beatmaps/Logic/BeatmapsetScanner.cs:199 | 6 | 0.0 | 202, 208, 219, 222, 226 |
| Basil.Application.Beatmaps | `StoredFileNames.PlainName` | src/Basil.Application.Beatmaps/Logic/StoredFileNames.cs:36 | 6 | 54.8 | 41, 47, 49 |
| Basil.Domain | `TeamVersusResult.Decide` | src/Basil.Domain/Multiplayer/Report/Rounds/RoundResult.cs:177 | 8 | 0.0 | 188, 193, 200, 203, 205 |
| Basil.Domain | `CountryExtensions..Describe` | src/Basil.Domain/Users/Country.cs:779 | 9 | 0.0 | 781, 783, 784, 785, 786, 787, 788, 789, 790 |
| Basil.Host.Cli | `ChannelRoomCommands.ShowMatchAsync` | src/Basil.Host.Cli/Commands/ChannelRoomCommands.cs:245 | 9 | 0.0 | 247, 254, 255, 257, 258, 259, 260, 261 |
| Basil.Host.Cli | `CommandSuggestions.Highlight` | src/Basil.Host.Cli/Commands/CommandSuggestions.cs:55 | 7 | 0.0 | 62, 63, 68, 74, 81, 83, 87 |
| Basil.Host.Cli | `ViewFormatter.FieldText` | src/Basil.Host.Cli/Commands/ViewFormatter.cs:52 | 8 | 0.0 | 54, 55, 56, 57, 58, 59 |
| Basil.Host.Cli | `DashboardApp.StatusBar` | src/Basil.Host.Cli/Dashboard/DashboardApp.cs:203 | 8 | 0.0 | 207, 223, 232, 236, 238 |
| Basil.Host.Cli | `DashboardSampler.Flatten` | src/Basil.Host.Cli/Dashboard/Data/DashboardSampler.cs:155 | 7 | 0.0 | 160, 166, 168 |
| Basil.Host.Cli | `GroupTitle.Draw` | src/Basil.Host.Cli/Dashboard/Shell/GroupTitle.cs:10 | 8 | 0.0 | 14, 16, 17, 19, 20, 22 |
| Basil.Host.Cli | `ListPage.Show` | src/Basil.Host.Cli/Dashboard/Shell/ListPage.cs:238 | 8 | 0.0 | 241, 248, 251, 254 |
| Basil.Host.Cli | `BeatmapDetails.Of` | src/Basil.Host.Cli/Dashboard/Tabs/BeatmapDetails.cs:50 | 8 | 0.0 | 52, 59, 60, 64, 68, 70, 77 |
| Basil.Host.Cli | `LobbySource.Matches` | src/Basil.Host.Cli/Dashboard/Tabs/LobbyTab.cs:94 | 6 | 0.0 | 96, 98 |
| Basil.Host.Cli | `SettingsTab.Place` | src/Basil.Host.Cli/Dashboard/Tabs/SettingsTab.cs:445 | 10 | 0.0 | 451, 452, 453, 455, 457, 460 |
| Basil.Host.Irc | `IrcCommands.AuthenticateAsync` | src/Basil.Host.Irc/Commands/IrcCommands.cs:335 | 8 | 0.0 | 337, 344, 351, 357, 363, 369, 370 |
| Basil.Host.Irc | `IrcCommands.Mode` | src/Basil.Host.Irc/Commands/IrcCommands.Messaging.cs:237 | 8 | 0.0 | 239, 246, 248, 250, 252, 257 |
| Basil.Host.Irc | `IrcCommands.WhoAsync` | src/Basil.Host.Irc/Commands/IrcCommands.Queries.cs:40 | 8 | 0.0 | 42, 43, 45, 46, 47, 52 |
| Basil.Host.Rest | `UserRoutes.ListSessionsAsync` | src/Basil.Host.Rest/Routes/UserRoutes.cs:397 | 10 | 0.0 | 401, 403, 405, 406, 407, 408, 410, 412, 421 |
| Basil.Host.Stable | `OsuWebRoutes.SearchAsync` | src/Basil.Host.Stable/Web/OsuWebRoutes.cs:336 | 13 | 50.0 | 340, 342, 349, 352, 363 |
| Basil.Infrastructure.Beatmaps | `FileBeatmapsetStorage.PackAsync` | src/Basil.Infrastructure.Beatmaps/Storage/FileBeatmapsetStorage.cs:101 | 9 | 0.0 | 104, 106, 108, 113, 118, 125 |
| Basil.Infrastructure.Bot | `MpCommands.PrepareMapAsync` | src/Basil.Infrastructure.Bot/Handlers/Commands/Mp/MpCommands.Settings.cs:295 | 7 | 0.0 | 298, 305, 307, 317 |
| Basil.Infrastructure.Bot | `RoomCountdowns.ElapseAsync` | src/Basil.Infrastructure.Bot/Workers/RoomCountdowns.cs:133 | 10 | 0.0 | 137, 141, 147, 154, 158, 159, 160, 162, 164 |
| Basil | `ShellRunner.RunWithServicesAsync` | src/Basil/Lifetime/ShellRunner.cs:74 | 7 | 0.0 | 79, 80, 81, 88, 89, 90 |
| Basil | `LineFormatter.HeadInk` | src/Basil/Logging/LineFormatter.cs:120 | 6 | 0.0 | 122, 124, 125, 126, 127, 128 |
| Basil.Host.Cli | `UserCommands.UpdateAsync` | src/Basil.Host.Cli/Commands/UserCommands.cs:207 | 9 | 18.8 | 210, 211, 216, 219, 227 |
| Basil.Host.Cli | `ViewFormatter.Scalar` | src/Basil.Host.Cli/Commands/ViewFormatter.cs:107 | 13 | 50.0 | 109, 111, 112, 113, 114, 115, 116, 117, 118, 120 |
| Basil.Host.Shared | `OutcomeErrors.Describe` | src/Basil.Host.Shared/Errors/OutcomeErrors.cs:92 | 45 | 82.2 | 99, 119, 120, 122, 123, 124, 132, 139, 141, 144, 151, 157, 160 |
| Basil.Infrastructure.Beatmaps | `BeatmapQueryFilter.Within` | src/Basil.Infrastructure.Beatmaps/Persistence/BeatmapQueryFilter.cs:129 | 10 | 7.1 | 133, 136, 137, 138, 139, 140, 141 |
| Basil.Application.Beatmaps | `BeatmapsetFileAudit.MissingFilesAsync` | src/Basil.Application.Beatmaps/Logic/BeatmapsetFileAudit.cs:9 | 7 | 0.0 | 11, 12, 14, 19, 20 |
| Basil.Application.Beatmaps | `BeatmapsetFileAudit.BeatmapFilesMissingAsync` | src/Basil.Application.Beatmaps/Logic/BeatmapsetFileAudit.cs:35 | 7 | 0.0 | 38, 41, 45, 48 |
| Basil.Application.Beatmaps | `BeatmapsetScanner.ScanArchiveAsync` | src/Basil.Application.Beatmaps/Logic/BeatmapsetScanner.cs:236 | 9 | 0.0 | 242, 247, 250, 253, 266, 271 |
| Basil.Application.Chat | `ChannelDirectory.VisibleTo` | src/Basil.Application.Chat/Registry/ChannelDirectory.cs:43 | 5 | 0.0 | 45, 49, 50 |
| Basil.Application.Shared | `Interval.Contains` | src/Basil.Application.Shared/Paging/Interval.cs:6 | 7 | 0.0 | 8, 11, 14, 17 |
| Basil.Application.Shared | `ServerSettings.PrivilegeAllowance.IsComplete.get` | src/Basil.Application.Shared/Settings/ServerSettings.cs:213 | 7 | 0.0 | 213 |
| Basil.Application.Users | `UserQuery.TryParseCountries` | src/Basil.Application.Users/Persistence/UserQuery.cs:67 | 7 | 0.0 | 70, 73, 75 |
| Basil.Host.Cli | `CommandSuggestions.Words` | src/Basil.Host.Cli/Commands/CommandSuggestions.cs:29 | 7 | 0.0 | 33, 35, 43, 45 |
| Basil.Host.Cli | `MetaCommands.HelpAsync` | src/Basil.Host.Cli/Commands/MetaCommands.cs:70 | 7 | 0.0 | 72, 75, 81, 90, 96, 97 |
| Basil.Host.Cli | `UserCommands.SessionsAsync` | src/Basil.Host.Cli/Commands/UserCommands.cs:288 | 9 | 0.0 | 291, 293, 294, 295, 296, 298, 304 |
| Basil.Host.Cli | `MonitorMetrics.Of` | src/Basil.Host.Cli/Dashboard/Data/MonitorMetrics.cs:192 | 7 | 0.0 | 194, 197, 204, 208 |
| Basil.Host.Cli | `FoldTitle.OnKeyDown` | src/Basil.Host.Cli/Dashboard/Shell/FoldTitle.cs:48 | 7 | 0.0 | 50, 52, 53, 54 |
| Basil.Host.Cli | `GraphPanel.BrailleLine` | src/Basil.Host.Cli/Dashboard/Shell/GraphPanel.cs:119 | 7 | 0.0 | 121, 127, 134, 135, 136 |
| Basil.Host.Cli | `GroupedList.VisibleItems` | src/Basil.Host.Cli/Dashboard/Shell/GroupedList.cs:79 | 8 | 0.0 | 86, 88, 90, 93, 95 |
| Basil.Host.Cli | `GroupedList.OnPointerPressed` | src/Basil.Host.Cli/Dashboard/Shell/GroupedList.cs:278 | 7 | 0.0 | 280, 283, 285, 294, 297 |
| Basil.Host.Cli | `GroupedList.RowAt` | src/Basil.Host.Cli/Dashboard/Shell/GroupedList.cs:312 | 8 | 0.0 | 314, 318, 320, 321, 324 |
| Basil.Host.Cli | `GroupedList.Settle` | src/Basil.Host.Cli/Dashboard/Shell/GroupedList.cs:343 | 7 | 0.0 | 345, 349, 350, 353 |
| Basil.Host.Cli | `HoverLabel.RenderOverride` | src/Basil.Host.Cli/Dashboard/Shell/HoverLabel.cs:30 | 7 | 0.0 | 33, 37, 38, 39 |
| Basil.Host.Cli | `Layout.Of` | src/Basil.Host.Cli/Dashboard/Shell/Layout.cs:24 | 7 | 0.0 | 27, 28, 30 |
| Basil.Host.Cli | `MetricList.SetLines` | src/Basil.Host.Cli/Dashboard/Shell/MetricList.cs:59 | 7 | 0.0 | 61, 64, 65, 66 |
| Basil.Host.Cli | `MetricList.DrawLine` | src/Basil.Host.Cli/Dashboard/Shell/MetricList.cs:150 | 7 | 0.0 | 157, 160, 164, 165, 173 |
| Basil.Host.Cli | `MetricList.OnPointerPressed` | src/Basil.Host.Cli/Dashboard/Shell/MetricList.cs:200 | 7 | 0.0 | 202, 205, 209, 210 |
| Basil.Host.Cli | `MetricList.Settle` | src/Basil.Host.Cli/Dashboard/Shell/MetricList.cs:241 | 7 | 0.0 | 243, 246, 247, 250 |
| Basil.Host.Cli | `WheelScroll.IsOverOther` | src/Basil.Host.Cli/Dashboard/Shell/WheelScroll.cs:62 | 6 | 0.0 | 64, 65, 66 |
| Basil.Host.Cli | `BeatmapsSource.Item` | src/Basil.Host.Cli/Dashboard/Tabs/BeatmapsTab.cs:59 | 13 | 0.0 | 62, 63 |
| Basil.Host.Cli | `ChannelDetails.Of` | src/Basil.Host.Cli/Dashboard/Tabs/ChannelDetails.cs:12 | 7 | 0.0 | 15, 21, 23, 25, 29, 37, 39 |
| Basil.Host.Cli | `ConsoleTab.OnAccepted` | src/Basil.Host.Cli/Dashboard/Tabs/ConsoleTab.cs:168 | 7 | 0.0 | 171, 177, 179 |
| Basil.Host.Cli | `ConsoleTab.Suggest` | src/Basil.Host.Cli/Dashboard/Tabs/ConsoleTab.cs:241 | 8 | 0.0 | 243, 246, 259, 268 |
| Basil.Host.Cli | `ConsoleTab.ShowPopup` | src/Basil.Host.Cli/Dashboard/Tabs/ConsoleTab.cs:284 | 7 | 0.0 | 286, 287, 291, 293, 300, 302 |
| Basil.Host.Cli | `SettingsTab.FocusNav` | src/Basil.Host.Cli/Dashboard/Tabs/SettingsTab.cs:213 | 7 | 0.0 | 215, 217, 221, 223, 224 |
| Basil.Host.Cli | `SettingsTab.Find` | src/Basil.Host.Cli/Dashboard/Tabs/SettingsTab.cs:370 | 7 | 0.0 | 372, 373, 375, 377, 378, 382 |
| Basil.Host.Cli | `UsersSource.Matches` | src/Basil.Host.Cli/Dashboard/Tabs/UsersTab.cs:60 | 5 | 0.0 | 62, 64 |
| Basil.Host.Stable | `WireMap.FromWire` | src/Basil.Host.Stable/Support/WireMap.cs:68 | 7 | 0.0 | 70, 72, 73, 74, 75, 76, 77 |
| Basil.Host.Stable | `OsuWebRoutes.SearchSetAsync` | src/Basil.Host.Stable/Web/OsuWebRoutes.cs:383 | 11 | 40.0 | 387, 389, 390, 391, 392, 393, 394, 396 |
| Basil.Infrastructure.Beatmaps | `BeatmapPreviewMaker.EncodePreview` | src/Basil.Infrastructure.Beatmaps/Adapters/BeatmapPreviewMaker.cs:64 | 7 | 0.0 | 68, 70, 76, 81, 84, 89 |
| Basil.Infrastructure.Beatmaps | `FileBeatmapsetNames.PathOf` | src/Basil.Infrastructure.Beatmaps/Storage/FileBeatmapsetNames.cs:77 | 15 | 45.5 | 80, 83, 85, 87, 89, 92, 94, 96, 98, 99 |
| Basil.Shared | `DurationText.TryParse` | src/Basil.Shared/Utilities/DurationText.cs:12 | 10 | 33.3 | 15, 20, 22, 24, 25, 26, 28 |
| Basil | `ShellRunner.RunAsync` | src/Basil/Lifetime/ShellRunner.cs:13 | 5 | 0.0 | 17, 18, 27, 36, 39, 47 |
| Basil | `LineFormatter.Format` | src/Basil/Logging/LineFormatter.cs:21 | 7 | 0.0 | 23, 25, 26, 31, 33, 36 |
| Basil | `LogRetention.Sweep` | src/Basil/Logging/LogRetention.cs:8 | 11 | 14.3 | 10, 15, 18, 19, 20, 21, 33 |
| Basil | `Program.Main` | src/Basil/Program.cs:12 | 8 | 0.0 | 14, 16, 19, 21, 22, 31, 36, 41 |
| Basil.Application.Bot | `MpReplies.Of` | src/Basil.Application.Bot/Commands/MpReplies.cs:43 | 12 | 0.0 | 45, 47, 48, 49, 50, 51, 52, 53, 54, 55, 56, 57 |
| Basil.Application.Chat | `ChannelDirectory.Find` | src/Basil.Application.Chat/Registry/ChannelDirectory.cs:76 | 14 | 69.4 | 81, 83, 87, 91, 96 |
| Basil.Application.Scores | `ScoreSubmitter.SubmitAsync` | src/Basil.Application.Scores/Objects/ScoreSubmitter.cs:38 | 10 | 31.2 | 43, 47, 51, 60, 62, 66, 68, 72 |
| Basil.Host.Cli | `CtrlCMachine.Press` | src/Basil.Host.Cli/Shutdown/CtrlCMachine.cs:44 | 9 | 0.0 | 49, 52, 53, 62 |
| Basil.Host.Shared | `UploadForm.ReadAsync` | src/Basil.Host.Shared/Http/UploadForm.cs:50 | 18 | 67.6 | 53, 67, 71, 77, 85, 90, 92 |
| Basil.Application.Beatmaps | `BeatmapsetScanner.PlanQueuedAsync` | src/Basil.Application.Beatmaps/Logic/BeatmapsetScanner.cs:119 | 6 | 16.7 | 125, 129, 135, 137, 141, 143 |
| Basil.Application.Users | `ScopedUser.UpdateAsync` | src/Basil.Application.Users/Capabilities/ScopedUser.cs:139 | 20 | 79.2 | 163, 166, 168, 172, 174, 177, 180, 183 |
| Basil.Domain | `BeatmapsetStatusExtensions.FromOsuDirect` | src/Basil.Domain/Beatmaps/BeatmapsetStatus.cs:32 | 8 | 0.0 | 34, 36, 37, 38, 39, 40, 41, 42 |
| Basil.Domain | `GeneralChannelChange.IsValid.get` | src/Basil.Domain/Chat/GeneralChannelChange.cs:19 | 6 | 0.0 | 20, 21, 22 |
| Basil.Domain | `HeadToHeadResult.Decide` | src/Basil.Domain/Multiplayer/Report/Rounds/RoundResult.cs:106 | 13 | 50.0 | 112, 114, 116, 118, 121, 123, 126 |
| Basil.Host.Cli | `ContentCommands.SetIconAsync` | src/Basil.Host.Cli/Commands/ContentCommands.cs:262 | 4 | 0.0 | 265, 269, 272 |
| Basil.Host.Cli | `ContentCommands.AnnounceAsync` | src/Basil.Host.Cli/Commands/ContentCommands.cs:426 | 5 | 0.0 | 429, 432, 441, 443 |
| Basil.Host.Cli | `ViewFormatter.Print` | src/Basil.Host.Cli/Commands/ViewFormatter.cs:31 | 4 | 0.0 | 35, 39, 44, 47 |
| Basil.Host.Cli | `DashboardApp.WithRefresh` | src/Basil.Host.Cli/Dashboard/DashboardApp.cs:246 | 6 | 0.0 | 249, 252, 259 |
| Basil.Host.Cli | `DashboardSampler.Sample` | src/Basil.Host.Cli/Dashboard/Data/DashboardSampler.cs:18 | 5 | 0.0 | 27, 36, 43 |
| Basil.Host.Cli | `Dialogs.WrapText` | src/Basil.Host.Cli/Dashboard/Shell/Dialogs.cs:218 | 6 | 0.0 | 222, 224, 230, 234 |
| Basil.Host.Cli | `GraphPanel.Paint` | src/Basil.Host.Cli/Dashboard/Shell/GraphPanel.cs:75 | 6 | 0.0 | 78, 82, 83, 86, 91 |
| Basil.Host.Cli | `GroupedList.MoveTo` | src/Basil.Host.Cli/Dashboard/Shell/GroupedList.cs:332 | 6 | 0.0 | 334, 339, 340 |
| Basil.Host.Cli | `GroupedList.Widths` | src/Basil.Host.Cli/Dashboard/Shell/GroupedList.cs:371 | 6 | 0.0 | 385, 389, 394, 396 |
| Basil.Host.Cli | `JumpToEndButton.Sync` | src/Basil.Host.Cli/Dashboard/Shell/JumpToEndButton.cs:16 | 6 | 0.0 | 18, 20 |
| Basil.Host.Cli | `ListPage.Activate` | src/Basil.Host.Cli/Dashboard/Shell/ListPage.cs:324 | 7 | 0.0 | 326, 335, 336, 347 |
| Basil.Host.Cli | `UserInk.Of` | src/Basil.Host.Cli/Dashboard/Shell/UserInk.cs:7 | 6 | 0.0 | 9, 10, 11, 12 |
| Basil.Host.Cli | `Words.Humanise` | src/Basil.Host.Cli/Dashboard/Shell/Words.cs:7 | 6 | 0.0 | 10, 12, 13 |
| Basil.Host.Cli | `SurfaceExtensions..Text` | src/Basil.Host.Cli/Dashboard/Surface.cs:64 | 6 | 0.0 | 67, 70, 72, 74 |
| Basil.Host.Cli | `ConsoleTab.Pump` | src/Basil.Host.Cli/Dashboard/Tabs/ConsoleTab.cs:113 | 7 | 0.0 | 115, 120, 126 |
| Basil.Host.Cli | `ConsoleTab.AcceptAt` | src/Basil.Host.Cli/Dashboard/Tabs/ConsoleTab.cs:317 | 6 | 0.0 | 319, 321, 323, 334 |
| Basil.Host.Cli | `RoomItem.CanStartRound.get` | src/Basil.Host.Cli/Dashboard/Tabs/LobbyTab.cs:34 | 4 | 0.0 | 34 |
| Basil.Host.Cli | `ScoresSource.Parse` | src/Basil.Host.Cli/Dashboard/Tabs/ScoresTab.cs:71 | 6 | 0.0 | 77, 80, 82, 84, 87 |
| Basil.Host.Cli | `ScoresTab.Rank` | src/Basil.Host.Cli/Dashboard/Tabs/ScoresTab.cs:186 | 7 | 0.0 | 188, 190, 191, 192, 193, 194, 195 |
| Basil.Host.Cli | `SessionsSource.Matches` | src/Basil.Host.Cli/Dashboard/Tabs/SessionsSource.cs:27 | 6 | 0.0 | 29 |
| Basil.Host.Cli | `UserDetails.Of` | src/Basil.Host.Cli/Dashboard/Tabs/UserDetails.cs:101 | 6 | 0.0 | 103, 107, 109, 111, 116, 123 |
| Basil.Host.Irc | `IrcCommands.CapAsync` | src/Basil.Host.Irc/Commands/IrcCommands.cs:274 | 7 | 0.0 | 276, 283, 289 |
| Basil.Host.Irc | `IrcCommands.CapReq` | src/Basil.Host.Irc/Commands/IrcCommands.cs:318 | 6 | 0.0 | 320, 321, 324, 326, 331 |
| Basil.Host.Irc | `IrcCommands.AwayAsync` | src/Basil.Host.Irc/Commands/IrcCommands.Messaging.cs:185 | 6 | 0.0 | 188, 190, 191, 195 |
| Basil.Host.Stable | `OsuWebRoutes.GetDifficultyRatingAsync` | src/Basil.Host.Stable/Web/OsuWebRoutes.cs:423 | 5 | 0.0 | 427, 429 |
| Basil.Infrastructure.Beatmaps | `OpenBeatmapsetFileHandler.Handle` | src/Basil.Infrastructure.Beatmaps/Handlers/OpenBeatmapsetFileHandler.cs:16 | 6 | 0.0 | 18, 21, 22, 25 |
| Basil.Infrastructure.Beatmaps | `BeatmapReloader.RequestAllAsync` | src/Basil.Infrastructure.Beatmaps/Services/BeatmapReloader.cs:61 | 7 | 16.7 | 63, 64, 67, 70, 71, 73, 76 |
| Basil.Infrastructure.Beatmaps | `FileBeatmapsetStorage.RestoreAfterFailure` | src/Basil.Infrastructure.Beatmaps/Storage/FileBeatmapsetStorage.cs:383 | 6 | 0.0 | 387, 390 |
| Basil.Infrastructure.Beatmaps | `FileBeatmapsetStorage.FindFolder` | src/Basil.Infrastructure.Beatmaps/Storage/FileBeatmapsetStorage.cs:508 | 8 | 28.6 | 510, 513, 517, 518 |
| Basil.Infrastructure.Bot | `MpCommands.UsageOf` | src/Basil.Infrastructure.Bot/Handlers/Commands/Mp/MpCommands.Players.cs:126 | 8 | 0.0 | 128, 130, 131, 132, 133, 134, 135, 136 |
| Basil.Infrastructure.Bot | `MpCommands.TryParseSetArguments` | src/Basil.Infrastructure.Bot/Handlers/Commands/Mp/MpCommands.Settings.cs:264 | 5 | 0.0 | 270, 272 |
| Basil.Infrastructure.Rulesets | `OsuBeatmapAnalyser.CountCatchRecursive` | src/Basil.Infrastructure.Rulesets/Adapters/OsuBeatmapAnalyser.cs:151 | 6 | 0.0 | 156, 157, 158, 159, 162 |
| Basil.Infrastructure.Shared | `ImageFiles.ContentTypeOf` | src/Basil.Infrastructure.Shared/Storage/ImageFiles.cs:35 | 8 | 28.6 | 38, 39, 40, 41 |
| Basil | `ConfigurationWatcher.Changed` | src/Basil/Configuration/ConfigurationWatcher.cs:54 | 6 | 0.0 | 58, 61, 67, 73, 76 |
| Basil | `LineFormatter.Message` | src/Basil/Logging/LineFormatter.cs:84 | 5 | 0.0 | 87, 88 |
| Basil.Application.Servers | `Server.FindChannel` | src/Basil.Application.Servers/Objects/Server.cs:84 | 10 | 50.0 | 87, 89, 92, 95 |
| Basil.Host.Cli | `CommandRunner.RunAsync` | src/Basil.Host.Cli/Commands/CommandRunner.cs:44 | 14 | 43.8 | 51, 58, 65, 71, 89, 94, 97, 104 |
| Basil.Host.Cli | `UserCommands.CreateAsync` | src/Basil.Host.Cli/Commands/UserCommands.cs:149 | 7 | 25.0 | 155, 159, 160, 168 |
| Basil.Host.Cli | `ViewFormatter.IsScalar` | src/Basil.Host.Cli/Commands/ViewFormatter.cs:124 | 3 | 35.7 | 127 |
| Basil.Infrastructure.Beatmaps | `BeatmapQueryFilter.ByRanges` | src/Basil.Infrastructure.Beatmaps/Persistence/BeatmapQueryFilter.cs:39 | 10 | 50.0 | 42, 44, 46, 48, 50, 52, 56, 60, 62 |
| Basil.Infrastructure.Bot | `SilenceCommands.Describe` | src/Basil.Infrastructure.Bot/Handlers/Commands/SilenceCommands.cs:79 | 7 | 10.0 | 81, 83, 85, 86, 87, 88 |
| Basil | `LineFormatter.Ansi` | src/Basil/Logging/LineFormatter.cs:200 | 9 | 0.0 | 202, 204, 205, 206, 207, 208, 209, 210 |
| Basil | `TelemetrySetup.Add` | src/Basil/Logging/TelemetrySetup.cs:10 | 7 | 25.0 | 12, 15, 21, 24 |
| Basil.Application.Beatmaps | `BeatmapsetMatcher.TouchesLockedAsync` | src/Basil.Application.Beatmaps/Logic/BeatmapsetMatcher.cs:30 | 9 | 60.0 | 34, 38, 41, 42, 45 |
| Basil.Application.Multiplayer | `RoomJoinResults.Of` | src/Basil.Application.Multiplayer/Objects/RoomJoinResult.cs:37 | 7 | 0.0 | 39, 41, 42, 43, 44, 45, 46 |
| Basil.Application.Multiplayer | `Room.SkipIntro` | src/Basil.Application.Multiplayer/Objects/Rooms/Room.RoundOps.cs:65 | 5 | 0.0 | 69, 70, 73, 75 |
| Basil.Application.Scores | `ScorePerformanceRequests.RequestAsync` | src/Basil.Application.Scores/Objects/ScorePerformanceRequests.cs:63 | 5 | 0.0 | 66, 76 |
| Basil.Application.Sessions | `BotSessions.EnsureBotAsync` | src/Basil.Application.Sessions/Registry/BotSessions.cs:34 | 5 | 55.6 | 37, 39, 41 |
| Basil.Application.Shared | `SearchSyntax.TryParseDateWindow` | src/Basil.Application.Shared/Paging/SearchSyntax.cs:110 | 5 | 0.0 | 114, 120, 126, 132 |
