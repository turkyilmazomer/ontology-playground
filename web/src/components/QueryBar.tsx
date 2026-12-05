import type { SyntheticEvent } from 'react';
import { t } from '../i18n';

/** Bottom bar for natural-language questions (wired up in M5). */
export function QueryBar() {
  const handleSubmit = (event: SyntheticEvent<HTMLFormElement>) => {
    event.preventDefault();
  };

  return (
    <form className="query-bar" onSubmit={handleSubmit} aria-label={t('query.label')}>
      <label htmlFor="query-input" className="visually-hidden">
        {t('query.label')}
      </label>
      <input
        id="query-input"
        className="query-bar__input"
        type="text"
        placeholder={t('query.placeholder')}
        disabled
      />
      <button className="query-bar__submit" type="submit" disabled>
        {t('query.submit')}
      </button>
    </form>
  );
}
