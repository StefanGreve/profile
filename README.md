# PowerShell Profile

[![Unit Test](https://github.com/StefanGreve/profile/actions/workflows/unit-tests.yml/badge.svg)](https://github.com/StefanGreve/profile/actions/workflows/unit-tests.yml)
[![PowerPrompt](https://github.com/StefanGreve/profile/actions/workflows/powerprompt.yml/badge.svg)](https://github.com/StefanGreve/profile/actions/workflows/powerprompt.yml)
[![Publish Module](https://github.com/StefanGreve/profile/actions/workflows/publish-module.yml/badge.svg)](https://github.com/StefanGreve/profile/actions/workflows/publish-module.yml)
![PowerShell Gallery Version](https://img.shields.io/powershellgallery/v/powertools?label=PSGallery%20Version)
![PowerShell Version](https://img.shields.io/badge/PowerShell_Version-7.4-blue)
![GitHub License](https://img.shields.io/github/license/stefangreve/profile)

The project contains the source code of my PowerShell profile, the `PowerTools`
module, and `PowerPrompt`, the .NET tool that renders the profile's prompt. You
need version 7.4 or higher to use this project.

The profile, the module and the tool ship independently: `profile.ps1` is installed
straight from this repository and picks up changes as soon as they land here,
whereas `PowerTools` and `PowerPrompt` follow their own versioned release schedules
on the PowerShell Gallery and on NuGet.

## Setup

Run [`install.ps1`](./install.ps1) as _administrator_ to download `profile.ps1`,
symlink it to your selected `$PROFILE`, install the `PowerTools` module (which
provides the remaining scripts), and install or update
[`PowerPrompt`](./src/PowerPrompt), the Native AOT .NET tool that renders the
command prompt. The installer requires the .NET 10 SDK or later:

```powershell
irm "https://raw.githubusercontent.com/StefanGreve/profile/master/install.ps1" | iex
```

> [!IMPORTANT]
> `profile.ps1` requires `PowerPrompt`. Without it, the profile prints a warning on
> startup and PowerShell shows its default prompt. `PowerPrompt` ships for Windows
> (x64), macOS (Apple silicon) and Linux (x64). To install or update it without the
> installer, run this command outside of this repository:
>
> ```pwsh
> dotnet tool update --global PowerPrompt
> ```

> [!TIP]
> Set your `ExecutionPolicy` to `Unrestricted` in order to run the installer
> script. Note that this configuration step only applies to Windows users.
> On non-Windows computers, `Unrestricted` is already the default `ExecutionPolicy`
> and cannot be changed (see also:
> [About Execution Policy](https://learn.microsoft.com/en-us/powershell/module/microsoft.powershell.core/about/about_execution_policies?view=powershell-7.4#long-description))
>
> ```pwsh
> Set-ExecutionPolicy -Scope CurrentUser -ExecutionPolicy Unrestricted
> ```

## Settings Documentation

The profile reads its configuration from a `profile.config.json` file that lives next to
`profile.ps1` (`install.ps1` downloads a default copy for you). Edit that file to
customize the profile; documentation for the configuration options is provided in
the form of a JSON schema file.

```json
{
    "$schema": "https://raw.githubusercontent.com/StefanGreve/profile/master/profile.config.schema.json",
    "DefaultCulture": "en-US",
    "DefaultEncoding": "utf8",
    "DotSourceDirectory": "~/Documents/Scripts",
    "EnableClassicProgressbar": true,
    "Modules": [],
    "Prompt": {
        "EnableBatteryStatus": true,
        "EnableGitUserName": true,
        "EnableTimestamp": true
    },
    "RegisterNativeCompletions": [ "gh", "pip", "winget" ]
}
```

> [!NOTE]
> PowerShell
> [imports an installed module automatically](https://learn.microsoft.com/powershell/module/microsoft.powershell.core/about/about_modules#module-autoloading)
> the first time one of its commands runs, so `Modules` only needs the modules that must be
> loaded at launch. `PowerTools` is not listed by default, which keeps its import time out
> of every launch. Until its first use, its `[Battery]` and `[XKCD]` type accelerators are
> missing, and the first tab completion of one of its parameters loads the module without
> suggesting anything. `install.ps1` keeps an existing `profile.config.json`, so remove
> `PowerTools` there by hand.

> [!NOTE]
> Completion scripts are cached, so the generator only runs on the first profile load
> and whenever the tool's executable changes. Later launches dot-source the cached
> script, which removes the subprocess cost but not the parse cost: very large
> completion scripts (notably `deno` and `uv`) still add measurable load time on
> every start.

> [!NOTE]
> To enable tab completion for `dotnet` and .NET-based CLI programs, optionally install the following:
> ```pwsh
> # install an LTS .NET SDK, e.g. version 10
> winget install --id "Microsoft.DotNet.SDK.10"
> dotnet tool install --global "dotnet-suggest"
> ```

> [!TIP]
> The shipped `profile.config.json` references a JSON schema for editor validation and
> completion. Visual Studio Code downloads remote schemas only from trusted domains,
> so add the following to your VS Code `settings.json` (User or Workspace) to allow it:
> ```json
> "json.schemaDownload.trustedDomains": {
>     "https://raw.githubusercontent.com/": true
> }
> ```

## Platform Support

The module targets Windows first, but most Cmdlets run cross-platform. The table below summarizes
which operating systems each exported Cmdlet supports. Cmdlets that are unsupported on a platform
throw a `NotImplemented` error rather than failing silently. The PowerShell profile (`profile.ps1`)
itself is supported on all major platforms.

| Cmdlet                       | ![Windows](https://custom-icon-badges.demolab.com/badge/Windows-0078D6?logo=windows11&logoColor=white) | ![macOS](https://img.shields.io/badge/macOS-000000?logo=apple&logoColor=F0F0F0&logoSize=auto) | ![Linux](https://img.shields.io/badge/Linux-FCC624?logo=linux&logoColor=black) |
| ---------------------------- | :--------: | :------: | :------: |
| `Get-Battery`                | ✅         | ✅       | ❌       |
| `Get-Definition`             | ✅         | ✅       | ✅       |
| `Get-EnvironmentVariable`    | ✅         | ⚠️       | ⚠️       |
| `Get-FileCount`              | ✅         | ✅       | ✅       |
| `Get-FileSize`               | ✅         | ✅       | ✅       |
| `Get-MaxPathLength`          | ✅         | ✅       | ✅       |
| `Get-RandomPassword`         | ✅         | ✅       | ✅       |
| `Get-Salt`                   | ✅         | ✅       | ✅       |
| `Get-StringHash`             | ✅         | ✅       | ✅       |
| `Install-Certificate`        | ✅         | ❌       | ❌       |
| `Install-Font`               | ✅         | ✅       | ❌       |
| `Invoke-TextToSpeech`        | ✅         | ✅       | ❌       |
| `Invoke-XKCD`                | ✅         | ✅       | ✅       |
| `Remove-EnvironmentVariable` | ✅         | ⚠️       | ⚠️       |
| `Set-EnvironmentVariable`    | ✅         | ⚠️       | ⚠️       |
| `Set-MonitorBrightness`      | ✅         | ✅       | ❌       |
| `Set-PowerState`             | ✅         | ✅       | ✅       |
| `Set-SystemTheme`            | ✅         | ✅       | ❌       |
| `Start-Timer`                | ✅         | ✅       | ✅       |
| `Stop-LocalServer`           | ✅         | ✅       | ✅       |
| `Test-Elevation`             | ✅         | ✅       | ✅       |

> [!WARNING]
> Some Cmdlets offer only partial support on certain platforms: they run but with reduced functionality
> or platform-specific limitations.

## Developer Notes

Set up the development environment. This restores the local .NET tools and installs the
[Husky Git](https://alirezanet.github.io/Husky.Net/)
hooks:

```pwsh
./scripts/init.ps1
```

Use the `dev.ps1` script to build and load a local development version of the
`PowerTools` module. It unloads the currently installed module, builds a local
`0.0.0` version, and re-imports it from source.

```pwsh
./scripts/dev.ps1
```

New releases are published to the PowerShell Gallery by the `Publish Module`
GitHub Actions workflow, which takes the version number as an input.

Run the unit tests with the `test.ps1` script. Pass `-Build` to rebuild the module
before the test run.

```pwsh
./scripts/test.ps1 -Build
```

See also
[`Types.ps1xml` and `Format.ps1xml` files](https://code.visualstudio.com/docs/languages/powershell#_typesps1xml-and-formatps1xml-files)
for editing `ps1xml` files.

Use the `powerprompt.ps1` script to build `PowerPrompt` from source and
install it as a global .NET tool. It packs a `0.0.0-dev.<timestamp>` version into
`artifacts/nupkg` and replaces the installed tool with it.

```pwsh
./scripts/powerprompt.ps1
```

Run the unit and integration tests of `PowerPrompt` with the .NET CLI:

```pwsh
dotnet test --solution PowerPrompt.slnx
```

New releases of `PowerPrompt` are published to nuget.org by the `PowerPrompt`
GitHub Actions workflow when it runs with a version number as input. It builds
the package of each runtime on its own operating system, then pushes the three
runtime packages and, last, the package that points to them.

To return to the latest release, run `dotnet tool update --global PowerPrompt`
outside this repository: its `nuget.config` resolves `PowerPrompt` packages from
`artifacts/nupkg` only.

For work on Linux, `.devcontainer/` describes an Ubuntu 24.04 container with the
SDK that `global.json` pins, `clang` for Native AOT, and the latest stable
PowerShell. Open the repository in it through the Dev Containers extension or
GitHub Codespaces. Creating the container runs `init.ps1`, so the Git hooks are in
place before the first commit. The `bin` and `obj` folders of both .NET projects
live in Docker volumes, so a Linux build in the container never mixes its output
with a Windows build on the host. The container matches the host's processor, so
on Apple silicon it builds `linux-arm64`, a runtime that `PowerPrompt` doesn't ship.

Outside VS Code, the [Dev Containers CLI](https://github.com/devcontainers/cli)
starts the container and runs commands in it, once the Docker engine is running:

```pwsh
devcontainer up --workspace-folder .
devcontainer exec --workspace-folder . pwsh -NoProfile -File ./scripts/test.ps1 -Build
```

The image installs the SDK and PowerShell when it is built. After an SDK bump, run
**Dev Containers: Rebuild Container**, and to pick up a newer PowerShell release,
**Dev Containers: Rebuild Container Without Cache**. The `Dev Container` workflow
builds the container and runs both test suites inside it whenever a file the
container depends on changes.
