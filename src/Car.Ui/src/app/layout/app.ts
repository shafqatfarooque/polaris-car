import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DatePipe, NgTemplateOutlet } from '@angular/common';
import { describeApiError } from '../core/http/api-error';
import { HttpErrorResponse, HttpEventType } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Api } from '../core/http/api';
import { Car, Evidence, Person, History } from '../core/models/car.models';
@Component({
  selector: 'app-root',
  imports: [FormsModule, DatePipe, NgTemplateOutlet],
  templateUrl: './app.html',
  styleUrls: ['./shell.css', './dashboard.css', './app.css', './login.css', './workspace.css', './report.css'],
})
export class App {
  readonly api = inject(Api);
  readonly busy = signal(false);
  readonly error = signal('');
  readonly errorTitle = signal('');
  readonly recovery = signal<'connection' | 'reload' | 'none'>('none');
  readonly checkingConnection = signal(false);
  readonly restoring = signal(true);
  readonly message = signal('');
  readonly cars = signal<Car[]>([]);
  readonly total = signal(0);
  readonly workQueue = signal<Car[]>([]);
  readonly queueTotal = signal(0);
  readonly workflowSteps = [
    {
      title: 'Create and submit',
      role: 'Initiator',
      status: 'Draft → Open',
      fields:
        'Describe the problem, plant, severity and source. Assign an owner, approver and due date.',
      done: 'Save the Draft, then open it when required fields are complete.',
    },
    {
      title: 'Contain the issue',
      role: 'Assigned owner',
      status: 'Open → Containment',
      fields: 'Record the immediate action taken to prevent further impact.',
      done: 'Save containment action before continuing to root cause analysis.',
    },
    {
      title: 'Find the root cause',
      role: 'Assigned owner',
      status: 'Root Cause Analysis',
      fields: 'Document why the issue happened and the investigation findings.',
      done: 'Save the root cause before moving to corrective action.',
    },
    {
      title: 'Implement the correction',
      role: 'Assigned owner',
      status: 'Corrective Action',
      fields: 'Record the corrective action plan and attach supporting evidence.',
      done: 'Save the action plan and send the CAR for verification.',
    },
    {
      title: 'Verify the outcome',
      role: 'Approver',
      status: 'Verification → Closed',
      fields: 'Review the investigation, actions and evidence. Record verification notes.',
      done: 'Close if the result is acceptable, or return to corrective action with a reason.',
    },
  ];
  dashboardCards() {
    const summary = this.summary();
    const count = (status: string) => summary?.byStatus.find(item => item.status === status)?.count ?? 0;
    return [
      { label: this.canReview() ? 'All requests' : this.canCreate() ? 'My requests' : 'Assigned requests', value: summary?.total ?? 0, note: this.canReview() ? 'Across your review workspace' : this.canCreate() ? 'Created by you' : 'Assigned to you', action: 'all', icon: 'file' },
      { label: this.canReview() ? 'Awaiting verification' : this.canCreate() ? 'Drafts to submit' : 'Investigation in progress', value: this.canReview() ? count('Verification') : this.canCreate() ? count('Draft') : count('Open') + count('Containment') + count('RootCauseAnalysis') + count('CorrectiveAction'), note: 'Open your work queue', action: 'queue', icon: 'clock' },
      { label: 'Verified and closed', value: count('Closed'), note: 'Completed requests', action: 'closed', icon: 'check' },
      { label: 'Overdue requests', value: summary?.overdue ?? 0, note: 'Past due and still active', action: 'overdue', icon: 'clock' },
    ];
  }
  openDashboardCard(action: string) {
    if (action === 'queue') { this.viewQueue(); return; }
    if (action === 'overdue') { this.navigate('Overdue requests'); return; }
    this.navigate('All requests', action === 'closed' ? 'Closed' : '');
  }
  nextTask(c: Car) {
    if (c.status === 'Draft') return 'Complete and submit';
    if (c.status === 'Open') return 'Start containment';
    if (c.status === 'Containment') return 'Record containment';
    if (c.status === 'RootCauseAnalysis') return 'Record root cause';
    if (c.status === 'CorrectiveAction') return 'Record corrective action';
    if (c.status === 'Verification') return 'Review and verify';
    return 'View request';
  }
  viewQueue() {
    this.navigate(
      this.canReview() ? 'Awaiting review' : this.canCreate() ? 'All requests' : 'My assignments',
      this.canCreate() && !this.canReview() ? 'Draft' : '',
    );
  }
  searchRequests() {
    this.navigate('All requests', '', this.filter.search);
  }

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
    return (
      this.api
        .user()
        ?.roles.some((r) => ['Car.Initiator', 'Car.Owner', 'Car.Approver'].includes(r)) ?? false
    );
  }
  canReview() {
    return this.api.user()?.roles.includes('Car.Approver') ?? false;
  }
  canOwn() {
    return this.api.user()?.roles.some((r) => ['Car.Owner', 'Car.Approver'].includes(r)) ?? false;
  }
  canNavigate(view: string) {
    return view === 'Accounts'
      ? this.isAdmin()
      : this.hasCarRole() &&
          (view !== 'Awaiting review' || this.canReview()) &&
          (view !== 'My assignments' || this.canOwn());
  }
  constructor() {
    this.api.restore().subscribe({
      next: () => {
        this.restoring.set(false);
        this.startWorkspace();
      },
      error: (e) => {
        this.restoring.set(false);
        if (e.status !== 401) this.fail(e);
      },
    });
  }
  private startWorkspace() {
    if (!this.hasCarRole()) {
      if (this.isAdmin()) this.navigate('Accounts');
      return;
    }
    this.activeNav.set('Dashboard');
    this.api.users().subscribe({ next: (r) => this.people.set(r), error: (e) => this.fail(e) });
    this.refresh();
    const id = new URLSearchParams(location.search).get('car');
    if (id) this.open(id);
  }
  closeDetail() {
    this.creating.set(false);
    this.selected.set(null);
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
        ?.roles.map((r) =>
          r === 'Account.Administrator' ? 'Account administrator' : r.replace('Car.', ''),
        )
        .join(' / ') ?? ''
    );
  }
  viewLabel(view: string) {
    if (view === 'Dashboard') return `${this.roleLabel()} dashboard`;
    if (view === 'All requests' && !this.canReview())
      return this.canCreate() ? 'My requests' : 'Assigned requests';
    return view;
  }
  accessDetails() {
    const access: string[] = [];
    if (this.canCreate())
      access.push(
        'Create a CAR, edit your Draft and submit it to the assigned owner.',
        'Track your own requests, upload evidence and view their history.',
      );
    if (this.api.user()?.roles.includes('Car.Owner'))
      access.push(
        'View assigned CARs and record containment, root cause and corrective action.',
        'Send completed work for verification. You cannot create or close a CAR without the relevant role.',
      );
    if (this.canReview())
      access.push(
        'View all CARs, record verification and close or return requests for correction.',
        'Cancel requests with a reason, reassign owners and manage evidence. Owner-stage work requires assignment.',
      );
    if (this.isAdmin())
      access.push(
        'Create and list user accounts with Initiator, Owner or Approver roles.',
        'Account administrator access alone does not allow viewing or creating CARs, investigation or approval.',
      );
    return access;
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
  navigate(view: string, status = '', search = '') {
    if (!this.canNavigate(view)) return;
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
      status,
      severity: '',
      plant: '',
      owner: '',
      overdue: '',
      search,
      sort: 'created',
    };
    this.showFilters.set(false);
    this.error.set('');
    this.message.set('');
    if (view === 'Workflow guide') return;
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
    setTimeout(() => {
      const dialog = document.getElementById('car-detail');
      if (dialog instanceof HTMLDialogElement && !dialog.open) dialog.showModal();
    }, 0);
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
    return this.api.user()?.roles.includes('Car.Initiator');
  }
  login() {
    this.run(this.api.login(this.username, this.password), () => {
      this.password = '';
      this.startWorkspace();
    });
  }
  logout() {
    this.run(this.api.logout(), () => {
      this.selected.set(null);
      this.summary.set(null);
      this.cars.set([]);
      this.error.set('');
      this.password = '';
      this.accounts.set([]);
      this.accountInput.password = '';
      this.workQueue.set([]);
      this.queueTotal.set(0);
      this.creating.set(false);
      this.message.set('');
    });
  }
  refresh() {
    this.load();
    if (this.activeNav() === 'Dashboard')
      this.api.list({ actionable: 'true', sort: 'due', page: 1, size: 5 }).subscribe({
        next: (r) => {
          this.workQueue.set(r.items);
          this.queueTotal.set(r.total);
        },
        error: (e) => this.fail(e),
      });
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
    if (!this.canCreate()) return;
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
    if (file.size > 20 * 1024 * 1024) {
      this.error.set('Maximum file size is 20 MB.');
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
          this.open(c.id);
          this.message.set('Evidence uploaded.');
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
  checkConnection() {
    if (this.checkingConnection()) return;
    this.checkingConnection.set(true);
    this.api.readiness().subscribe({
      next: () => {
        this.checkingConnection.set(false);
        this.error.set('');
        this.message.set(
          'Service is available. You can continue. Check the latest request before retrying a save.',
        );
        if (!this.api.user())
          this.api.restore().subscribe({
            next: () => this.startWorkspace(),
            error: (e) => {
              if (e.status !== 401) this.fail(e);
            },
          });
      },
      error: (e) => {
        this.checkingConnection.set(false);
        this.fail(e);
      },
    });
  }
  private fail(e: HttpErrorResponse) {
    this.busy.set(false);
    const signingIn = !this.api.user();
    const problem = describeApiError(e.status, e.error, signingIn);
    if (e.status === 401 && !signingIn) {
      this.api.clearSession();
      this.selected.set(null);
      this.creating.set(false);
      this.cars.set([]);
      this.workQueue.set([]);
      this.accounts.set([]);
      this.accountInput.password = '';
    }
    this.errorTitle.set(problem.title);
    this.recovery.set(problem.recovery);
    this.error.set(problem.message);
  }
}
