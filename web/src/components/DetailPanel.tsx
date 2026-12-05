import type { Ontology, Schema } from '../api/types';
import { t } from '../i18n';
import { ClassDetails } from './ClassDetails';

interface DetailPanelProps {
  ontology: Ontology | null;
  schema: Schema | null;
  selectedClassId: string | null;
}

/** Right panel: details of the selected concept. */
export function DetailPanel({ ontology, schema, selectedClassId }: DetailPanelProps) {
  const ontClass = ontology?.classes.find((candidate) => candidate.id === selectedClassId);
  const table = schema?.tables.find((candidate) => candidate.name === ontClass?.sourceTable);

  return (
    <aside className="panel panel--detail" aria-labelledby="detail-title">
      <h2 id="detail-title" className="panel__title">
        {t('detail.title')}
      </h2>
      {ontClass && schema ? (
        <ClassDetails ontClass={ontClass} table={table} foreignKeys={schema.foreignKeys} />
      ) : (
        <p className="panel__hint">{t('detail.empty')}</p>
      )}
    </aside>
  );
}
