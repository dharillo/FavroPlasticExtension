# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Overview

A Plastic SCM issue-tracker extension that integrates Favro (cards = tasks, branches named `<prefix><cardId><suffix>`). It builds to a single DLL (`FavroPlasticExtension.dll`) that the Plastic client loads via `customextensions.conf` (see the contract section below). See README.md for install/debug steps and the meaning of each configuration parameter.

## Build & test

SDK-style projects: the extension is `netstandard2.0` and the tests are `net8.0`, so everything builds and tests on Linux with the .NET 8 SDK (`apt-get install -y dotnet-sdk-8.0` in the cloud container). CI is `.github/workflows/build.yml`.

```bash
dotnet build FavroPlasticExtension.sln -c Release
dotnet test FavroPlasticExtension.sln -c Release
dotnet publish FavroPlasticExtension/FavroPlasticExtension.csproj -c Release -o publish   # DLL + dependencies to deploy
```

Run a single test/fixture with `dotnet test --filter "FullyQualifiedName~GetCard"` (NUnit; test classes are partial `FavroApiFacadeTests.<Method>.cs`).

No linter is configured. `lib/issuetrackerinterface.dll` (assembly version 11.0.16.10740, taken from the Windows client folder; the Linux client embeds a 10784 build in `cm`/`linplasticx` with an identical API) is the only checked-in binary: it is referenced with `Private=false` because the client provides it at runtime. **Keep it at the oldest client interface you want to support**: the extension's reference records that exact version, and .NET fails to load it ("Could not load file or assembly 'issuetrackerinterface, Version=...'") on any client whose interface is older. A newer client is fine. This broke Windows 10740 when it was compiled against the 10784 Linux build. Other dependencies come from NuGet (log4net 3.x, Newtonsoft.Json 13.x; tests: NUnit 3, Moq 4.16).

## Distribution

`.github/workflows/release.yml` runs on a `v*` tag: it tests, publishes, and attaches `FavroPlasticExtension.tar.gz` (+ `.sha256`) and `installer/install.sh` to a GitHub release. `install.sh` (bash, Linux; `--client-dir` for other layouts) downloads the latest release, verifies the checksum, replaces `<client>/extensions/favro/` and rewrites the `Favro=` line of `customextensions.conf` (backup at `customextensions.conf.favro.bak`); it uses `sudo` only when the client folder is not writable, and supports `--uninstall`, `--dry-run`, `--package` and `FAVRO_DOWNLOAD_BASE_URL`. Lint it with `shellcheck installer/install.sh` and test it against a fake client folder (`mkdir -p fake/extensions`) with `--package`; the release download and the `sudo` path are untested end to end until a real release exists.

Windows: `installer/windows/Package.wxs` (WiX 5.0.2, pinned; `wix` does not work on Linux, so the `msi` job of `build.yml`/`release.yml` builds it on `windows-latest`) produces `FavroPlasticExtension.msi`. The client folder comes from `HKLM\SOFTWARE\Unity Software Inc.\Unity Version Control\Location` (64-bit view) + `\client`, editable in the UI; `register-extension.ps1` (run as a deferred custom action) adds/removes the `Favro=` line keeping other lines and the file's line endings. Source paths in the `.wxs` are relative to that file. Verified only that it builds and, by hand, on the author's Windows client when noted in the PR; the install/uninstall/upgrade paths need a real Windows machine.

## Plastic SCM / Unity VCS extension contract

The official authoring guide was removed from the Plastic/Unity sites; the last copy is the Wayback snapshot linked in README.md (guide last updated Nov 2021). Per that guide:

- A class library referencing `issuetrackerinterface.dll` implements `IPlasticIssueTrackerExtensionFactory` (`GetConfiguration`, `GetIssueTrackerExtension`, `GetIssueTrackerName`) and `IPlasticIssueTrackerExtension` (`Connect`, `Disconnect`, `GetExtensionName`, `GetPendingTasks` x2, `GetTaskForBranch`, `GetTasksForBranches`, `LoadTasks`, `LogCheckinResult`, `MarkTaskAsOpen`, `OpenTaskExternally`, `TestConnection`, `UpdateLinkedTasksToChangeset`).
- Config parameters have `Name`, `Value`, `Type` (`Host`, `User`, `Password`, `Label`, `BranchPrefix`, `Text`, `Boolean`) and `IsGlobal` (global value from the server's `plastic-global-config` repo vs. local per-user value). Only one each of Host/User/Password is allowed.
- Registration: a line `Name=relative/path/to.dll` in `customextensions.conf` in the client folder. Verified on the Linux client 11.x (the `client/config_samples/customextensions.conf` sample exists). Registering the DLL in `client.conf` `<Extensions>` (used by the official extensions) loads it but does not list it in Preferences > Issue trackers, so use only `customextensions.conf`.
- Release notes 11.0.16.x: `issuetrackerinterface.dll` is now netstandard2.0. The official Jira extension (client 11.x) is a netstandard2.0 assembly shipped with a `deps.json`; this repo mirrors that. The current interface assembly was inspected directly: `IPlasticIssueTrackerExtension` and its factory still have exactly the methods listed above. It also defines optional `IDevOpsTaskOperationsFactory` (`GetDevOpsTaskOperations(List<IssueTrackerConfigurationParameter>)`) and `IDevOpsTaskOperations` (`CheckConnection`, `GetStatus`, `UpdateStatus`, `FindTaskIdsByStatus`), used by Jira for DevOps/mergebot features and not implemented here.
- The client stores `Password` parameters as `|SoC|` + Base64 TripleDES; the extension must decode them itself (`PasswordProtection.cs`; the old `utils.dll` `CryptoServices` is gone). Covered by `PasswordProtectionTests` using vectors from the Jira extension.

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

- This is a public repository: everything published to GitHub (code, comments, commit messages, PR titles and descriptions, review replies, release notes) is written in English, even when the conversation with the maintainer is in another language.
- Source files carry an LGPL license header and a UTF-8 BOM; keep both when creating files.
- `FavroApiFacade` is `internal`; the test project gets access via `InternalsVisibleTo` items in `FavroPlasticExtension.csproj`.
