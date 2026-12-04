import React, { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { Card } from '../ui/Card';
import { Badge } from '../ui/Badge';
import { Button } from '../ui/Button';
import { useAuth } from '../app/auth/AuthContext';
import type { UserRole } from '../app/auth/types';
import {
  IconDocument,
  IconPrescription,
  IconShare,
  IconUsers,
  IconDoctor,
  IconPatient,
  IconPharmacyPerson,
  IconDashboard,
  IconClock,
  IconCalendar,
  IconChat,
  IconShield,
  IconAlert
} from '../ui/Icons';
import { getAdminDashboard } from '../app/admin/adminApi';
import type { AdminDashboardResponse } from '../app/admin/types';

const statCardsDoctor = [
  { label: 'Pacientii mei', value: '147', sub: '+5 saptamana aceasta', icon: IconUsers, color: 'text-sky-600 bg-sky-50', subColor: 'text-emerald-600' },
  { label: 'Intrari recente', value: '23', sub: 'Astazi', icon: IconDocument, color: 'text-emerald-600 bg-emerald-50', subColor: 'text-emerald-600' },
  { label: 'Sarcini in asteptare', value: '8', sub: 'Necesita atentie', icon: IconClock, color: 'text-red-600 bg-red-50', subColor: 'text-red-600' },
  { label: 'Programari azi', value: '12', sub: '3 finalizate', icon: IconCalendar, color: 'text-indigo-600 bg-indigo-50', subColor: 'text-emerald-600' }
] as const;

const doctorPendingTasks = [
  { title: 'Revizuire rezultate laborator', patient: 'Pacient: John Doe', time: 'acum 2 ore', priority: 'error' as const, label: 'ridicata' },
  { title: 'Aproba prescriptie', patient: 'Pacient: Jane Smith', time: 'acum 5 ore', priority: 'warning' as const, label: 'medie' },
  { title: 'Semneaza raport medical', patient: 'Pacient: Robert Johnson', time: 'acum 1 zi', priority: 'error' as const, label: 'ridicata' },
  { title: 'Necesita follow-up', patient: 'Pacient: Emily Davis', time: 'acum 2 zile', priority: 'info' as const, label: 'scazuta' }
] as const;

const doctorRecentEntries = [
  { title: 'Consultatie', patient: 'Pacient: John Doe', status: 'Finalizat', statusVariant: 'success' as const, time: 'acum 30 minute' },
  { title: 'Prescriptie', patient: 'Pacient: Sarah Williams', status: 'Finalizat', statusVariant: 'success' as const, time: 'acum 1 ora' },
  { title: 'Bilet de trimitere', patient: 'Pacient: Michael Brown', status: 'In lucru', statusVariant: 'error' as const, time: 'acum 2 ore' },
  { title: 'Consultatie', patient: 'Pacient: Lisa Anderson', status: 'Finalizat', statusVariant: 'success' as const, time: 'acum 3 ore' },
  { title: 'Referire', patient: 'Pacient: James Wilson', status: 'Finalizat', statusVariant: 'success' as const, time: 'acum 5 ore' }
] as const;

const recentActivity = [
  {
    title: 'Dosar actualizat',
    description: 'Dr. Smith a adaugat notite de consultatie',
    time: 'acum 2 ore',
    icon: IconDocument,
    color: 'bg-emerald-50 text-emerald-700'
  },
  {
    title: 'Prescriptie reinnoita',
    description: 'Lisinopril 10mg reinnoit pentru 90 de zile',
    time: 'acum 1 zi',
    icon: IconPrescription,
    color: 'bg-amber-50 text-amber-700'
  },
  {
    title: 'Acces acordat',
    description: 'Ai partajat dosarul cu City Hospital',
    time: 'acum 3 zile',
    icon: IconShare,
    color: 'bg-sky-50 text-sky-700'
  },
  {
    title: 'Programare creata',
    description: 'Control pe 15 feb, 2026',
    time: 'acum 5 zile',
    icon: IconCalendar,
    color: 'bg-indigo-50 text-indigo-700'
  }
] as const;

const activePrescriptions = [
  { name: 'Lisinopril', dosage: '10mg zilnic', refills: '2 reinnoiri ramase' },
  { name: 'Metformin', dosage: '500mg de doua ori pe zi', refills: '1 reinnoire ramasa' },
  { name: 'Atorvastatin', dosage: '20mg seara', refills: '3 reinnoiri ramase' }
] as const;

const accessGrants = [
  {
    name: 'City Hospital',
    level: 'Acces complet la dosar',
    status: 'Activ',
    statusVariant: 'success' as const,
    expires: 'Expira in 30 zile'
  },
  {
    name: 'Dr. Sarah Chen',
    level: 'Doar prescriptii si rezultate',
    status: 'Activ',
    statusVariant: 'success' as const,
    expires: 'Expira in 15 zile'
  },
  {
    name: 'MedLab Inc.',
    level: 'Rezultate de laborator',
    status: 'Expirat',
    statusVariant: 'error' as const,
    expires: 'Expirat'
  }
] as const;

const latestEntries = [
  {
    date: '02 feb 2026',
    type: 'Consultatie',
    provider: 'Dr. Smith',
    status: 'Finalizat',
    statusVariant: 'success' as const
  },
  {
    date: '28 ian 2026',
    type: 'Rezultate laborator',
    provider: 'MedLab Inc.',
    status: 'Disponibil',
    statusVariant: 'info' as const
  },
  {
    date: '20 ian 2026',
    type: 'Prescriptie',
    provider: 'Dr. Smith',
    status: 'Activ',
    statusVariant: 'success' as const
  },
  {
    date: '15 ian 2026',
    type: 'Investigatie imagistica',
    provider: 'Imaging Center',
    status: 'Arhivat',
    statusVariant: 'default' as const
  }
] as const;

/** Date demo pentru următoarea programare a pacientului. */
const nextAppointment = {
  doctor: 'Dr. Maria Popescu',
  specialty: 'Cardiologie',
  date: '24 mai 2026',
  time: '10:30',
  location: 'Clinica Centrală'
} as const;

/** Carduri de acțiune rapidă pentru dashboard-ul pacientului. */
const quickActions = [
  { to: '/record', icon: IconDocument, titleKey: 'nav.medicalRecord', descKey: 'dashboard.cardRecordDesc' },
  { to: '/appointments', icon: IconCalendar, titleKey: 'nav.appointments', descKey: 'dashboard.cardAppointmentsDesc' },
  { to: '/prescriptions', icon: IconPrescription, titleKey: 'nav.prescriptions', descKey: 'dashboard.cardPrescriptionsDesc' },
  { to: '/assistant', icon: IconChat, titleKey: 'nav.assistant', descKey: 'dashboard.cardAssistantDesc' }
] as const;

const adminStatCards = [
  { label: 'Total utilizatori', value: '1,247', sub: '+12% fata de perioada anterioara', icon: IconUsers, color: 'text-sky-600 bg-sky-50' },
  { label: 'Pacienti', value: '892', sub: '+8% fata de perioada anterioara', icon: IconPatient, color: 'text-emerald-600 bg-emerald-50' },
  { label: 'Medici', value: '245', sub: '+3% fata de perioada anterioara', icon: IconDoctor, color: 'text-indigo-600 bg-indigo-50' },
  { label: 'Farmacii', value: '110', sub: '+5% fata de perioada anterioara', icon: IconPharmacyPerson, color: 'text-amber-600 bg-amber-50' }
] as const;

const adminAuditEvents = [
  { time: 'acum 10 min', actor: 'admin@medrecord.com', action: 'Utilizator activat', target: 'john.doe@email.com', status: 'Succes', statusVariant: 'success' as const },
  { time: 'acum 25 min', actor: 'dr.smith@hospital.com', action: 'Dosar medical creat', target: 'Pacient PT-2401', status: 'Succes', statusVariant: 'success' as const },
  { time: 'acum 1 ora', actor: 'pharmacy@downtown.com', action: 'Incercare autentificare', target: 'Sistem', status: 'Esec', statusVariant: 'error' as const },
  { time: 'acum 2 ore', actor: 'admin@medrecord.com', action: 'Medic aprobat', target: 'dr.chen@clinic.com', status: 'Succes', statusVariant: 'success' as const }
] as const;

export const Dashboard: React.FC = () => {
  const { user } = useAuth();
  const navigate = useNavigate();
  const { t } = useTranslation();
  const role = (user?.roles[0] ?? 'Patient') as UserRole;

  const [adminData, setAdminData] = useState<AdminDashboardResponse | null>(null);
  const [adminLoading, setAdminLoading] = useState(false);
  const [adminError, setAdminError] = useState<string | null>(null);

  useEffect(() => {
    if (role !== 'Admin') return;
    setAdminLoading(true);
    setAdminError(null);
    getAdminDashboard()
      .then((res) => {
        setAdminData(res);
      })
      .catch((err: any) => {
        // eslint-disable-next-line no-console
        console.error('Failed to load admin dashboard', err);
        setAdminError(err?.response?.data?.message ?? 'Eroare la încărcarea dashboard-ului admin.');
      })
      .finally(() => {
        setAdminLoading(false);
      });
  }, [role]);

  if (role !== 'Patient') {
    if (role === 'Doctor') {
      return (
        <div className="space-y-6">
          <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
            {statCardsDoctor.map((card) => (
              <Card key={card.label} className="p-5">
                <div className="flex items-start justify-between gap-3">
                  <div>
                    <p className="text-sm font-medium text-slate-600">{card.label}</p>
                    <p className="mt-3 text-3xl font-bold text-slate-900">{card.value}</p>
                    <p className={`mt-1 text-sm ${card.subColor}`}>{card.sub}</p>
                  </div>
                  <span className={`inline-flex h-11 w-11 items-center justify-center rounded-xl ${card.color}`}>
                    <card.icon className="h-5 w-5" />
                  </span>
                </div>
              </Card>
            ))}
          </div>

          <div className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_minmax(0,1.9fr)]">
            <Card className="p-5">
              <div className="mb-4">
                <div className="flex items-center justify-between gap-3">
                  <h2 className="text-3xl font-semibold text-slate-900">Sarcini in asteptare</h2>
                  <button
                    type="button"
                    className="whitespace-nowrap text-sm font-medium text-teal-600 hover:underline"
                    onClick={() => navigate('/doctor/patients')}
                  >
                    Vezi toate
                  </button>
                </div>
                <Badge variant="default" className="mt-2 whitespace-nowrap bg-white text-slate-700 border-slate-200">
                  8 sarcini
                </Badge>
              </div>
              <ul className="space-y-3">
                {doctorPendingTasks.map((task) => (
                  <li key={task.title} className="rounded-xl border border-slate-200 bg-white p-3">
                    <div className="flex items-start justify-between gap-2">
                      <p className="text-sm font-semibold text-slate-900">{task.title}</p>
                      <Badge variant={task.priority}>{task.label}</Badge>
                    </div>
                    <p className="mt-1 text-sm text-slate-600">{task.patient}</p>
                    <p className="mt-1 text-xs text-slate-400">{task.time}</p>
                  </li>
                ))}
              </ul>
            </Card>

            <Card className="p-5">
              <div className="mb-4 flex items-center justify-between gap-3">
                <h2 className="text-3xl font-semibold text-slate-900">Intrari recente create</h2>
                <button
                  type="button"
                  className="text-sm font-medium text-teal-600 hover:underline"
                  onClick={() => navigate('/doctor/patients')}
                >
                  Vezi toate
                </button>
              </div>
              <ul className="divide-y divide-slate-100">
                {doctorRecentEntries.map((entry) => (
                  <li key={`${entry.title}-${entry.patient}-${entry.time}`} className="flex items-start justify-between gap-3 py-3">
                    <div className="flex items-start gap-3">
                      <span className="inline-flex h-9 w-9 items-center justify-center rounded-full bg-sky-50 text-sky-600">
                        <IconDocument className="h-4 w-4" />
                      </span>
                      <div>
                        <p className="text-sm font-semibold text-slate-900">{entry.title}</p>
                        <p className="text-sm text-slate-600">{entry.patient}</p>
                      </div>
                    </div>
                    <div className="text-right">
                      <Badge variant={entry.statusVariant}>{entry.status}</Badge>
                      <p className="mt-1 text-xs text-slate-400">{entry.time}</p>
                    </div>
                  </li>
                ))}
              </ul>
            </Card>
          </div>
        </div>
      );
    }

    if (role === 'Admin') {
      const counts = adminData?.counts;
      const pendingApprovals = counts?.pendingApprovalsTotal ?? 0;
      const pendingSummaryParts: string[] = [];
      if ((counts?.pendingDoctors ?? 0) > 0) {
        pendingSummaryParts.push(
          `${counts?.pendingDoctors} ${counts?.pendingDoctors === 1 ? 'medic' : 'medici'}`
        );
      }
      if ((counts?.pendingPharmacies ?? 0) > 0) {
        pendingSummaryParts.push(
          `${counts?.pendingPharmacies} ${counts?.pendingPharmacies === 1 ? 'farmacie' : 'farmacii'}`
        );
      }
      const pendingSummary =
        pendingApprovals > 0
          ? `${pendingSummaryParts.join(', ')} așteaptă verificarea`
          : 'Nicio aprobare în așteptare';

      const securityAlertsCount = adminData?.recentActivity.length ?? 0;

      return (
        <div className="space-y-6">
          <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
            <Card className="p-5">
              <div className="flex items-baseline gap-2">
                <p className="text-4xl font-bold text-slate-900">
                  {adminLoading ? '—' : counts?.totalUsers ?? 0}
                </p>
                <p className="text-base font-medium text-slate-700">Total utilizatori</p>
              </div>
            </Card>
            <Card className="p-5">
              <div className="flex items-baseline gap-2">
                <p className="text-4xl font-bold text-slate-900">
                  {adminLoading ? '—' : counts?.patients ?? 0}
                </p>
                <p className="text-base font-medium text-slate-700">Pacienți</p>
              </div>
            </Card>
            <Card className="p-5">
              <div className="flex items-baseline gap-2">
                <p className="text-4xl font-bold text-slate-900">
                  {adminLoading ? '—' : counts?.doctors ?? 0}
                </p>
                <p className="text-base font-medium text-slate-700">Medici</p>
              </div>
            </Card>
            <Card className="p-5">
              <div className="flex items-baseline gap-2">
                <p className="text-4xl font-bold text-slate-900">
                  {adminLoading ? '—' : counts?.pharmacies ?? 0}
                </p>
                <p className="text-base font-medium text-slate-700">Farmacii</p>
              </div>
            </Card>
          </div>

          <div className="grid gap-4 lg:grid-cols-2">
            <Card className="border-amber-200 bg-amber-50/60 p-5">
              <div className="flex items-start gap-3 pl-4 sm:pl-8">
                <span className="inline-flex h-12 w-12 items-center justify-center rounded-xl bg-amber-100 text-amber-600">
                  <IconShield className="h-6 w-6" />
                </span>
                <div className="flex flex-col gap-2">
                  <div className="flex items-baseline gap-2">
                    <p className="text-4xl font-bold text-amber-600">
                      {adminLoading ? '—' : pendingApprovals}
                    </p>
                    <p className="text-base font-semibold text-amber-700">Aprobări în așteptare</p>
                  </div>
                  <p className="text-sm text-amber-700">{pendingSummary}</p>
                  <button
                    type="button"
                    className="mt-2 rounded-xl bg-amber-500 px-4 py-2 text-sm font-semibold text-white hover:bg-amber-600"
                    onClick={() => navigate('/admin/approvals')}
                  >
                    Revizuiește
                  </button>
                </div>
              </div>
            </Card>

            <Card className="border-red-200 bg-red-50/60 p-5">
              <div className="flex items-start gap-3 pl-4 sm:pl-8">
                <span className="inline-flex h-12 w-12 items-center justify-center rounded-xl bg-red-100 text-red-600">
                  <IconAlert className="h-6 w-6" />
                </span>
                <div className="flex flex-col gap-2">
                  <div className="flex items-baseline gap-2">
                    <p className="text-4xl font-bold text-red-600">
                      {adminLoading ? '—' : securityAlertsCount}
                    </p>
                    <p className="text-base font-semibold text-red-700">Alerte de securitate</p>
                  </div>
                  <p className="text-sm text-red-700">
                    Număr de evenimente de audit recente.
                  </p>
                  <button
                    type="button"
                    className="mt-2 rounded-xl bg-red-500 px-4 py-2 text-sm font-semibold text-white hover:bg-red-600"
                    onClick={() => navigate('/admin/audit')}
                  >
                    Vezi detalii
                  </button>
                </div>
              </div>
            </Card>
          </div>

          <Card className="p-0">
            <div className="flex items-center justify-between border-b border-slate-200 px-5 py-4">
              <div>
                <h2 className="text-xl font-semibold text-slate-900">Evenimente audit recente</h2>
                <p className="text-sm text-slate-600">Ultimele activitati din sistem si actiuni ale utilizatorilor</p>
              </div>
              <button
                type="button"
                className="text-sm font-medium text-teal-600 hover:underline"
                onClick={() => navigate('/admin/audit')}
              >
                Vezi toate jurnalele
              </button>
            </div>
            <div className="overflow-hidden">
              {adminError && (
                <div className="px-5 py-3 text-sm text-red-700 bg-red-50 border-b border-red-200">
                  {adminError}
                </div>
              )}
              <table className="min-w-full divide-y divide-slate-100 text-sm">
                <thead className="bg-slate-50">
                  <tr>
                    <th className="px-5 py-3 text-left text-xs font-semibold uppercase tracking-wide text-slate-500">Timp</th>
                    <th className="px-5 py-3 text-left text-xs font-semibold uppercase tracking-wide text-slate-500">Actor</th>
                    <th className="px-5 py-3 text-left text-xs font-semibold uppercase tracking-wide text-slate-500">Actiune</th>
                    <th className="px-5 py-3 text-left text-xs font-semibold uppercase tracking-wide text-slate-500">Tinta</th>
                    <th className="px-5 py-3 text-right text-xs font-semibold uppercase tracking-wide text-slate-500">Status</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100 bg-white">
                  {adminLoading && !adminData && (
                    <tr>
                      <td className="px-5 py-4 text-sm text-slate-500" colSpan={5}>
                        Se încarcă evenimentele de audit...
                      </td>
                    </tr>
                  )}
                  {!adminLoading && adminData && adminData.recentActivity.length === 0 && (
                    <tr>
                      <td className="px-5 py-4 text-sm text-slate-500" colSpan={5}>
                        Nicio activitate recentă.
                      </td>
                    </tr>
                  )}
                  {adminData &&
                    adminData.recentActivity.map((event) => (
                      <tr key={event.id}>
                        <td className="whitespace-nowrap px-5 py-3 text-slate-700">
                          {new Date(event.timestampUtc).toLocaleString('ro-RO')}
                        </td>
                        <td className="whitespace-nowrap px-5 py-3 text-slate-700">
                          {event.actorEmail ?? event.actorRole ?? '-'}
                        </td>
                        <td className="whitespace-nowrap px-5 py-3 text-slate-700">{event.action}</td>
                        <td className="whitespace-nowrap px-5 py-3 text-slate-700">
                          {event.patientEmail ?? event.entityType ?? '-'}
                        </td>
                        <td className="whitespace-nowrap px-5 py-3 text-right text-xs text-slate-400">
                          {event.ipAddress ?? ''}
                        </td>
                      </tr>
                    ))}
                </tbody>
              </table>
            </div>
          </Card>
        </div>
      );
    }

    return (
      <div className="space-y-6">
        {(role === 'Pharmacy' || role === 'Admin') && (
          <div className="grid gap-4 sm:grid-cols-2">
            <Card className="p-5">
              <div className="flex items-center gap-3">
                <span className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-slate-100 text-slate-600">
                  <IconDashboard className="h-5 w-5" />
                </span>
                <div>
                  <h3 className="font-semibold text-slate-900">Panou</h3>
                  <p className="text-sm text-slate-600">Acceseaza sectiunile principale din meniul lateral.</p>
                </div>
              </div>
            </Card>
          </div>
        )}
      </div>
    );
  }

  return (
    <div className="space-y-10">
      {/* 1. Hero — secțiune luminoasă cu accente teal */}
      <section className="overflow-hidden rounded-3xl border border-teal-100 bg-gradient-to-br from-teal-50 via-white to-white p-6 sm:p-8 lg:p-10">
        <div className="grid gap-8 lg:grid-cols-[1.6fr_1fr] lg:items-center">
          <div>
            <p className="text-xs font-semibold uppercase tracking-wider text-primary">
              {t('dashboard.heroKicker')}
            </p>
            <h1 className="mt-3 text-3xl font-bold tracking-tight text-slate-900 sm:text-4xl">
              {t('dashboard.heroTitle')}
            </h1>
            <p className="mt-3 max-w-xl text-base leading-relaxed text-slate-600 sm:text-lg">
              {t('dashboard.heroSubtitle')}
            </p>
            <div className="mt-7 flex flex-col gap-3 sm:flex-row">
              <Button type="button" onClick={() => navigate('/appointments')}>
                {t('dashboard.heroPrimaryAction')}
              </Button>
              <Button type="button" variant="secondary" onClick={() => navigate('/record')}>
                {t('dashboard.heroSecondaryAction')}
              </Button>
            </div>
          </div>

          {/* Card sumar medical */}
          <div className="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm">
            <p className="text-sm font-semibold text-slate-900">{t('dashboard.healthSummary')}</p>
            <div className="mt-3 flex flex-col divide-y divide-slate-100">
              <div className="flex items-center justify-between gap-3 py-2.5 first:pt-0">
                <span className="flex items-center gap-2 text-sm text-slate-600">
                  <span className="inline-flex h-8 w-8 items-center justify-center rounded-lg bg-teal-50 text-primary">
                    <IconCalendar className="h-4 w-4" />
                  </span>
                  {t('dashboard.nextAppointment')}
                </span>
                <span className="text-sm font-semibold text-slate-900">{nextAppointment.date}</span>
              </div>
              <div className="flex items-center justify-between gap-3 py-2.5">
                <span className="flex items-center gap-2 text-sm text-slate-600">
                  <span className="inline-flex h-8 w-8 items-center justify-center rounded-lg bg-teal-50 text-primary">
                    <IconPrescription className="h-4 w-4" />
                  </span>
                  {t('dashboard.activePrescriptions')}
                </span>
                <span className="text-sm font-semibold text-slate-900">{activePrescriptions.length}</span>
              </div>
              <div className="flex items-center justify-between gap-3 py-2.5 last:pb-0">
                <span className="flex items-center gap-2 text-sm text-slate-600">
                  <span className="inline-flex h-8 w-8 items-center justify-center rounded-lg bg-teal-50 text-primary">
                    <IconDocument className="h-4 w-4" />
                  </span>
                  {t('dashboard.summaryLastEntry')}
                </span>
                <span className="text-sm font-semibold text-slate-900">{latestEntries[0].date}</span>
              </div>
            </div>
          </div>
        </div>
      </section>

      {/* 2. Acțiuni rapide — carduri mari, ușor de scanat */}
      <section>
        <h2 className="mb-5 text-xl font-semibold text-slate-900">{t('dashboard.quickActions')}</h2>
        <div className="grid gap-5 sm:grid-cols-2 lg:grid-cols-4">
          {quickActions.map((action) => (
            <button
              key={action.to}
              type="button"
              onClick={() => navigate(action.to)}
              className="flex h-full flex-col items-start rounded-2xl border border-slate-200 bg-white p-6 text-left shadow-sm transition-all hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md focus:outline-none focus:ring-2 focus:ring-primary/20"
            >
              <span className="inline-flex h-14 w-14 items-center justify-center rounded-2xl bg-teal-50 text-primary">
                <action.icon className="h-7 w-7" />
              </span>
              <h3 className="mt-5 text-lg font-semibold text-slate-900">{t(action.titleKey)}</h3>
              <p className="mt-1.5 text-sm leading-relaxed text-slate-500">{t(action.descKey)}</p>
              <span className="mt-5 inline-flex items-center gap-1 text-sm font-semibold text-primary">
                {t('dashboard.cardOpen')}
                <span aria-hidden="true">→</span>
              </span>
            </button>
          ))}
        </div>
      </section>

      {/* 3. Prezentare generală — programare prioritară + carduri secundare */}
      <section>
        <h2 className="mb-5 text-xl font-semibold text-slate-900">{t('dashboard.overview')}</h2>

        <div className="grid gap-5 lg:grid-cols-3">
          {/* Următoarea programare — panou accentuat */}
          <div className="rounded-2xl border border-teal-100 bg-teal-50/70 p-6 lg:col-span-2">
            <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
              <div className="flex items-start gap-4">
                <span className="inline-flex h-12 w-12 shrink-0 items-center justify-center rounded-xl bg-primary text-white">
                  <IconCalendar className="h-6 w-6" />
                </span>
                <div>
                  <p className="text-sm font-semibold text-primary">{t('dashboard.nextAppointment')}</p>
                  <p className="mt-1 text-lg font-semibold text-slate-900">{nextAppointment.doctor}</p>
                  <p className="text-sm text-slate-600">
                    {nextAppointment.specialty} · {nextAppointment.date} · {nextAppointment.time}
                  </p>
                  <p className="text-sm text-slate-500">{nextAppointment.location}</p>
                </div>
              </div>
              <Button
                type="button"
                variant="secondary"
                className="shrink-0"
                onClick={() => navigate('/appointments')}
              >
                {t('dashboard.viewAppointment')}
              </Button>
            </div>
          </div>

          {/* Acces acordat */}
          <Card className="p-6">
            <div className="mb-4 flex items-center justify-between gap-3">
              <h3 className="text-base font-semibold text-slate-900">{t('dashboard.accessGranted')}</h3>
              <button
                type="button"
                className="text-sm font-medium text-primary hover:underline"
                onClick={() => navigate('/share')}
              >
                {t('common.viewAll')}
              </button>
            </div>
            <ul className="divide-y divide-slate-100">
              {accessGrants.map((grant) => (
                <li key={grant.name} className="flex items-start justify-between gap-3 py-3 first:pt-0 last:pb-0">
                  <div className="min-w-0">
                    <p className="text-sm font-semibold text-slate-900">{grant.name}</p>
                    <p className="mt-0.5 text-xs text-slate-500">{grant.level}</p>
                  </div>
                  <div className="shrink-0 text-right">
                    <Badge variant={grant.statusVariant}>{grant.status}</Badge>
                    <p className="mt-1 text-xs text-slate-400">{grant.expires}</p>
                  </div>
                </li>
              ))}
            </ul>
          </Card>
        </div>

        <div className="mt-5 grid gap-5 lg:grid-cols-3">
          {/* Prescripții active */}
          <Card className="p-6">
            <div className="mb-4 flex items-center justify-between gap-3">
              <div className="flex items-center gap-2">
                <h3 className="text-base font-semibold text-slate-900">{t('dashboard.activePrescriptions')}</h3>
                <Badge variant="success">{t('dashboard.prescriptionsActiveBadge')}</Badge>
              </div>
              <button
                type="button"
                className="text-sm font-medium text-primary hover:underline"
                onClick={() => navigate('/prescriptions')}
              >
                {t('common.viewAll')}
              </button>
            </div>
            <ul className="divide-y divide-slate-100">
              {activePrescriptions.map((rx) => (
                <li key={rx.name} className="flex items-start gap-3 py-3 first:pt-0 last:pb-0">
                  <span className="inline-flex h-9 w-9 shrink-0 items-center justify-center rounded-lg bg-teal-50 text-primary">
                    <IconPrescription className="h-4 w-4" />
                  </span>
                  <div className="min-w-0">
                    <p className="text-sm font-semibold text-slate-900">{rx.name}</p>
                    <p className="text-sm text-slate-500">{rx.dosage}</p>
                    <p className="mt-0.5 text-xs text-slate-400">{rx.refills}</p>
                  </div>
                </li>
              ))}
            </ul>
          </Card>

          {/* Ultimele înregistrări */}
          <Card className="p-6">
            <div className="mb-4 flex items-center justify-between gap-3">
              <h3 className="text-base font-semibold text-slate-900">{t('dashboard.latestEntries')}</h3>
              <button
                type="button"
                className="text-sm font-medium text-primary hover:underline"
                onClick={() => navigate('/timeline')}
              >
                {t('common.viewAll')}
              </button>
            </div>
            <ul className="divide-y divide-slate-100">
              {latestEntries.map((entry) => (
                <li
                  key={`${entry.date}-${entry.type}-${entry.provider}`}
                  className="flex items-center justify-between gap-3 py-3 first:pt-0 last:pb-0"
                >
                  <div className="min-w-0">
                    <p className="text-sm font-semibold text-slate-900">{entry.type}</p>
                    <p className="mt-0.5 text-xs text-slate-500">
                      {entry.provider} · {entry.date}
                    </p>
                  </div>
                  <Badge variant={entry.statusVariant}>{entry.status}</Badge>
                </li>
              ))}
            </ul>
          </Card>

          {/* Activitate recentă */}
          <Card className="p-6">
            <div className="mb-4 flex items-center justify-between gap-3">
              <h3 className="text-base font-semibold text-slate-900">{t('dashboard.recentActivity')}</h3>
              <button
                type="button"
                className="text-sm font-medium text-primary hover:underline"
                onClick={() => navigate('/timeline')}
              >
                {t('common.viewAll')}
              </button>
            </div>
            <ul className="divide-y divide-slate-100">
              {recentActivity.map((item) => (
                <li key={item.title} className="flex items-start gap-3 py-3 first:pt-0 last:pb-0">
                  <span className={`inline-flex h-9 w-9 shrink-0 items-center justify-center rounded-lg ${item.color}`}>
                    <item.icon className="h-4 w-4" />
                  </span>
                  <div className="min-w-0">
                    <p className="text-sm font-semibold text-slate-900">{item.title}</p>
                    <p className="text-sm text-slate-500">{item.description}</p>
                    <p className="mt-0.5 text-xs text-slate-400">{item.time}</p>
                  </div>
                </li>
              ))}
            </ul>
          </Card>
        </div>
      </section>
    </div>
  );
};
