import { ApiStatus } from './components/ApiStatus';
import { DetailPanel } from './components/DetailPanel';
import { GraphPanel } from './components/GraphPanel';
import { PipelinePanel } from './components/PipelinePanel';
import { QueryBar } from './components/QueryBar';
import { t } from './i18n';

export function App() {
  return (
    <div className="app-shell">
      <header className="app-header">
        <div>
          <h1 className="app-title">{t('app.title')}</h1>
          <p className="app-tagline">{t('app.tagline')}</p>
        </div>
        <ApiStatus />
      </header>
      <PipelinePanel />
      <GraphPanel />
      <DetailPanel />
      <QueryBar />
    </div>
  );
}
