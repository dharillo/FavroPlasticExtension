# Favro - Plastic SCM integration

Issue tracker extension for Plastic SCM (now Unity Version Control) that uses Favro cards as tasks.

[![Build and test](https://github.com/dharillo/FavroPlasticExtension/actions/workflows/build.yml/badge.svg)](https://github.com/dharillo/FavroPlasticExtension/actions/workflows/build.yml)

## Important

This project is still under development. Some functionalities may not work as expected.

## Installation

### Quick install (Linux)

You do not need to compile anything. The installer downloads the latest [release](https://github.com/dharillo/FavroPlasticExtension/releases/latest), checks its checksum, copies the extension to the `extensions/favro` folder of your client and registers it in `customextensions.conf`. It asks for administrator rights (`sudo`) only if your client folder is not writable by you.

```bash
curl -fsSL https://github.com/dharillo/FavroPlasticExtension/releases/latest/download/install.sh | bash
```

If you prefer to read the script before running it, download `install.sh` from the release page (or from the `installer` folder of this repository) and run it with `bash install.sh`. Close the client completely and open it again afterwards, then select *Favro* in *Preferences > Issue trackers*.

Options (pass them after `bash -s --` when piping, for example `... | bash -s -- --uninstall`):

- `--client-dir DIR`: client folder (the one that contains `extensions`). It is detected automatically at `/opt/plasticscm5/client`.
- `--version X.Y.Z`: install a specific release instead of the latest one.
- `--package FILE_OR_URL`: install from a local `FavroPlasticExtension.tar.gz`.
- `--uninstall`: remove the extension and its registration. Your saved settings are kept.
- `--dry-run`: show what would be done without changing anything.

The script has been tested on Linux against a simulated client folder. The macOS and Windows client folders are not detected: on macOS you can try `--client-dir`, and on Windows follow the manual steps below.

### Quick install (Windows)

Download `FavroPlasticExtension.msi` from the [latest release](https://github.com/dharillo/FavroPlasticExtension/releases/latest) and run it (it asks for administrator rights). The installer detects the client folder (by default `C:\Program Files\PlasticSCM5\client`; you can change it), copies the extension to `extensions\favro` and adds the `Favro=` line to `customextensions.conf`, keeping any other entries. Close the Plastic SCM / Unity VCS client first and restart it afterwards. The MSI is not code-signed, so Windows SmartScreen may warn about an unknown publisher. Uninstall it from *Apps > Installed apps*; that also removes the line from `customextensions.conf`.

### Manual install

You can also build the plugin library from the source code (below) or download the `FavroPlasticExtension` artifact (the whole folder) produced by the [GitHub Actions build](https://github.com/dharillo/FavroPlasticExtension/actions/workflows/build.yml) and copy it by hand.

The extension is a `netstandard2.0` library, the same kind the Plastic SCM / Unity Version Control client uses for its own extensions, so it works on Windows, Linux and macOS clients. It is compiled against the `issuetrackerinterface.dll` of the client version 11.0.16.10740 (kept in `lib/`), and has been tested with the Linux client 11.0.16.10784. .NET refuses to load an extension that references a newer interface version than the one the client has, but accepts a newer client, so `lib/` must always hold the **oldest** client interface the extension should support. That assembly is embedded in the client executables and is not copied to the output. When the extension loads it writes the interface version it was loaded against to the client log (`favroextension - Favro issue tracker ... is initialized (issuetrackerinterface ...)`), which is the first thing to check if it stops working after the client is updated.

### Build from source

Prerequisites:

- [.NET SDK 8.0](https://dotnet.microsoft.com/download) (any platform)
- Git

Steps:

1. Clone this repository into your local computer.
2. Run `dotnet test FavroPlasticExtension.sln` to build and run the tests.
3. Run `dotnet publish FavroPlasticExtension/FavroPlasticExtension.csproj -c Release -o publish`. The `publish` folder contains `FavroPlasticExtension.dll` and its dependencies (`FavroPlasticExtension.deps.json`, `log4net.dll`, `Newtonsoft.Json.dll`, ...).
4. Copy the whole `publish` folder into a new `favro` folder inside the extensions folder of your Plastic SCM client (for example *C:\Program Files\PlasticSCM5\client\extensions* on Windows or */opt/plasticscm5/client/extensions* on Linux).
5. Register the extension in the `customextensions.conf` file of the client (`client/customextensions.conf`; the client ships an example at `client/config_samples/customextensions.conf`). Add one line with a name and the path to the DLL, relative to the `client` folder:
   ```text
   Favro=extensions/favro/FavroPlasticExtension.dll
   ```
6. Restart the client. *Favro* will be listed in *Preferences > Issue trackers*.

This was verified on the Linux client 11.x. Note that registering the DLL in `client.conf` (`<Extensions><Extension AssemblyFile="..."/></Extensions>`, the way the official extensions are documented) makes the client load it but does **not** list it in the Preferences dialog, so use `customextensions.conf` and do not register it in both places.

Debugging: build the *Debug* configuration, copy the output to the extensions folder as above and attach your IDE debugger to the Plastic SCM client process.

## Plugin configuration

Once installed, we will be able to configure the plugin using the *Preferences* window of the *Plastic SCM* client. Once there, go to the *Issue Tracker* section. An option to select Favro as issue tracker will be available.

The parameters that you will need to configure are:

- **User**: the email used to log into *Favro*
- **Password**: Your Favro password or API Key
- **Prefix**: Prefix used to build the name of the branches
- **Suffix**: Suffix used to build the name of the branches
- **Doing column name**: setup workflow of tasks specifying the name of the Doing column in Favro boards (on going tasks)
- **Organization**: The hash identifier of your organization in the Favro page. You can know this ID easly by looking at the Favro URL once logged in. The URL will be something similar to: ```https://favro.com/organization/<organization_id>/<collection_id>```. The *organization_id* part is the one needed.
- **CollectionId**: The identifier of a Favro Collection, used to filter cards for a specific project. You can know this ID easly by looking at the Favro URL once logged in. The URL will be something similar to: ```https://favro.com/organization/<organization_id>/<collection_id>```. The *collection_id* part is the one needed.
- **WidgetCommonId**: The identifier of a Favro Widget (a Board or a Baglog), used to filter cards for a specific project even more. You can know this ID from the Board/Backlog options menu "(...)" -> "Link to this board/backlog". The URL will be something similar to: ```https://favro.com/widget/<organization_id>/<widget_common_id>```. The *widget_common_id* part is the one needed.

### About the stored credentials

The Plastic SCM client saves the *Password* parameter in your user configuration folder (`~/.plastic4` on Linux and macOS, `%LOCALAPPDATA%\plastic4` on Windows). It does so with a fixed-key obfuscation that is part of the client itself, not real encryption: anyone who can read that file can recover the value. To limit the exposure:

- Use a Favro API token instead of your account password, and revoke it if it leaks or you stop using the extension.
- Keep the configuration file readable only by your user (for example `chmod 600` on Linux and macOS).
- Do not put the user or the password in the server `plastic-global-config` repository: both are local parameters of this extension on purpose.

## References

The code of this project was developed using the following documentation

- [Plastic SCM extensions guide](https://web.archive.org/web/20241114205855/https://docs.plasticscm.com/extensions/plastic-scm-version-control-task-and-issue-tracking-guide) (archived copy, see the *Writing Plastic SCM custom extensions* chapter; the original page has been removed from the official site)
- [Unity Version Control: global issue tracker configuration](https://docs.unity.com/en-us/unity-version-control/vcs-plugins/issue-tracking/global-extension)
- [Favro API Reference](https://favro.com/developer/)
- [Liquid Planner Plastic SCM Extension](https://github.com/dharillo/LiquidPlannerPlasticExtension)
