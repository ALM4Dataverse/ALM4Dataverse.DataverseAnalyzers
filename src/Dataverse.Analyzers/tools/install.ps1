param($installPath, $toolsPath, $package, $project)

$analyzersPath = Join-Path (Join-Path (Split-Path -Path $toolsPath -Parent) "analyzers") "dotnet\cs"
if (-not (Test-Path $analyzersPath)) {
    return
}

foreach ($analyzerFile in Get-ChildItem $analyzersPath -Filter *.dll) {
    if ($project.Object.AnalyzerReferences -and -not ($project.Object.AnalyzerReferences | Where-Object { $_.FullName -eq $analyzerFile.FullName })) {
        $project.Object.AnalyzerReferences.Add($analyzerFile.FullName)
    }
}
