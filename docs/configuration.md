---
title: Configuration
date: 2026-12-17
description: Every setting of profile.config.json, its type and its default.
---

# Configuration

[TOC]

The profile reads its settings from `profile.config.json`, which sits next to the `$PROFILE` file that the installer
links, not next to the downloaded `profile.ps1`. For the default `CurrentUserAllHosts` profile, that is
`~/Documents/PowerShell/profile.config.json` on Windows and `~/.config/powershell/profile.config.json` on macOS and
Linux. The installer downloads a default copy there on the first run and keeps yours on every later one. Edit it to
customize the profile, then start a new session.

The default copy looks like this:

```json
{
    "$schema": "https://raw.githubusercontent.com/StefanGreve/profile/master/profile.config.schema.json",
    "DefaultCulture": "en-US",
    "DefaultEncoding": "utf8",
    "DotSourceDirectory": "~/Documents/Scripts",
    "EnableClassicProgressbar": true,
    "Modules": [],
    "Prompt": {
        "EnableBatteryStatus": false,
        "EnableGitUserName": true,
        "EnableTimestamp": false
    },
    "RegisterNativeCompletions": [
        "winget"
    ]
}
```

## Settings

[`profile.config.schema.json`](https://github.com/StefanGreve/profile/blob/master/profile.config.schema.json)
defines these keys. The "When missing" column gives the value a key takes when you leave it out, which can differ
from the default copy above:

| Key                         | Type    | When missing | Effect                                                                                   |
| --------------------------- | ------- | ------------ | ---------------------------------------------------------------------------------------- |
| `DefaultCulture`            | string  | `en-US`  | Culture of the session, set through `[CultureInfo]::CurrentCulture`. An empty string selects the invariant culture. |
| `DefaultEncoding`           | string  | `utf8`   | Default `-Encoding` of cmdlets, set through `$PSDefaultParameterValues`. Accepts the [encodings](https://learn.microsoft.com/powershell/module/microsoft.powershell.core/about/about_character_encoding) of PowerShell 7.1 and later. |
| `DotSourceDirectory`        | string  | none     | Directory whose `*.ps1` scripts are dot-sourced on launch. A missing directory raises a warning. |
| `EnableClassicProgressbar`  | boolean | `false`  | Shows the classic progress bar, cyan with yellow text, in place of the default minimal view. |
| `Modules`                   | array   | `[]`     | Modules to import on launch. A module that isn't installed raises a warning.                 |
| `RegisterNativeCompletions` | array   | none     | Command-line tools to register tab completion for, each only when it is installed. Accepts `bat`, `delta`, `deno`, `dotnet`, `dotnet-suggest`, `gh`, `op`, `pip`, `rustup`, `uv` and `winget`. |
| `Prompt.EnableBatteryStatus`| boolean | `false`  | Shows the remaining battery charge while running on battery power or charging.               |
| `Prompt.EnableGitUserName`  | boolean | `false`  | Shows the active Git user name next to the branch name.                                      |
| `Prompt.EnableTimestamp`    | boolean | `false`  | Shows the wall-clock time (`HH:mm:ss`) next to the elapsed execution time.                   |

## Modules load on first use

PowerShell [imports an installed module automatically](https://learn.microsoft.com/powershell/module/microsoft.powershell.core/about/about_modules#module-autoloading)
the first time one of its commands runs, so `Modules` only needs the modules that must be loaded at launch.
`PowerTools` is not listed by default, which keeps its import time out of every launch. Until its first use, its
`[Battery]` and `[XKCD]` type accelerators are missing, and the first tab completion of one of its parameters loads
the module without suggesting anything. The installer keeps an existing `profile.config.json`, so remove `PowerTools`
there by hand if an older copy lists it.

## Tab completion is cached

The profile caches each completion script in the temporary directory as `<tool>-completion.*.ps1`, so a tool's
generator only runs on the first launch and whenever the tool's executable changes. Later launches dot-source the
cached script, which removes the cost of running the generator but not the cost of parsing its output. The scripts of
`uv` and `deno` are several hundred kilobytes each and still add measurable time to every launch. Deleting the cached
files makes the next launch generate them again.

To complete `dotnet` and other tools built on System.CommandLine, install `dotnet-suggest`, then add `dotnet` and
`dotnet-suggest` to `RegisterNativeCompletions`. The .NET SDK that [setup](setup.md#requirements) requires already
provides the completions of `dotnet` itself:

```powershell
dotnet tool install --global "dotnet-suggest"
```

## Validate the file in VS Code

The default copy references the schema for validation and completion in your editor. Visual Studio Code downloads
remote schemas only from trusted domains, so add this to your user or workspace `settings.json`:

```json
"json.schemaDownload.trustedDomains": {
    "https://raw.githubusercontent.com/": true
}
```
