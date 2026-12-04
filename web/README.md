# MedRecord Web UI (Phase 2.5)

Interfață web minimală pentru sistemul `medical-records-system`, inspirată de aplicațiile mobile. Pentru testarea rapidă a fluxurilor de autentificare și roluri peste backend-ul existent.

## Tech stack

- React + TypeScript + Vite
- React Router
- Axios
- TailwindCSS
- react-hot-toast (feedback vizual)

## Setup

Pornește [API-ul](../backend/README.md), apoi rulează comenzile din directorul `web/`.

```powershell
npm ci
npm run dev
```

Interfața pornește la [http://localhost:5174](http://localhost:5174) și folosește implicit API-ul de la `http://localhost:5120`. Dacă rulezi API-ul pe altă adresă, poți seta `VITE_API_BASE_URL` într-un fișier local `web/.env`.


## Rute principale

- `/` – Splash (redirect automat către `/auth`)
- `/auth` – ecran intermediar cu butoane **Sign Up** / **Log In**
- `/login`, `/signup`, `/signup/extra` – autentificare și înregistrare
- `/dashboard` – dashboard protejat (quick actions în funcție de rol)
- `/me` – profil utilizator + JSON de debug

### Phase 3 – Pacient

- `/record` – fișa medicală (vizualizare + editare)
- `/timeline` – timeline intrări medicale
- `/prescriptions` – listă rețete
- `/share` – acordare/revocare acces doctorilor

### Phase 3 – Doctor

- `/doctor/patients` – listă pacienți cu consimțământ activ
- `/doctor/patients/:id` – detalii pacient, adăugare intrări și rețete

## Integrare API

- Auth: `POST /api/auth/register`, `POST /api/auth/login`, `GET /api/me`
- Phase 3: `GET/PUT /api/records/me`, `GET /api/entries/me`, `GET /api/prescriptions/me`, `GET/POST /api/consent/*`, `GET /api/doctor/patients`, `GET/POST /api/patients/:id/*`
