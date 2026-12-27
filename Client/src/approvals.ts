import { Component, Input } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CommonModule } from '@angular/common';
import { request } from './request';
@Component({
  selector: 'account-approvals',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: ` <div class="stack">
    <div class="between">
      <div>
        <h2>{{ pending.length }} awaiting review</h2>
        <p>Pending learners can study. Approval does not confirm email ownership.</p>
      </div>
      <button class="outline" (click)="load()">Refresh</button>
    </div>
    <div class="chips filterbox">
      <label>Find a learner<input type="search" [(ngModel)]="search" /></label
      ><label
        >Status<select [(ngModel)]="status">
          @for (t of ['All', 'Pending Approval', 'Approved', 'Rejected', 'Suspended']; track t) {
            <option>{{ t }}</option>
          }
        </select></label
      >
      <button class="soft" (click)="selectPage()">Select pending</button
      ><button class="primary" [disabled]="busy || !selection.length" (click)="act('Approve')">
        Approve selected ({{ selection.length }})
      </button>
    </div>
    @if (message) {
      <p class="callout" role="status">{{ message }}</p>
    }
    @for (u of visible; track u.id) {
      <article class="card stack">
        <div class="between">
          <label class="inline">
            @if (u.status === 'Pending Approval') {
              <input type="checkbox" [(ngModel)]="u.selected" />
            }
            {{ u.fullName || u.name }} · {{ u.email }}</label
          ><span class="pill" [class.success]="u.status === 'Approved'">{{ u.status }}</span>
        </div>
        <div class="fields">
          <p>
            Registered {{ u.created | date: 'mediumDate' }} · Last login
            {{ (u.login | date: 'short') || 'Never' }}
          </p>
          <p>
            {{ u.name || 'Profile pending' }} · {{ u.years ?? '—' }} years · {{ u.attempts }} assessments
          </p>
          <p>{{ name(u.industry) }} · {{ name(u.profession) }} → {{ name(u.role) }}</p>
          <p>Email ownership · {{ u.emailConfirmed ? 'Confirmed' : 'Unconfirmed' }}</p>
        </div>
        <label
          >Internal review notes<textarea [(ngModel)]="u.reviewNotes" maxlength="2000"></textarea>
        </label>
        <div class="chips">
          @for (t of actions(u); track t) {
            <button
              [class]="t === 'Approve' ? 'primary sm' : 'outline sm'"
              [disabled]="busy"
              (click)="act(t, u)"
            >
              {{ t === 'Note' ? 'Save notes' : t }}
            </button>
          }
          <select aria-label="Plan" [(ngModel)]="u.tier">
            <option>Free</option>
            <option>Pro</option>
            <option>Premium</option></select
          ><button class="outline sm" (click)="act('Plan', u)">Assign plan</button>
        </div>
      </article>
    } @empty {
      <p class="card">No matching accounts.</p>
    }
  </div>`,
})
export class Approvals {
  @Input() catalog: any[] = [];
  people: any[] = [];
  status = 'All';
  search = '';
  message = '';
  busy = false;
  name(id: number) {
    return this.catalog.find((e) => e.id === id)?.name || '—';
  }
  get pending() {
    return this.people.filter((x) => x.status === 'Pending Approval');
  }
  get visible() {
    return this.people.filter(
      (x) =>
        (this.status === 'All' || this.status === x.status) &&
        (x.email + ' ' + x.fullName + ' ' + x.name).toLowerCase().includes(this.search.toLowerCase()),
    );
  }
  get selection() {
    return this.visible.filter((x) => x.selected && x.status === 'Pending Approval');
  }
  selectPage() {
    this.visible
      .filter((x) => x.status === 'Pending Approval')
      .slice(0, 100)
      .forEach((x) => (x.selected = true));
  }
  actions(u: any) {
    return u.status === 'Suspended' || u.status === 'Rejected'
      ? ['Reactivate', 'Note']
      : [...(u.status === 'Pending Approval' ? ['Approve'] : []), 'Reject', 'Suspend', 'Note'];
  }
  ngOnInit() {
    this.load();
  }
  async load() {
    try {
      this.people = await request('admin/approvals');
    } catch (e: any) {
      this.message = e.message;
    }
  }
  async act(action: string, u?: any) {
    if (this.busy || !confirm(action + ' · ' + (u?.email || this.selection.length + ' accounts') + '?'))
      return;
    this.busy = true;
    try {
      await request('admin/approval', {
        ids: u ? [u.id] : this.selection.map((x) => x.id),
        action,
        note: u?.reviewNotes,
        tier: u?.tier,
      });
      this.message = 'Review saved.';
      await this.load();
    } catch (e: any) {
      this.message = e.message;
    } finally {
      this.busy = false;
    }
  }
}
