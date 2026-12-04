# Șabloane de proiectare în MedRecord

## Cum se leagă fluxurile

1. **Dosar, rețetă și farmacie.** Accesul medicului trece prin verificarea aprobării și apoi prin consimțământul pacientului. Medicul creează o ciornă cu două medicamente, apoi o duplică. Emite doar copia. Pacientul generează un cod de unică folosință. Farmacistul verifică acel cod și eliberează medicamentele pe rând. Rețeta rămâne activă după prima eliberare și devine completă după a doua. Ciorna originală rămâne editabilă.
2. **Programări.** Medicul setează disponibilitatea pe o zi a săptămânii. Pacientul caută specialitatea, alege medicul și rezervă un interval disponibil. Slotul rezervat dispare din listă. Pacientul poate anula, iar medicul poate anula sau finaliza.
3. **AI.** Modul local Demo produce răspunsuri fixe, marcate ca demonstrative, pentru asistent și rezumat. Furnizorul OpenAI rămâne implicit la pornirea standard. Modul Demo permite verificarea fără cheie și fără apel extern.

## Cele 12 șabloane

| Categorie | Șablon | Unde se vede în cod |
| --- | --- | --- |
| Creațional | Builder | [PrescriptionBuilder](../backend/src/MedicalRecords.Application/Prescriptions/PrescriptionBuilder.cs) formează o prescripție și adaugă medicamentele înainte de salvare. |
| Creațional | Prototype | [Prescription.DuplicateDraft](../backend/src/MedicalRecords.Domain/Entities/Prescription.cs) creează o copie independentă a ciornei, cu identificatori noi și pentru medicamente. |
| Creațional | Factory Method | [AiCompletionClientFactory](../backend/src/MedicalRecords.Infrastructure/AiSummary/AiCompletionClientFactory.cs) lasă subclasele să construiască furnizorul OpenAI sau Demo. |
| Structural | Facade | [PharmacyFacade](../backend/src/MedicalRecords.Application/Pharmacy/PharmacyFacade.cs) coordonează aprobarea farmaciei, verificarea codului și eliberarea. |
| Structural | Adapter | [OpenAiCompletionAdapter](../backend/src/MedicalRecords.Infrastructure/AiSummary/OpenAiCompletionAdapter.cs) adaptează contractul intern la transportul OpenAI Chat Completions. |
| Structural | Decorator | [TimedAiCompletionClient](../backend/src/MedicalRecords.Infrastructure/AiSummary/TimedAiCompletionClient.cs) măsoară apelurile furnizorului, fără să includă conținutul în jurnal. |
| Comportamental | Chain of Responsibility | [DoctorPatientAccessChain](../backend/src/MedicalRecords.Infrastructure/Consent/DoctorPatientAccessChain.cs) transmite solicitarea de la aprobarea medicului la consimțământul pacientului și oprește lanțul la primul refuz. |
| Comportamental | State | [PrescriptionState](../backend/src/MedicalRecords.Domain/Entities/PrescriptionState.cs) aplică regulile ciornei, rețetei active și rețetei închise, păstrând stările existente în baza de date. |
| Comportamental | Strategy | [DirectorySlotPolicy și BookableSlotPolicy](../backend/src/MedicalRecords.Infrastructure/Appointments/AvailableAppointmentSlots.cs) controlează acceptarea sloturilor pentru director, respectiv pentru rezervare. |
| Comportamental | Iterator | [AvailableAppointmentSlots](../backend/src/MedicalRecords.Infrastructure/Appointments/AvailableAppointmentSlots.cs) parcurge leneș sloturile. Căutarea se poate opri la primul slot disponibil. |
| Comportamental | Command | [AppointmentCommands](../backend/src/MedicalRecords.Application/Appointments/AppointmentCommands.cs) reprezintă rezervarea, anularea și finalizarea ca obiecte executate prin dispatcher. |
| Comportamental | Template Method | [AppointmentTransition](../backend/src/MedicalRecords.Infrastructure/Appointments/AppointmentTransition.cs) fixează ordinea încărcării, autorizării, schimbării stării, salvării și auditului. Subclasele definesc regulile fiecărei acțiuni. |

## Verificare reproductibilă

Pornește baza și interfața folosind [instrucțiunile din repository](../README.md). Configurează Admin:Email și Admin:Password în User Secrets sau în mediul procesului Development. Scriptul folosește implicit administratorul local admin@tpss.test. Pentru verificare AI, pornește API-ul cu Ai__Provider=Demo, conform [instrucțiunilor pentru backend](../backend/README.md).

Rulează din rădăcina repository-ului:

    dotnet build backend/MedicalRecords.sln
    npm --prefix web run typecheck
    npm --prefix web run build
    python backend/scripts/verify_tpss_demo.py --check-ai-demo

Scriptul cere parola administratorului și parola pentru noile conturi fictive. Creează un pacient, un medic și o farmacie cu o etichetă unică, apoi le aprobă și parcurge fluxurile. Folosește API-ul local de curs pe portul 5120. La final afișează emailurile conturilor pe care le poți folosi în [interfață](http://localhost:5174/login) pentru a repeta scenariul manual. Pentru o nouă rulare, folosește o etichetă nouă sau lasă scriptul să o genereze.
