---
title: Development
date: 2026-12-17
description: Build, test and release PowerTools and PowerPrompt, locally or in the dev container.
---

# Development

[TOC]

## Make targets

The `Makefile` drives development and needs GNU make 3.81 or later. macOS and the dev container ship it, and on
Windows `winget install GnuWin32.Make` installs it. `make` alone lists the commands. `build`, `test`, `install` and
`uninstall` take the component as a second word, `powerprompt` or `powertools`, and work on both without one:

```powershell
make setup                # restores tools and packages, installs the Git hooks, enables signing
make test                 # builds and tests both components
make test powertools      # builds the PowerTools manifest and runs its Pester tests
make install powerprompt  # replaces the installed PowerPrompt with a build of this tree
```

`make setup` restores the local .NET tools and installs the [Husky.Net](https://alirezanet.github.io/Husky.Net/) Git
hooks. It also turns on commit and tag signing for this clone, so a GPG key must be set up first.

`make test powerprompt categories=integration,regression` runs only the tests of the named categories. `make lint`
verifies the C# formatting and fails on any PSScriptAnalyzer warning in `src/PowerTools`.

When you edit the `ps1xml` files of the module, see
[`Types.ps1xml` and `Format.ps1xml` files](https://code.visualstudio.com/docs/languages/powershell#_typesps1xml-and-formatps1xml-files).

## Try a local build

`make install powertools` builds the module as version `9999.0.0` and copies it into the module folder of the current
user. PowerShell loads the highest installed version, so the local build replaces the release from the PowerShell
Gallery in every new session, until `make uninstall powertools` or `make clean` removes it again.

`make install powerprompt` packs a `0.0.0-dev.<timestamp>` version into `artifacts/nupkg` and replaces the installed
tool with it. `make uninstall powerprompt` removes the global tool, whichever version is installed. To return to the
latest release, run `dotnet tool update --global PowerPrompt` outside this repository, since its `nuget.config`
resolves `PowerPrompt` packages from `artifacts/nupkg` only.

## Releases

New releases of `PowerTools` are published to the PowerShell Gallery by the `PowerTools` GitHub Actions workflow,
which takes the version number as an input.

New releases of `PowerPrompt` are published to nuget.org by the `PowerPrompt` workflow when it runs with a version
number as input. It builds the package of each runtime on its own operating system, then pushes the three runtime
packages and, last, the package that points to them.

## Dev container

For work on Linux, `.devcontainer/` describes an Ubuntu 24.04 container with the SDK that `global.json` pins, `clang`
for Native AOT, and the latest stable PowerShell. Open the repository in it through the Dev Containers extension or
GitHub Codespaces. Creating the container runs `make setup`, so the Git hooks are in place before the first commit.

The `bin` and `obj` folders of both .NET projects live in Docker volumes, so a Linux build in the container never mixes
its output with a Windows build on the host. The container matches the host's processor, so on Apple silicon it
builds `linux-arm64`, a runtime that `PowerPrompt` doesn't ship.

Outside VS Code, the [Dev Containers CLI](https://github.com/devcontainers/cli) starts the container and runs commands
in it, once the Docker engine is running:

```powershell
devcontainer up --workspace-folder .
devcontainer exec --workspace-folder . make test
```

The image installs the SDK and PowerShell when it is built. After an SDK bump, run **Dev Containers: Rebuild
Container**, and to pick up a newer PowerShell release, **Dev Containers: Rebuild Container Without Cache**. The
`Dev Container` workflow builds the container and runs both test suites inside it whenever a file the container
depends on changes.
