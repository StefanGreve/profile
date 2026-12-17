# PowerShell Profile

[![Unit Test](https://github.com/StefanGreve/profile/actions/workflows/unit-tests.yml/badge.svg)](https://github.com/StefanGreve/profile/actions/workflows/unit-tests.yml)
[![PowerPrompt](https://github.com/StefanGreve/profile/actions/workflows/powerprompt.yml/badge.svg)](https://github.com/StefanGreve/profile/actions/workflows/powerprompt.yml)
[![PowerTools](https://github.com/StefanGreve/profile/actions/workflows/powertools.yml/badge.svg)](https://github.com/StefanGreve/profile/actions/workflows/powertools.yml)
[![Documentation](https://github.com/StefanGreve/profile/actions/workflows/docs.yml/badge.svg)](https://github.com/StefanGreve/profile/actions/workflows/docs.yml)
![PowerShell Gallery Version](https://img.shields.io/powershellgallery/v/powertools?label=PSGallery%20Version)
![PowerShell Version](https://img.shields.io/badge/PowerShell_Version-7.4-blue)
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
