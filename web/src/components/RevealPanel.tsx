import type { ItemReveal, MatchResult } from '../api/guided';
import { t } from '../i18n';
import { describeAssumption, describeField, formatAnswer } from '../guided/format';

function FieldList({ match }: { match: MatchResult }) {
  return (
    <ul className="field-list">
      {match.fields.map((field) => (
        <li key={field.field} className={field.matched ? 'field-list__item field-list__item--ok' : 'field-list__item field-list__item--off'}>
          {describeField(field)}
        </li>
      ))}
    </ul>
  );
}

/** Our suggestion, the walkthrough note and warnings, shown once the user answered or skipped. */
export function RevealPanel({ reveal }: { reveal: ItemReveal }) {
  const note = reveal.walkthrough;
  return (
    <div className="reveal">
      {reveal.warnings.map((warning) => (
        <p key={warning.kind} role="alert" className="reveal__warning">
          {t('warning.droppedAttributes', { columns: warning.columns.join(', ') })}
        </p>
      ))}

      <section className="reveal__section" aria-labelledby="reveal-suggestion">
        <h4 id="reveal-suggestion" className="reveal__heading">
          {t('reveal.suggestion')}
        </h4>
        <p className="reveal__answer">{formatAnswer(reveal.suggestion.proposedValue)}</p>
        <p className="reveal__reason">
          <span className="badge badge--muted">{reveal.suggestion.rule}</span> {reveal.suggestion.provenance.evidence[0]?.description}
        </p>
        <FieldList match={reveal.suggestionMatch} />
      </section>

      {note && (
        <section className="reveal__section" aria-labelledby="reveal-walkthrough">
          <h4 id="reveal-walkthrough" className="reveal__heading">
            {t('reveal.walkthrough')}
          </h4>
          {note.available && note.expected && note.match ? (
            <>
              <p className="reveal__answer">{formatAnswer(note.expected)}</p>
              <FieldList match={note.match} />
              <p className="reveal__explanation">{note.explanation}</p>
              {note.assumptions.map((assumption) => (
                <p key={`${assumption.step}:${assumption.targetId}`} className="reveal__assumption">
                  {describeAssumption(assumption)}
                </p>
              ))}
            </>
          ) : (
            <p className="reveal__explanation">{t('reveal.noNote')}</p>
          )}
        </section>
      )}
    </div>
  );
}
