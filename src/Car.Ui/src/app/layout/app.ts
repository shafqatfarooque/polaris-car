import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DatePipe } from '@angular/common';
import { HttpErrorResponse, HttpEventType } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Api } from '../core/http/api';
import { Car, Evidence, Person, History } from '../core/models/car.models';
@Component({
  selector: 'app-root',
  imports: [FormsModule, DatePipe],
  templateUrl: './app.html',
  styleUrls: ['./shell.css', './dashboard.css', './app.css', './login.css'],
})
export class App {
  readonly api = inject(Api);
  readonly busy = signal(false);
  readonly error = signal('');
  readonly message = signal('');
  readonly cars = signal<Car[]>([]);
  readonly total = signal(0);
  readonly selected = signal<Car | null>(null);
  readonly people = signal<Person[]>([]);
  readonly evidence = signal<Evidence[]>([]);
  readonly history = signal<History[]>([]);
  readonly summary = signal<{
    total: number;
    overdue: number;
    byStatus: { status: string; count: number }[];
    bySeverity: { severity: string; count: number }[];
    today: string;
  } | null>(null);
  readonly showPassword = signal(false);
  demoVerified = false;
  readonly activeNav = signal('Dashboard');
  readonly showFilters = signal(false);
  readonly showGuide = signal(false);
  readonly creating = signal(false);
  readonly progress = signal<number | null>(null);
  readonly sources = [
    'Internal Audit',
    'Customer Complaint',
    'Production Nonconformance',
    'Supplier',
  ];
  readonly severities = ['Low', 'Medium', 'High', 'Critical'];
  readonly statuses = [
    'Draft',
    'Open',
    'Containment',
    'RootCauseAnalysis',
    'CorrectiveAction',
    'Verification',
    'Closed',
    'Cancelled',
  ];
  username = '';
  password = '';
  page = 1;
  size = 5;
  filter = {
    status: '',
    severity: '',
    plant: '',
    owner: '',
    overdue: '',
    search: '',
    sort: 'created',
  };
  fields = this.blank();
  stageText = '';
  reason = '';
  newOwner = '';
  comment = '';
  private createKey = crypto.randomUUID();
  readonly accounts = signal<{ id: string; displayName: string; email: string; roles: string[] }[]>(
    [],
  );
  accountInput = { displayName: '', email: '', password: '', role: 'Car.Initiator' };
  isAdmin() {
    return this.api.user()?.roles.includes('Account.Administrator') ?? false;
  }
  hasCarRole() {
    return this.canCreate();
  }
  loadAccounts() {
    this.run(this.api.accounts(), (r) => this.accounts.set(r));
  }
  createAccount() {
    this.run(this.api.createAccount(this.accountInput), () => {
      this.accountInput = { displayName: '', email: '', password: '', role: 'Car.Initiator' };
      this.loadAccounts();
      this.message.set('Account created.');
    });
  }
  greeting() {
    const h = new Date().getHours();
    return h < 12 ? 'Good morning' : h < 17 ? 'Good afternoon' : 'Good evening';
  }
  firstName() {
    return this.api.user()?.displayName.split(' ')[0] ?? '';
  }
  initials(name: string) {
    return name
      .split(' ')
      .filter(Boolean)
      .slice(0, 2)
      .map((n) => n[0])
      .join('')
      .toUpperCase();
  }
  roleLabel() {
    return (
      this.api
        .user()
        ?.roles.map((r) => r.replace('Car.', ''))
        .join(' ? ') ?? ''
    );
  }
  statusCount(status: string) {
    return this.summary()?.byStatus.find((s) => s.status === status)?.count ?? 0;
  }
  activeCount() {
    return (
      (this.summary()?.total ?? 0) - this.statusCount('Closed') - this.statusCount('Cancelled')
    );
  }
  completion() {
    return Math.round((this.statusCount('Closed') / Math.max(1, this.summary()?.total ?? 0)) * 100);
  }
  navigate(view: string) {
    this.activeNav.set(view);
    if (view === 'Accounts') {
      this.selected.set(null);
      this.creating.set(false);
      this.loadAccounts();
      return;
    }
    this.showGuide.set(view === 'Workflow guide');
    this.selected.set(null);
    this.creating.set(false);
    this.page = 1;
    this.filter = {
      status: '',
      severity: '',
      plant: '',
      owner: '',
      overdue: '',
      search: '',
      sort: 'created',
    };
    if (view === 'My assignments') this.filter.owner = this.api.user()?.id ?? '';
    if (view === 'Awaiting review') this.filter.status = 'Verification';
    if (view === 'Overdue requests') this.filter.overdue = 'true';
    this.refresh();
  }
  filterStatus(status: string) {
    this.showGuide.set(false);
    this.filter.status = status;
    this.page = 1;
    this.activeNav.set('All requests');
    this.load();
  }
  exportPage() {
    const rows = [
      ['CAR number', 'Title', 'Severity', 'Status', 'Owner', 'Due date'],
      ...this.cars().map((c) => [
        c.number,
        c.title,
        c.severity,
        this.label(c.status),
        this.name(c.ownerId),
        c.dueDate ?? '',
      ]),
    ];
    const csv = rows
      .map((row) =>
        row
          .map(
            (value) =>
              '"' + (/^[=+@\-\t\r]/.test(value) ? "'" + value : value).replaceAll('"', '""') + '"',
          )
          .join(','),
      )
      .join('\r\n');
    const url = URL.createObjectURL(new Blob(['\ufeff' + csv], { type: 'text/csv;charset=utf-8' }));
    const link = document.createElement('a');
    link.href = url;
    link.download = 'car-register-page-' + this.page + '.csv';
    link.click();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
  }
  goDetail() {
    setTimeout(
      () =>
        document
          .getElementById('car-detail')
          ?.scrollIntoView({ behavior: 'smooth', block: 'start' }),
      0,
    );
  }
  blank() {
    return {
      title: '',
      description: '',
      source: 'Internal Audit',
      severity: 'Medium',
      plant: 'Acme Rockets - Plant 1',
      line: '',
      partNumber: '',
      ownerId: '',
      approverId: '',
      dueDate: '',
    };
  }
  label(value: string) {
    return value.replace(/([a-z])([A-Z])/g, '$1 $2');
  }
  name(id: string | null) {
    return this.people().find((p) => p.id === id)?.displayName ?? id ?? 'Unassigned';
  }
  owners() {
    return this.people().filter(
      (p) => p.roles.includes('Car.Owner') || p.roles.includes('Car.Approver'),
    );
  }
  approvers() {
    return this.people().filter((p) => p.roles.includes('Car.Approver'));
  }
  canCreate() {
    return this.api
      .user()
      ?.roles.some((r) => ['Car.Initiator', 'Car.Owner', 'Car.Approver'].includes(r));
  }
  login() {
    this.run(this.api.login(this.username, this.password), () => {
      this.password = '';
      if (!this.hasCarRole()) {
        if (this.isAdmin()) this.navigate('Accounts');
        return;
      }
      this.activeNav.set('Dashboard');
      this.api.users().subscribe({ next: (r) => this.people.set(r), error: (e) => this.fail(e) });
      this.refresh();
      const id = new URLSearchParams(location.search).get('car');
      if (id) this.open(id);
    });
  }
  logout() {
    this.api.logout();
    this.selected.set(null);
    this.summary.set(null);
    this.cars.set([]);
    this.error.set('');
    this.password = '';
    this.accounts.set([]);
    this.accountInput.password = '';
  }
  refresh() {
    this.load();
    this.api
      .dashboard()
      .subscribe({ next: (r) => this.summary.set(r), error: (e) => this.fail(e) });
  }
  load() {
    const query: Record<string, string | number> = { page: this.page, size: this.size };
    for (const [key, value] of Object.entries(this.filter)) if (value) query[key] = value;
    this.run(this.api.list(query), (r) => {
      this.cars.set(r.items);
      this.total.set(r.total);
    });
  }
  changePage(delta: number) {
    this.page += delta;
    this.load();
  }
  open(id: string) {
    this.creating.set(false);
    this.run(this.api.detail(id), (r) => {
      this.select(r);
      this.loadRelated(r.id);
      this.goDetail();
    });
  }
  private select(r: Car) {
    this.selected.set(r);
    this.fields = {
      title: r.title,
      description: r.description,
      source: r.source,
      severity: r.severity,
      plant: r.plant,
      line: r.line ?? '',
      partNumber: r.partNumber ?? '',
      ownerId: r.ownerId ?? '',
      approverId: r.approverId ?? '',
      dueDate: r.dueDate ?? '',
    };
    this.reason = '';
    this.newOwner = r.ownerId ?? '';
    this.stageText = this.workValue(r);
  }
  loadRelated(id: string) {
    this.api
      .evidence(id)
      .subscribe({ next: (r) => this.evidence.set(r), error: (e) => this.fail(e) });
    this.api
      .history(id)
      .subscribe({ next: (r) => this.history.set(r), error: (e) => this.fail(e) });
  }
  newCar() {
    this.selected.set(null);
    this.creating.set(true);
    this.fields = this.blank();
    this.createKey = crypto.randomUUID();
    this.error.set('');
    this.goDetail();
  }
  saveDraft() {
    const c = this.selected();
    const input = {
      ...this.fields,
      ownerId: this.fields.ownerId || null,
      approverId: this.fields.approverId || null,
      dueDate: this.fields.dueDate || null,
    };
    this.run(c ? this.api.edit(c, input) : this.api.create(input, this.createKey), (r) => {
      this.creating.set(false);
      this.select(r);
      this.loadRelated(r.id);
      this.refresh();
      this.message.set('Draft saved. Assign users and due date before opening.');
    });
  }
  workField(c: Car) {
    return c.status === 'Containment'
      ? 'containmentAction'
      : c.status === 'RootCauseAnalysis'
        ? 'rootCause'
        : c.status === 'CorrectiveAction'
          ? 'correctiveActionPlan'
          : c.status === 'Verification'
            ? 'verificationNotes'
            : '';
  }
  workValue(c: Car) {
    const key = this.workField(c);
    return (c as unknown as Record<string, string>)[key] ?? '';
  }
  canRecord(c: Car) {
    return (
      c.canWork &&
      !!this.workField(c) &&
      (c.status !== 'Verification' || this.api.user()?.roles.includes('Car.Approver'))
    );
  }
  saveWork() {
    const c = this.selected();
    if (!c) return;
    this.run(this.api.work(c, { [this.workField(c)]: this.stageText }), (r) => {
      this.select(r);
      this.loadRelated(r.id);
      this.message.set('Work recorded.');
    });
  }
  move(status: string) {
    const c = this.selected();
    if (!c) return;
    this.run(this.api.transition(c, status, this.reason), (r) => {
      this.select(r);
      this.loadRelated(r.id);
      this.refresh();
      this.message.set(`CAR moved to ${this.label(r.status)}.`);
    });
  }
  reassign() {
    const c = this.selected();
    if (c)
      this.run(this.api.reassign(c, this.newOwner), (r) => {
        this.select(r);
        this.loadRelated(r.id);
        this.message.set('Owner reassigned.');
        this.refresh();
      });
  }
  addComment() {
    const c = this.selected();
    if (c && this.comment.trim())
      this.run(this.api.comment(c, this.comment), (r) => {
        this.select(r);
        this.comment = '';
        this.loadRelated(r.id);
      });
  }
  upload(event: Event) {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    const c = this.selected();
    if (!file || !c) return;
    if (file.size > 25 * 1024 * 1024) {
      this.error.set('Maximum file size is 25 MB.');
      input.value = '';
      return;
    }
    this.busy.set(true);
    this.error.set('');
    this.progress.set(0);
    this.api.upload(c, file).subscribe({
      next: (e) => {
        if (e.type === HttpEventType.UploadProgress)
          this.progress.set(Math.round((100 * e.loaded) / (e.total ?? file.size)));
        if (e.type === HttpEventType.Response) {
          this.busy.set(false);
          this.progress.set(null);
          this.message.set('Evidence uploaded.');
          this.open(c.id);
        }
      },
      error: (e) => {
        this.progress.set(null);
        this.fail(e);
      },
    });
    input.value = '';
  }
  download(file: Evidence) {
    const c = this.selected();
    if (c)
      this.run(this.api.download(c, file), (blob) => {
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = file.originalName;
        a.click();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
      });
  }
  remove(file: Evidence) {
    const c = this.selected();
    if (
      c &&
      confirm('Remove this evidence from the CAR? The stored file remains retained for audit.')
    )
      this.run(this.api.remove(c, file), () => {
        this.open(c.id);
        this.message.set('Evidence removed from the list; retained for audit.');
      });
  }
  final(c: Car) {
    return ['Closed', 'Cancelled'].includes(c.status);
  }
  private run<T>(work: Observable<T>, success: (result: T) => void) {
    this.busy.set(true);
    this.error.set('');
    this.message.set('');
    work.subscribe({
      next: (r) => {
        this.busy.set(false);
        success(r);
      },
      error: (e) => this.fail(e),
    });
  }
  private fail(e: HttpErrorResponse) {
    this.busy.set(false);
    if (e.status === 401) {
      this.api.logout();
      this.error.set('Sign in again. Credentials were invalid or the session expired.');
      return;
    }
    this.error.set(
      e.error?.errors
        ? Object.values(e.error.errors).flat().join(' ')
        : (e.error?.detail ??
            (e.status === 0
              ? 'Cannot reach the API. Check local HTTPS startup.'
              : `Request failed (${e.status}).`)),
    );
  }
}
