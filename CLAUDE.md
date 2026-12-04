# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Overview

A Plastic SCM issue-tracker extension that integrates Favro (cards = tasks, branches named `<prefix><cardId><suffix>`). It builds to a single DLL (`FavroPlasticExtension.dll`) that the Plastic client loads via `customextensions.conf`. See README.md for install/debug steps and the meaning of each configuration parameter.

## Build & test

.NET Framework 4.7 classic-style csproj (not SDK-style); builds with msbuild/Visual Studio, or mono + msbuild on Linux. CI (`.travis.yml`) is the reference:

```bash
nuget restore FavroPlasticExtension.sln
msbuild /p:Configuration=Release FavroPlasticExtension.sln
nuget install NUnit.Console -Version 3.10.0 -OutputDirectory testrunner
mono ./testrunner/NUnit.ConsoleRunner.3.10.0/tools/nunit3-console.exe ./FavroPlasticExtensionTests/bin/Release/FavroPlasticExtensionTests.dll
```

Run a single test/fixture with NUnit's `--where`, e.g. `--where "test =~ GetCard"`.

No linter is configured. The Plastic SDK assemblies (`issuetrackerinterface.dll`, `utils.dll`, `log4net.dll`) are checked in under `lib/` and referenced by HintPath; everything else comes from NuGet (`packages.config`, Newtonsoft.Json, NUnit, Moq).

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
