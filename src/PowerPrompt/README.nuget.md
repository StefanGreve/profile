# PowerPrompt

PowerPrompt renders the PowerShell prompt of [profile.ps1](https://github.com/StefanGreve/profile): user, host,
directory, the duration of the last command, the Git branch or tag, and optionally the time, the battery charge
and the active Python virtual environment. It reads the Git state from the repository files and starts no `git`
process, so a render costs one native process.

## Install

```sh
dotnet tool install --global PowerPrompt
```

Installing requires the .NET 10 SDK or later. The tool itself is compiled to a native executable for Windows
(x64), macOS (arm64) and Linux (x64), so it runs without a .NET runtime.

## Usage

`profile.ps1` calls the tool from its `prompt` function. To call it from your own profile:

```powershell
powerprompt --path $PWD.Path --repository $PWD.ProviderPath --nested $NestedPromptLevel [--duration-ms <ms>] [--git-user] [--timestamp] [--battery]
```

`--path` sets the name the prompt shows, `--repository` the directory whose Git state it shows. Leave out
`--repository` outside the file system provider, such as in `HKLM:\`, where `ProviderPath` is no file system path.

The output contains ANSI color sequences, unless `NO_COLOR` is set to a non-empty value or `TERM` is `dumb`. The
source code and the changelog live on [GitHub](https://github.com/StefanGreve/profile).
