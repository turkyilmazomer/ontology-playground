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
  selectedClassId: string | null;
  onSelectSample: (sample: Sample) => void;
  onSelectClass: (classId: string | null) => void;
}

/** Center panel: sample picker before a session, then the ontology graph. */
export function GraphPanel(props: GraphPanelProps) {
  const { samples, samplesError, sessionActive, ontology, error, selectedClassId, onSelectSample, onSelectClass } = props;

  const content = () => {
    if (!sessionActive) {
      return <SamplePicker samples={samples} error={samplesError} onSelect={onSelectSample} />;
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
            onSelectClass={onSelectClass}
            label={t('graph.title')}
          />
        </Suspense>
        <div className="graph-legend" aria-hidden="true">
          <span className="graph-legend__item graph-legend__item--declared">{t('graph.legend.declared')}</span>
          <span className="graph-legend__item graph-legend__item--inferred">{t('graph.legend.inferred')}</span>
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
