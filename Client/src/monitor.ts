import { SignInHelp } from './support';
import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { request } from './request';

@Component({
  selector: 'praga-monitor',
  standalone: true,
  imports: [CommonModule, FormsModule, SignInHelp],
  templateUrl: './monitor.html',
})
export class Monitor {
  @Input() view = 'Overview';
  @Input() catalog: any[] = [];
  dates = [
    'Today',
    'Yesterday',
    'Last 7 days',
    'Last 30 days',
    'This week',
    'This month',
    'Last month',
    'This year',
    'All time',
    'Custom',
  ];
  tabs = [
    'Profile',
    'Learning progress',
    'Task history',
    'Performance',
    'Activity',
    'Devices',
    'Rewards',
    'AI insights',
  ];
  range = 'Last 30 days';
  from = '';
  until = '';
  status = '';
  query = '';
  data: any;
  person: any;
  tab = 'Profile';
  error = '';
  message = '';
  insight: any;
  interval: any;
  busy = false;
  visible = 25;
  filter: any = { industry: 0, profession: 0, role: 0, skill: 0 };
  keys = Object.keys;
  json = JSON;
  math = Math;
  ngOnInit() {
    this.refresh();
    this.interval = setInterval(() => {
      if (!document.hidden) this.refresh(true);
    }, 15000);
  }
  ngOnDestroy() {
    clearInterval(this.interval);
  }
  ngOnChanges() {
    this.person = null;
    this.insight = null;
    this.error = '';
    this.message = '';
  }
  name(id: number) {
    return this.catalog.find((e) => e.id === id)?.name || 'Unknown';
  }
  choices(field: string) {
    return this.catalog.filter(
      (e) =>
        e.enabled &&
        e.kind.toLowerCase() === field &&
        (!(field === 'profession' && this.filter.industry) || e.parentId === this.filter.industry) &&
        (!(field === 'role' && this.filter.profession) || e.parentId === this.filter.profession),
    );
  }
  label(k: string) {
    return k.replace(/([A-Z])/g, ' $1').replace(/^./, (m) => m.toUpperCase());
  }
  rows(o: any) {
    return Object.entries(o || {})
      .filter(
        ([k, v]) =>
          !Array.isArray(v) &&
          k !== 'picture' &&
          k !== 'memberId' &&
          k !== 'version' &&
          k !== 'breakdown' &&
          typeof v !== 'object',
      )
      .map(([key, value]) => ({ key: this.label(key), value }));
  }
  span(person = false) {
    const n = new Date(),
      day = 86400000,
      t = Date.UTC(n.getUTCFullYear(), n.getUTCMonth(), n.getUTCDate()),
      m = Date.UTC(n.getUTCFullYear(), n.getUTCMonth(), 1);
    let start = t,
      end = t + day;
    switch (person ? 'All time' : this.range) {
      case 'Yesterday':
        start -= day;
        end = t;
        break;
      case 'Last 7 days':
        start -= 6 * day;
        break;
      case 'Last 30 days':
        start -= 29 * day;
        break;
      case 'This week':
        start -= ((n.getUTCDay() + 6) % 7) * day;
        break;
      case 'This month':
        start = m;
        break;
      case 'Last month':
        start = Date.UTC(n.getUTCFullYear(), n.getUTCMonth() - 1, 1);
        end = m;
        break;
      case 'This year':
        start = Date.UTC(n.getUTCFullYear(), 0, 1);
        break;
      case 'All time':
        start = 0;
        break;
      case 'Custom':
        start = Date.parse(this.from);
        end = Date.parse(this.until) + day;
        break;
    }
    if (!(start < end)) throw Error('Choose a valid date range.');
    return { from: new Date(start).toISOString(), until: new Date(end).toISOString() };
  }
  async refresh(auto = false) {
    if (this.busy) return;
    try {
      this.busy = true;
      if (!auto) {
        this.error = '';
        this.insight = null;
      }
      this.data = await request('admin/monitor?' + new URLSearchParams({ ...this.span(), ...this.filter }));
    } catch (e: any) {
      this.error = e.message;
    } finally {
      this.busy = false;
    }
  }
  get users() {
    return (this.data?.users || []).filter(
      (u: any) =>
        (!this.status || u.status === this.status) &&
        (u.email + ' ' + u.userName + ' ' + u.fullName + ' ' + u.id).toLowerCase().includes(this.query.toLowerCase()),
    );
  }
  get a() {
    return this.person?.analysis || this.data.analysis;
  }
  get recent() {
    return this.a.trend.slice(-30);
  }
  get path() {
    return this.recent.map((x: any, i: number) => [this.x(i), 145 - x.score * 1.28].join(',')).join(' ');
  }
  x(i: number) {
    return 15 + (i * 460) / Math.max(this.recent.length - 1, 1);
  }
  radar(factor: number, real = false) {
    const arr = this.a.skillData.slice(0, 6);
    return arr
      .map((s: any, i: number) => {
        const angle = (i * 2 * Math.PI) / arr.length,
          r = 80 * factor * (real ? s.average / 100 : 1);
        return [100 + r * Math.sin(angle), 100 - r * Math.cos(angle)].join(',');
      })
      .join(' ');
  }
  duration(date: string, end?: string) {
    return date
      ? Math.max(0, Math.floor(((end ? Date.parse(end) : Date.now()) - Date.parse(date)) / 60000)) + ' min'
      : '—';
  }
  get done() {
    return this.person.activities.filter((a: any) => a.done).length;
  }
  get missed() {
    return this.person.activities.filter(
      (a: any) => !a.done && Date.parse(a.created) + a.day * 86400000 < Date.now(),
    ).length;
  }
  async select(id: string) {
    try {
      this.person = await request('admin/person/' + id);
      this.insight = null;
      this.tab = 'Profile';
      this.error = '';
      window.scrollTo(0, 0);
    } catch (e: any) {
      this.error = e.message;
    }
  }
  async act(action: string, reference?: string) {
    const p = this.person;
    if (!window.confirm('Confirm ' + action + ' for ' + p.email + '?')) return;
    try {
      const tab = this.tab;
      await request(
        action === 'member' ? 'admin/member' : 'admin/person/' + p.id + '/' + action,
        action === 'member' ? { id: p.id } : { reference, all: !reference },
      );
      await this.select(p.id);
      this.tab = tab;
      await this.refresh();
      this.message = 'Action completed.';
    } catch (e: any) {
      this.error = e.message;
    }
  }
  async ask() {
    try {
      this.error = '';
      this.insight = await request(
        'admin/insight',
        this.person ? { ...this.span(true), person: this.person.id } : { ...this.span(), ...this.filter },
      );
    } catch (e: any) {
      this.error = e.message;
    }
  }
  async export(type: string) {
    try {
      const { writeReport } = await import('./exports');
      const title = this.person ? 'Learner ' + this.person.fullName : this.view + ' · ' + this.range;
      await request('admin/export', { title: type, route: this.person?.id || this.view });
      const records = [
        ['PraGa Test V4.0', title],
        ['Period', this.person ? 'All time' : this.range],
        ...(this.person ? [] : this.rows(this.data.totals).map((x) => [x.key, x.value])),
        ...this.rows(this.a).map((x) => [x.key, x.value]),
        ...(this.person
          ? this.person.ledger.map((l: any) => [l.type + ' ' + l.source, l.amount + ' XP'])
          : Object.entries(this.filter)
              .filter(([k, v]) => v)
              .map(([k, v]) => [this.label(k), this.name(Number(v))])),
        ...(this.a.topics || []).map((t: any) => [
          t.skill + ' / ' + t.format,
          t.mean + '% (' + t.count + ' answers)',
        ]),
        ...this.a.skillData.map((s: any) => [s.name, (s.average==null?'Insufficient evidence':s.average+'%')+' · '+s.learners+' eligible learners · '+s.assessed+' tasks']),
        ...this.a.trend.map((s: any) => [s.day.slice(0, 10), s.score + '/100 · ' + s.count + ' sessions']),
      ];
      await writeReport(type, records);
    } catch (e: any) {
      this.error = e.message;
    }
  }
}
