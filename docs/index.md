---
title: PowerShell Profile
date: 2026-12-17
description: A PowerShell profile with the PowerTools module and PowerPrompt, the tool that renders its prompt.
---

# PowerShell Profile

This project holds three parts that work together:

- **`profile.ps1`**, the PowerShell profile itself. It applies the settings of `profile.config.json`, registers tab
  completions and hands the prompt to PowerPrompt.
- **`PowerTools`**, a PowerShell module with cmdlets for everyday tasks, such as `Get-FileSize`, `Set-PowerState`
  and `Start-Timer`.
- **`PowerPrompt`**, a Native AOT .NET tool that renders the command prompt.

The three ship independently. The installer downloads `profile.ps1` straight from the `master` branch of this
repository, so running it again brings the profile up to date. `PowerTools` and `PowerPrompt` follow their own
versioned releases on the
[PowerShell Gallery](https://www.powershellgallery.com/packages/PowerTools) and on
[nuget.org](https://www.nuget.org/packages/PowerPrompt). All of them need PowerShell 7.4 or later.

## Install

Run this in PowerShell, on Windows in an elevated session:

```powershell
irm "https://raw.githubusercontent.com/StefanGreve/profile/master/scripts/install.ps1" | iex
```

[Set up the profile](setup.md) lists the requirements and what the installer changes.

## Where to go next

- [Set up the profile](setup.md): requirements, the installer step by step, and PowerPrompt on its own.
- [Configuration](configuration.md): every setting of `profile.config.json`.
- [Platform support](platform-support.md): which `PowerTools` cmdlets run on Windows, macOS and Linux.
- [Development](development.md): building, testing and releasing the module and the tool.
