---
title: Set up the profile
date: 2026-12-17
description: Install the profile, PowerTools and PowerPrompt with one command, and what the installer changes.
---

# Set up the profile

[TOC]

## Requirements

- PowerShell 7.4 or later.
- `git` on your `PATH`.
- The .NET 10 SDK or later, which installs PowerPrompt as a .NET tool.
- On Windows, an elevated session, since creating the symbolic link of the profile needs administrator rights.
- For an `AllUsers` profile, write access to PowerShell's installation directory, which on macOS and Linux means
  running PowerShell with `sudo`.

The installer checks for `git` and the SDK first and stops before changing anything when either is missing.

## Allow scripts to run on Windows

Windows client computers default to the `Restricted` execution policy, which runs no script files, the profile and
the module included. Set your policy to `Unrestricted` before you install:

```powershell
Set-ExecutionPolicy -Scope CurrentUser -ExecutionPolicy Unrestricted
```

On macOS and Linux, `Unrestricted` is already the default and can't be changed, as
[About Execution Policies](https://learn.microsoft.com/en-us/powershell/module/microsoft.powershell.core/about/about_execution_policies?view=powershell-7.4#long-description)
describes.

## Run the installer

```powershell
irm "https://raw.githubusercontent.com/StefanGreve/profile/master/scripts/install.ps1" | iex
```

In an interactive session, the installer first asks which `$PROFILE` to link, with `CurrentUserAllHosts` as the
default. It then works through four steps:

1. **Download.** It downloads `profile.ps1` from the `master` branch into a `profile` folder below the current
   directory.
2. **Link.** It links the selected `$PROFILE` to the downloaded file. Unless a `profile.config.json` already sits next
   to that link, it downloads the default one there.
3. **Module.** It installs `PowerTools` from the PowerShell Gallery, for all users when the selected profile is one of
   the `AllUsers` profiles, and for the current user otherwise.
4. **Prompt.** It installs or updates PowerPrompt as a global .NET tool, which is always installed for the current
   user.

Restart PowerShell, or run `. $PROFILE` to load the profile in the current session.

## Update the profile

Run the installer again. It downloads the current `profile.ps1`, replaces the link, updates `PowerTools` and
PowerPrompt, and keeps your `profile.config.json`. A profile that the installer did not link itself is backed up, and
the installer asks before replacing it.

## Choose where the profile goes

The one-liner can't pass parameters, so download the script first to set them:

```powershell
irm "https://raw.githubusercontent.com/StefanGreve/profile/master/scripts/install.ps1" -OutFile install.ps1
./install.ps1 -InstallDirectory ~/repos -ProfileKind CurrentUserCurrentHost
```

| Parameter           | Default               | Effect                                                                   |
| ------------------- | --------------------- | ------------------------------------------------------------------------ |
| `-InstallDirectory` | The current directory | Downloads `profile.ps1` into a `profile` folder below this directory    |
| `-ProfileKind`      | `CurrentUserAllHosts` | The member of `$PROFILE` to link. Passing it skips the question          |
| `-Force`            | Off                   | Replaces an existing profile without asking                              |

`-ProfileKind` accepts `AllUsersAllHosts`, `AllUsersCurrentHost`, `CurrentUserAllHosts` and `CurrentUserCurrentHost`.

## Install PowerPrompt on its own

> [!IMPORTANT]
> `profile.ps1` requires PowerPrompt. Without it, the profile prints a warning on startup and PowerShell shows its
> default prompt. PowerPrompt ships for Windows (x64), macOS (Apple silicon) and Linux (x64), so on any other platform
> the profile keeps the default prompt.

To install or update it without the installer, run this outside of a clone of this repository, whose `nuget.config`
resolves PowerPrompt from local builds only:

```powershell
dotnet tool update --global PowerPrompt
```

The profile finds PowerPrompt on your `PATH`, so the folder of global .NET tools, `~/.dotnet/tools`, has to be on it.
