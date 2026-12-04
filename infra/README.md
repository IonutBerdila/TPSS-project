# PostgreSQL local pentru curs

Urmează [prima pornire a backend-ului](../backend/README.md) pentru a genera parola locală în `infra/.env` și a porni PostgreSQL. Docker Compose folosește proiectul `medical-records-course` și volumul lui separat, `course_postgres_data`.

| Setare | Valoare |
| --- | --- |
| Gazdă | `127.0.0.1` |
| Port | `5433` |
| Bază de date | `medical_records_course` |
| Utilizator | `medical_records_course` |
| Parolă | `POSTGRES_PASSWORD` din `infra/.env` |

Rulează comenzile din rădăcina repository-ului.

```powershell
docker compose --file infra/docker-compose.yml --env-file infra/.env ps
docker compose --file infra/docker-compose.yml --env-file infra/.env logs postgres
docker compose --file infra/docker-compose.yml --env-file infra/.env down
```

`down` oprește serviciul și păstrează datele în volum.
