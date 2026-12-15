#Requires -Version 7.4

using namespace System
using namespace System.Diagnostics
using namespace System.IO
using namespace System.Management.Automation
using namespace System.Text

using namespace Microsoft.PowerShell

# pwsh reads no zsh startup file, so a session launched outside a shell only has launchd's minimal PATH
if ($IsMacOS -and ($env:PATH -split ":") -notcontains "/opt/homebrew/bin") {
    $env:PATH = & /bin/zsh -lc 'printf %s $PATH'
}

# gpg-agent draws the pinentry dialog on this terminal; without it a terminal pinentry fails with
# "Inappropriate ioctl for device". Guarded because the profile also runs without a terminal attached.
if (($IsMacOS -or $IsLinux) -and ![Console]::IsInputRedirected) {
    $env:GPG_TTY = tty
}

# profile.config.json lives next to the profile link itself
$ProfileConfigPath = [Path]::Join([Path]::GetDirectoryName($PSCommandPath), "profile.config.json")
$ProfileConfigFile = if (Test-Path $ProfileConfigPath) {
    Get-Content -Path $ProfileConfigPath -Raw | ConvertFrom-Json
} else {
    [PSCustomObject]@{
        DefaultCulture = "en-US"
        DefaultEncoding = "utf8"
    }
}

[CultureInfo]::CurrentCulture = [CultureInfo]::CreateSpecificCulture($ProfileConfigFile.DefaultCulture)
$PSDefaultParameterValues["*:Encoding"] = $ProfileConfigFile.DefaultEncoding
$ErrorView = "ConciseView"

if ($ProfileConfigFile.EnableClassicProgressbar -eq $true) {
    $PSStyle.Progress.View = "Classic"
    $Host.PrivateData.ProgressBackgroundColor = "Cyan"
    $Host.PrivateData.ProgressForegroundColor = "Yellow"
}

$global:IsAdmin = [Environment]::IsPrivilegedProcess

if ($IsWindows) {
    $global:Natural = { [Regex]::Replace($_.Name, "\d+", { $Args[0].Value.PadLeft(20) }) }
}

foreach ($Module in $ProfileConfigFile.Modules) {
    if (Get-Module -Name $Module -ListAvailable) {
        Import-Module -Name $Module
    } else {
        Write-Warning "The configured module `"$Module`" is not installed; skipping import."
    }
}

if (![string]::IsNullOrWhiteSpace($ProfileConfigFile.DotSourceDirectory)) {
    $DotSourceDirectory = [Environment]::ExpandEnvironmentVariables($ProfileConfigFile.DotSourceDirectory)

    if (!(Test-Path $DotSourceDirectory)) {
        Write-Warning "DotSourceDirectory `"$($DotSourceDirectory)`" does not exist; no scripts were dot-sourced."
    } else {
        Get-ChildItem -Path $DotSourceDirectory -Filter "*.ps1"
            | ForEach-Object { . $_.FullName }
    }
}

# Required by Python for custom virtual environment status indicator in prompt function
$env:VIRTUAL_ENV_DISABLE_PROMPT = 1

#region Aliases

Set-Alias -Name ^ -Value Select-Object

if ($IsWindows) {
    Set-Alias -Name man -Value Get-Help -Option AllScope
    Set-Alias -Name touch -Value New-Item
    Set-Alias -Name activate -Value ".\venv\Scripts\Activate.ps1"
    Set-Alias -Name np -Value notepad.exe
    Set-Alias -Name exp -Value explorer.exe
}

#endregion

#region PSReadLine Configuration

Set-PSReadLineOption -PredictionSource HistoryAndPlugin `
    -PredictionViewStyle ListView `
    -HistoryNoDuplicates `
    -HistorySearchCursorMovesToEnd `
    -ShowToolTips `
    -EditMode Windows `
    -BellStyle None

Set-PSReadLineKeyHandler -Key Tab -Function Complete
Set-PSReadLineKeyHandler -Key UpArrow -Function HistorySearchBackward
Set-PSReadLineKeyHandler -Key DownArrow -Function HistorySearchForward
Set-PSReadLineKeyHandler -Key Ctrl+u -Function RevertLine

Set-PSReadLineKeyHandler -Key Ctrl+s -BriefDescription SaveInHistory -LongDescription "Save current line in history without execution" -ScriptBlock {
    param($Key, $Arg)

    $Line = $null
    $Cursor = $null

    [PSConsoleReadLine]::GetBufferState([ref]$Line, [ref]$Cursor)
    [PSConsoleReadLine]::AddToHistory($Line)
    [PSConsoleReadLine]::RevertLine()
}

Set-PSReadLineKeyHandler -Key "(", "[", "{" -BriefDescription InsertPairedBraces -LongDescription "Insert matching braces" -ScriptBlock {
    param($Key, $Arg)

    $CloseChar = switch ($Key.KeyChar) {
        <#case#> "(" { [char]")"; break }
        <#case#> "[" { [char]"]"; break }
        <#case#> "{" { [char]"}"; break }
    }

    $SelectionStart = $null
    $SelectionLength = $null
    [PSConsoleReadLine]::GetSelectionState([ref]$SelectionStart, [ref]$SelectionLength)

    $Line = $null
    $Cursor = $null
    [PSConsoleReadLine]::GetBufferState([ref]$Line, [ref]$Cursor)

    if ($SelectionStart -ne -1) {
        [PSConsoleReadLine]::Replace($SelectionStart, $SelectionLength, $Key.KeyChar + $Line.SubString($SelectionStart, $SelectionLength) + $CloseChar)
        [PSConsoleReadLine]::SetCursorPosition($SelectionStart + $SelectionLength + 2)
    }
    else {
        [PSConsoleReadLine]::Insert("$($Key.KeyChar)$CloseChar")
        [PSConsoleReadLine]::SetCursorPosition($Cursor + 1)
    }
}

Set-PSReadLineKeyHandler -Key ")", "]", "}" -BriefDescription SmartClosingBraces -LongDescription "Insert closing brace or skip" -ScriptBlock {
    param($Key, $Arg)

    $Line = $null
    $Cursor = $null
    [PSConsoleReadLine]::GetBufferState([ref]$Line, [ref]$Cursor)

    if ($Line[$Cursor] -and $Key.KeyChar) {
        [PSConsoleReadLine]::SetCursorPosition($Cursor + 1)
    }
    else {
        [PSConsoleReadLine]::Insert("$($Key.KeyChar)")
    }
}

#endregion

#region Tab Completions

$NativeCompletions = $ProfileConfigFile.RegisterNativeCompletions

function Resolve-CompletionCache {
    [OutputType([string])]
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)]
        [string] $Name,

        [Parameter(Mandatory)]
        [scriptblock] $Generator,

        [string[]] $WatchPath = @()
    )

    $Command = Get-Command $Name -ErrorAction SilentlyContinue

    if (!$Command) { return $null }

    $CacheKey = @($Command.Source) + $WatchPath
        | Where-Object { Test-Path $_ }
        | ForEach-Object { (Get-Item $_).LastWriteTimeUtc.Ticks }
        | Sort-Object -Descending
        | Select-Object -First 1

    $CacheFile = [Path]::Join([Path]::GetTempPath(), "$Name-completion.$CacheKey.ps1")

    if (!(Test-Path $CacheFile)) {
        Get-ChildItem -Path ([Path]::GetTempPath()) -Filter "$Name-completion.*.ps1"
            | Remove-Item -ErrorAction SilentlyContinue

        # Out-String would wrap the larger scripts at the console width and flatten dotnet-suggest's
        # list into one blob; an array keeps long lines intact and one tool name per line.
        $Completion = & $Generator

        if (!$Completion) {
            Write-Warning "Failed to generate shell completions for `"$Name`"; skipping."
            return $null
        }

        Set-Content -Path $CacheFile -Value $Completion -Encoding utf8
    }

    return $CacheFile
}

$CompletionGenerators = [ordered]@{
    dotnet = { dotnet completions script pwsh }           # ~176 KB
    gh     = { gh completion --shell powershell }         # ~11 KB
    bat    = { bat --completion ps1 }                     # ~18 KB
    uv     = { uv generate-shell-completion powershell }  # ~730 KB
    pip    = { pip completion --powershell }              # <1 KB, but a full Python startup
    op     = { op completion powershell }                 # ~10 KB
    delta  = { delta --generate-completion powershell }   # ~21 KB
    rustup = { rustup completions powershell }            # ~47 KB
    deno   = { deno completions powershell }              # ~625 KB
}

foreach ($Name in $CompletionGenerators.Keys) {
    if ($NativeCompletions -notcontains $Name) { continue }

    $CacheFile = Resolve-CompletionCache -Name $Name -Generator $CompletionGenerators[$Name]

    if ($CacheFile) {
        . $CacheFile
    }
}

# dotnet-suggest emits a tool list rather than a completion script, so the list is what gets cached.
if ($NativeCompletions -contains "dotnet-suggest") {
    if (Get-Command "dotnet-suggest" -ErrorAction SilentlyContinue) {
        $CacheFile = Resolve-CompletionCache -Name "dotnet-suggest" `
            -WatchPath @(
                [Path]::Join($HOME, ".dotnet", "tools")
                [Path]::Join($HOME, ".dotnet-suggest-registration.txt")
            ) `
            -Generator { dotnet-suggest list }

        $AvailableToCompleteArray = if ($CacheFile) {
            Get-Content -Path $CacheFile | Where-Object { ![string]::IsNullOrWhiteSpace($_) }
        }

        if ($AvailableToCompleteArray) {
            Register-ArgumentCompleter -Native -CommandName $AvailableToCompleteArray -ScriptBlock {
                param($WordToComplete, $CommandAst, $CursorPosition)

                $FullPath = (Get-Command $CommandAst.CommandElements[0]).Source
                $Arguments = $CommandAst.Extent.ToString().Replace('"', '\"')

                dotnet-suggest get -e $FullPath --position $CursorPosition -- "$Arguments" | ForEach-Object {
                    [CompletionResult]::new($_, $_, 'ParameterValue', $_)
                }
            }

            $env:DOTNET_SUGGEST_SCRIPT_VERSION = "1.0.2"
        }
    } else {
        "Unable to provide System.CommandLine tab completion support unless the [dotnet-suggest] tool is first installed."
        "See the following for tool installation: https://www.nuget.org/packages/dotnet-suggest"
    }
}

if (($NativeCompletions -contains "winget") -and (Get-Command "winget" -ErrorAction SilentlyContinue)) {
    # winget is a native C++ application, so it exposes its own completion
    # backend independent of what dotnet-suggest is built upon.
    Register-ArgumentCompleter -Native -CommandName winget -ScriptBlock {
        param($WordToComplete, $CommandAst, $CursorPosition)

        [Console]::InputEncoding = [Console]::OutputEncoding = $OutputEncoding = [System.Text.Utf8Encoding]::new()
        $Local:Word = $WordToComplete.Replace('"', '""')
        $Local:Ast = $CommandAst.ToString().Replace('"', '""')

        winget complete --word="$Local:Word" --commandline "$Local:Ast" --position $CursorPosition | ForEach-Object {
            [CompletionResult]::new($_, $_, 'ParameterValue', $_)
        }
    }
}

#endregion

#region Command Prompt

function Resolve-PowerPrompt {
    [OutputType([string])]
    [CmdletBinding()]
    param()

    $Command = Get-Command -Name "powerprompt" -CommandType Application -ErrorAction SilentlyContinue
        | Select-Object -First 1

    if (!$Command) { return $null }
    if ([Path]::GetExtension($Command.Source) -ne ".cmd") { return $Command.Source }

    $Match = [Regex]::Match([File]::ReadAllText($Command.Source), '"%~dp0(?<Path>[^"]+)"')

    if (!$Match.Success) {
        Write-Warning "Unrecognized shim `"$($Command.Source)`"; PowerPrompt runs through cmd.exe."
        return $Command.Source
    }

    return [Path]::GetFullPath([Path]::Join([Path]::GetDirectoryName($Command.Source), $Match.Groups["Path"].Value))
}

$PowerPromptPath = Resolve-PowerPrompt

if ($PowerPromptPath) {
    function prompt {
        $WindowTitle = $PWD.Path.Replace($HOME, "~", [StringComparison]::OrdinalIgnoreCase)

        if ($IsWindows) {
            $WindowTitle = $WindowTitle.Replace([Environment]::SystemDirectory, "#", [StringComparison]::OrdinalIgnoreCase)
        }

        $Host.UI.RawUI.WindowTitle = $WindowTitle

        $LastCommand = Get-History -Count 1
        $Duration = $LastCommand ? $LastCommand.EndExecutionTime - $LastCommand.StartExecutionTime : [TimeSpan]::Zero

        if (![File]::Exists($PowerPromptPath)) {
            $script:PowerPromptPath = Resolve-PowerPrompt

            if (!$PowerPromptPath) {
                return "PS> "
            }
        }

        $StartInfo = [ProcessStartInfo]::new($PowerPromptPath)
        $StartInfo.ArgumentList.Add("--path")
        $StartInfo.ArgumentList.Add($PWD.Path)

        if ($PWD.Provider.Name -eq "FileSystem") {
            $StartInfo.ArgumentList.Add("--repository")
            $StartInfo.ArgumentList.Add($PWD.ProviderPath)
        }

        $StartInfo.ArgumentList.Add("--nested")
        $StartInfo.ArgumentList.Add($NestedPromptLevel)
        $StartInfo.ArgumentList.Add("--duration-ms")
        $StartInfo.ArgumentList.Add([long][Math]::Floor($Duration.TotalMilliseconds))

        if ($ProfileConfigFile.Prompt.EnableGitUserName -eq $true) {
            $StartInfo.ArgumentList.Add("--git-user")
        }

        if ($ProfileConfigFile.Prompt.EnableTimestamp -eq $true) {
            $StartInfo.ArgumentList.Add("--timestamp")
        }

        if ($ProfileConfigFile.Prompt.EnableBatteryStatus -eq $true) {
            $StartInfo.ArgumentList.Add("--battery")
        }

        $StartInfo.RedirectStandardOutput = $true
        $StartInfo.StandardOutputEncoding = [UTF8Encoding]::new($false)

        $Process = [Process]::Start($StartInfo)

        try {
            $Text = $Process.StandardOutput.ReadToEnd()
            $Process.WaitForExit()
        } finally {
            $Process.Dispose()
        }

        return $Text ? $Text : "PS> "
    }
} else {
    Write-Warning "PowerPrompt is not installed; run `"dotnet tool install --global PowerPrompt`" for the prompt."
}

#endregion
