import type { Premise, Why } from '../api/knowledgeGraph';
import { isMessageKey, t } from '../i18n';

interface WhyPanelProps {
  why: Why | null;
  loading: boolean;
  error: string | null;
  onExplain: (tripleId: string) => void;
  onClose: () => void;
}

const prefixes: readonly (readonly [string, string])[] = [
  ['http://www.w3.org/1999/02/22-rdf-syntax-ns#', 'rdf:'],
  ['http://www.w3.org/2000/01/rdf-schema#', 'rdfs:'],
  ['http://www.w3.org/2002/07/owl#', 'owl:'],
  ['http://www.w3.org/2004/02/skos/core#', 'skos:'],
  ['http://www.w3.org/2001/XMLSchema#', 'xsd:'],
];

/** A readable label: the server's label, or the IRI with a standard vocabulary prefix (rdf:type, owl:TransitiveProperty). */
export function label(why: Why, iri: string): string {
  const known = why.labels[iri];
  if (known && known !== iri) return known;
  const prefix = prefixes.find(([namespace]) => iri.startsWith(namespace));
  return prefix ? prefix[1] + iri.slice(prefix[0].length) : iri;
}

/** The rule's explanation from the UI resources, with the parameters as labels. */
export function ruleExplanation(why: Why): string {
  const values = Object.fromEntries(Object.entries(why.parameters).map(([name, iri]) => [name, label(why, iri)]));
  const key = `rule.${why.rule}.explanation`;
  return isMessageKey(key) ? t(key, values) : why.rule;
}

function ruleTitle(rule: string): string {
  const key = `rule.${rule}.title`;
  return isMessageKey(key) ? t(key) : rule;
}

function PremiseItem({ why, premise, onExplain }: { why: Why; premise: Premise; onExplain: (tripleId: string) => void }) {
  const triple = premise.triple;
  const object = triple.isLiteral ? `"${triple.value}"` : label(why, triple.value);
  return (
    <li className={`why-premise why-premise--${premise.origin}`}>
      <p>
        <span className="badge badge--muted">{t(`origin.${premise.origin}`)}</span> {label(why, triple.subject)} <em>{label(why, triple.predicate)}</em> {object}
      </p>
      {premise.source && (
        <p className="panel__hint">{t('why.source', { table: premise.source.table, key: premise.source.key, column: premise.source.column ?? '—' })}</p>
      )}
      {premise.decision && <p className="panel__hint">{t('why.decision', { step: t(`guidedStep.${premise.decision.step}`), target: premise.decision.targetId })}</p>}
      {premise.origin === 'inferred' && (
        <button
          type="button"
          className="button button--small"
          onClick={() => {
            onExplain(triple.id);
          }}
        >
          {t('why.explainPremise')}
        </button>
      )}
    </li>
  );
}

/** "Why?": the rule that inferred a triple and the premises it used; inferred premises can be explained in turn. */
export function WhyPanel({ why, loading, error, onExplain, onClose }: WhyPanelProps) {
  return (
    <article className="decision-card why-panel" aria-labelledby="why-title">
      <h3 id="why-title" className="decision-card__title">
        {t('why.title')}
      </h3>
      {loading && <p className="panel__hint">{t('kg.loading')}</p>}
      {error && (
        <p role="alert" className="decision-card__error">
          {error}
        </p>
      )}
      {why && (
        <>
          <p className="why-panel__triple">
            {label(why, why.triple.subject)} <em>{label(why, why.triple.predicate)}</em> {why.triple.isLiteral ? `"${why.triple.value}"` : label(why, why.triple.value)}
          </p>
          <h4 className="reveal__heading">
            {ruleTitle(why.rule)} <code className="badge badge--muted">{why.rule}</code>
          </h4>
          <p className="reveal__explanation">{ruleExplanation(why)}</p>
          {why.ruleDefinition && (
            <details className="why-panel__definition">
              <summary>{t('why.definition')}</summary>
              <pre className="metric-check__sql">{why.ruleDefinition}</pre>
            </details>
          )}
          <h4 className="reveal__heading">{t('why.premises')}</h4>
          <ul className="why-premises">
            {why.premises.map((premise) => (
              <PremiseItem key={premise.triple.id} why={why} premise={premise} onExplain={onExplain} />
            ))}
          </ul>
        </>
      )}
      <button type="button" className="button" onClick={onClose}>
        {t('ai.close')}
      </button>
    </article>
  );
}
