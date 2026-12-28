import { Component, Injectable, signal } from '@angular/core';
const stages: Record<string, string> = {
  auth: 'Signing in',
  state: 'Loading your dashboard',
  admin: 'Loading administration',
  profile: 'Saving profile',
  start: 'Preparing assessment',
  finish: 'Marking answers',
  resume: 'Reading CV',
  posting: 'Reading job description',
  coach: 'Waiting for coaching',
  compile: 'Running isolated tests',
  board: 'Updating standings',
  file: 'Saving changes',
  studio: 'Opening workspace',
  refresh: 'Checking market sources',
  export: 'Preparing export',
  lesson: 'Preparing lesson',
  answer: 'Saving answer',
};
type Task = {
  token: string;
  scope: string;
  stage: string;
  started: number;
  updated: string;
  done: number;
  total: number;
  status: string;
  cancel?: () => void;
  retry?: () => void;
};
@Injectable({ providedIn: 'root' })
export class Operations {
  jobs = signal<Task[]>([]);
  begin(scope: string, stage: string, cancel?: () => void) {
    const task: Task = {
      token: crypto.randomUUID(),
      scope,
      stage,
      cancel,
      started: Date.now(),
      updated: '',
      done: 0,
      total: 0,
      status: 'Running',
    };
    this.jobs.update((a) => [...a.filter((x) => x.scope !== scope || x.status !== 'Failed'), task]);
    return task;
  }
  update = (x: any) =>
    this.jobs.update((a) =>
      a.map((j) =>
        j.token !== x.token || j.updated > x.updated || j.status !== 'Running' ? j : { ...j, ...x },
      ),
    );
  end(j: Task) {
    this.jobs.update((a) => a.filter((x) => x.token !== j.token));
  }
  async track<T>(
    scope: string,
    fn: (step: (stage: string, done: number, total: number) => void) => Promise<T>,
  ) {
    const task = this.begin(scope, scope);
    try {
      return await fn((stage, done, total) => this.update({ ...task, stage, done, total }));
    } finally {
      this.end(task);
    }
  }
  async fetch(path: string, options: RequestInit) {
    const key = path.split(/[/?]/)[0];
    if (['pulse', 'heartbeat', 'visit', 'seen', 'activity'].includes(key))
      return fetch('/api/' + path, options);
    const safe = !options.body,
      remote = ['start', 'finish', 'compile', 'coach', 'resume', 'refresh'].includes(key);
    const ctrl = new AbortController(),
      task = this.begin(
        key,
        path === 'auth/status' ? 'Connecting to PraGa Test' : stages[key] || 'Loading ' + key,
        safe || key === 'resume' ? () => ctrl.abort() : undefined,
      );
    const headers = options.headers as Record<string, string>;
    if (remote) headers['X-Operation'] = task.token;
    const poll = remote ? setInterval(() => this.poll(task.token), 3200) : 0;
    if (remote && ['start', 'finish'].includes(key)) sessionStorage.setItem('work-id', task.token);
    let interrupted = false;
    try {
      const r = await fetch('/api/' + path, { ...options, signal: ctrl.signal });
      if (!r.ok) {
        this.update({ ...task, status: 'Failed', stage: 'Check the message and retry this action.' });
      }
      return r;
    } catch (e) {
      if (safe && !ctrl.signal.aborted) {
        interrupted = true;
        const close = () => this.end(task);
        this.update({
          ...task,
          status: 'Failed',
          stage: 'Connection interrupted · ' + task.stage,
          cancel: close,
          retry: () => {
            close();
            location.reload();
          },
        });
        setTimeout(close, 30000);
      }
      throw Error(
        ctrl.signal.aborted
          ? 'Cancelled. Your draft is unchanged.'
          : 'Connection interrupted. Check your connection and retry.',
      );
    } finally {
      clearInterval(poll);
      if (!interrupted) this.end(task);
      if (sessionStorage.getItem('work-id') === task.token) sessionStorage.removeItem('work-id');
    }
  }
  async poll(token: string) {
    try {
      const r = await fetch('/api/work/' + token);
      if (r.ok) {
        const v = await r.json();
        this.update(v);
        return v;
      }
    } catch {}
  }
  async recover() {
    const token = sessionStorage.getItem('work-id');
    if (!token) return;
    const j = this.begin('reconnect', 'Restoring assessment');
    j.token = token;
    try {
      for (let i = 0; i < 30; i++) {
        const v = await this.poll(token);
        if (!v || v.status !== 'Running') {
          if (v?.status === 'Ready' && v.target) location.hash = '/session/' + v.target;
          break;
        }
        await new Promise((r) => setTimeout(r, 2000));
      }
    } finally {
      this.end(j);
      sessionStorage.removeItem('work-id');
    }
  }
}
export const operations = new Operations();
@Component({
  selector: 'operation-status',
  template: `
    @for (j of jobs(); track j.token) {
      @if (now() - j.started > 380) {
        <div class="op card" role="status" aria-live="polite">
          <strong>{{ label(j) }}</strong> · {{ seconds(j) }} s
          @if (j.total) {
            <p>{{ j.done }} of {{ j.total }} · {{ percent(j) }}% of steps</p>
            <progress [value]="percent(j)" max="100" [attr.aria-label]="j.stage"></progress>
          } @else {
            <progress [attr.aria-label]="j.stage"></progress>
          }
          @if (j.retry) {
            <button class="text" (click)="j.retry()">Reload page</button>
          }
          @if (j.cancel) {
            <button class="text" (click)="j.cancel()">{{ j.retry ? 'Dismiss' : 'Cancel' }}</button>
          }
        </div>
      }
    }
  `,
  styles: [
    `
      :host {
        position: fixed;
        bottom: 82px;
        right: 12px;
        width: min(320px, 92vw);
        z-index: 120;
        pointer-events: none;
      }
      .op {
        padding: 12px;
        font-size: 13px;
        box-shadow: 0 4px 24px #25254424;
      }
      .op button {
        pointer-events: auto;
      }
      progress {
        display: block;
        accent-color: #6849ed;
        width: 100%;
        height: 8px;
      }
      @media (prefers-reduced-motion: reduce) {
        progress:indeterminate {
          visibility: hidden;
        }
      }
    `,
  ],
})
export class OperationStatus {
  jobs = operations.jobs;
  now = signal(Date.now());
  timer = setInterval(() => {
    if (this.jobs().length) this.now.set(Date.now());
  }, 250);
  seconds(j: Task) {
    return Math.floor((this.now() - j.started) / 1000);
  }
  percent(j: Task) {
    return Math.min(j.status === 'Ready' ? 100 : 99, Math.floor((j.done / j.total) * 100));
  }
  label(j: Task) {
    const t = this.seconds(j);
    return t > 6 && !j.updated && j.scope === 'auth'
      ? 'Waking up the server'
      : t > 6 && !j.updated && j.scope === 'start'
        ? 'Waiting for the assessment service'
        : t > 12
          ? 'Still processing · ' + j.stage
          : j.stage;
  }
  ngOnDestroy() {
    clearInterval(this.timer);
  }
}
