import { useEffect, useState } from 'react';
import { t } from '../i18n';

type Status = 'checking' | 'online' | 'offline';

/** Small indicator that pings the API's /health endpoint once on load. */
export function ApiStatus() {
  const [status, setStatus] = useState<Status>('checking');

  useEffect(() => {
    const controller = new AbortController();
    fetch('/health', { signal: controller.signal })
      .then((response) => {
        setStatus(response.ok ? 'online' : 'offline');
      })
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          console.warn('API health check failed', error);
          setStatus('offline');
        }
      });
    return () => {
      controller.abort();
    };
  }, []);

  return (
    <output className={`api-status api-status--${status}`} aria-live="polite">
      <span className="api-status__dot" aria-hidden="true" />
      {t('api.status.label')}: {t(`api.status.${status}`)}
    </output>
  );
}
