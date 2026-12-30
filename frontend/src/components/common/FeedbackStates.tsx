import React from 'react';

export function LoadingState({ message = 'Veriler yükleniyor...' }: { message?: string }) {
  return (
    <div className="d-flex flex-column align-items-center justify-content-center py-5 text-center">
      <div className="spinner-border text-primary mb-3" role="status" aria-hidden="true" />
      <p className="text-secondary mb-0 fw-medium">{message}</p>
    </div>
  );
}

export function ErrorAlert({
  message,
  onRetry,
  onDismiss,
}: {
  message: string;
  onRetry?: () => void;
  onDismiss?: () => void;
}) {
  return (
    <div
      className="alert alert-danger d-flex align-items-center justify-content-between gap-3 rounded-3 shadow-sm"
      role="alert"
    >
      <div className="d-flex align-items-center gap-2">
        <i className="bi bi-exclamation-triangle-fill fs-5 flex-shrink-0" aria-hidden="true" />
        <span>{message}</span>
      </div>
      <div className="d-flex align-items-center gap-2 flex-shrink-0">
        {onRetry && (
          <button type="button" className="btn btn-sm btn-outline-danger" onClick={onRetry}>
            Tekrar Dene
          </button>
        )}
        {onDismiss && (
          <button
            type="button"
            className="btn-close"
            aria-label="Kapat"
            onClick={onDismiss}
          />
        )}
      </div>
    </div>
  );
}

export function SuccessAlert({
  message,
  onDismiss,
}: {
  message: string;
  onDismiss?: () => void;
}) {
  return (
    <div
      className="alert alert-success d-flex align-items-center justify-content-between gap-3 rounded-3 shadow-sm"
      role="status"
    >
      <div className="d-flex align-items-center gap-2">
        <i className="bi bi-check-circle-fill fs-5 flex-shrink-0" aria-hidden="true" />
        <span>{message}</span>
      </div>
      {onDismiss && (
        <button
          type="button"
          className="btn-close"
          aria-label="Kapat"
          onClick={onDismiss}
        />
      )}
    </div>
  );
}

export function EmptyState({
  icon = 'bi-inbox',
  title,
  description,
  action,
}: {
  icon?: string;
  title: string;
  description: string;
  action?: React.ReactNode;
}) {
  return (
    <div className="sp-card p-4 p-md-5 text-center">
      <div className="sp-empty-icon mx-auto mb-3">
        <i className={`bi ${icon} fs-2 text-primary`} aria-hidden="true" />
      </div>
      <h2 className="h5 fw-semibold mb-2">{title}</h2>
      <p className="text-secondary mb-3 mx-auto" style={{ maxWidth: '460px' }}>
        {description}
      </p>
      {action}
    </div>
  );
}

function renderInlineFormatting(text: string): React.ReactNode[] {
  const tokens = text.split(/(\*\*[^*]+\*\*|`[^`]+`)/g);
  return tokens.map((token, idx) => {
    if (token.startsWith('**') && token.endsWith('**') && token.length > 4) {
      return <strong key={idx}>{token.slice(2, -2)}</strong>;
    }
    if (token.startsWith('`') && token.endsWith('`') && token.length > 2) {
      return (
        <code key={idx} className="bg-light text-danger px-1 rounded">
          {token.slice(1, -1)}
        </code>
      );
    }
    return <React.Fragment key={idx}>{token}</React.Fragment>;
  });
}

export function SafeMarkdown({ content }: { content: string }) {
  const lines = content.split(/\r?\n/);

  return (
    <div className="sp-markdown">
      {lines.map((rawLine, index) => {
        const line = rawLine.trim();
        if (!line) {
          return <div key={index} className="my-2" />;
        }
        if (line.startsWith('### ')) {
          return (
            <h3 key={index} className="h6 fw-bold mt-3 mb-2">
              {renderInlineFormatting(line.slice(4))}
            </h3>
          );
        }
        if (line.startsWith('## ')) {
          return (
            <h2 key={index} className="h5 fw-bold mt-3 mb-2">
              {renderInlineFormatting(line.slice(3))}
            </h2>
          );
        }
        if (line.startsWith('# ')) {
          return (
            <h1 key={index} className="h4 fw-bold mt-3 mb-2">
              {renderInlineFormatting(line.slice(2))}
            </h1>
          );
        }
        if (line.startsWith('- ') || line.startsWith('* ')) {
          return (
            <div key={index} className="d-flex align-items-start gap-2 mb-1 ps-2">
              <span className="text-primary fw-bold">•</span>
              <span>{renderInlineFormatting(line.slice(2))}</span>
            </div>
          );
        }
        return (
          <p key={index} className="mb-2">
            {renderInlineFormatting(rawLine)}
          </p>
        );
      })}
    </div>
  );
}
