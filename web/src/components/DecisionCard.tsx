import type { DecisionValue, GuidedStep, StepItem } from '../api/guided';
import { t } from '../i18n';
import { roleLabel } from '../guided/format';
import { ClassifyForm, NameForm, RelationshipForm } from './AnswerForms';
import { RevealPanel } from './RevealPanel';

interface DecisionCardProps {
  step: GuidedStep;
  item: StepItem;
  editable: boolean;
  busy: boolean;
  error: string | null;
  onSubmit: (answer: Partial<DecisionValue>) => void;
  onSkip: () => void;
}

function Facts({ item }: { item: StepItem }) {
  if (item.relationship) {
    const facts = item.relationship;
    return (
      <dl className="facts">
        <div>
          <dt>{t('facts.connects')}</dt>
          <dd>
            {facts.fromLabel} → {facts.toLabel}
          </dd>
        </div>
        <div>
          <dt>{item.kind === 'linkTable' ? t('facts.linkColumns') : t('facts.foreignKey')}</dt>
          <dd>
            <code>{facts.columns.join(', ')}</code>
          </dd>
        </div>
        {facts.selfReference && <p className="facts__note">{t('facts.selfReference')}</p>}
        {facts.targetIsEnumeration && <p className="facts__note">{t('facts.enumerationTarget')}</p>}
        {facts.inferred && <p className="facts__note">{t('facts.inferred')}</p>}
      </dl>
    );
  }
  const table = item.table;
  if (!table) return null;
  return (
    <div className="facts">
      <p className="facts__meta">
        {t('detail.rows', { value: table.rowCount.toLocaleString('en-US') })}
        {table.role !== 'concept' && <> · {roleLabel(table.role)}</>}
      </p>
      <ul className="facts__columns">
        {table.columns.map((column) => (
          <li key={column.name}>
            <code>{column.name}</code> <span className="facts__type">{column.declaredType}</span>
            {column.primaryKey && <span className="badge">{t('column.primaryKey')}</span>}
            {column.foreignKey && <span className="badge badge--muted">{t('column.foreignKey')}</span>}
          </li>
        ))}
      </ul>
      {table.outgoing.length > 0 && <p className="facts__meta">{t('facts.references', { list: table.outgoing.join('; ') })}</p>}
      {table.incoming.length > 0 && <p className="facts__meta">{t('facts.referencedBy', { list: table.incoming.join(', ') })}</p>}
    </div>
  );
}

/** Decide → see our suggestion → read the walkthrough note. */
export function DecisionCard({ step, item, editable, busy, error, onSubmit, onSkip }: DecisionCardProps) {
  const pending = item.status === 'pending';
  const formProps = {
    current: item.answer,
    disabled: !editable || busy,
    submitLabel: pending ? t('form.submit') : t('form.update'),
    onSubmit,
  };

  return (
    <article className="decision-card" aria-labelledby="decision-card-title">
      <h3 id="decision-card-title" className="decision-card__title">
        {item.targetId}
      </h3>
      <Facts item={item} />
      <div key={`${item.targetId}:${item.status}`}>
        {step === 'classifyTables' && <ClassifyForm {...formProps} />}
        {step === 'nameConcepts' && <NameForm {...formProps} suggestedColumnLabels={item.reveal?.llmSuggestion?.proposedValue.name?.columnLabels ?? null} />}
        {step === 'defineRelationships' && item.relationship && <RelationshipForm {...formProps} facts={item.relationship} />}
      </div>
      {pending && editable && (
        <button type="button" className="button decision-card__skip" disabled={busy} onClick={onSkip}>
          {t('form.showSuggestion')}
        </button>
      )}
      {error && (
        <p role="alert" className="decision-card__error">
          {error}
        </p>
      )}
      {item.status === 'skipped' && <p className="panel__hint">{t('reveal.skippedNote')}</p>}
      {item.reveal && <RevealPanel reveal={item.reveal} />}
    </article>
  );
}
