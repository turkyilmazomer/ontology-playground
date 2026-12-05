import { t } from '../i18n';

/** Right panel: details of the selected concept or relationship. */
export function DetailPanel() {
  return (
    <aside className="panel panel--detail" aria-labelledby="detail-title">
      <h2 id="detail-title" className="panel__title">
        {t('detail.title')}
      </h2>
      <p className="panel__hint">{t('detail.empty')}</p>
    </aside>
  );
}
