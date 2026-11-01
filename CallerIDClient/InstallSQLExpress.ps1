# Ensure script runs as Administrator
if (-not ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Write-Host "Please run this script as Administrator."
    exit 1
}

# Remote SQL Server name
$remoteServer = "SQLSERVER01\CallCRM"

# Check if local instance exists
$instanceKey = "HKLM:\SOFTWARE\Microsoft\Microsoft SQL Server\Instance Names\SQL"
if (Get-ItemProperty -Path $instanceKey -ErrorAction SilentlyContinue | Select-Object -ExpandProperty CallCRM -ErrorAction SilentlyContinue) {
    Write-Host "Local SQL instance 'CallCRM' is already installed. Skipping installation."
    exit 0
}

# Check remote connectivity
try {
    $connection = New-Object System.Data.SqlClient.SqlConnection
    $connection.ConnectionString = "Server=$remoteServer;Database=master;Integrated Security=True;"
    $connection.ConnectionTimeout = 5
    $connection.Open()
    Write-Host "Remote SQL Server '$remoteServer' is reachable. Skipping local installation."
    $connection.Close()
    exit 0
}
catch {
    Write-Host "Remote SQL Server not reachable. Proceeding with local installation..."
}

# Configure firewall for SQL Server
Write-Host "Configuring firewall rule for SQL Server..."
New-NetFirewallRule -DisplayName "SQL Server TCP 1433" -Direction Inbound -Protocol TCP -LocalPort 1433 -Action Allow

# Define paths
$downloadsPath = [Environment]::GetFolderPath("UserProfile") + "\Downloads"
$isoPath = Join-Path $downloadsPath "SQL2022.iso"
$mountPath = "D:\SQL2022"  # Change if needed

# Download SQL Express ISO
$isoUrl = "https://download.microsoft.com/download/8/6/8/868F5E6F-7F8E-4F3E-9F2E-6C3F3F3F3F3F/SQL2022-SSEI-Expr.iso"
Write-Host "Downloading SQL Server Express ISO..."
Invoke-WebRequest -Uri $isoUrl -OutFile $isoPath

# Mount ISO
Write-Host "Mounting ISO..."
$mountResult = Mount-DiskImage -ImagePath $isoPath -PassThru
$driveLetter = ($mountResult | Get-Volume).DriveLetter
$setupExe = "$driveLetter`:\setup.exe"

if (-not (Test-Path $setupExe)) {
    Write-Host "Setup.exe not found. ISO mount failed."
    exit 1
}

# Silent install with custom instance and SA password
$arguments = '/Q /IACCEPTSQLSERVERLICENSETERMS /ACTION=Install /FEATURES=SQLEngine /INSTANCENAME="CallCRM" /SECURITYMODE=SQL /SAPWD="arionsapwd" /SQLSYSADMINACCOUNTS="Builtin\Administrators" /TCPENABLED=1'

Write-Host "Installing SQL Server Express..."
$process = Start-Process -FilePath $setupExe -ArgumentList $arguments -Wait -PassThru
Write-Host "Installation Exit Code: $($process.ExitCode)"

# Dismount ISO
Dismount-DiskImage -ImagePath $isoPath

# Verify installation
Write-Host "Verifying SQL Server instance..."
if (Get-Service -Name 'MSSQL$CallCRM' -ErrorAction SilentlyContinue) {
    Write-Host "SQL Server Express installed successfully with instance 'CallCRM'."
} else {
    Write-Host "Installation failed. Check setup logs in C:\Program Files\Microsoft SQL Server\Setup Bootstrap\Log."
}