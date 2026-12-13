# Changelog

## Version 1.0.0 (Unreleased)

### Added

- `powerprompt` renders the prompt of `profile.ps1` as a Native AOT tool for `win-x64`, `osx-arm64` and
  `linux-x64`: user, host and directory, the `>` or `#` marker per nested level, the duration of the last command
  (`--duration-ms`), the Git branch or tag with the optional `user.name` (`--git-user`), the time
  (`--timestamp`), the battery charge while on battery power (`--battery`) and the active Python virtual
  environment.
- The Git state is read from the repository files, so a render starts no `git` process. Loose and packed refs,
  worktrees, submodules and annotated tags in loose objects or packs are supported.
- `NO_COLOR` with a non-empty value and `TERM=dumb` turn off the color sequences.

### Fixed

Compared to the `prompt` function of `profile.ps1` before PowerPrompt:

- The `main`/`master` fallback applies when `origin/HEAD` is missing.
- Several tags on `HEAD` show the lowest in version order instead of `System.Object[]`.
- The prompt leaves `$LASTEXITCODE` untouched.
- The virtual environment renders as ` (<name>)` after the Git segment instead of directly after it.
