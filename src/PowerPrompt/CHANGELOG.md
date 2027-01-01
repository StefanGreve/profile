# Changelog

## Version 1.1.0 (Unreleased)

### Added

- `--battery` supports Linux. It reads the batteries from `/sys/class/power_supply`, shows several batteries as one
  charge weighted by their capacity, and skips the batteries of peripherals such as a wireless mouse.

## Version 1.0.0 (15 Dec 2026)

Initial release. PowerPrompt replaces the `prompt` function of `profile.ps1` with a native executable.

### Added

- `powerprompt` is a .NET tool, installed with `dotnet tool install --global PowerPrompt`. It ships as a Native AOT
  executable for `win-x64`, `osx-arm64` and `linux-x64` that runs without a .NET runtime. Installing it requires the
  .NET 10 SDK or later.
- `powerprompt` renders the prompt of `profile.ps1`: user, host and directory, the `>` or `#` marker per nested level
  (`--nested`), the duration of the last command (`--duration-ms`), the Git branch or tag with the optional
  `user.name` (`--git-user`), the time (`--timestamp`), the battery charge on battery power or while charging
  (`--battery`) and the active Python virtual environment, shown as ` (<name>)` after the Git segment.
- The Git state is read from the repository files, so a render starts no `git` process. Loose and packed refs,
  worktrees, submodules and annotated tags in loose objects or packs are supported. The `main`/`master` fallback
  applies when `origin/HEAD` is missing, and several tags on `HEAD` show the lowest in version order. The Git
  segment needs a fully qualified path, so a PowerShell provider path such as `HKLM:\SOFTWARE` shows none.
  `--repository` takes the file system path for the Git lookup, so `--path` can keep the location as the shell
  shows it, such as `Repo:\` on a PowerShell drive.
- `NO_COLOR` with a non-empty value and `TERM=dumb` turn off the color sequences.
- The `prompt` function of `profile.ps1` starts the tool through `System.Diagnostics.Process`, so it leaves
  `$LASTEXITCODE` untouched.
