import { t, type MessageKey } from '../i18n';

const steps: readonly MessageKey[] = [
  'step.classifyTables',
  'step.nameConcepts',
  'step.defineRelationships',
  'step.defineMetrics',
  'step.askQuestions',
  'step.breakIt',
];

/** Left panel: the six guided steps (inactive until a session starts). */
export function PipelinePanel() {
  return (
    <aside className="panel panel--pipeline" aria-labelledby="pipeline-title">
      <h2 id="pipeline-title" className="panel__title">
        {t('pipeline.title')}
      </h2>
      <p className="panel__hint">{t('pipeline.hint')}</p>
      <ol className="step-list">
        {steps.map((key, index) => (
          <li key={key} className="step-list__item" aria-disabled="true">
            <span className="step-list__number">{index + 1}</span>
            {t(key)}
          </li>
        ))}
      </ol>
    </aside>
  );
}
