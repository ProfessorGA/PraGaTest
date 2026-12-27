import { Operations } from './operations';
import { Approvals } from './approvals';
import { Monitor } from './monitor';
import { Component, EventEmitter, Output } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { request } from './request';
@Component({
  selector: 'admin-portal',
  standalone: true,
  imports: [CommonModule, FormsModule, Monitor, Approvals, Operations],
  templateUrl: './admin.html',
})
export class Admin {
  @Output() leave = new EventEmitter();
  @Output() theme = new EventEmitter();
  tabs = [
    'Overview',
    'Account approvals',
    'V3 management',
    'Reward',
    'Live users',
    'AI analytics',
    'Users',
    'Industry',
    'Profession',
    'Role',
    'Skill',
    'Concept',
    'Level',
    'Mappings',
    'Questions',
    'Practical tasks',
    'AI review',
    'Reports',
    'Assessments',
    'Scoring',
    'Roadmap',
    'Leaderboard',
    'Badge',
    'Notifications',
    'AI and sources',
    'Article',
    'Usage',
    'Audit logs',
    'System',
  ];
  current = 'Overview';
  data: any;
  edit: any;
  search = '';
  page = 1;
  message = '';
  busy = false;
  role = 0;
  max = 25;
  parent: any = { Role: 'Profession', Profession: 'Industry', Article: 'Skill', Concept: 'Skill' };
  kinds = [
    'Single choice',
    'Multiple select',
    'True or false',
    'Written',
    'Scenario',
    'Logical reasoning',
    'Problem solving',
    'Practical',
    'Coding',
  ];
  weights = ['Knowledge', 'Practical', 'Problem solving', 'Coverage', 'Decision-making', 'Communication'];
  rubric = [
    'Correctness',
    'Reasoning',
    'Approach',
    'Efficiency',
    'Completeness',
    'Professional standards',
    'Best practices',
  ];
  async ngOnInit() {
    await this.load();
  }
  async load() {
    try {
      this.data = await request('admin?page=' + this.page);
    } catch (e: any) {
      this.message = e.message;
    }
  }
  async password(old: HTMLInputElement, next: HTMLInputElement, confirm: HTMLInputElement) {
    if (next.value !== confirm.value) {
      this.message = 'Passwords do not match.';
      return;
    }
    try {
      await request('account', { email: 'change', password: old.value, token: next.value });
      old.value = next.value = confirm.value = '';
      location.reload();
    } catch (e: any) {
      this.message = e.message;
    }
  }
  cat(kind: string) {
    return this.data.catalog.filter((e: any) => e.kind === kind);
  }
  name(id: number) {
    return this.data.catalog.find((e: any) => e.id === id)?.name;
  }
  open(t: string) {
    this.current = t;
    this.edit = null;
    this.search = '';
    this.message = '';
    this.role = 0;
    this.max = 25;
  }
  get question() {
    return ['Questions', 'Practical tasks', 'AI review'].includes(this.current);
  }
  get records() {
    const c = this.current;
    return (
      c === 'Mappings'
        ? this.data.requirements
        : this.question
          ? this.data.questions.filter(
              (x: any) =>
                c === 'Questions' ||
                (c === 'AI review'
                  ? x.source.startsWith('AI')
                  : ['Coding', 'Practical'].includes(x.format)),
            )
          : this.cat(c)
    ).filter((e: any) =>
      [e.name, e.prompt, this.name(e.skillId), this.name(e.roleId)]
        .join(' ')
        .toLowerCase()
        .includes(this.search.toLowerCase()),
    );
  }
  change(row?: any) {
    this.edit = row
      ? structuredClone(row)
      : this.question
        ? {
            format: this.current === 'Practical tasks' ? 'Practical' : 'Single choice',
            difficulty: 'Intermediate',
            enabled: true,
            options: '[]',
            tests: '[]',
            source: 'Editorial',
          }
        : this.current === 'Mappings'
          ? { importance: 80, category: 'Mandatory' }
          : { kind: this.current, name: '', details: '', enabled: true };
  }
  async save(action: string, data: any) {
    if (this.busy) return;
    this.busy = true;
    try {
      await request('admin/' + action, data);
      this.edit = null;
      await this.load();
      this.message = 'Changes saved';
    } catch (e: any) {
      this.message = e.message;
    } finally {
      this.busy = false;
    }
  }
  async turn(n: number) {
    this.page += n;
    await this.load();
  }
}
