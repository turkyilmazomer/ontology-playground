import { lazy, Suspense } from 'react';
import type { Ontology, Sample } from '../api/types';
import { t } from '../i18n';
import { SamplePicker } from './SamplePicker';

// Cytoscape + ELK are large; load them only when a graph is shown.
const OntologyGraph = lazy(async () => ({ default: (await import('./OntologyGraph')).OntologyGraph }));

interface GraphPanelProps {
  samples: Sample[] | null;
  samplesError: string | null;
  sessionActive: boolean;
  ontology: Ontology | null;
  error: string | null;
  expired: boolean;
  selectedClassId: string | null;
  highlightedEdgeIds: string[];
  onSelectSample: (sample: Sample) => void;
  onSelectClass: (classId: string | null) => void;
}

/** Center panel: sample picker before a session, then the ontology graph. */
export function GraphPanel(props: GraphPanelProps) {
  const { samples, samplesError, sessionActive, ontology, error, expired, selectedClassId, highlightedEdgeIds, onSelectSample, onSelectClass } = props;

  const content = () => {
    if (!sessionActive) {
      return (
        <div className="graph-panel__picker">
          {expired && (
            <p role="alert" className="graph-panel__notice">
              {t('session.expired')}
            </p>
          )}
          <SamplePicker samples={samples} error={samplesError} onSelect={onSelectSample} />
        </div>
      );
    }
    if (error) {
      return <p role="alert">{error}</p>;
    }
    if (!ontology) {
      return <div className="empty-state">{t('graph.building')}</div>;
    }
    return (
      <>
        <Suspense fallback={<div className="empty-state">{t('graph.building')}</div>}>
          <OntologyGraph
            ontology={ontology}
            selectedClassId={selectedClassId}
            highlightedEdgeIds={highlightedEdgeIds}
            onSelectClass={onSelectClass}
            label={t('graph.title')}
          />
        </Suspense>
        <div className="graph-legend" aria-hidden="true">
          <span className="graph-legend__item graph-legend__item--declared">{t('graph.legend.declared')}</span>
          <span className="graph-legend__item graph-legend__item--inferred">{t('graph.legend.inferred')}</span>
          <span className="graph-legend__item graph-legend__item--enumeration">{t('graph.legend.enumeration')}</span>
        </div>
      </>
    );
  };

  return (
    <main className="panel panel--graph" aria-labelledby="graph-title">
      <h2 id="graph-title" className="panel__title visually-hidden">
        {t('graph.title')}
      </h2>
      {content()}
    </main>
  );
}
