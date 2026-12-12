import { AlertCircle, WifiOff } from 'lucide-react';
import { extractErrorMessages } from '../api/client';

interface ErrorAlertProps {
  error: unknown;
  onRetry?: () => void;
  className?: string;
}

export function ErrorAlert({ error, onRetry, className = '' }: ErrorAlertProps) {
  if (!error) return null;

  const { title, details, isNetworkError } = extractErrorMessages(error);
  const Icon = isNetworkError ? WifiOff : AlertCircle;

  return (
    <div
      role="alert"
      className={`rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-900 ${className}`}
    >
      <div className="flex items-start justify-between gap-3">
        <div className="flex items-start gap-2.5">
          <Icon className="h-5 w-5 text-red-600 shrink-0 mt-0.5" />
          <div>
            <p className="font-medium">{title}</p>
            {details.length > 0 && (
              <ul className="mt-1 list-disc list-inside space-y-0.5 text-red-800">
                {details.map((detail) => (
                  <li key={detail}>{detail}</li>
                ))}
              </ul>
            )}
          </div>
        </div>
        {onRetry && (
          <button
            type="button"
            onClick={onRetry}
            className="shrink-0 rounded-md border border-red-300 bg-white px-2.5 py-1 text-xs font-medium text-red-800 hover:bg-red-100 cursor-pointer"
          >
            Retry
          </button>
        )}
      </div>
    </div>
  );
}
