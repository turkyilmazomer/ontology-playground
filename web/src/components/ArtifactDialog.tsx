import { useEffect, useState } from 'react';
import { fetchArtifact, type ArtifactName } from '../api/knowledgeGraph';
import { t } from '../i18n';

interface ArtifactDialogProps {
  sessionId: string;
  name: ArtifactName;
  onClose: () => void;
}

/** Shows a pipeline artifact (Turtle) as text. */
export function ArtifactDialog({ sessionId, name, onClose }: ArtifactDialogProps) {
  const [text, setText] = useState<{ name: ArtifactName; content: string } | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    const controller = new AbortController();
    fetchArtifact(sessionId, name, controller.signal)
      .then((content) => {
        setText({ name, content });
      })
      .catch((reason: unknown) => {
        if (!controller.signal.aborted) setError(reason instanceof Error ? reason.message : String(reason));
      });
    return () => {
      controller.abort();
    };
  }, [sessionId, name]);

  return (
    <div className="ai-preview" role="dialog" aria-modal="true" aria-labelledby="artifact-title">
      <div className="ai-preview__body">
        <h3 id="artifact-title">{name}</h3>
        {error && (
          <p role="alert" className="decision-card__error">
            {error}
          </p>
        )}
        {text?.name === name ? <pre className="ai-preview__message">{text.content}</pre> : !error && <p className="panel__hint">{t('kg.loading')}</p>}
        <button type="button" className="button" onClick={onClose}>
          {t('ai.close')}
        </button>
      </div>
    </div>
  );
}
