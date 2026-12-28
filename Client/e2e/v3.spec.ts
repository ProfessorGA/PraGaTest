import { test, expect, type APIRequestContext, type BrowserContext } from '@playwright/test';
import { randomUUID } from 'node:crypto';
import { readFile } from 'node:fs/promises';
import { unzipSync } from 'fflate';
const post = (a: APIRequestContext, path: string, data: any = {}) =>
  a.post('/api/' + path, { headers: { 'X-Forge': '1' }, data });
async function call(a: APIRequestContext, path: string, data?: any, status = 200) {
  const res = data === undefined ? await a.get('/api/' + path) : await post(a, path, data);
  expect(res.status(), path).toBe(status);
  const body = await res.text();
  return body ? JSON.parse(body) : {};
}
async function learner(c: BrowserContext, industry: string, profession: string) {
  const a = c.request,
    user = { email: randomUUID() + '@example.test', password: 'As1!' + randomUUID() };
  await call(a, 'auth/register', { ...user, confirm: user.password, fullName: 'V3 Learner', accept: true });
  await call(a, 'auth/login', user);
  const s = await call(a, 'state');
  expect(s.approval).toBe('Pending Approval');
  expect(s.emailConfirmed).toBe(false);
  const id = (k: string, n: string) => s.cat.find((x: any) => x.kind === k && x.name === n).id;
  await call(a, 'zone', { title: 'Asia/Kolkata', route: '' });
  await call(a, 'profile', {
    profile: {
      name: 'V3 Learner',
      alias: 'QA',
      country: 'India',
      location: 'Kochi',
      industryId: id('Industry', industry),
      professionId: id('Profession', profession),
      currentRoleId: id('Role', profession),
    },
    goal: { roleId: id('Role', profession), levelId: id('Level', 'Entry'), location: 'Remote' },
    skills: [],
  });
  return user;
}
test('V3 approvals, learning continuity, local calendar, account recovery and privacy', async ({
  browser,
  baseURL,
  page,
}) => {
  expect(new URL(baseURL!).hostname).toBe('localhost');
  const a = page.request,
    admin = await browser.newContext({ baseURL }),
    op = admin.request;
  await call(op, 'auth/login', { email: process.env.Admin__Email, password: process.env.Admin__Password });
  const user = await learner(page.context(), 'Medical and Healthcare', 'Registered Nurse');
  const rows = await call(op, 'admin/approvals'),
    id = rows.find((p: any) => p.email === user.email).id;
  try {
    const initial = await call(a, 'start', { mode: 'Initial assessment' });
    const session = await call(a, 'session/' + initial.id);
    expect(session.questions).toHaveLength(10);
    expect(session.questions.every((q: any) => q.answer === null)).toBeTruthy();
    const daily = await call(a, 'start', { mode: 'Daily challenge' });
    const qs = (await call(a, 'session/' + daily.id)).questions;
    expect(qs).toHaveLength(3);
    await call(a, 'finish/' + daily.id, {}, 400);
    for (const q of qs)
      await call(a, 'answer', {
        id: q.id,
        value: q.options[0] || 'Confirm safety and escalate, verify and document.',
        flag: false,
      });
    await call(a, 'finish/' + daily.id, {});
    expect((await call(a, 'start', { mode: 'Daily challenge' })).id).toBe(daily.id);
    await call(a, 'admin/approval', { ids: [id], action: 'Approve' }, 403);
    await call(op, 'admin/approval', {
      ids: [id],
      action: 'Approve',
      note: 'Only administrators should see this',
    });
    const state = await call(a, 'state');
    expect(state.approval).toBe('Approved');
    expect(state.emailConfirmed).toBe(false);
    expect(state.reviewNotes).toBeUndefined();
    expect(state.week.count).toBe(1);
    expect(state.week.zone).toBe('Asia/Kolkata');
    await call(op, 'admin/approval', { ids: [id], action: 'Reject' });
    await call(a, 'state', undefined, 401);
    await call(a, 'auth/login', user, 400);
    await call(op, 'admin/approval', { ids: [id], action: 'Reactivate' });
    await call(a, 'auth/login', user);
    await call(op, 'admin/approval', { ids: [id], action: 'Suspend' });
    await call(a, 'state', undefined, 401);
    await call(op, 'admin/approval', { ids: [id], action: 'Reactivate' });
    await call(a, 'auth/login', user);
    const recovery = await call(a, 'recovery-code', user);
    const reset = { email: user.email, code: recovery.code, password: 'New8!' + randomUUID() };
    await call(a, 'auth/recover', reset);
    user.password = reset.password;
    await call(a, 'auth/recover', reset, 400);
    await call(a, 'auth/login', user);
    await call(op, 'admin/operations?from=2020-01-01T00:00:00.000Z&until=2040-01-01T00:00:00.000Z');
    expect((await call(a, 'state')).week.count).toBe(1);
  } finally {
    await post(op, 'auth/logout');
    await admin.close();
    await post(a, 'account', { ...user, email: 'delete' });
  }
});
test('Gaming, job analysis, eight text rounds, notes, exports and responsive V3 screens', async ({
  page,
  baseURL,
}) => {
  expect(new URL(baseURL!).hostname).toBe('localhost');
  const a = page.request,
    user = await learner(page.context(), 'Gaming', 'Game Developer');
  page.setDefaultTimeout(7500);
  const errors: string[] = [];
  page.on('pageerror', (e) => errors.push(e.name + e.message.slice(0, 70)));
  try {
    const s = await call(a, 'state');
    expect(s.skills.length).toBeGreaterThan(2);
    const initial = await call(a, 'start', { mode: 'Initial assessment' });
    expect((await call(a, 'session/' + initial.id)).questions.length).toBe(10);
    await call(a, 'compile', { language: 'Python', code: 'print(1)' }, 400);
    await page.goto('/#/dashboard');
    await expect(page.getByText('Skill Capability', { exact: true })).toBeVisible();
    await expect(page.locator('.dayStrip button')).toHaveCount(7);
    await page.locator('.wheel circle').first().dispatchEvent('click');
    const jump = async (v: string) => {
      await page.goto('/#/' + v);
      await expect(page.locator('main')).toHaveAttribute('data-route', v);
      await expect(page.locator('career-studio .studio').first()).toBeVisible();
      await page.waitForTimeout(140);
    };
    await jump('jobs');
    await page
      .getByLabel('Job description', { exact: true })
      .fill('Required Game loops and Playtesting. Preferred Game accessibility. 3 years experience.');
    await page.getByText('Analyze and save', { exact: true }).click();
    await expect(page.getByText('Saved privately.')).toBeVisible();
    await jump('interviews');
    await page.getByText('Start eight rounds').click();
    for (let i = 0; i < 11; i++) {
      const box = page.getByPlaceholder('Type your answer');
      await expect(box).toHaveValue('');
      await box.fill('I compared 2 alternatives because the result mattered. I tested it.');
      await page.getByText('Submit answer', { exact: true }).click();
    }
    await expect(page.getByText(/practice performance/)).toBeVisible();
    await jump('notes');
    await page.getByPlaceholder('Title', { exact: true }).fill('Rendering');
    await page.getByPlaceholder('What did you learn?').fill('Measure frame time.');
    await page.getByText('Save note', { exact: true }).click();
    await expect(page.getByText('Measure frame time.', { exact: true })).toBeVisible();
    await jump('resume');
    for (const type of ['PDF', 'DOCX']) {
      const d = page.waitForEvent('download');
      await page.getByText('Download ' + type, { exact: true }).click();
      const bytes = await readFile(await (await d).path());
      if (type === 'PDF') expect(bytes.toString('ascii', 0, 4)).toBe('%PDF');
      else expect(unzipSync(bytes)['word/document.xml']).toBeDefined();
    }
    for (const v of [
      'career',
      'jobs',
      'interviews',
      'notes',
      'communication',
      'wallet',
      'rooms',
      'preferences',
      'code',
    ]) {
      await jump(v);
      if (v === 'code') await expect(page.locator('.cm-editor')).toBeVisible();
      for (const width of [320, 390, 768, 960, 1152, 1440, 1920, 3840]) {
        await page.setViewportSize({ width, height: 850 });
        await page.evaluate(
          () => new Promise((resolve) => requestAnimationFrame(() => requestAnimationFrame(resolve))),
        );
        expect(
          await page.evaluate(() => document.documentElement.scrollWidth),
          v + ' ' + width,
        ).toBeLessThanOrEqual(width + 1);
      }
    }
    expect(errors).toEqual([]);
  } finally {
    await call(a, 'account', { ...user, email: 'delete' });
  }
});
test('private rooms, answer lock, no XP, restricted wallet and private notes', async ({
  page,
  baseURL,
  browser,
}) => {
  expect(new URL(baseURL!).hostname).toBe('localhost');
  const b = await browser.newContext({ baseURL }),
    a = page.request;
  const user = await learner(page.context(), 'Gaming', 'Unity Developer'),
    other = await learner(b, 'Gaming', 'Game Tester');
  try {
    const s = await call(a, 'state');
    const r = await call(a, 'room', { action: 'create', skill: s.skills[0].id, seconds: 10, capacity: 2 });
    const code = r.code;
    await call(b.request, 'room', { action: 'join', code });
    const q = await call(a, 'room', { action: 'start', code });
    expect(q.review).toBeNull();
    expect(q.answer).toBeUndefined();
    const ans = { action: 'answer', code, number: 0, value: q.options[0] };
    await call(a, 'room', ans);
    await call(a, 'room', ans, 400);
    await call(a, 'file', { kind: 'Note', key: '1', data: { body: 'private' } });
    expect((await call(b.request, 'studio')).files).toHaveLength(0);
    await call(a, 'redeem', { id: s.cat.find((e: any) => e.kind === 'Reward').id }, 400);
    expect(q.count).toBeGreaterThan(0);
    await page.waitForTimeout(q.count*10000+200);
    const final = await call(b.request, 'room', { action: 'state', code });
    expect(final.finished).toBeTruthy();
    expect(final.review[0].explanation).toBeTruthy();
    expect((await call(a, 'state')).xp).toEqual(0);
  } finally {
    await call(a, 'account', { ...user, email: 'delete' });
    await call(b.request, 'account', { ...other, email: 'delete' });
    await b.close();
  }
});

test('earned XP is spent once, QR certificate verifies, offline page excludes private data', async ({
  page,
  baseURL,
  browser,
}) => {
  expect(new URL(baseURL!).hostname).toBe('localhost');
  const a = page.request,
    user = await learner(page.context(), 'Information Technology', 'Software Engineer');
  const guest = await browser.newContext({ baseURL });
  try {
    const s = await call(a, 'state');
    const skillId = s.skills.find((x: any) => x.name === 'Angular').id;
    const pairs = [
      ['Dependency injection', 'On the editor component'],
      ['Components', 'Emit an output event'],
      ['Data binding', 'Bind the disabled property to a boolean'],
      ['Services', 'In an injected order service'],
      ['Routing', 'Changes to the route parameter map'],
      ['RxJS', 'switchMap'],
      ['Signals', 'A computed signal'],
      ['Reactive forms', 'A validator on their form group'],
      ['Change detection', 'Pass a new input reference'],
      ['State management', 'Derive the filtered view from canonical state'],
      ['Rendering performance', 'A stable unique product ID'],
      ['Application architecture', 'A lazy route for reporting'],
    ];
    for (const [topic, value] of pairs) {
      const r = await call(a, 'start', {
        mode: 'Topic practice',
        skillId,
        count: 1,
        topic,
        format: 'Single choice',
      });
      const q = (await call(a, 'session/' + r.id)).questions[0];
      await call(a, 'answer', { id: q.id, value, flag: false });
      await call(a, 'finish/' + r.id, {});
      if ((await call(a, 'studio')).balance >= 50) break;
    }
    const id = s.cat.find((x: any) => x.name === 'Midnight theme').id;
    const res = await Promise.all([post(a, 'redeem', { id }), post(a, 'redeem', { id })]);
    expect(res.map((x) => x.status()).sort()).toEqual([200, 400]);
    await call(a, 'certificate', {});
    const wallet = await call(a, 'studio');
    expect(wallet.balance).toBe(wallet.earned - 50);
    const code = wallet.certs[0].code;
    const cert = await call(guest.request, 'certificate/' + code);
    expect(cert.learner).toBe('V3 Learner');
    expect(cert.email).toBeUndefined();
    await page.goto('/#/wallet');
    const d = page.waitForEvent('download', { timeout: 12000 });
    await page.getByText('Download PDF', { exact: true }).first().click();
    const file = await readFile(await (await d).path());
    expect(file.toString('ascii', 0, 4)).toBe('%PDF');
    await page.evaluate(() => navigator.serviceWorker.ready.then(() => true));
    await page.waitForFunction(() => !!navigator.serviceWorker.controller);
    expect(
      await page.evaluate(async () => {
        const urls = await Promise.all(
          (await caches.keys()).map(async (k) =>
            (await (await caches.open(k)).keys()).map((r) => new URL(r.url).pathname),
          ),
        );
        return urls
          .flat()
          .every((x) => /^\/(offline\.html|install-\d+\.png|forge\.svg|peak\.svg)$/.test(x));
      }),
    ).toBeTruthy();
    await page.context().setOffline(true);
    await page.reload();
    await expect(page.locator('h1')).toContainText('offline');
  } finally {
    await page.context().setOffline(false);
    await guest.close();
    await call(a, 'account', { ...user, email: 'delete' });
  }
});
