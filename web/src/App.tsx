import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { checkMetric, type MetricFacts } from './api/guided';
import type { Sample } from './api/types';
import { AiPanel } from './components/AiPanel';
import { ApiStatus } from './components/ApiStatus';
import { DecisionCard, NewMetricCard } from './components/DecisionCard';
import { DetailPanel } from './components/DetailPanel';
import { GraphPanel, type GraphView } from './components/GraphPanel';
import { KnowledgeGraphPanel } from './components/KnowledgeGraphPanel';
import { PipelinePanel } from './components/PipelinePanel';
import { QueryBar } from './components/QueryBar';
import { StepBar } from './components/StepBar';
import { StepPanel } from './components/StepPanel';
import { WhyPanel } from './components/WhyPanel';
import { edgeIdsForItem } from './graph/toCytoscapeElements';
import { t } from './i18n';
import { newMetricTarget, useGuided } from './state/useGuided';
import { useInstances, useWhy } from './state/useInferences';
import { useKnowledgeGraph } from './state/useKnowledgeGraph';
import { useLlm } from './state/useLlm';
import { useSamples } from './state/useSamples';
import { sessionIdFromHash, useSession } from './state/useSession';

export function App() {
  const { samples, error: samplesError } = useSamples();
  const { state, start, resume, reset, refreshOntology } = useSession();
  const guided = useGuided(state.sessionId, state.ontology !== null, refreshOntology);
  const { reload: reloadGuided } = guided;
  const llm = useLlm(
    state.sessionId,
    state.ontology !== null,
    useCallback(async () => {
      refreshOntology();
      await reloadGuided();
    }, [refreshOntology, reloadGuided]),
  );
  const [selectedClassId, setSelectedClassId] = useState<string | null>(null);
  const [graphView, setGraphView] = useState<GraphView>('concepts');
  const [whyTripleId, setWhyTripleId] = useState<string | null>(null);
  const resumed = useRef(false);
  const sessionId = state.sessionId;
  const knowledgeGraph = useKnowledgeGraph(state.ontology ? sessionId : null, guided.overview?.currentStep ?? null);
  const instancesAvailable = knowledgeGraph.state?.status === 'completed' && knowledgeGraph.quality !== null;
  const { instances } = useInstances(sessionId, selectedClassId, instancesAvailable && graphView === 'instances');
  const why = useWhy(sessionId, whyTripleId);
  const onCheck = useCallback((grain: string, expression: string) => (sessionId ? checkMetric(sessionId, grain, expression) : Promise.reject(new Error(t('session.expired')))), [sessionId]);
  const metricFacts = useMemo<MetricFacts>(() => {
    const tables = (state.ontology?.classes ?? []).map((ontClass) => ({
      name: ontClass.sourceTable,
      label: ontClass.label,
      columns: state.schema?.tables.find((table) => table.name === ontClass.sourceTable)?.columns.map((column) => column.name) ?? [],
    }));
    return { custom: true, template: null, choices: [], tables: tables.sort((left, right) => left.name.localeCompare(right.name)) };
  }, [state.ontology, state.schema]);

  useEffect(() => {
    if (resumed.current || samples === null) return;
    resumed.current = true;
    const sessionId = sessionIdFromHash(window.location.hash);
    if (sessionId) resume(sessionId, (sampleId) => samples.find((sample) => sample.id === sampleId));
  }, [samples, resume]);

  const selectSample = (sample: Sample) => {
    setSelectedClassId(null);
    setWhyTripleId(null);
    setGraphView('concepts');
    start(sample);
  };
  const changeSample = () => {
    setSelectedClassId(null);
    setWhyTripleId(null);
    setGraphView('concepts');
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
    setWhyTripleId(null);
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
            setWhyTripleId(null);
            guided.selectItem(targetId);
          }}
          onComplete={() => void guided.complete()}
          onAddMetric={() => {
            setSelectedClassId(null);
            setWhyTripleId(null);
            guided.selectItem(newMetricTarget);
          }}
        />
        {guided.overview.currentStep === 'askQuestions' && <p className="panel__hint">{t('step.later')}</p>}
        {sessionId && <KnowledgeGraphPanel sessionId={sessionId} state={knowledgeGraph.state} quality={knowledgeGraph.quality} error={knowledgeGraph.error} />}
        {llm.status && (
          <AiPanel
            status={llm.status}
            preview={llm.preview}
            progress={llm.progress}
            busy={llm.busy || guided.busy}
            error={llm.error}
            autoAvailable={guided.overview.steps.some((candidate) => candidate.status === 'current' && ['classifyTables', 'nameConcepts', 'defineRelationships', 'defineMetrics'].includes(candidate.step))}
            onPreview={(dataPolicy, model) => void llm.openPreview(dataPolicy, model)}
            onClosePreview={llm.closePreview}
            onGenerate={(dataPolicy, model, apiKey) => void llm.generate(dataPolicy, model, apiKey)}
            onAuto={() => void llm.auto()}
          />
        )}
      </>
    ) : null;

  const decisionCard =
    item && step ? (
      <DecisionCard
        step={step.step}
        item={item}
        editable={step.status === 'current'}
        busy={guided.busy}
        error={guided.error}
        onSubmit={(answer) => void guided.decide(answer)}
        onSkip={() => void guided.skip()}
        onCheck={onCheck}
      />
    ) : null;
  const newMetricCard = guided.addingMetric ? (
    <NewMetricCard
      facts={metricFacts}
      busy={guided.busy}
      error={guided.error}
      onAdd={(metric) => void guided.addMetric(metric)}
      onCheck={onCheck}
      onCancel={() => {
        guided.selectItem(null);
      }}
    />
  ) : null;
  const whyCard = whyTripleId ? (
    <WhyPanel
      why={why.why}
      loading={why.loading}
      error={why.error}
      onExplain={setWhyTripleId}
      onClose={() => {
        setWhyTripleId(null);
      }}
    />
  ) : null;
  const card = whyCard ?? newMetricCard ?? decisionCard;

  return (
    <div className="app-shell">
      <header className="app-header">
        <div>
          <h1 className="app-title">
            {t('app.title')}
            {state.sample && <span className="app-title__sample"> · {state.sample.title}</span>}
          </h1>
          <p className="app-tagline">{t('app.tagline')}</p>
          {state.sample?.synthetic && (
            <p className="synthetic-banner" role="note">
              {t('samples.syntheticBanner')}
            </p>
          )}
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
        instancesAvailable={instancesAvailable}
        view={graphView}
        onViewChange={setGraphView}
        instances={instances}
        onSelectInference={setWhyTripleId}
      />
      <DetailPanel ontology={state.ontology} schema={state.schema} selectedClassId={selectedClassId} card={card} />
      <QueryBar />
    </div>
  );
}
