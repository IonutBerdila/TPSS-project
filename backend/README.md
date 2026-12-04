# Pornirea API-ului MedRecord

Ai nevoie de .NET 8 SDK, Docker Compose și PowerShell 7. Rulează comenzile din rădăcina repository-ului.

## Prima pornire

```powershell
$apiProject = 'backend/src/MedicalRecords.Api'

if (-not (Test-Path 'infra/.env')) {
    $dbPassword = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
    Set-Content -LiteralPath 'infra/.env' -Value "POSTGRES_PASSWORD=$dbPassword" -Encoding utf8
}

$dbPassword = (Get-Content -LiteralPath 'infra/.env' |
    Where-Object { $_ -like 'POSTGRES_PASSWORD=*' } |
    Select-Object -First 1).Substring('POSTGRES_PASSWORD='.Length)
$connection = "Host=127.0.0.1;Port=5433;Database=medical_records_course;Username=medical_records_course;Password=$dbPassword"
$jwtKey = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))

dotnet user-secrets set --project $apiProject 'ConnectionStrings:DefaultConnection' $connection | Out-Null
dotnet user-secrets set --project $apiProject 'Jwt:Key' $jwtKey | Out-Null
docker compose --file infra/docker-compose.yml --env-file infra/.env up -d --wait
```

Rulează blocul de configurare la prima instalare. Un JWT nou invalidează sesiunile emise cu cheia anterioară.

## Pornirea de zi cu zi

```powershell
docker compose --file infra/docker-compose.yml --env-file infra/.env up -d --wait
dotnet run --project backend/src/MedicalRecords.Api --launch-profile http
```

API-ul ascultă pe `http://localhost:5120`. Verificarea rapidă este la [`/api/health`](http://localhost:5120/api/health), iar Swagger este la [`/swagger`](http://localhost:5120/swagger). API-ul aplică migrările existente la pornire. Profilul `https` ascultă și pe `https://localhost:7061` cu certificatul local de dezvoltare.

## Configurare opțională

- Pentru a crea un administrator local la pornirea în Development, setează `Admin:Email` și `Admin:Password` cu `dotnet user-secrets set --project backend/src/MedicalRecords.Api`, apoi repornește API-ul.
- Furnizorul AI implicit este OpenAI. Pentru a-l folosi cu date fictive, configurează `Ai:ApiKey` în User Secrets, apoi repornește API-ul.

## Demonstrație AI locală

```powershell
$env:Ai__Provider = 'Demo'
dotnet run --project backend/src/MedicalRecords.Api --launch-profile http
```

Modul `Demo` afișează răspunsuri fixe, marcate ca demonstrative, în asistentul pacientului și în rezumatul medicului. Funcționează fără cheie API și fără apeluri externe. Drepturile de acces și condițiile normale ale fiecărui flux se aplică și în modul demo. Înlătură variabila `Ai__Provider` din sesiunea PowerShell și repornește API-ul pentru a reveni la furnizorul implicit.
