# Favro - Plastic SCM integration

Issue tracker extension for Plastic SCM (now Unity Version Control) that uses Favro cards as tasks.

[![Build and test](https://github.com/dharillo/FavroPlasticExtension/actions/workflows/build.yml/badge.svg)](https://github.com/dharillo/FavroPlasticExtension/actions/workflows/build.yml)

## Important

This project is still under development. Some functionalities may not work as expected.

## Installation

There are two options to install the plugin in your local client. You can build the plugin library from the source code or download the `FavroPlasticExtension` artifact (the whole folder) produced by the [GitHub Actions build](https://github.com/dharillo/FavroPlasticExtension/actions/workflows/build.yml).

The extension is a `netstandard2.0` library, the same kind the Plastic SCM / Unity Version Control client uses for its own extensions, so it works on Windows, Linux and macOS clients. It is compiled against the `issuetrackerinterface.dll` from the client version 11.0.16.10784 (kept in `lib/`). That assembly is embedded in the client executables and is not copied to the output.

### Build from source

Prerequisites:

- [.NET SDK 8.0](https://dotnet.microsoft.com/download) (any platform)
- Git

Steps:

1. Clone this repository into your local computer.
2. Run `dotnet test FavroPlasticExtension.sln` to build and run the tests.
3. Run `dotnet publish FavroPlasticExtension/FavroPlasticExtension.csproj -c Release -o publish`. The `publish` folder contains `FavroPlasticExtension.dll` and its dependencies (`FavroPlasticExtension.deps.json`, `log4net.dll`, `Newtonsoft.Json.dll`, ...).
4. Copy the whole `publish` folder into a new `favro` folder inside the extensions folder of your Plastic SCM client (for example *C:\Program Files\PlasticSCM5\client\extensions* on Windows or */opt/plasticscm5/client/extensions* on Linux).
5. Register the extension in the client. The official extensions are registered in the `client.conf` file:
   ```xml
   <Extensions>
       <Extension AssemblyFile="<plasticscm_install_path>/client/extensions/favro/FavroPlasticExtension.dll" />
   </Extensions>
   ```
   Older versions of the client read the `customextensions.conf` file instead, adding the line ```Favro=extensions/favro/FavroPlasticExtension.dll```. Which one applies to your client version has not been verified for this extension.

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

## References

The code of this project was developed using the following documentation

- [Plastic SCM extensions guide](https://web.archive.org/web/20241114205855/https://docs.plasticscm.com/extensions/plastic-scm-version-control-task-and-issue-tracking-guide) (archived copy, see the *Writing Plastic SCM custom extensions* chapter; the original page has been removed from the official site)
- [Unity Version Control: global issue tracker configuration](https://docs.unity.com/en-us/unity-version-control/vcs-plugins/issue-tracking/global-extension)
- [Favro API Reference](https://favro.com/developer/)
- [Liquid Planner Plastic SCM Extension](https://github.com/dharillo/LiquidPlannerPlasticExtension)
