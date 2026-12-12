$ErrorActionPreference = 'Stop'

$executable = Join-Path $PSScriptRoot 'ConTix.exe'
if (-not (Test-Path -LiteralPath $executable -PathType Leaf)) {
    throw 'ConTix.exe was not found. Run Install-ConTix.ps1 from an extracted release package.'
}

$secureConnectionString = Read-Host 'SQL Server connection string' -AsSecureString
if ($secureConnectionString.Length -eq 0) {
    throw 'A SQL Server connection string is required.'
}

$connectionStringPointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secureConnectionString)
try {
    $env:ConnectionStrings__DefaultConnection = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($connectionStringPointer)
}
finally {
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($connectionStringPointer)
}

$adminEmail = Read-Host 'Optional administrator email (leave blank to skip)'
if (-not [string]::IsNullOrWhiteSpace($adminEmail)) {
    $secureAdminPassword = Read-Host 'Administrator password' -AsSecureString
    if ($secureAdminPassword.Length -eq 0) {
        Remove-Item Env:\ConnectionStrings__DefaultConnection -ErrorAction SilentlyContinue
        throw 'An administrator password is required when an administrator email is provided.'
    }

    $adminPasswordPointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secureAdminPassword)
    try {
        $env:SeedAdmin__Email = $adminEmail
        $env:SeedAdmin__Password = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($adminPasswordPointer)
        $env:SeedAdmin__FullName = Read-Host 'Administrator full name'
    }
    finally {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($adminPasswordPointer)
    }
}

$env:ASPNETCORE_URLS = 'http://127.0.0.1:5000'
$process = $null
try {
    $process = Start-Process -FilePath $executable -WorkingDirectory $PSScriptRoot -PassThru -NoNewWindow
    Start-Sleep -Seconds 2
    if ($process.HasExited) {
        throw "ConTix exited during startup with code $($process.ExitCode). Check the console output and database configuration."
    }

    Start-Process 'http://127.0.0.1:5000'
    Wait-Process -Id $process.Id
}
finally {
    Remove-Item Env:\ConnectionStrings__DefaultConnection -ErrorAction SilentlyContinue
    Remove-Item Env:\SeedAdmin__Email -ErrorAction SilentlyContinue
    Remove-Item Env:\SeedAdmin__Password -ErrorAction SilentlyContinue
    Remove-Item Env:\SeedAdmin__FullName -ErrorAction SilentlyContinue
    Remove-Item Env:\ASPNETCORE_URLS -ErrorAction SilentlyContinue
}
