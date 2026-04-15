import { CommonModule } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { SubmissionsApiService, LookupResponse, DocumentListItem } from '../services/submissions-api.service';

@Component({
  selector: 'app-lookup-page',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  template: `
    <div class="stack">
      <div class="card">
        <h2>Page 2: Find Submitted Documents</h2>

        <form [formGroup]="form" (ngSubmit)="lookup()" class="stack">
          <div class="row">
            <div class="field">
              <label>Email</label>
              <input type="email" formControlName="email" placeholder="name@example.com" />
            </div>
            <div class="field">
              <label>Transaction Number</label>
              <input type="text" formControlName="transactionNumber" placeholder="HX-XXXXXXXXXXXX" />
            </div>
          </div>

          <div class="actions">
            <button class="btn" type="submit" [disabled]="form.invalid || isBusy()">Search</button>
          </div>

          <div class="alert error" *ngIf="error()">{{ error() }}</div>
        </form>
      </div>

      <div class="card" *ngIf="result() as r">
        <div class="stack">
          <div class="row">
            <div><span class="hint">Full Name</span><div><strong>{{ r.fullName }}</strong></div></div>
            <div><span class="hint">Email</span><div><strong>{{ r.email }}</strong></div></div>
          </div>
          <div class="row">
            <div><span class="hint">Transaction</span><div><strong>{{ r.transactionNumber }}</strong></div></div>
            <div>
              <span class="hint">Submitted</span>
              <div>
                <span class="badge" [class.success]="r.isSubmitted" [class.pending]="!r.isSubmitted">{{ r.isSubmitted ? 'Yes' : 'No' }}</span>
                <span class="hint" *ngIf="r.submittedAt">&nbsp;{{ r.submittedAt | date: 'medium' }}</span>
              </div>
            </div>
          </div>

          <div>
            <h3>Uploaded Documents</h3>
            <div class="hint" *ngIf="r.documents.length === 0">No documents found for this transaction.</div>
          </div>

          <table class="table" *ngIf="r.documents.length > 0">
            <thead>
              <tr>
                <th>Title</th>
                <th style="width: 140px;">Size</th>
                <th style="width: 220px;">Uploaded</th>
                <th style="width: 120px;">Action</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let doc of r.documents">
                <td>{{ doc.title }}</td>
                <td>{{ formatBytes(doc.sizeBytes) }}</td>
                <td>{{ doc.uploadedAt | date: 'medium' }}</td>
                <td>
                  <a [href]="documentUrl(r.transactionNumber, doc, r.email)" target="_blank" rel="noopener noreferrer">Open</a>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>
    </div>
  `
})
export class LookupPageComponent {
  private readonly api = inject(SubmissionsApiService);
  private readonly fb = inject(FormBuilder);

  readonly form = this.fb.group({
    email: this.fb.control('', { validators: [Validators.required, Validators.email] }),
    transactionNumber: this.fb.control('', { validators: [Validators.required] })
  });

  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly result = signal<LookupResponse | null>(null);

  readonly isBusy = computed(() => this.loading());

  async lookup(): Promise<void> {
    const email = this.form.value.email?.trim() ?? '';
    const transactionNumber = this.form.value.transactionNumber?.trim() ?? '';

    this.loading.set(true);
    this.error.set(null);
    this.result.set(null);

    try {
      const response = await firstValueFrom(this.api.lookup(email, transactionNumber));
      this.result.set(response);
    } catch (e: any) {
      this.error.set(e?.error?.message ?? 'Lookup failed.');
    } finally {
      this.loading.set(false);
    }
  }

  documentUrl(transactionNumber: string, doc: DocumentListItem, email: string): string {
    return this.api.documentUrl(transactionNumber, doc.id, email);
  }

  formatBytes(bytes: number): string {
    if (!bytes) return '0 B';
    const units = ['B', 'KB', 'MB', 'GB'];
    const index = Math.min(Math.floor(Math.log(bytes) / Math.log(1024)), units.length - 1);
    const value = bytes / Math.pow(1024, index);
    return `${value.toFixed(index === 0 ? 0 : 1)} ${units[index]}`;
  }
}
