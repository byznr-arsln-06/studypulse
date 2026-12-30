'use client';

import React, { useEffect, useState } from 'react';
import { apiFetchBlob } from '@/lib/apiClient';
import { extractErrorMessage } from '@/lib/labels';

export function MistakeImagePreview({
  fileId,
  altText,
}: {
  fileId: string;
  altText: string;
}) {
  const [objectUrl, setObjectUrl] = useState<string | null>(null);
  const [contentType, setContentType] = useState<string>('');
  const [fileName, setFileName] = useState<string>('ek');
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [error, setError] = useState<string | null>(null);
  const [showLightbox, setShowLightbox] = useState<boolean>(false);

  useEffect(() => {
    let active = true;
    let createdUrl: string | null = null;

    const loadPreview = async () => {
      setIsLoading(true);
      setError(null);
      try {
        const result = await apiFetchBlob(`/api/mistakes/files/${fileId}`);
        if (!active) {
          return;
        }
        createdUrl = URL.createObjectURL(result.blob);
        setObjectUrl(createdUrl);
        setContentType(result.contentType);
        if (result.fileName) {
          setFileName(result.fileName);
        }
      } catch (err) {
        if (active) {
          setError(extractErrorMessage(err));
        }
      } finally {
        if (active) {
          setIsLoading(false);
        }
      }
    };

    void loadPreview();

    return () => {
      active = false;
      if (createdUrl) {
        URL.revokeObjectURL(createdUrl);
      }
    };
  }, [fileId]);

  if (isLoading) {
    return (
      <div className="p-3 bg-light rounded-3 text-secondary small">
        <span className="spinner-border spinner-border-sm me-2" aria-hidden="true" />
        Görsel yükleniyor...
      </div>
    );
  }

  if (error || !objectUrl) {
    return (
      <div className="p-2 bg-danger-subtle text-danger rounded-3 small">
        Ek önizlenemedi: {error ?? 'Dosya bulunamadı'}
      </div>
    );
  }

  const isPdf = contentType.toLowerCase().includes('pdf');

  if (isPdf) {
    return (
      <div className="d-flex align-items-center justify-content-between p-2 rounded-3 bg-light border">
        <span className="small fw-medium text-truncate">
          <i className="bi bi-file-earmark-pdf text-danger me-2" aria-hidden="true" />
          {fileName}
        </span>
        <a
          href={objectUrl}
          download={fileName}
          target="_blank"
          rel="noopener noreferrer"
          className="btn btn-sm btn-outline-primary"
        >
          PDF Aç
        </a>
      </div>
    );
  }

  return (
    <>
      <div className="mt-2">
        <img
          src={objectUrl}
          alt={altText}
          onClick={() => setShowLightbox(true)}
          className="img-fluid rounded-3 border"
          style={{
            maxHeight: '180px',
            objectFit: 'cover',
            cursor: 'zoom-in',
          }}
        />
      </div>

      {showLightbox && (
        <div
          className="modal d-block bg-dark bg-opacity-75"
          tabIndex={-1}
          role="dialog"
          aria-modal="true"
          onClick={() => setShowLightbox(false)}
        >
          <div
            className="modal-dialog modal-lg modal-dialog-centered"
            onClick={(e) => e.stopPropagation()}
          >
            <div className="modal-content rounded-4 border-0 overflow-hidden">
              <div className="modal-header">
                <h5 className="modal-title fw-bold small">{altText}</h5>
                <button
                  type="button"
                  className="btn-close"
                  aria-label="Kapat"
                  onClick={() => setShowLightbox(false)}
                />
              </div>
              <div className="modal-body text-center bg-light">
                <img
                  src={objectUrl}
                  alt={altText}
                  className="img-fluid rounded-3"
                  style={{ maxHeight: '75vh' }}
                />
              </div>
            </div>
          </div>
        </div>
      )}
    </>
  );
}
