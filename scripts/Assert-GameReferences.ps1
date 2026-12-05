[CmdletBinding()]
param(
    # Every reference path the compiler receives (@(ReferencePathWithRefAssemblies)), joined with '|'.
    [Parameter(Mandatory = $true)][string] $CompilerInputs,
    # Where to record the verified game compiler inputs for the build receipt.
    [Parameter(Mandatory = $true)][string] $Record
)

# Called by the product and harness projects immediately before CoreCompile (Build.ps1 and direct builds alike). Every
# compiler input named in references\game-identity.json must have the qualified SHA-256, and Assembly-CSharp.dll must be
# among them, whatever directory or property override resolved it. The verified inputs are recorded for the receipt.
. (Join-Path $PSScriptRoot 'Common.ps1')
try {
    $definition = Get-GameIdentityDefinition
    $inputs = @($CompilerInputs.Split('|') | Where-Object { $_ })
    $verified = @()
    foreach ($assembly in @($definition.assemblies)) {
        $matches = @($inputs | Where-Object { Test-OrdinalEqual ([IO.Path]::GetFileName($_)) ([string]$assembly.file) })
        if ($matches.Count -gt 1) { throw "More than one compiler input named $($assembly.file): $($matches -join ', ')" }
        if ($matches.Count -eq 0) { continue }
        $hash = Get-Sha256 $matches[0]
        if (-not (Test-OrdinalEqual $hash ([string]$assembly.sha256))) {
            throw "The compiler input $($matches[0]) has SHA-256 $hash; the qualified game reference is $($assembly.sha256)."
        }
        $verified += [ordered]@{ file = [string]$assembly.file; path = $matches[0]; sha256 = $hash }
        Write-Host "Game compiler input: $($matches[0]) $hash"
    }
    if (-not @($verified | Where-Object { $_.file -eq 'Assembly-CSharp.dll' })) { throw 'Assembly-CSharp.dll is not among the compiler inputs.' }
    Write-JsonFile $Record ([ordered]@{ game = $definition.game; inputs = @($verified) })
}
catch {
    [Console]::Error.WriteLine('error KMFGAME: ' + $_.Exception.Message)
    exit 1
}
