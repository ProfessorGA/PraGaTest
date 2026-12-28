import { Component, Input } from '@angular/core';
@Component({
  selector: 'first-steps',
  template: ` <article class="card stack">
    <h2>Starting your first job?</h2>
    <p>
      Use coursework, a volunteer activity or a personal project. You can start without a CV or paid work.
    </p>
    <ol>
      <li>
        <a href="#/initial">Take the 10-question assessment</a>. It gives you a starting point. If you are
        unsure, flag a question and return to it before submitting.
      </li>
      @if (skill) {
        <li>
          <a [href]="'#/lesson/' + skill.id">Learn {{ skill.name }}</a
          >. Read the example, try it yourself and check the explanation.
        </li>
      }
      <li>
        <a href="#/interviews">Practise an introduction</a>. Name one task you did, how you checked it and
        what you learned.
      </li>
    </ol>
    <details>
      <summary>Try a sample first · no points</summary>
      <p>Your class project is ready. What would help someone check your work?</p>
      <button class="outline" (click)="tip = 'Try again. A finished project can still contain mistakes.'">
        Say it is finished
      </button>
      <button class="soft" (click)="tip = 'Exactly. A reader can repeat your steps and compare the result.'">
        Give an example and the result you expect
      </button>
      <p role="status">{{ tip }}</p>
    </details>
    <small
      >Marks describe one test. Provisional means we need more examples before judging a skill. XP counts
      activity.</small
    >
  </article>`,
})
export class FirstSteps {
  @Input() skill: any;
  tip = '';
}
