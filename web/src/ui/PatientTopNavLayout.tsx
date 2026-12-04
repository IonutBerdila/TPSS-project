import React, { useState } from 'react';
import { NavLink, useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { useAuth } from '../app/auth/AuthContext';
import { RoleBadge } from './RoleBadge';
import { LanguageSelector } from './LanguageSelector';
import { IconPulse } from './Icons';

/**
 * Layout pentru pacienți: navigație orizontală în partea de sus, în stilul unui
 * portal medical clasic. Celelalte roluri (Doctor/Admin/Farmacie) folosesc în
 * continuare layout-ul cu bară laterală din AppShell.
 */

interface PatientNavItem {
  to: string;
  /** Cheie i18n existentă din namespace-ul nav.* */
  labelKey: string;
}

const PATIENT_NAV_ITEMS: PatientNavItem[] = [
  { to: '/dashboard', labelKey: 'nav.dashboard' },
  { to: '/record', labelKey: 'nav.medicalRecord' },
  { to: '/timeline', labelKey: 'nav.history' },
  { to: '/prescriptions', labelKey: 'nav.prescriptions' },
  { to: '/appointments', labelKey: 'nav.appointments' },
  { to: '/share', labelKey: 'nav.accessSharing' },
  { to: '/assistant', labelKey: 'nav.assistant' }
];

interface PatientTopNavLayoutProps {
  children: React.ReactNode;
}

export const PatientTopNavLayout: React.FC<PatientTopNavLayoutProps> = ({ children }) => {
  const { user, logout } = useAuth();
  const navigate = useNavigate();
  const { t } = useTranslation();
  const [menuOpen, setMenuOpen] = useState(false);

  const role = user?.roles[0];
  const initials = user?.email?.slice(0, 2).toUpperCase() ?? '?';

  const handleLogout = () => {
    logout();
    navigate('/login', { replace: true });
  };

  return (
    <div className="min-h-screen bg-slate-50">
      <header className="sticky top-0 z-40 border-b border-slate-200 bg-white">
        <div className="mx-auto flex h-16 w-full max-w-7xl items-center justify-between gap-4 px-4 md:px-6">
          {/* Logo */}
          <button
            type="button"
            onClick={() => navigate('/dashboard')}
            className="flex shrink-0 items-center gap-2"
            aria-label="MedRecord"
          >
            <IconPulse className="text-primary" />
            <span className="text-lg font-bold tracking-tight text-slate-900">MedRecord</span>
          </button>

          {/* Navigație orizontală — desktop */}
          <nav className="hidden flex-1 items-center justify-center gap-1 lg:flex">
            {PATIENT_NAV_ITEMS.map((item) => (
              <NavLink
                key={item.to}
                to={item.to}
                end={item.to === '/dashboard'}
                className={({ isActive }) =>
                  [
                    'whitespace-nowrap rounded-lg px-3 py-2 text-sm font-medium transition-colors',
                    isActive
                      ? 'bg-teal-50 text-primary'
                      : 'text-slate-600 hover:bg-slate-100 hover:text-slate-900'
                  ].join(' ')
                }
              >
                {t(item.labelKey)}
              </NavLink>
            ))}
          </nav>

          {/* Controale dreapta */}
          <div className="flex shrink-0 items-center gap-1.5 sm:gap-2">
            <LanguageSelector />
            <button
              type="button"
              className="relative rounded-lg p-2 text-slate-500 hover:bg-slate-100 hover:text-slate-700"
              aria-label={t('topbar.notifications')}
            >
              <svg className="h-5 w-5" viewBox="0 0 24 24" fill="none" stroke="currentColor">
                <path
                  d="M15 17h5l-1.4-1.4a2 2 0 0 1-.6-1.4V11a6 6 0 1 0-12 0v3.2a2 2 0 0 1-.6 1.4L4 17h5"
                  strokeWidth={1.8}
                  strokeLinecap="round"
                  strokeLinejoin="round"
                />
                <path
                  d="M9.5 17a2.5 2.5 0 0 0 5 0"
                  strokeWidth={1.8}
                  strokeLinecap="round"
                  strokeLinejoin="round"
                />
              </svg>
              <span className="absolute right-1.5 top-1.5 h-2 w-2 rounded-full bg-red-500" />
            </button>
            <span className="hidden sm:block h-8 w-px bg-slate-200" aria-hidden />
            <span className="hidden sm:inline-flex h-8 w-8 items-center justify-center rounded-full bg-slate-200 text-xs font-semibold text-slate-700">
              {initials}
            </span>
            {role && (
              <span className="hidden sm:inline-flex">
                <RoleBadge role={role} />
              </span>
            )}
            <button
              type="button"
              onClick={handleLogout}
              className="rounded-lg p-2 text-slate-500 hover:bg-slate-100 hover:text-slate-700"
              aria-label={t('topbar.logout')}
            >
              <svg className="h-5 w-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M17 16l4-4m0 0l-4-4m4 4H7m6 4v1a3 3 0 01-3 3H6a3 3 0 01-3-3V7a3 3 0 013-3h4a3 3 0 013 3v1z" />
              </svg>
            </button>
            {/* Buton meniu — mobil/tabletă */}
            <button
              type="button"
              onClick={() => setMenuOpen((open) => !open)}
              className="rounded-lg p-2 text-slate-600 hover:bg-slate-100 lg:hidden"
              aria-label={menuOpen ? t('topbar.closeMenu') : t('topbar.openMenu')}
              aria-expanded={menuOpen}
            >
              {menuOpen ? (
                <svg className="h-5 w-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
                </svg>
              ) : (
                <svg className="h-5 w-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M4 6h16M4 12h16M4 18h16" />
                </svg>
              )}
            </button>
          </div>
        </div>

        {/* Navigație — meniu mobil/tabletă */}
        {menuOpen && (
          <nav className="border-t border-slate-200 bg-white lg:hidden">
            <div className="mx-auto flex w-full max-w-7xl flex-col gap-1 px-4 py-3 md:px-6">
              {PATIENT_NAV_ITEMS.map((item) => (
                <NavLink
                  key={item.to}
                  to={item.to}
                  end={item.to === '/dashboard'}
                  onClick={() => setMenuOpen(false)}
                  className={({ isActive }) =>
                    [
                      'block rounded-lg px-3 py-2.5 text-sm font-medium transition-colors',
                      isActive
                        ? 'bg-teal-50 text-primary'
                        : 'text-slate-700 hover:bg-slate-100'
                    ].join(' ')
                  }
                >
                  {t(item.labelKey)}
                </NavLink>
              ))}
            </div>
          </nav>
        )}
      </header>

      <main className="mx-auto w-full max-w-7xl px-4 py-8 md:px-6">{children}</main>
    </div>
  );
};
