import { Injectable, inject, signal } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { tap } from 'rxjs';
export interface User {
  id: string;
  displayName: string;
  roles: string[];
}
export interface Person extends User {
  username: string;
}
export interface Car {
  id: string;
  number: string;
  title: string;
  description: string;
  source: string;
  severity: string;
  plant: string;
  line: string | null;
  partNumber: string | null;
  initiatorId: string;
  ownerId: string | null;
  approverId: string | null;
  dueDate: string | null;
  status: string;
  rowVersion: string;
  containmentAction: string | null;
  rootCause: string | null;
  correctiveActionPlan: string | null;
  verificationNotes: string | null;
  cancellationComment: string | null;
  createdAtUtc: string;
  closedAtUtc: string | null;
  allowedActions: string[];
  canEditDraft: boolean;
  canWork: boolean;
  canUpload: boolean;
  canReassign: boolean;
}
export interface Evidence {
  id: string;
  originalName: string;
  contentType: string;
  sizeBytes: number;
  sha256: string;
  uploadedBy: string;
  uploadedAtUtc: string;
  canRemove: boolean;
}
export interface History {
  id: string;
  actorId: string;
  occurredAtUtc: string;
  action: string;
  oldValue: string | null;
  newValue: string | null;
  comment: string | null;
}
@Injectable({ providedIn: 'root' })
export class Api {
  private readonly http = inject(HttpClient);
  readonly user = signal<User | null>(null);
  // Access tokens are held in memory only. Reload requires sign-in.
  private token = '';
  private headers(extra: Record<string, string> = {}) {
    return new HttpHeaders({ ...extra, Authorization: `Bearer ${this.token}` });
  }
  login(username: string, password: string) {
    return this.http
      .post<{ accessToken: string; user: User }>('/auth/login', { username, password })
      .pipe(
        tap((r) => {
          this.token = r.accessToken;
          this.user.set(r.user);
        }),
      );
  }
  logout() {
    this.token = '';
    this.user.set(null);
  }
  accounts() {
    return this.http.get<{ id: string; displayName: string; email: string; roles: string[] }[]>(
      '/api/v1/accounts',
      { headers: this.headers() },
    );
  }
  createAccount(input: unknown) {
    return this.http.post('/api/v1/accounts', input, { headers: this.headers() });
  }
  users() {
    return this.http.get<Person[]>('/api/v1/users', { headers: this.headers() });
  }
  list(query: Record<string, string | number>) {
    return this.http.get<{ total: number; page: number; size: number; items: Car[] }>(
      '/api/v1/cars',
      { headers: this.headers(), params: query },
    );
  }
  dashboard() {
    return this.http.get<{
      total: number;
      overdue: number;
      byStatus: { status: string; count: number }[];
      bySeverity: { severity: string; count: number }[];
      today: string;
    }>('/api/v1/dashboard', { headers: this.headers() });
  }
  detail(id: string) {
    return this.http.get<Car>(`/api/v1/cars/${id}`, { headers: this.headers() });
  }
  create(fields: unknown, key: string) {
    return this.http.post<Car>('/api/v1/cars', fields, {
      headers: this.headers({ 'Idempotency-Key': key }),
    });
  }
  edit(car: Car, fields: unknown) {
    return this.http.put<Car>(
      `/api/v1/cars/${car.id}`,
      { rowVersion: car.rowVersion, fields },
      { headers: this.headers() },
    );
  }
  work(car: Car, fields: Record<string, string>) {
    return this.http.put<Car>(
      `/api/v1/cars/${car.id}/work`,
      { rowVersion: car.rowVersion, ...fields },
      { headers: this.headers() },
    );
  }
  transition(car: Car, toStatus: string, comment: string) {
    return this.http.post<Car>(
      `/api/v1/cars/${car.id}/transitions`,
      { rowVersion: car.rowVersion, toStatus, comment },
      { headers: this.headers() },
    );
  }
  reassign(car: Car, ownerId: string) {
    return this.http.post<Car>(
      `/api/v1/cars/${car.id}/reassign`,
      { rowVersion: car.rowVersion, ownerId },
      { headers: this.headers() },
    );
  }
  comment(car: Car, comment: string) {
    return this.http.post<Car>(
      `/api/v1/cars/${car.id}/comments`,
      { rowVersion: car.rowVersion, comment },
      { headers: this.headers() },
    );
  }
  history(id: string) {
    return this.http.get<History[]>(`/api/v1/cars/${id}/history`, { headers: this.headers() });
  }
  evidence(id: string) {
    return this.http.get<Evidence[]>(`/api/v1/cars/${id}/attachments`, { headers: this.headers() });
  }
  upload(car: Car, file: File) {
    const data = new FormData();
    data.append('file', file);
    return this.http.post(`/api/v1/cars/${car.id}/attachments`, data, {
      headers: this.headers({ 'If-Match': car.rowVersion }),
      observe: 'events',
      reportProgress: true,
    });
  }
  download(car: Car, file: Evidence) {
    return this.http.get(`/api/v1/cars/${car.id}/attachments/${file.id}`, {
      headers: this.headers(),
      responseType: 'blob',
    });
  }
  remove(car: Car, file: Evidence) {
    return this.http.delete(`/api/v1/cars/${car.id}/attachments/${file.id}`, {
      headers: this.headers({ 'If-Match': car.rowVersion }),
    });
  }
}
