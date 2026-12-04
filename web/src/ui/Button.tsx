import React from 'react';

type ButtonVariant = 'primary' | 'secondary' | 'outline' | 'ghost' | 'destructive';

interface ButtonProps extends React.ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: ButtonVariant;
  loading?: boolean;
  size?: 'sm' | 'md';
}

export const Button: React.FC<ButtonProps> = ({
  children, variant = 'primary', size = 'md', loading, disabled, className, ...rest
}) => {
  const base =
    'inline-flex items-center justify-center rounded-xl font-semibold transition-colors focus:outline-none focus:ring-2 focus:ring-primary/20 focus:ring-offset-2 disabled:opacity-60 disabled:cursor-not-allowed';

  const padding = size === 'sm' ? 'px-3 py-1.5 text-xs' : 'px-4 py-2.5 text-sm';
  const variants: Record<ButtonVariant, string> = {
    primary: 'bg-primary text-white hover:bg-primaryDark',
    secondary: 'border border-slate-200 bg-white text-slate-700 hover:bg-slate-50',
    outline: 'border border-slate-200 bg-transparent text-slate-700 hover:bg-slate-50',
    ghost: 'bg-transparent text-slate-700 hover:bg-slate-100',
    destructive: 'bg-red-600 text-white hover:bg-red-700 focus:ring-red-500/20'
  };

  return (
    <button {...rest} className={`${base} ${padding} ${variants[variant]} ${className ?? ''}`} disabled={loading || disabled}>
      {loading && (
        <span className="mr-2 h-4 w-4 animate-spin rounded-full border-2 border-current border-t-transparent" />
      )}
      {children}
    </button>
  );
};

