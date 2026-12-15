# PowerShell Profile

[![Unit Test](https://github.com/StefanGreve/profile/actions/workflows/unit-tests.yml/badge.svg)](https://github.com/StefanGreve/profile/actions/workflows/unit-tests.yml)
[![PowerPrompt](https://github.com/StefanGreve/profile/actions/workflows/powerprompt.yml/badge.svg)](https://github.com/StefanGreve/profile/actions/workflows/powerprompt.yml)
[![PowerTools](https://github.com/StefanGreve/profile/actions/workflows/powertools.yml/badge.svg)](https://github.com/StefanGreve/profile/actions/workflows/powertools.yml)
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

Run [`install.ps1`](./scripts/install.ps1) as _administrator_ to download `profile.ps1`,
symlink it to your selected `$PROFILE`, install the `PowerTools` module (which
provides the remaining scripts), and install or update
[`PowerPrompt`](./src/PowerPrompt), the Native AOT .NET tool that renders the
command prompt. The installer requires the .NET 10 SDK or later:

```powershell
irm "https://raw.githubusercontent.com/StefanGreve/profile/master/scripts/install.ps1" | iex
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

The `Makefile` drives development and needs GNU make 3.81 or later. macOS and the
dev container ship it, and on Windows `winget install GnuWin32.Make` installs it.
`make` alone lists the commands. `build`, `test` and `install` take the component
as a second word, `powerprompt` or `powertools`, and work on both without one:

```pwsh
make setup                # restores tools and packages, installs the Git hooks, enables signing
make test                 # builds and tests both components
make test powertools      # builds the PowerTools manifest and runs its Pester tests
make install powerprompt  # replaces the installed PowerPrompt with a build of this tree
```

`make setup` restores the local .NET tools and installs the
[Husky Git](https://alirezanet.github.io/Husky.Net/)
hooks. It also turns on commit and tag signing for this clone, so a GPG key must be
set up first.

`make test powerprompt categories=integration,regression` runs only the tests of
the named categories. `make lint` verifies the C# formatting and fails on any
PSScriptAnalyzer warning in `src/PowerTools`.

`make install powertools` builds the module as version `9999.0.0` and copies it into
the module folder of the current user. PowerShell loads the highest installed
version, so the local build replaces the release from the PowerShell Gallery in
every new session, until `make clean` removes it again.

`make install powerprompt` packs a `0.0.0-dev.<timestamp>` version into
`artifacts/nupkg` and replaces the installed tool with it. To return to the latest
release, run `dotnet tool update --global PowerPrompt` outside this repository: its
`nuget.config` resolves `PowerPrompt` packages from `artifacts/nupkg` only.

See also
[`Types.ps1xml` and `Format.ps1xml` files](https://code.visualstudio.com/docs/languages/powershell#_typesps1xml-and-formatps1xml-files)
for editing `ps1xml` files.

New releases of `PowerTools` are published to the PowerShell Gallery by the
`PowerTools` GitHub Actions workflow, which takes the version number as an
input.

New releases of `PowerPrompt` are published to nuget.org by the `PowerPrompt`
GitHub Actions workflow when it runs with a version number as input. It builds
the package of each runtime on its own operating system, then pushes the three
runtime packages and, last, the package that points to them.

For work on Linux, `.devcontainer/` describes an Ubuntu 24.04 container with the
SDK that `global.json` pins, `clang` for Native AOT, and the latest stable
PowerShell. Open the repository in it through the Dev Containers extension or
GitHub Codespaces. Creating the container runs `make setup`, so the Git hooks are in
place before the first commit. The `bin` and `obj` folders of both .NET projects
live in Docker volumes, so a Linux build in the container never mixes its output
with a Windows build on the host. The container matches the host's processor, so
on Apple silicon it builds `linux-arm64`, a runtime that `PowerPrompt` doesn't ship.

Outside VS Code, the [Dev Containers CLI](https://github.com/devcontainers/cli)
starts the container and runs commands in it, once the Docker engine is running:

```pwsh
devcontainer up --workspace-folder .
devcontainer exec --workspace-folder . make test
```

The image installs the SDK and PowerShell when it is built. After an SDK bump, run
**Dev Containers: Rebuild Container**, and to pick up a newer PowerShell release,
**Dev Containers: Rebuild Container Without Cache**. The `Dev Container` workflow
builds the container and runs both test suites inside it whenever a file the
container depends on changes.
