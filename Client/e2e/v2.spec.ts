import { test, expect, type APIRequestContext } from '@playwright/test';
import { randomUUID } from 'node:crypto';
import { readFile } from 'node:fs/promises';
import { unzipSync, strFromU8 } from 'fflate';
import { PDFDocument } from 'pdf-lib';

const post = (r: APIRequestContext, path: string, data: any = {}) =>
  r.post('/api/' + path, { headers: { 'X-Forge': '1' }, data });
const get = async (r: APIRequestContext, path: string) => {
  const res = await r.get('/api/' + path);
  expect(res.status(), path).toBe(200);
  return res.json();
};
test.beforeEach(async ({ baseURL, request }) => {
  expect(new URL(baseURL!).hostname).toBe('localhost');
  expect((await get(request, 'auth/status')).demo).toBeTruthy();
});
test('verified learners, monitoring, device revocation and private ranking', async ({
  browser,
  baseURL,
  page,
}) => {
  const admin = page.request;
  const client = await browser.newContext({ baseURL }),
    other = await browser.newContext({ baseURL });
  const a = client.request,
    b = other.request;
  const person = { email: randomUUID() + '@example.test', password: 'A1!x' + randomUUID() };
  const reg = { ...person, fullName: 'Temporary Learner', accept: true, confirm: person.password };
  const range = {
    from: new Date(Date.now() - 86400000).toISOString(),
    until: new Date(Date.now() + 86400000).toISOString(),
  };
  const path = 'admin/monitor?' + new URLSearchParams(range);
  const report = () => get(admin, path);
  expect(
    (
      await post(admin, 'auth/login', {
        email: process.env.Admin__Email,
        password: process.env.Admin__Password,
      })
    ).status(),
  ).toBe(200);
  const initial = await report();
  const mail = await (await post(a, 'auth/register', reg)).json();
  expect((await post(a, 'auth/register', reg)).status()).toBe(400);
  const row = async () => (await report()).users.find((x: any) => x.email === person.email);
  const id = (await row()).id;
  const detail = () => get(admin, 'admin/person/' + id);
  expect((await report()).totals.registered).toEqual(initial.totals.registered + 1);
  expect((await detail()).profile).toBeNull();
  expect(
    (
      await post(a, 'auth/verify', {
        ...person,
        token: new URLSearchParams(mail.route.split('?')[1]).get('token'),
      })
    ).ok(),
  ).toBeTruthy();
  for (const actor of [a, b]) expect((await post(actor, 'auth/login', person)).status()).toBe(200);
  try {
    expect((await a.get('/api/' + path)).status()).toBe(403);
    expect((await a.get('/api/admin/person/' + id)).status()).toBe(403);
    expect((await post(a, 'admin/export', { title: 'PDF', route: 'Users' })).status()).toBe(403);
    expect(
      (
        await a.post('/api/resume', {
          headers: { 'X-Forge': '1' },
          multipart: {
            file: { name: 'unsupported.txt', mimeType: 'text/plain', buffer: Buffer.from('example') },
          },
        })
      ).status(),
    ).toBe(400);
    const state = await get(a, 'state');
    const key = (kind: string, name: string) =>
      state.cat.find((x: any) => x.kind === kind && x.name === name).id;
    const industry = 'Information Technology',
      profession = 'Software Engineer',
      role = 'Senior Full Stack .NET Developer';
    const profile = {
      name: 'Temporary Learner',
      alias: 'Test ' + randomUUID().slice(0, 7),
      country: 'India',
      location: 'Delhi',
      industryId: key('Industry', industry),
      professionId: key('Profession', profession),
      currentRoleId: key('Role', profession),
      public: true,
    };
    const goal = { roleId: key('Role', role), location: 'Remote', levelId: key('Level', 'Senior') };
    const setup = { profile, goal, skills: [] };
    expect((await post(a, 'draft', { ...setup, industry: profile.industryId, step: 3 })).status()).toBe(
      200,
    );
    expect(JSON.parse((await get(b, 'state')).draft).step).toBe(3);
    expect(
      (
        await post(a, 'profile', {
          ...setup,
          profile: { ...profile, picture: 'data:image/png;base64,AA==' },
        })
      ).status(),
    ).toBe(400);
    expect((await post(a, 'profile', setup)).status()).toBe(200);
    expect((await row()).readiness).toBeNull();
    const first = await client.newPage(),
      second = await client.newPage();
    await first.goto('/#/dashboard');
    await second.goto('/#/dashboard');
    await expect.poll(async () => (await row()).tabs, { timeout: 12000 }).toBe(2);
    expect((await report()).totals.online).toBe(initial.totals.online + 1);
    expect((await row()).devices).toBe(2);
    expect((await detail()).devices.some((d: any) => JSON.parse(d.device).browser)).toBeTruthy();
    const session = (await (await post(a, 'start', { mode: 'Topic practice', count: 2 })).json()).id;
    const item = (await get(a, 'session/' + session)).questions[0];
    await post(a, 'answer', { id: item.id, value: item.options[0], flag: false });
    expect((await post(a, 'finish/' + session)).status()).toBe(200);
    const learner = await detail();
    await post(a, 'finish/' + session);
    expect((await detail()).ledger).toEqual(learner.ledger);
    expect(learner.ledger.reduce((n: number, x: any) => n + x.amount, 0)).toEqual((await row()).xp);
    expect(learner.analysis.assessments).toBe(1);
    expect((await post(admin, 'admin/insight', { ...range, person: id })).status()).toBe(400);
    for (const period of ['Weekly', 'Monthly', 'All time']) {
      for (const scope of ['Global', 'Industry', 'Profession', 'Target role']) {
        const filter = {
          scope,
          period,
          industry: scope === 'Global' ? '' : industry,
          profession: ['Profession', 'Target role'].includes(scope) ? profession : '',
          role: scope === 'Target role' ? role : '',
          search: profile.alias,
        };
        const board = await get(a, 'board?' + new URLSearchParams(filter));
        expect(board.rows).toHaveLength(1);
        expect(board.rows[0].rank).toBe(board.myRank);
        expect(board.rows[0].email).toBeUndefined();
        expect(board.rows[0].id).toBeUndefined();
      }
    }
    expect((await get(a, 'board?scope=Industry&period=Monthly&industry=Healthcare')).myRank).toBeNull();
    await page.goto('/admin');
    await page.locator('.admin nav').getByText('Live users', { exact: true }).click();
    await page.getByPlaceholder('Name, email or ID').fill(person.email);
    await page.getByRole('button', { name: reg.fullName, exact: true }).click();
    for (const name of [
      'Profile',
      'Learning progress',
      'Task history',
      'Performance',
      'Activity',
      'Devices',
      'Rewards',
      'AI insights',
    ])
      await page.locator('praga-monitor').getByRole('button', { name, exact: true }).click();
    await page.reload();
    await expect(page.locator('praga-monitor .live-dot')).toBeVisible();
    await post(a, 'profile', { ...setup, profile: { ...profile, public: false } });
    expect((await get(a, 'board?scope=Global&period=Weekly')).myRank).toBeNull();
    const reference = (await get(b, 'devices')).find((d: any) => d.current).reference;
    expect((await post(admin, 'admin/person/' + id + '/revoke', { reference })).ok()).toBeTruthy();
    expect((await b.get('/api/state')).status()).toBe(401);
    expect((await row()).devices).toBe(1);
    await post(b, 'auth/login', person);
    expect((await post(a, 'devices/revoke', { all: true })).ok()).toBeTruthy();
    for (const actor of [a, b]) expect((await actor.get('/api/state')).status()).toBe(401);
  } finally {
    await post(a, 'auth/login', person);
    expect((await post(a, 'account', { email: 'delete', password: person.password })).ok()).toBeTruthy();
    await client.close();
    await other.close();
    await post(admin, 'auth/logout');
  }
});
test('administrator reports download as readable workbooks, CSV and PDF', async ({ page }) => {
  const errors: string[] = [];
  page.on('pageerror', (e) => errors.push(e.name));
  await post(page.request, 'auth/login', {
    email: process.env.Admin__Email,
    password: process.env.Admin__Password,
  });
  await page.goto('/admin');
  for (const name of ['Excel', 'CSV', 'PDF']) {
    const dl = page.waitForEvent('download', { timeout: 12000 });
    await page.locator('praga-monitor').getByRole('button', { name, exact: true }).click();
    const bytes = await readFile(await (await dl).path());
    if (name === 'Excel')
      expect(strFromU8(unzipSync(bytes)['xl/worksheets/sheet1.xml'])).toContain('PraGa Test V2.0');
    if (name === 'PDF') expect((await PDFDocument.load(bytes)).getPageCount()).toBeGreaterThan(0);
    if (name === 'CSV') expect(bytes.toString()).toContain('PraGa Test V2.0');
  }
  await page.locator('.admin nav').getByText('AI analytics', { exact: true }).click();
  await expect(page.locator('praga-monitor button').first()).toBeEnabled();
  for (const width of [1440, 1024, 960, 768, 390, 360]) {
    await page.setViewportSize({ width, height: 820 });
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(width);
  }
  expect(errors).toEqual([]);
  await post(page.request, 'auth/logout');
});
test('loopback API request budget rejects excess reads', async ({ request }) => {
  await post(request, 'auth/demo/1');
  let status = 200;
  for (let i = 0; i < 201 && status === 200; i++) status = (await request.get('/api/devices')).status();
  expect(status).toBe(429);
  await post(request, 'auth/logout');
});
