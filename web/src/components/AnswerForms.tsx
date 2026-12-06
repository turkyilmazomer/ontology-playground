import { useState, type SyntheticEvent } from 'react';
import type { Characteristic, DecisionValue, Direction, RelationshipFacts } from '../api/guided';
import type { TableRole } from '../api/types';
import { t } from '../i18n';
import { roleLabel, tokenLabel } from '../guided/format';

interface FormProps {
  current: DecisionValue | null;
  disabled: boolean;
  submitLabel: string;
  onSubmit: (answer: Partial<DecisionValue>) => void;
}

const roles: readonly TableRole[] = ['concept', 'linkTable', 'enumeration'];
const characteristics: readonly Characteristic[] = ['functional', 'inverseFunctional', 'transitive', 'symmetric'];

function prevent(event: SyntheticEvent<HTMLFormElement>, submit: () => void) {
  event.preventDefault();
  submit();
}

export function ClassifyForm({ current, disabled, submitLabel, onSubmit }: FormProps) {
  const [role, setRole] = useState<TableRole | null>(current?.role ?? null);
  return (
    <form
      className="answer-form"
      onSubmit={(event) => {
        prevent(event, () => {
          if (role) onSubmit({ role });
        });
      }}
    >
      <fieldset disabled={disabled}>
        <legend>{t('form.role.legend')}</legend>
        {roles.map((candidate) => (
          <label key={candidate} className="answer-form__choice">
            <input
              type="radio"
              name="role"
              value={candidate}
              checked={role === candidate}
              onChange={() => {
                setRole(candidate);
              }}
            />
            <span>
              <strong>{roleLabel(candidate)}</strong> — {t(`form.role.hint.${candidate}`)}
            </span>
          </label>
        ))}
      </fieldset>
      <button type="submit" className="button button--primary" disabled={disabled || !role}>
        {submitLabel}
      </button>
    </form>
  );
}

interface NameFormProps extends FormProps {
  /** Column labels the AI suggested; offered as attribute labels. */
  suggestedColumnLabels: Record<string, string> | null;
}

export function NameForm({ current, disabled, submitLabel, onSubmit, suggestedColumnLabels }: NameFormProps) {
  const columnLabels = current?.name?.columnLabels ?? suggestedColumnLabels;
  const [useColumnLabels, setUseColumnLabels] = useState(Boolean(current?.name?.columnLabels));
  const [label, setLabel] = useState(current?.name?.label ?? '');
  const [description, setDescription] = useState(current?.name?.description ?? '');
  const [synonyms, setSynonyms] = useState(current?.name?.synonyms.join(', ') ?? '');
  return (
    <form
      className="answer-form"
      onSubmit={(event) => {
        prevent(event, () => {
          onSubmit({
            name: {
              label,
              description: description.trim() === '' ? null : description,
              synonyms: synonyms.split(',').map((synonym) => synonym.trim()).filter((synonym) => synonym !== ''),
              columnLabels: useColumnLabels && columnLabels ? columnLabels : null,
            },
          });
        });
      }}
    >
      <fieldset disabled={disabled}>
        <label className="answer-form__field">
          {t('form.name.label')}
          <input
            value={label}
            onChange={(event) => {
              setLabel(event.target.value);
            }}
            required
          />
        </label>
        <label className="answer-form__field">
          {t('form.name.description')}
          <textarea
            rows={2}
            value={description}
            onChange={(event) => {
              setDescription(event.target.value);
            }}
          />
        </label>
        <label className="answer-form__field">
          {t('form.name.synonyms')}
          <input
            value={synonyms}
            placeholder={t('form.name.synonymsHint')}
            onChange={(event) => {
              setSynonyms(event.target.value);
            }}
          />
        </label>
        {columnLabels && Object.keys(columnLabels).length > 0 && (
          <div className="answer-form__group">
            <label className="answer-form__check">
              <input
                type="checkbox"
                checked={useColumnLabels}
                onChange={(event) => {
                  setUseColumnLabels(event.target.checked);
                }}
              />
              {t('form.name.columnLabels')}
            </label>
            <span className="panel__hint">{t('form.name.columnLabelsHint')}</span>
            <ul className="answer-form__labels">
              {Object.entries(columnLabels).map(([column, columnLabel]) => (
                <li key={column}>
                  <code>{column}</code> → {columnLabel}
                </li>
              ))}
            </ul>
          </div>
        )}
      </fieldset>
      <button type="submit" className="button button--primary" disabled={disabled || label.trim() === ''}>
        {submitLabel}
      </button>
    </form>
  );
}

interface RelationshipFormProps extends FormProps {
  facts: RelationshipFacts;
}

export function RelationshipForm({ current, disabled, submitLabel, onSubmit, facts }: RelationshipFormProps) {
  const value = current?.relationship;
  const [name, setName] = useState(value?.name ?? '');
  const [direction, setDirection] = useState<Direction>(value?.direction ?? 'forward');
  const [chosen, setChosen] = useState<Characteristic[]>(value?.characteristics ?? []);
  const [inferChain, setInferChain] = useState(value?.inferChain ?? false);
  const [inverse, setInverse] = useState(value?.inverse ?? '');

  const toggle = (characteristic: Characteristic) => {
    setChosen((previous) =>
      previous.includes(characteristic) ? previous.filter((item) => item !== characteristic) : [...previous, characteristic],
    );
  };

  return (
    <form
      className="answer-form"
      onSubmit={(event) => {
        prevent(event, () => {
          onSubmit({
            relationship: {
              name,
              direction,
              characteristics: chosen,
              inferChain: facts.selfReference && inferChain,
              inverse: inverse.trim() === '' ? null : inverse,
            },
          });
        });
      }}
    >
      <fieldset disabled={disabled}>
        <label className="answer-form__field">
          {t('form.relationship.name')}
          <input
            value={name}
            onChange={(event) => {
              setName(event.target.value);
            }}
            required
          />
        </label>
        <label className="answer-form__field">
          {t('form.relationship.direction')}
          <select
            value={direction}
            onChange={(event) => {
              setDirection(event.target.value as Direction);
            }}
          >
            <option value="forward">{`${facts.fromLabel} → ${facts.toLabel}`}</option>
            <option value="reverse">{`${facts.toLabel} → ${facts.fromLabel}`}</option>
          </select>
        </label>
        <div className="answer-form__group" role="group" aria-label={t('form.relationship.characteristics')}>
          <span className="answer-form__group-label">{t('form.relationship.characteristics')}</span>
          {characteristics.map((characteristic) => (
            <label key={characteristic} className="answer-form__check">
              <input
                type="checkbox"
                checked={chosen.includes(characteristic)}
                onChange={() => {
                  toggle(characteristic);
                }}
              />
              {tokenLabel(characteristic)}
            </label>
          ))}
          {facts.selfReference && (
            <label className="answer-form__check">
              <input
                type="checkbox"
                checked={inferChain}
                onChange={(event) => {
                  setInferChain(event.target.checked);
                }}
              />
              {t('characteristic.inferChain')}
            </label>
          )}
        </div>
        <label className="answer-form__field">
          {t('form.relationship.inverse')}
          <input
            value={inverse}
            placeholder={t('form.relationship.inverseHint')}
            onChange={(event) => {
              setInverse(event.target.value);
            }}
          />
        </label>
      </fieldset>
      <button type="submit" className="button button--primary" disabled={disabled || name.trim() === ''}>
        {submitLabel}
      </button>
    </form>
  );
}
