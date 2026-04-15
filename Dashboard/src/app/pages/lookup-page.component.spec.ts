import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { LookupPageComponent } from './lookup-page.component';
import { SubmissionsApiService } from '../services/submissions-api.service';

describe('LookupPageComponent', () => {
  let fixture: ComponentFixture<LookupPageComponent>;
  let component: LookupPageComponent;
  let api: jasmine.SpyObj<SubmissionsApiService>;

  beforeEach(async () => {
    api = jasmine.createSpyObj<SubmissionsApiService>('SubmissionsApiService', ['lookup', 'documentUrl']);
    api.documentUrl.and.returnValue('http://localhost/doc');

    await TestBed.configureTestingModule({
      imports: [LookupPageComponent],
      providers: [{ provide: SubmissionsApiService, useValue: api }]
    }).compileComponents();

    fixture = TestBed.createComponent(LookupPageComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('disables search when form is invalid', () => {
    component.form.setValue({ email: '', transactionNumber: '' });
    fixture.detectChanges();

    const button: HTMLButtonElement | null = fixture.nativeElement.querySelector('button[type="submit"]');
    expect(button).withContext('Search button not found').not.toBeNull();
    expect(button!.disabled).toBeTrue();
  });

  it('shows lookup result with documents', async () => {
    api.lookup.and.returnValue(
      of({
        fullName: 'Test User',
        email: 'test@example.com',
        transactionNumber: 'HX-TEST',
        isSubmitted: true,
        submittedAt: new Date().toISOString(),
        documents: [{ id: '1', title: 'doc.txt', sizeBytes: 2, uploadedAt: new Date().toISOString() }]
      })
    );

    component.form.setValue({ email: 'test@example.com', transactionNumber: 'HX-TEST' });
    await component.lookup();
    fixture.detectChanges();

    expect(component.result()).not.toBeNull();
    expect(component.result()!.documents.length).toBe(1);
  });

  it('shows error for invalid lookup', async () => {
    api.lookup.and.returnValue(throwError(() => ({ error: { message: 'Invalid email address or transaction number.' } })));

    component.form.setValue({ email: 'test@example.com', transactionNumber: 'HX-BAD' });
    await component.lookup();
    fixture.detectChanges();

    expect(component.error()).toBe('Invalid email address or transaction number.');
  });
});

