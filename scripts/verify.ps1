param(
    [string]$Configuration = 'Release',
    [switch]$SkipIntegration,
    [switch]$IncludeBroker,
    [switch]$AcceptMicrosoftEula
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path

# Reads the line coverage of one assembly from the report the coverage collector wrote under $results.
function Get-LineCoverage([string]$results, [string]$assembly) {
    # TRX also copies attachments under <machine>/In; read the collector output, once.
    $reports = @(Get-ChildItem -LiteralPath $results -Directory | ForEach-Object {
        Get-ChildItem -LiteralPath $_.FullName -File -Filter coverage.cobertura.xml
    })
    if ($reports.Count -ne 1) { throw "Expected exactly one fresh coverage report in $results." }
    [xml]$report = Get-Content -Raw -LiteralPath $reports[0].FullName
    $package = @($report.coverage.packages.package | Where-Object name -eq $assembly)
    if ($package.Count -ne 1) { throw "The whole $assembly assembly must be present in coverage." }
    $rate = [double]::Parse($package[0].'line-rate', [Globalization.CultureInfo]::InvariantCulture)
    return [Math]::Round(100 * $rate, 2)
}

Push-Location $root
try {
    # Every run writes into a folder of its own, so a report of an earlier run is never taken for a fresh one.
    $run = Join-Path $root ('evidence/run-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
    New-Item -ItemType Directory -Force -Path $run | Out-Null

    # This repository treats warnings as errors, so a NuGet advisory on any package stops the restore.
    dotnet restore Vairas.LearningTracking.slnx
    if ($LASTEXITCODE -ne 0) { throw 'Restore or NuGet audit failed.' }
    dotnet build Vairas.LearningTracking.slnx -c $Configuration --no-restore --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }

    dotnet tool restore
    if ($LASTEXITCODE -ne 0) { throw 'EF tool restore failed.' }
    dotnet ef migrations has-pending-model-changes --project Vairas.LearningTracking.Persistence --startup-project Vairas.LearningTracking.Persistence --configuration $Configuration --no-build
    if ($LASTEXITCODE -ne 0) { throw 'EF model and snapshot differ.' }

    # Unit tests need no Docker: Domain and Business have their own projects, the API project has a few of its own.
    dotnet test Vairas.LearningTracking.Domain.Tests -c $Configuration --no-build --no-restore --settings coverage.runsettings --collect:'XPlat Code Coverage' --logger 'trx;LogFileName=unit.trx' --results-directory (Join-Path $run 'domain')
    if ($LASTEXITCODE -ne 0) { throw 'Domain unit tests failed.' }
    dotnet test Vairas.LearningTracking.Business.Tests -c $Configuration --no-build --no-restore --settings coverage.runsettings --collect:'XPlat Code Coverage' --logger 'trx;LogFileName=unit.trx' --results-directory (Join-Path $run 'business')
    if ($LASTEXITCODE -ne 0) { throw 'Business unit tests failed.' }
    dotnet test Vairas.LearningTracking.Tests -c $Configuration --no-build --no-restore --filter 'TestCategory=Unit' --logger 'trx;LogFileName=unit.trx' --results-directory (Join-Path $run 'api-unit')
    if ($LASTEXITCODE -ne 0) { throw 'API unit tests failed.' }

    # Each layer is measured by its own unit tests: Domain by Domain.Tests, Business by Business.Tests.
    $metrics = [ordered]@{
        'Vairas.LearningTracking.Business' = Get-LineCoverage (Join-Path $run 'business') 'Vairas.LearningTracking.Business'
        'Vairas.LearningTracking.Domain'   = Get-LineCoverage (Join-Path $run 'domain') 'Vairas.LearningTracking.Domain'
    }
    foreach ($name in $metrics.Keys) {
        if ($metrics[$name] -lt 70) { throw "Unit coverage below 70% for ${name}: $($metrics[$name])" }
        Write-Output "Unit-test line coverage of ${name}: $($metrics[$name])%"
    }

    $integration = 'NOT RUN'
    if ($SkipIntegration) {
        Write-Output 'Integration tests NOT RUN: unit-only verification requested.'
    } else {
        # The services on PostgreSQL in a container. When the sources of the neighbour services lie next to this
        # repository, the run also starts five services together and writes the OpenAPI export.
        dotnet test Vairas.LearningTracking.Tests -c $Configuration --no-build --no-restore --filter 'TestCategory=Integration' --logger 'trx;LogFileName=integration.trx' --results-directory (Join-Path $run 'integration')
        if ($LASTEXITCODE -ne 0) { throw 'Integration tests failed.' }
        $integration = 'PASSED'
    }

    $audit = dotnet list Vairas.LearningTracking.slnx package --vulnerable --include-transitive --format json
    if ($LASTEXITCODE -ne 0) { throw 'Dependency vulnerability query failed.' }
    $audit | Set-Content -Encoding UTF8 (Join-Path $run 'dependency-audit.json')
    $packages = (($audit -join "`n") | ConvertFrom-Json).projects.frameworks |
        ForEach-Object { @($_.topLevelPackages) + @($_.transitivePackages) }
    if ($packages | Where-Object { $_.vulnerabilities }) { throw 'A vulnerable dependency was reported.' }

    # The broker test needs the Service Bus emulator, which runs under a Microsoft licence the caller must accept.
    $broker = 'NOT RUN'
    if ($IncludeBroker) {
        & (Join-Path $PSScriptRoot 'test-broker.ps1') -AcceptMicrosoftEula:$AcceptMicrosoftEula
        $broker = 'PASSED'
    }

    $siblings = Test-Path (Join-Path $root '../Vairas.SchoolManagement/Vairas.SchoolManagement.Tests/Vairas.SchoolManagement.Tests.csproj')
    @{
        verifiedAt            = (Get-Date).ToUniversalTime().ToString('o')
        unitCoverage          = $metrics
        integration           = $integration
        broker                = $broker
        siblingServiceSources = $siblings
    } | ConvertTo-Json -Depth 6 | Set-Content -Encoding UTF8 (Join-Path $run 'verification-summary.json')
    Write-Output "Verification passed. Evidence: $run"
} finally { Pop-Location }
