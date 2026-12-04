"""Exercise the TPSS workflows on the local course instance with fictional records."""

import argparse
from datetime import date, timedelta
from getpass import getpass
import json
import os
import re
from urllib.error import HTTPError
from urllib.parse import urlencode
from urllib.request import Request, urlopen
from uuid import uuid4

API = "http://localhost:5120"


def call(method, path, status, token=None, body=None):
    headers = {"Accept": "application/json"}
    if token:
        headers["Authorization"] = f"Bearer {token}"
    if body is not None:
        headers["Content-Type"] = "application/json"
    request = Request(
        f"{API}{path}",
        data=None if body is None else json.dumps(body).encode(),
        headers=headers,
        method=method,
    )
    try:
        response = urlopen(request, timeout=25)
    except HTTPError as error:
        response = error

    with response:
        data = response.read()
        if response.status != status:
            detail = json.loads(data) if data and response.headers.get_content_type().endswith("json") else {}
            message = detail.get("message") or detail.get("detail") or detail.get("title") or ""
            raise RuntimeError(f"{method} {path} returned {response.status}, expected {status}. {message}")
    return json.loads(data) if data else None


def login(email, password):
    token = call("POST", "/api/auth/login", 200, body={"email": email, "password": password})["accessToken"]
    return token, call("GET", "/api/me", 200, token)


def check(condition, message):
    if not condition:
        raise AssertionError(message)


def prescription_workflow(patient, doctor, pharmacist, patient_id, doctor_id):
    record_path = f"/api/patients/{patient_id}/record"
    rx_path = f"/api/patients/{patient_id}/prescriptions"
    call("GET", record_path, 403, doctor)
    call("POST", "/api/consent/grant", 204, patient, {"doctorUserId": doctor_id})
    call("GET", record_path, 200, doctor)
    call("POST", f"/api/patients/{patient_id}/entries", 201, doctor,
         {"type": "Note", "title": "Fișă fictivă TPSS", "description": "Scenariu didactic"})

    items = [{"medicationName": "Produs fictiv A"}, {"medicationName": "Produs fictiv B"}]
    draft = call("POST", rx_path, 201, doctor, {"status": "Draft", "items": items})
    check(draft["status"] == "Draft" and len(draft["items"]) == 2, "The Builder did not create a two-item draft.")
    copy = call("POST", f"{rx_path}/{draft['id']}/duplicate", 201, doctor)
    check(copy["status"] == "Draft" and copy["id"] != draft["id"], "Prototype must use a new draft identifier.")
    check(
        {item["id"] for item in copy["items"]}.isdisjoint(item["id"] for item in draft["items"]),
        "Prototype must clone the medication items independently.",
    )

    update = {"items": [{"id": item["id"], "medicationName": item["medicationName"]} for item in copy["items"]]}
    issued = call("POST", f"{rx_path}/{copy['id']}/issue", 200, doctor, update)
    check(issued["status"] == "Active", "Issuing must move the draft to Active.")
    call("POST", f"{rx_path}/{copy['id']}/issue", 409, doctor, update)
    check(call("GET", f"{rx_path}/{draft['id']}", 200, doctor)["status"] == "Draft",
          "Issuing the copy must leave the original draft intact.")

    token = call("POST", "/api/consent/share-token", 200, patient, {"expiresInMinutes": 10})["token"]
    session = call("POST", "/api/pharmacy/verify-v2", 200, pharmacist, {"token": token})
    pharmacy_rx = next(row for row in session["prescriptions"] if row["id"] == issued["id"])
    call("POST", "/api/pharmacy/verify-v2", 400, pharmacist, {"token": token})
    for index, item in enumerate(pharmacy_rx["items"]):
        body = {"verificationId": session["verificationId"], "prescriptionItemIds": [item["id"]]}
        call("POST", "/api/pharmacy/dispense", 200, pharmacist, body)
        current = call("GET", f"{rx_path}/{copy['id']}", 200, doctor)
        expected = "Active" if index == 0 else "Completed"
        check(current["status"] == expected, f"Dispensing must leave the prescription in {expected}.")
    print("OK  Approval + consent, Builder, Prototype, State and pharmacy Facade")


def appointments_workflow(patient, doctor, specialty_id):
    institution = call("GET", "/api/me/doctor-institutions", 200, doctor)[0]["id"]
    day = date.today() + timedelta(days=1)
    call("POST", "/api/doctor/availability", 200, doctor, {
        "doctorInstitutionId": institution,
        "dayOfWeek": (day.weekday() + 1) % 7,
        "startTime": "09:00:00",
        "endTime": "11:00:00",
        "slotDurationMinutes": 30,
    })
    search = f"/api/appointments/doctors/search?specialtyId={specialty_id}"
    check(any(result["doctorInstitutionId"] == institution for result in call("GET", search, 200, patient)),
          "The directory search must contain the demo doctor.")
    dated = call("GET", f"{search}&date={day}", 200, patient)
    check(any(result["doctorInstitutionId"] == institution and result["hasAvailabilityOnDate"] for result in dated),
          "The dated search must find a free slot.")
    slots_path = f"/api/appointments/available-slots?doctorInstitutionId={institution}&date={day}"
    slots = call("GET", slots_path, 200, patient)
    check(len(slots) == 4, "The schedule iterator should expose four slots.")
    actions = (
        ("cancel-by-patient", "/api/appointments", patient, "CancelledByPatient"),
        ("complete", "/api/doctor/appointments", doctor, "Completed"),
        ("cancel", "/api/doctor/appointments", doctor, "CancelledByDoctor"),
    )
    for index, (action, prefix, actor, expected) in enumerate(actions):
        slot = slots[index]
        booked = call("POST", "/api/appointments", 200, patient, {
            "doctorInstitutionId": institution,
            "specialtyId": specialty_id,
            "appointmentDate": str(day),
            "startTime": slot["startTime"],
            "reason": "Demonstrație TPSS",
        })
        check(booked["status"] == "Confirmed", "Booking should confirm the selected slot.")
        check(
            all(item["startTime"] != slot["startTime"] for item in call("GET", slots_path, 200, patient)),
            "The list must exclude an occupied slot.",
        )
        appointment_id = booked["id"] if "id" in booked else booked["appointmentId"]
        body = None if action == "complete" else {"reason": "Demonstrație TPSS"}
        call("POST", f"{prefix}/{appointment_id}/{action}", 204, actor, body)
        history = call("GET", "/api/appointments/my", 200, patient)
        check(
            any(row["appointmentId"] == appointment_id and row["status"] == expected for row in history),
            f"The appointment transition should save {expected}.",
        )
    print("OK  Appointment Strategy, Iterator, Command and Template Method")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--label", default=uuid4().hex[:8], help="Unique lowercase label for this fixture run")
    parser.add_argument("--admin-email", default="admin@tpss.test", help="Course Development administrator")
    parser.add_argument("--check-ai-demo", action="store_true", help="Exercise AI endpoints in the local Demo configuration")
    args = parser.parse_args()
    if not re.fullmatch(r"[a-z0-9-]{1,18}", args.label):
        parser.error("The label must have 1–18 lowercase letters, digits or hyphens.")

    admin_password = os.getenv("TPSS_ADMIN_PASSWORD") or getpass("Local demo admin password: ")
    password = os.getenv("TPSS_DEMO_PASSWORD") or getpass("Password for newly created fictional accounts: ")
    admin, profile = login(args.admin_email, admin_password)
    check("Admin" in profile["roles"], "The configured account must be the local administrator.")
    specialties = call("GET", "/api/metadata/specialties", 200)
    specialty = next(item for item in specialties if item["name"] == "Medic de familie")
    emails = {}
    users = {}
    for role in ("Patient", "Doctor", "Pharmacy"):
        email = f"{role.lower()}.{args.label}@tpss.test"
        data = {"role": role, "email": email, "password": password, "fullName": f"{role} TPSS {args.label}"}
        if role == "Doctor":
            data.update({
                "professionalLicenseNumber": f"TPSS-{args.label}",
                "primarySpecialtyId": specialty["id"],
                "primaryInstitutionName": "Clinica fictivă TPSS",
            })
        call("POST", "/api/auth/register", 201, body=data)
        emails[role] = email
        users[role] = login(email, password)
        check(role in users[role][1]["roles"], f"The {role} fixture acquired an unexpected role.")

    patient, patient_profile = users["Patient"]
    doctor, doctor_profile = users["Doctor"]
    pharmacist, pharmacist_profile = users["Pharmacy"]
    patient_id = patient_profile["userId"]
    doctor_id = doctor_profile["userId"]
    call("GET", f"/api/patients/{patient_id}/record", 403, doctor)
    for professional in (doctor_profile, pharmacist_profile):
        call("POST", f"/api/admin/approvals/{professional['userId']}/approve", 200, admin, {})
    query = urlencode({"query": emails["Doctor"]})
    doctors = call("GET", f"/api/consent/search-doctors?{query}", 200, patient)
    check(any(item["userId"] == doctor_id for item in doctors), "The approved doctor should be searchable by email.")
    prescription_workflow(patient, doctor, pharmacist, patient_id, doctor_id)
    appointments_workflow(patient, doctor, specialty["id"])

    if args.check_ai_demo:
        summary = call("POST", f"/api/patients/{patient_id}/ai-summary", 200, doctor)
        answer = call("POST", "/api/assistant/chat", 200, patient, {"message": "Vreau o programare demonstrativă."})
        check(summary["model"] == "demo-fixture" and "demo" in answer["answer"].lower(),
              "Expected preset local responses from the Demo provider.")
        print("OK  Deterministic AI Demo Factory Method + Decorator")

    call("POST", "/api/consent/revoke", 204, patient, {"doctorUserId": doctor_id})
    call("GET", f"/api/patients/{patient_id}/record", 403, doctor)
    call("POST", "/api/consent/grant", 204, patient, {"doctorUserId": doctor_id})
    print("OK  Revocation blocks the doctor; consent restored for replay")
    for role, email in emails.items():
        print(f"{role}: {email}")


if __name__ == "__main__":
    main()
