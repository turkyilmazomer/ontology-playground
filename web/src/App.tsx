import { useState } from 'react';
import type { Sample } from './api/types';
import { ApiStatus } from './components/ApiStatus';
import { DetailPanel } from './components/DetailPanel';
import { GraphPanel } from './components/GraphPanel';
import { PipelinePanel } from './components/PipelinePanel';
import { QueryBar } from './components/QueryBar';
import { t } from './i18n';
import { useSamples } from './state/useSamples';
import { useSession } from './state/useSession';

export function App() {
  const { samples, error: samplesError } = useSamples();
  const { state, start, reset } = useSession();
  const [selectedClassId, setSelectedClassId] = useState<string | null>(null);

  const selectSample = (sample: Sample) => {
    setSelectedClassId(null);
    start(sample);
  };
  const changeSample = () => {
    setSelectedClassId(null);
    reset();
  };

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
      <PipelinePanel pipeline={state.pipeline} connectionLost={state.connectionLost} />
      <GraphPanel
        samples={samples}
        samplesError={samplesError}
        sessionActive={state.sample !== null}
        ontology={state.ontology}
        error={state.error}
        selectedClassId={selectedClassId}
        onSelectSample={selectSample}
        onSelectClass={setSelectedClassId}
      />
      <DetailPanel ontology={state.ontology} schema={state.schema} selectedClassId={selectedClassId} />
      <QueryBar />
    </div>
  );
}
