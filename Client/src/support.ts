import { Component, Input, Output, EventEmitter } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CommonModule } from '@angular/common';
import { request } from './request';
@Component({
  selector: 'sign-in-help',
  imports: [FormsModule, CommonModule],
  template: ` <details class="card stack" (toggle)="clear()">
    <summary>Sign-in help</summary>
    <div class="stack">
      <p>
        {{ person.userName }} · {{ person.suspended ? 'Suspended' : person.approval }} ·
        {{ person.locked ? 'Locked' : 'Unlocked' }}
      </p>
      <p>
        Last successful sign-in · {{ (person.lastLogin | date: 'medium') || 'None' }}. Personal code
        {{ person.hasRecovery ? 'available' : 'not set' }}. Admin reset available after identity check.
      </p>
      <label
        >Support action<select [(ngModel)]="action" (change)="clear()">
          @for (a of actions; track a) {
            <option [value]="a[0]">{{ a[1] }}</option>
          }
        </select></label
      >
      @if (['Display', 'Username', 'Email'].includes(action)) {
        <label>New {{ action }}<input [(ngModel)]="value" autocomplete="off" /></label>
      }
      <label
        >Reason<select [(ngModel)]="reason">
          <option value="">Choose reason</option>
          @for (
            r of ['Identity correction', 'Lost access', 'Display correction', 'Security request'];
            track r
          ) {
            <option>{{ r }}</option>
          }
        </select></label
      >
      <label class="inline"
        ><input type="checkbox" [(ngModel)]="verified" />I verified this learner through our independent
        support process</label
      >
      <label
        >Re-enter your administrator password<input
          type="password"
          autocomplete="current-password"
          [(ngModel)]="password"
      /></label>
      <button class="primary" [disabled]="!verified || !reason || !password || busy" (click)="apply()">
        Confirm action
      </button>
      @if (code) {
        <p role="status">
          Share privately once. Expires in 15 minutes. Use Forgot password → Use recovery code.
        </p>
        <code style="overflow-wrap:anywhere">{{ code }}</code
        ><button class="outline" (click)="clear()">Hide permanently</button>
      }
      <p aria-live="polite">{{ message }}</p>
    </div>
  </details>`,
})
export class SignInHelp {
  @Input() person: any;
  @Output() saved = new EventEmitter<void>();
  actions = [
    ['Display', 'Edit public display name'],
    ['Username', 'Change username'],
    ['Email', 'Correct email'],
    ['Reset', 'Issue one-use reset code'],
    ['Unlock', 'Unlock sign-in'],
    ['Revoke', 'Revoke sessions'],
  ];
  action = 'Display';
  reason = '';
  value = '';
  password = '';
  message = '';
  code = '';
  verified = false;
  busy = false;
  clear() {
    this.password = this.code = this.value = this.reason = this.message = '';
    this.verified = false;
  }
  async apply() {
    if (
      this.busy ||
      !confirm(this.action + ' for ' + this.person.email + '? Sign-in changes invalidate sessions.')
    )
      return;
    this.busy = true;
    const args = {
      id: this.person.id,
      action: this.action,
      reason: this.reason,
      password: this.password,
      verified: this.verified,
      value: this.value,
    };
    this.clear();
    try {
      const r = await request('admin/support', args);
      this.code = r.code;
      this.message = 'Action recorded.';
      this.saved.emit();
    } catch (e: any) {
      this.message = e.message;
    } finally {
      this.busy = false;
    }
  }
}
