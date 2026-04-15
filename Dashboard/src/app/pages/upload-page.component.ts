import { CommonModule } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { SubmissionsApiService, DocumentListItem } from '../services/submissions-api.service';
import { firstValueFrom } from 'rxjs';

type UploadItem = {
  file: File;
  progress: number;
  status: 'pending' | 'uploading' | 'done' | 'error';
  error?: string;
};

@Component({
  selector: 'app-upload-page',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  template: `
    <div class="stack">
      <div class="card">
        <h2>Page 1: Upload Documents</h2>

        <form [formGroup]="form" (ngSubmit)="start()" class="stack">
          <div class="row">
            <div class="field">
              <label>Full Name</label>
              <input type="text" formControlName="fullName" placeholder="Enter your name" />
            </div>
            <div class="field">
              <label>Email</label>
              <input type="email" formControlName="email" placeholder="name@example.com" />
            </div>
          </div>

          <div class="actions">
            <button class="btn" type="submit" [disabled]="form.invalid || isBusy()">Start Transaction</button>
            <span class="hint" *ngIf="transactionNumber()">Transaction: <strong>{{ transactionNumber() }}</strong></span>
          </div>

          <div class="alert error" *ngIf="startError()">{{ startError() }}</div>
        </form>
      </div>

      <div class="card" *ngIf="transactionNumber()">
        <div class="stack">
          <div>
            <h3>Attach Documents</h3>
            <div class="hint">Select 2, 3, 4, 5 or more documents. Upload uses the filename as the document title.</div>
          </div>

          <input type="file" multiple (change)="onFilesSelected($event)" />

          <div class="actions">
            <button class="btn" type="button" (click)="uploadAll()" [disabled]="isBusy() || files().length === 0">Upload</button>
            <button class="btn secondary" type="button" (click)="submit()" [disabled]="isBusy() || documents().length === 0">Submit</button>
          </div>

          <div class="alert error" *ngIf="submitError()">{{ submitError() }}</div>
          <div class="alert success" *ngIf="submitSuccess()">{{ submitSuccess() }}</div>

          <table class="table" *ngIf="files().length > 0">
            <thead>
              <tr>
                <th>File</th>
                <th style="width: 240px;">Progress</th>
                <th style="width: 220px;">Status</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let item of files()">
                <td>{{ item.file.name }}</td>
                <td><progress [value]="item.progress" max="100"></progress> {{ item.progress }}%</td>
                <td>
                  <span class="badge pending" *ngIf="item.status === 'pending'">Pending</span>
                  <span class="badge pending" *ngIf="item.status === 'uploading'">Uploading</span>
                  <span class="badge success" *ngIf="item.status === 'done'">Done</span>
                  <span class="badge error" *ngIf="item.status === 'error'">Error</span>
                  <span class="hint" *ngIf="item.status === 'error'">&nbsp;{{ item.error }}</span>
                </td>
              </tr>
            </tbody>
          </table>

          <div *ngIf="documents().length > 0" class="stack">
            <h3>Uploaded Documents</h3>
            <table class="table">
              <thead>
                <tr>
                  <th>Title</th>
                  <th style="width: 140px;">Size</th>
                  <th style="width: 220px;">Uploaded</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let doc of documents()">
                  <td>{{ doc.title }}</td>
                  <td>{{ formatBytes(doc.sizeBytes) }}</td>
                  <td>{{ doc.uploadedAt | date: 'medium' }}</td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>
      </div>
    </div>
  `
})
export class UploadPageComponent {
  private readonly api = inject(SubmissionsApiService);
  private readonly fb = inject(FormBuilder);

  readonly form = this.fb.group({
    fullName: this.fb.control('', { validators: [Validators.required] }),
    email: this.fb.control('', { validators: [Validators.required, Validators.email] })
  });

  readonly transactionNumber = signal<string | null>(null);
  readonly files = signal<UploadItem[]>([]);
  readonly documents = signal<DocumentListItem[]>([]);

  readonly isUploading = signal(false);
  readonly startError = signal<string | null>(null);
  readonly submitError = signal<string | null>(null);
  readonly submitSuccess = signal<string | null>(null);

  readonly isBusy = computed(() => this.isUploading());

  async start(): Promise<void> {
    this.startError.set(null);
    this.submitError.set(null);
    this.submitSuccess.set(null);
    this.transactionNumber.set(null);
    this.files.set([]);
    this.documents.set([]);

    const fullName = this.form.value.fullName?.trim() ?? '';
    const email = this.form.value.email?.trim() ?? '';

    try {
      const response = await firstValueFrom(this.api.start(fullName, email));
      this.transactionNumber.set(response?.transactionNumber ?? null);
    } catch (e: any) {
      this.startError.set(e?.error?.message ?? 'Failed to start transaction.');
    }
  }

  onFilesSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const list = input.files ? Array.from(input.files) : [];

    this.files.set(
      list.map((file) => ({
        file,
        progress: 0,
        status: 'pending' as const
      }))
    );
  }

  async uploadAll(): Promise<void> {
    const tx = this.transactionNumber();
    const email = this.form.value.email?.trim() ?? '';
    if (!tx || !email) {
      return;
    }

    this.submitError.set(null);
    this.submitSuccess.set(null);
    this.isUploading.set(true);

    try {
      const items = this.files().slice();
      for (const item of items) {
        item.status = 'uploading';
        item.progress = 0;
        this.files.set(items.slice());

        await new Promise<void>((resolve) => {
          this.api.uploadSingleFile(tx, item.file).subscribe({
            next: (ev) => {
              item.progress = ev.progress;
              if (ev.documents) {
                this.documents.set(ev.documents);
              }
              this.files.set(items.slice());
            },
            error: (err) => {
              item.status = 'error';
              item.error = err?.error?.message ?? 'Upload failed.';
              this.files.set(items.slice());
              resolve();
            },
            complete: () => {
              item.status = 'done';
              item.progress = 100;
              this.files.set(items.slice());
              resolve();
            }
          });
        });
      }
    } finally {
      this.isUploading.set(false);
    }
  }

  async submit(): Promise<void> {
    const tx = this.transactionNumber();
    const email = this.form.value.email?.trim() ?? '';
    if (!tx || !email) {
      return;
    }

    this.submitError.set(null);
    this.submitSuccess.set(null);
    this.isUploading.set(true);

    try {
      await firstValueFrom(this.api.submit(tx, email));
      this.submitSuccess.set('Submitted. Uploaded documents have been emailed to the provided address.');
    } catch (e: any) {
      this.submitError.set(e?.error?.message ?? 'Submit failed.');
    } finally {
      this.isUploading.set(false);
    }
  }

  formatBytes(bytes: number): string {
    if (!bytes) return '0 B';
    const units = ['B', 'KB', 'MB', 'GB'];
    const index = Math.min(Math.floor(Math.log(bytes) / Math.log(1024)), units.length - 1);
    const value = bytes / Math.pow(1024, index);
    return `${value.toFixed(index === 0 ? 0 : 1)} ${units[index]}`;
  }
}
