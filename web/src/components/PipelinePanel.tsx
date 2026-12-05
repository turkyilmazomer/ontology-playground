import { t, type MessageKey } from '../i18n';
import type { PipelineState } from '../state/pipelineReducer';
import { PipelineProgress } from './PipelineProgress';

const steps: readonly MessageKey[] = [
  'step.classifyTables',
  'step.nameConcepts',
  'step.defineRelationships',
  'step.defineMetrics',
  'step.askQuestions',
  'step.breakIt',
];

interface PipelinePanelProps {
  pipeline: PipelineState | null;
  connectionLost: boolean;
}

/** Left panel: pipeline progress and the six guided steps (unlocked in later milestones). */
export function PipelinePanel({ pipeline, connectionLost }: PipelinePanelProps) {
  return (
    <aside className="panel panel--pipeline" aria-labelledby="pipeline-title">
      <h2 id="pipeline-title" className="panel__title">
        {t('pipeline.title')}
      </h2>
      {pipeline ? (
        <PipelineProgress pipeline={pipeline} connectionLost={connectionLost} />
      ) : (
        <p className="panel__hint">{t('pipeline.hint')}</p>
      )}
      <h2 className="panel__title panel__title--spaced">{t('steps.title')}</h2>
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
