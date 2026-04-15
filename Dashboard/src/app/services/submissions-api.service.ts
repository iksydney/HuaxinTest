import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpEvent, HttpEventType, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { APP_SETTINGS, AppSettings } from '../core/app-settings';

export type StartSubmissionResponse = {
  transactionNumber: string;
};

export type DocumentListItem = {
  id: string;
  title: string;
  sizeBytes: number;
  uploadedAt: string;
};

export type LookupResponse = {
  fullName: string;
  email: string;
  transactionNumber: string;
  isSubmitted: boolean;
  submittedAt: string | null;
  documents: DocumentListItem[];
};

@Injectable({ providedIn: 'root' })
export class SubmissionsApiService {
  private readonly http = inject(HttpClient);
  private readonly settings = inject<AppSettings>(APP_SETTINGS);

  start(fullName: string, email: string): Observable<StartSubmissionResponse> {
    return this.http.post<StartSubmissionResponse>(`${this.settings.apiBaseUrl}/api/submissions/start`, {
      fullName,
      email
    });
  }

  uploadSingleFile(transactionNumber: string, file: File): Observable<{ progress: number; documents?: DocumentListItem[] }> {
    const form = new FormData();
    form.append('files', file, file.name);

    return this.http
      .post<DocumentListItem[]>(`${this.settings.apiBaseUrl}/api/submissions/${encodeURIComponent(transactionNumber)}/documents`, form, {
        observe: 'events',
        reportProgress: true
      })
      .pipe(
        map((event: HttpEvent<DocumentListItem[]>) => {
          if (event.type === HttpEventType.UploadProgress) {
            const total = event.total ?? file.size;
            const progress = total > 0 ? Math.round((100 * (event.loaded ?? 0)) / total) : 0;
            return { progress };
          }
          if (event.type === HttpEventType.Response) {
            return { progress: 100, documents: event.body ?? [] };
          }
          return { progress: 0 };
        })
      );
  }

  submit(transactionNumber: string, email: string): Observable<void> {
    return this.http.post<void>(`${this.settings.apiBaseUrl}/api/submissions/${encodeURIComponent(transactionNumber)}/submit`, {
      email
    });
  }

  lookup(email: string, transactionNumber: string): Observable<LookupResponse> {
    const params = new HttpParams().set('email', email).set('transactionNumber', transactionNumber);
    return this.http.get<LookupResponse>(`${this.settings.apiBaseUrl}/api/submissions/lookup`, { params });
  }

  documentUrl(transactionNumber: string, documentId: string, email: string): string {
    const qs = new URLSearchParams({ email }).toString();
    return `${this.settings.apiBaseUrl}/api/submissions/${encodeURIComponent(transactionNumber)}/documents/${encodeURIComponent(documentId)}?${qs}`;
  }
}

