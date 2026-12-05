import type { StepItem, StepView } from '../api/guided';
import { t } from '../i18n';

interface StepPanelProps {
  step: StepView;
  selectedTarget: string | null;
  busy: boolean;
  onSelect: (targetId: string) => void;
  onComplete: () => void;
}

function itemMarker(item: StepItem): { className: string; label: string } {
  if (item.status === 'pending') return { className: 'pending', label: t('itemStatus.pending') };
  if (item.status === 'skipped') return { className: 'skipped', label: t('itemStatus.skipped') };
  if (item.firstAnswerMatched === true) return { className: 'matched', label: t('itemStatus.matched') };
  if (item.firstAnswerMatched === false) return { className: 'differs', label: t('itemStatus.differs') };
  return { className: 'decided', label: t('itemStatus.decided') };
}

function itemCaption(item: StepItem): string | null {
  const relationship = item.relationship;
  return relationship ? `${relationship.fromLabel} → ${relationship.toLabel}` : null;
}

/** Intro, score and items of the viewed step, plus the button that completes it. */
export function StepPanel({ step, selectedTarget, busy, onSelect, onComplete }: StepPanelProps) {
  const counter = step.counter;
  const allAnswered = counter.answered === counter.total;
  const counterText = t(counter.basis === 'walkthrough' ? 'counter.walkthrough' : 'counter.suggestion', {
    matched: counter.matched,
    compared: counter.compared,
  });

  return (
    <section className="step-panel" aria-labelledby="step-panel-title">
      <h3 id="step-panel-title" className="step-panel__title">
        {t(`guidedStep.${step.step}`)}
      </h3>
      {step.intro && <p className="panel__hint">{step.intro}</p>}
      <p className="step-panel__counter" aria-live="polite">
        {counterText}
        {counter.skipped > 0 && <> · {t('counter.skipped', { count: counter.skipped })}</>}
        <> · {t('counter.answered', { answered: counter.answered, total: counter.total })}</>
      </p>
      <ul className="item-list">
        {step.items.map((item) => {
          const marker = itemMarker(item);
          const caption = itemCaption(item);
          return (
            <li key={item.targetId}>
              <button
                type="button"
                className={`item-list__item${selectedTarget === item.targetId ? ' item-list__item--selected' : ''}`}
                aria-pressed={selectedTarget === item.targetId}
                onClick={() => {
                  onSelect(item.targetId);
                }}
              >
                <span className={`item-marker item-marker--${marker.className}`} aria-hidden="true" />
                <span className="item-list__text">
                  <span className="item-list__name">{item.targetId}</span>
                  {caption && <span className="item-list__caption">{caption}</span>}
                </span>
                <span className="visually-hidden"> ({marker.label})</span>
              </button>
            </li>
          );
        })}
      </ul>
      {step.status === 'current' ? (
        <button type="button" className="button button--primary step-panel__complete" disabled={!allAnswered || busy} onClick={onComplete}>
          {t('step.complete')}
        </button>
      ) : (
        <p className="panel__hint">{t('step.completedReadOnly')}</p>
      )}
    </section>
  );
}
