# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Overview

A Plastic SCM issue-tracker extension that integrates Favro (cards = tasks, branches named `<prefix><cardId><suffix>`). It builds to a single DLL (`FavroPlasticExtension.dll`) that the Plastic client loads via `customextensions.conf` (see the contract section below). See README.md for install/debug steps and the meaning of each configuration parameter.

## Build & test

.NET Framework 4.7 classic-style csproj (not SDK-style), so CI (`.github/workflows/build.yml`) builds on `windows-latest` with msbuild; there is no local toolchain in the cloud container (no mono/msbuild). The equivalent commands:

```bash
nuget restore FavroPlasticExtension.sln
msbuild /p:Configuration=Release FavroPlasticExtension.sln
nuget install NUnit.ConsoleRunner -Version 3.18.3 -OutputDirectory testrunner
testrunner/NUnit.ConsoleRunner.3.18.3/tools/nunit3-console.exe FavroPlasticExtensionTests/bin/Release/FavroPlasticExtensionTests.dll
```

Run a single test/fixture with NUnit's `--where`, e.g. `--where "test =~ GetCard"`.

No linter is configured. The Plastic SDK assemblies (`issuetrackerinterface.dll`, `utils.dll`, `log4net.dll`) are checked in under `lib/` and referenced by HintPath; they are old copies and have not been compared with the current Unity Version Control client's DLL. Everything else comes from NuGet (`packages.config`: Newtonsoft.Json, NUnit, Moq).

## Plastic SCM / Unity VCS extension contract

The official authoring guide was removed from the Plastic/Unity sites; the last copy is the Wayback snapshot linked in README.md (guide last updated Nov 2021). Per that guide:

- A class library referencing `issuetrackerinterface.dll` implements `IPlasticIssueTrackerExtensionFactory` (`GetConfiguration`, `GetIssueTrackerExtension`, `GetIssueTrackerName`) and `IPlasticIssueTrackerExtension` (`Connect`, `Disconnect`, `GetExtensionName`, `GetPendingTasks` x2, `GetTaskForBranch`, `GetTasksForBranches`, `LoadTasks`, `LogCheckinResult`, `MarkTaskAsOpen`, `OpenTaskExternally`, `TestConnection`, `UpdateLinkedTasksToChangeset`).
- Config parameters have `Name`, `Value`, `Type` (`Host`, `User`, `Password`, `Label`, `BranchPrefix`, `Text`, `Boolean`) and `IsGlobal` (global value from the server's `plastic-global-config` repo vs. local per-user value). Only one each of Host/User/Password is allowed.
- Registration is a line in `customextensions.conf` in the client folder (`Name=relative/path/to.dll`). Official extensions use a `client.conf` `<Extensions><Extension AssemblyFile="..."/></Extensions>` entry (Unity docs); whether custom ones still work through `customextensions.conf` on current clients is unverified.
- Release notes 11.0.16.x: `issuetrackerinterface.dll` is now netstandard2.0; extensions must target .NET Framework 4.0+.

## Architecture

Three layers, top to bottom:

1. **`FavroExtensionFactory`** (`IPlasticIssueTrackerExtensionFactory`) – declares the config UI parameters shown in Plastic's Preferences and creates the extension. Parameter keys are constants on `FavroExtension` (`KEY_USER`, `KEY_ORGANIZATION`, ...). User/password are local (`IsGlobal=false`); everything else is global (shared across the team).
2. **`FavroExtension`** (`IPlasticIssueTrackerExtension`) – maps Plastic's task/branch/changeset callbacks (`GetTaskForBranch`, `LoadTasks`, `GetPendingTasks`, `MarkTaskAsOpen`, `LogCheckinResult`, ...) onto Favro operations, converting Favro `Card`s to `PlasticTask`s. Note the namespace here is `Codice.Client.IssueTracker.FavroExtension`.
3. **`Favro/API/`** (namespace `FavroPlasticExtension.Favro.API`) – the Favro REST client:
   - `IConnection`/`Connection` – raw HTTP (basic auth, headers, `Response`); `IFavroConnection` adds the `OrganizationId` context.
   - `FavroApiFacade` (internal) – typed operations (users, organizations, collections, widgets, columns, cards, comments). Handles paging via a generic `GetAllPagesFromEndpoint<T>`, requires an organization to be selected, and logs-and-returns-null/empty on API errors rather than throwing in most cases.
   - `Favro/*.cs` – Newtonsoft.Json DTOs for Favro entities.

`FavroPlasticExtensionTests` has tests only for the API layer, split by method as partial classes (`FavroApiFacadeTests.<Method>.cs`). They mock `IFavroConnection` with Moq and serve canned JSON from `FavroPlasticExtensionTests/Responses/` through `Helpers/FakeResponseFactory` (including paged responses). New facade tests follow this pattern: add a JSON fixture and a new partial file.

## Notes

- Source files carry an LGPL license header and a UTF-8 BOM; keep both when creating files.
- `FavroApiFacade` is `internal`; the test project gets access via `InternalsVisibleTo` in `Properties/AssemblyInfo.cs`.
