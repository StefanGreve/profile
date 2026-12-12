#Requires -Version 7.4

using namespace System.IO
using namespace System.Runtime.InteropServices

[CmdletBinding()]
param(
    [string] $Version = "0.0.0-dev.$([DateTime]::UtcNow.ToString("yyyyMMddHHmmss"))"
)

begin {
    $PackageId = "PowerPrompt"
    $ProjectRoot = Split-Path -Path $PSScriptRoot -Parent
    $ProjectPath = [Path]::Join($ProjectRoot, "src", $PackageId, "${PackageId}.csproj")
    $PackageDirectory = [Path]::Join($ProjectRoot, "artifacts", "nupkg")
    $RuntimeIdentifier = [RuntimeInformation]::RuntimeIdentifier

    Push-Location $ProjectRoot
}
process {
    Get-ChildItem -Path $PackageDirectory -Filter "${PackageId}*.nupkg" -ErrorAction SilentlyContinue
        | Remove-Item

    dotnet pack $ProjectPath --configuration Release -p:Version=$Version

    if ($LASTEXITCODE -ne 0) {
        Write-Error "Failed to pack the pointer package of ${PackageId} ${Version}." -Category InvalidResult -ErrorAction Stop
    }

    dotnet pack $ProjectPath --configuration Release --runtime $RuntimeIdentifier -p:Version=$Version

    if ($LASTEXITCODE -ne 0) {
        Write-Error "Failed to pack the ${RuntimeIdentifier} package of ${PackageId} ${Version}." -Category InvalidResult -ErrorAction Stop
    }

    dotnet tool uninstall --global $PackageId *> $null
    dotnet tool install --global $PackageId --version $Version

    if ($LASTEXITCODE -ne 0) {
        Write-Error "Failed to install ${PackageId} ${Version}." -Category InvalidResult -ErrorAction Stop
    }
}
clean {
    Pop-Location
}
