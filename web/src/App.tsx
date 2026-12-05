import { useEffect, useRef, useState } from 'react';
import type { Sample } from './api/types';
import { ApiStatus } from './components/ApiStatus';
import { DecisionCard } from './components/DecisionCard';
import { DetailPanel } from './components/DetailPanel';
import { GraphPanel } from './components/GraphPanel';
import { PipelinePanel } from './components/PipelinePanel';
import { QueryBar } from './components/QueryBar';
import { StepBar } from './components/StepBar';
import { StepPanel } from './components/StepPanel';
import { edgeIdsForItem } from './graph/toCytoscapeElements';
import { t } from './i18n';
import { useGuided } from './state/useGuided';
import { useSamples } from './state/useSamples';
import { sessionIdFromHash, useSession } from './state/useSession';

export function App() {
  const { samples, error: samplesError } = useSamples();
  const { state, start, resume, reset, refreshOntology } = useSession();
  const guided = useGuided(state.sessionId, state.ontology !== null, refreshOntology);
  const [selectedClassId, setSelectedClassId] = useState<string | null>(null);
  const resumed = useRef(false);

  useEffect(() => {
    if (resumed.current || samples === null) return;
    resumed.current = true;
    const sessionId = sessionIdFromHash(window.location.hash);
    if (sessionId) resume(sessionId, (sampleId) => samples.find((sample) => sample.id === sampleId));
  }, [samples, resume]);

  const selectSample = (sample: Sample) => {
    setSelectedClassId(null);
    start(sample);
  };
  const changeSample = () => {
    setSelectedClassId(null);
    reset();
  };

  const step = guided.step;
  const item = guided.selectedItem;
  const itemClassId =
    item?.table && state.ontology ? (state.ontology.classes.find((candidate) => candidate.sourceTable === item.targetId)?.id ?? null) : null;
  const highlightedEdgeIds = item && step?.step === 'defineRelationships' && state.ontology ? edgeIdsForItem(state.ontology, item.targetId) : [];

  const selectClass = (classId: string | null) => {
    const sourceTable = state.ontology?.classes.find((candidate) => candidate.id === classId)?.sourceTable;
    const matchingItem = step?.step !== 'defineRelationships' ? step?.items.find((candidate) => candidate.targetId === sourceTable) : undefined;
    if (matchingItem) {
      guided.selectItem(matchingItem.targetId);
      setSelectedClassId(null);
      return;
    }
    guided.selectItem(null);
    setSelectedClassId(classId);
  };

  const guidedPanel =
    guided.overview && step ? (
      <>
        <StepBar overview={guided.overview} viewedStep={step.step} onSelect={guided.selectStep} />
        <StepPanel
          step={step}
          selectedTarget={item?.targetId ?? null}
          busy={guided.busy}
          onSelect={(targetId) => {
            setSelectedClassId(null);
            guided.selectItem(targetId);
          }}
          onComplete={() => void guided.complete()}
        />
        {guided.overview.currentStep === 'defineMetrics' && <p className="panel__hint">{t('step.later')}</p>}
      </>
    ) : null;

  const card =
    item && step ? (
      <DecisionCard
        step={step.step}
        item={item}
        editable={step.status === 'current'}
        busy={guided.busy}
        error={guided.error}
        onSubmit={(answer) => void guided.decide(answer)}
        onSkip={() => void guided.skip()}
      />
    ) : null;

  return (
    <div className="app-shell">
      <header className="app-header">
        <div>
          <h1 className="app-title">
            {t('app.title')}
            {state.sample && <span className="app-title__sample"> · {state.sample.title}</span>}
          </h1>
          <p className="app-tagline">{t('app.tagline')}</p>
        </div>
        <div className="app-header__actions">
          {state.sample && (
            <button type="button" className="button" onClick={changeSample}>
              {t('app.changeSample')}
            </button>
          )}
          <ApiStatus />
        </div>
      </header>
      <PipelinePanel pipeline={state.pipeline} connectionLost={state.connectionLost} guided={guidedPanel} />
      <GraphPanel
        samples={samples}
        samplesError={samplesError}
        sessionActive={state.sample !== null}
        ontology={state.ontology}
        error={state.error}
        expired={state.expired}
        selectedClassId={itemClassId ?? selectedClassId}
        highlightedEdgeIds={highlightedEdgeIds}
        onSelectSample={selectSample}
        onSelectClass={selectClass}
      />
      <DetailPanel ontology={state.ontology} schema={state.schema} selectedClassId={selectedClassId} card={card} />
      <QueryBar />
    </div>
  );
}
