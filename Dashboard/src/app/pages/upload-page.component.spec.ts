import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { UploadPageComponent } from './upload-page.component';
import { SubmissionsApiService } from '../services/submissions-api.service';

describe('UploadPageComponent', () => {
  let fixture: ComponentFixture<UploadPageComponent>;
  let component: UploadPageComponent;
  let api: jasmine.SpyObj<SubmissionsApiService>;

  beforeEach(async () => {
    api = jasmine.createSpyObj<SubmissionsApiService>('SubmissionsApiService', ['start', 'uploadSingleFile', 'submit']);

    await TestBed.configureTestingModule({
      imports: [UploadPageComponent],
      providers: [{ provide: SubmissionsApiService, useValue: api }]
    }).compileComponents();

    fixture = TestBed.createComponent(UploadPageComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('disables start when form is invalid', () => {
    component.form.setValue({ fullName: '', email: '' });
    fixture.detectChanges();

    const button: HTMLButtonElement | null = fixture.nativeElement.querySelector('button[type="submit"]');
    expect(button).withContext('Start button not found').not.toBeNull();
    expect(button!.disabled).toBeTrue();
  });

  it('starts a transaction and shows transaction number', async () => {
    api.start.and.returnValue(of({ transactionNumber: 'HX-TEST' }));

    component.form.setValue({ fullName: 'Test User', email: 'test@example.com' });
    await component.start();
    fixture.detectChanges();

    expect(component.transactionNumber()).toBe('HX-TEST');
  });

  it('shows error when start fails', async () => {
    api.start.and.returnValue(throwError(() => ({ error: { message: 'Bad request' } })));

    component.form.setValue({ fullName: 'Test User', email: 'test@example.com' });
    await component.start();
    fixture.detectChanges();

    expect(component.startError()).toBe('Bad request');
  });

  it('uploads selected files and updates documents list', async () => {
    api.start.and.returnValue(of({ transactionNumber: 'HX-TEST' }));
    api.uploadSingleFile.and.returnValue(
      of({
        progress: 100,
        documents: [{ id: '1', title: 'doc.txt', sizeBytes: 2, uploadedAt: new Date().toISOString() }]
      })
    );

    component.form.setValue({ fullName: 'Test User', email: 'test@example.com' });
    await component.start();

    const file = new File(['ab'], 'doc.txt', { type: 'text/plain' });
    component.onFilesSelected({ target: { files: [file] } } as any);
    await component.uploadAll();
    fixture.detectChanges();

    expect(component.documents().length).toBe(1);
    expect(component.documents()[0].title).toBe('doc.txt');
  });

  it('submits and shows success message', async () => {
    api.start.and.returnValue(of({ transactionNumber: 'HX-TEST' }));
    api.uploadSingleFile.and.returnValue(
      of({
        progress: 100,
        documents: [{ id: '1', title: 'doc.txt', sizeBytes: 2, uploadedAt: new Date().toISOString() }]
      })
    );
    api.submit.and.returnValue(of(void 0));

    component.form.setValue({ fullName: 'Test User', email: 'test@example.com' });
    await component.start();

    const file = new File(['ab'], 'doc.txt', { type: 'text/plain' });
    component.onFilesSelected({ target: { files: [file] } } as any);
    await component.uploadAll();

    await component.submit();
    fixture.detectChanges();

    expect(component.submitSuccess()).toContain('Submitted');
  });
});

