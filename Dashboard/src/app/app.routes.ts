import { Routes } from '@angular/router';
import { UploadPageComponent } from './pages/upload-page.component';
import { LookupPageComponent } from './pages/lookup-page.component';

export const routes: Routes = [
  { path: '', pathMatch: 'full', component: UploadPageComponent },
  { path: 'lookup', component: LookupPageComponent }
];
