import { t } from '../i18n';

/** Center panel: the ontology graph canvas (Cytoscape arrives in M1). */
export function GraphPanel() {
  return (
    <main className="panel panel--graph" aria-labelledby="graph-title">
      <h2 id="graph-title" className="panel__title visually-hidden">
        {t('graph.title')}
      </h2>
      <div className="empty-state">{t('graph.empty')}</div>
    </main>
  );
}
