# PowerShell Profile

[![Unit Test](https://github.com/StefanGreve/profile/actions/workflows/unit-tests.yml/badge.svg)](https://github.com/StefanGreve/profile/actions/workflows/unit-tests.yml)
[![PowerPrompt](https://github.com/StefanGreve/profile/actions/workflows/powerprompt.yml/badge.svg)](https://github.com/StefanGreve/profile/actions/workflows/powerprompt.yml)
[![PowerTools](https://github.com/StefanGreve/profile/actions/workflows/powertools.yml/badge.svg)](https://github.com/StefanGreve/profile/actions/workflows/powertools.yml)
[![Documentation](https://github.com/StefanGreve/profile/actions/workflows/docs.yml/badge.svg)](https://github.com/StefanGreve/profile/actions/workflows/docs.yml)
[![Dev Container](https://github.com/StefanGreve/profile/actions/workflows/devcontainer.yml/badge.svg)](https://github.com/StefanGreve/profile/actions/workflows/devcontainer.yml)
[![PowerTools Version](https://img.shields.io/powershellgallery/v/powertools?label=PowerTools)](https://www.powershellgallery.com/packages/PowerTools)
[![PowerPrompt Version](https://img.shields.io/nuget/v/PowerPrompt?label=PowerPrompt)](https://www.nuget.org/packages/PowerPrompt)
![PowerShell Version](https://img.shields.io/badge/PowerShell_Version-7.4-blue)
![.NET Version](https://img.shields.io/badge/.NET_Version-10.0-512BD4)
![Platform](https://img.shields.io/badge/Platform-macOS%20%7C%20Linux%20%7C%20Windows-lightgrey)
![GitHub License](https://img.shields.io/github/license/stefangreve/profile)

The project contains the source code of my PowerShell profile, the `PowerTools`
module, and `PowerPrompt`, the .NET tool that renders the profile's prompt. You
need version 7.4 or higher to use this project.

## Install

Run this in PowerShell on Windows, macOS or Linux. On Windows, use an elevated
session:

```powershell
irm "https://raw.githubusercontent.com/StefanGreve/profile/master/scripts/install.ps1" | iex
```

For the requirements, the settings and everything else, see the
[documentation](https://stefangreve.github.io/profile/).
