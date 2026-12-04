# API Contract

## Auth

## Patient

## Doctor

## Pharmacy (QR access & token)

### Crearea codului de partajare

**POST `/api/consent/share-token`** necesită un cont autentificat cu rolul `Patient`. Corpul JSON acceptă următoarele câmpuri opționale.

| Câmp | Semnificație |
| --- | --- |
| `scope` | Valoarea implicită este `prescriptions:read`. |
| `expiresInMinutes` | Valoarea implicită este `10`. Serverul limitează valoarea la intervalul 1–60. |
| `prescriptionId` | Limitează accesul la o rețetă a pacientului. Când lipsește, selecția include toate rețetele eligibile ale pacientului. |

Răspunsul `200 OK` conține `token`, `expiresAtUtc` și `scope`. Codul are 10 caractere din alfabetul `ABCDEFGHJKMNPQRSTUVWXYZ23456789`. Codul în clar este returnat la creare, iar baza de date păstrează hashul său.

### Verificarea codului și deschiderea sesiunii

**POST `/api/pharmacy/verify-v2`** necesită rolul `Pharmacy` și un profil aprobat. Corpul JSON conține `token`. Verificarea ignoră diferențele dintre majuscule și minuscule și elimină spațiile de la extremități.

Un cod valid este consumat și deschide o sesiune pentru farmacistul curent, valabilă 5 minute. Răspunsul `200 OK` conține `verificationId` și o listă `prescriptions`. Selecția este limitată la pacientul care a creat codul și, dacă a fost precizat, la `prescriptionId`. Sunt returnate numai rețetele `Active` cu cel puțin un element `Pending`. Fiecare rețetă din rezultat include lista completă `items`, inclusiv elementele deja eliberate.

```json
{
  "verificationId": "00000000-0000-0000-0000-000000000001",
  "prescriptions": [
    {
      "id": "00000000-0000-0000-0000-000000000002",
      "createdAtUtc": "2026-12-04T10:00:00Z",
      "doctorName": "Medic fictiv",
      "doctorInstitutionName": null,
      "diagnosis": null,
      "generalNotes": null,
      "validUntilUtc": null,
      "status": "Active",
      "items": [
        {
          "id": "00000000-0000-0000-0000-000000000003",
          "medicationName": "Produs fictiv A",
          "form": null,
          "dosage": null,
          "frequency": null,
          "durationDays": null,
          "quantity": null,
          "instructions": null,
          "warnings": null,
          "status": "Pending",
          "dispensedAtUtc": null,
          "dispensedByPharmacyName": null
        }
      ]
    }
  ]
}
```

**POST `/api/pharmacy/verify`** este ruta de compatibilitate care primește același corp JSON. Pentru codurile cu permisiunea `prescriptions:read`, consumă codul și returnează direct lista de rețete. Valoarea `scope` este verificată de această rută. Ruta fără sesiune nu emite `verificationId`.

Ambele rute de verificare folosesc aceeași limită de 10 solicitări într-o fereastră de un minut, fără coadă de așteptare. Cheia politicii este identitatea, când este disponibilă, sau adresa IP. La depășire, API-ul răspunde cu `503 Service Unavailable`. Codurile lipsă, invalide, expirate, revocate sau consumate sunt respinse cu `400 Bad Request`.

### Eliberarea medicamentelor

**POST `/api/pharmacy/dispense`** necesită rolul `Pharmacy` și un profil aprobat. Cererea folosește identificatorul obținut din `verify-v2` și identificatorii elementelor din `items`.

```json
{
  "verificationId": "00000000-0000-0000-0000-000000000001",
  "prescriptionItemIds": ["00000000-0000-0000-0000-000000000003"]
}
```

- Sesiunea trebuie să fie valabilă și să aparțină farmacistului curent. Elementele trebuie să aparțină pacientului din sesiune și să respecte eventuala limitare la o singură rețetă.
- Elementele selectate trec din `Pending` în `Dispensed`. Rețeta devine `Completed` când toate elementele sunt `Dispensed` sau `Cancelled`.
- Răspunsul `200 OK` conține direct lista actualizată a rețetelor active permise de sesiune. Structura elementelor din listă este cea din `prescriptions`. Rețetele care au rămas fără elemente în așteptare dispar din listă, iar rezultatul poate fi `[]`.
- O listă goală de elemente, o sesiune invalidă sau expirată ori un element inexistent sau în afara sesiunii produce `400 Bad Request`. O rețetă care nu este `Active` sau un element care nu este `Pending` produce `409 Conflict`.

Pentru toate rutele de mai sus, `401 Unauthorized` indică lipsa unei autentificări valabile. `403 Forbidden` indică lipsa rolului cerut sau, pentru operațiile farmaciei, a aprobării profilului.

## Audit

| Eveniment | Actor | Entitate |
| --- | --- | --- |
| `SHARE_TOKEN_CREATED` | `Patient` | `ShareToken` |
| `SHARE_TOKEN_VERIFIED` | `Pharmacy` | `ShareToken` |
| `PRESCRIPTION_ITEM_DISPENSED` | `Pharmacy` | `PrescriptionItem` |

Eliberarea înregistrează câte un eveniment pentru fiecare element eliberat.
