---
title: Platform support
date: 2026-12-17
description: Which PowerTools cmdlets run on Windows, macOS and Linux.
---

# Platform support

The profile itself, `profile.ps1`, runs on Windows, macOS and Linux. The `PowerTools` module targets Windows first,
but most cmdlets run on every platform. A cmdlet that a platform doesn't support throws a `NotImplemented` error
there, so it never fails silently.

| Cmdlet                       | Windows | macOS | Linux |
| ---------------------------- | :-----: | :---: | :---: |
| `Get-Battery`                | ✅      | ✅    | ❌    |
| `Get-Definition`             | ✅      | ✅    | ✅    |
| `Get-EnvironmentVariable`    | ✅      | ⚠️    | ⚠️    |
| `Get-FileCount`              | ✅      | ✅    | ✅    |
| `Get-FileSize`               | ✅      | ✅    | ✅    |
| `Get-MaxPathLength`          | ✅      | ✅    | ✅    |
| `Get-RandomPassword`         | ✅      | ✅    | ✅    |
| `Get-Salt`                   | ✅      | ✅    | ✅    |
| `Get-StringHash`             | ✅      | ✅    | ✅    |
| `Install-Certificate`        | ✅      | ❌    | ❌    |
| `Install-Font`               | ✅      | ✅    | ❌    |
| `Invoke-TextToSpeech`        | ✅      | ✅    | ❌    |
| `Invoke-XKCD`                | ✅      | ✅    | ✅    |
| `Remove-EnvironmentVariable` | ✅      | ⚠️    | ⚠️    |
| `Set-EnvironmentVariable`    | ✅      | ⚠️    | ⚠️    |
| `Set-MonitorBrightness`      | ✅      | ✅    | ❌    |
| `Set-PowerState`             | ✅      | ✅    | ✅    |
| `Set-SystemTheme`            | ✅      | ✅    | ❌    |
| `Start-Timer`                | ✅      | ✅    | ✅    |
| `Stop-LocalServer`           | ✅      | ✅    | ✅    |
| `Test-Elevation`             | ✅      | ✅    | ✅    |

> [!WARNING]
> A cmdlet marked ⚠️ runs on that platform with reduced functionality. On macOS and Linux, .NET supports only the
> `Process` scope for environment variables, so `Get-EnvironmentVariable`, `Set-EnvironmentVariable` and
> `Remove-EnvironmentVariable` print a warning and do nothing when you pass `-Scope User` or `-Scope Machine` there.
