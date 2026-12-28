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
  await call(a, 'auth/register', {
    ...user,
    confirm: user.password,
    fullName: 'Synthetic Learner',
    accept: true,
  });
  await call(a, 'auth/login', user);
  const s = await call(a, 'state');
  expect(s.approval).toBe('Pending Approval');
  expect(s.emailConfirmed).toBe(false);
  const id = (k: string, n: string) => s.cat.find((x: any) => x.kind === k && x.name === n).id;
  await call(a, 'zone', { title: 'Asia/Kolkata', route: '' });
  await call(a, 'profile', {
    profile: {
      name: 'Synthetic Learner',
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
import { PDFDocument } from 'pdf-lib';
import { strToU8, zipSync } from 'fflate';
const users = new WeakMap<any, any>();
test.beforeEach(async ({ page, baseURL }) => {
  expect(new URL(baseURL!).hostname).toBe('localhost');
  const user = await learner(page.context(), 'Gaming', 'Game Developer');
  users.set(page, user);
});
test('Long CV, multi-column, OCR, DOCX and multilingual exports', async ({ page }, info) => {
  test.setTimeout(115000);
  await page.setContent(
    '<div style="font:52px Arial;padding:28px;background:white">Certified Logistics Specialist</div>',
  );
  const image = await page.locator('div').screenshot();
  const pdf = await PDFDocument.create();
  for (let i = 1; i <= 16; i++) {
    const p = pdf.addPage([600, 800]);
    if (i === 1) {
      ['Synthetic Learner', 'Experience', 'Build 01/2019 - 12/2020', 'QA 01/2020 - 12/2021'].forEach(
        (text, j) => p.drawText(text, { x: 24, y: 760 - j * 25, size: 12 }),
      );
      ['Skills', 'Python', 'Java', 'SQL'].forEach((text, j) =>
        p.drawText(text, { x: 360, y: 760 - j * 25, size: 12 }),
      );
    } else if (i === 2) {
      p.drawImage(await pdf.embedPng(image), { x: 10, y: 610, width: 570, height: 50 });
    } else if (i === 16)
      p.drawText('Certifications\nFinalPage Qualification Sentinel', { x: 20, y: 700, size: 14 });
    else
      for (let j = 0; j < 30; j++)
        p.drawText('Managed the delivery process with several partner teams on day ' + i + ' row ' + j, {
          x: 20,
          y: 720 - j * 20,
          size: 11,
        });
  }
  await page.goto('/#/resume');
  const input = page.locator('cv-review input[type=file]');
  await input.setInputFiles({
    name: 'long.pdf',
    mimeType: 'application/pdf',
    buffer: Buffer.from(await pdf.save()),
  });
  await expect(page.getByText(/Original text · 16/)).toBeVisible({ timeout: 95000 });
  await expect(page.getByText(/36 distinct months/)).toBeVisible();
  await expect(page.locator('[name=page1]')).toHaveValue(/Logistics/i);
  await expect(page.locator('[name=suggestedcertifications]')).toHaveValue(
    /FinalPage Qualification Sentinel/,
  );
  await page.locator('cv-review').screenshot({ path: info.outputPath('cv.png') });
  await page.locator('[name=acceptcertifications]').check();
  page.on('dialog', (d) => d.accept());
  await page.getByText(/Apply selected fields/).click();
  const word = (s: string) =>
    strToU8(
      '<w:document xmlns:w="urn:test"><w:body><w:tbl><w:tr><w:tc><w:p><w:r><w:t>' +
        s +
        '</w:t></w:r></w:p></w:tc></w:tr></w:tbl></w:body></w:document>',
    );
  await input.setInputFiles({
    name: 'bilingual.docx',
    mimeType: 'application/vnd.openxmlformats-officedocument.wordprocessingml.document',
    buffer: Buffer.from(
      zipSync({
        'word/header1.xml': word('Synthetic Learner'),
        'word/document.xml': word('Projects: മലയാളം Test project'),
      }),
    ),
  });
  await expect(page.locator('[name=page0]')).toHaveValue('Synthetic Learner');
  await expect(page.locator('[name=suggestedprojects]')).toHaveValue('മലയാളം Test project');
  await page.locator('[name=acceptprojects]').check();
  await page.getByText(/Apply selected fields/).click();
  await page.getByText('Save resume', { exact: true }).click();
  await expect(page.getByText(/Saved version/).first()).toBeVisible();
  for (const type of ['PDF', 'DOCX']) {
    const pending = page.waitForEvent('download', { timeout: 12000 });
    await page.getByText('Download ' + type, { exact: true }).click();
    const f = await pending;
    await f.saveAs(info.outputPath('resume.' + type.toLowerCase()));
    if (type === 'DOCX') {
      const xml = Buffer.from(unzipSync(await readFile(await f.path()))['word/document.xml']).toString();
      expect(xml).toContain('മലയാളം Test project');
      expect(xml).toContain('FinalPage Qualification Sentinel');
    } else {
      await input.setInputFiles(await f.path().then(() => info.outputPath('resume.pdf')));
      await expect(page.locator('[name=page0]')).toHaveValue(/FinalPage Qualification Sentinel/);
    }
  }
});
test('Communication practice checks SQL and coordinator retries', async ({ page }, info) => {
  await page.goto('/#/interviews');
  const card = page.locator('communication-challenge');
  const answer = async (text: string) => {
    await card.locator('textarea').fill(text);
    await card.getByText('Review answer', { exact: true }).click();
    await expect(card.getByText('Try again')).toBeVisible();
  };
  await card.locator('select').selectOption({ label: 'Technical decision' });
  await answer('We optimized SQL and fixed it.');
  await expect(card.getByText(/^You identified the component/)).toBeVisible();
  await card.getByText('Follow-up', { exact: true }).click();
  await expect(card.getByText('What did you measure before and after the change?')).toBeVisible();
  await card.locator('select').selectOption({ label: 'Stakeholder update' });
  await answer('The project will be late.');
  await card.getByText('Try again').click();
  await answer(
    'The delay affects acceptance. Please confirm the revised scope by Friday. I will update you on Monday.',
  );
  await card.getByText('Compare versions').click();
  await expect(card.getByText(/New wording/)).toContainText('Friday');
  await card.screenshot({ path: info.outputPath('interview.png') });
});

test('Fresher starts a reviewed baseline, resumes across tabs and keeps pending history', async ({
  page,
  browser,
  baseURL,
}, info) => {
  const a = page.request,
    admin = await browser.newContext({ baseURL }),
    op = admin.request;
  await call(op, 'auth/login', { email: process.env.Admin__Email, password: process.env.Admin__Password });
  const user = users.get(page),
    id = (await call(op, 'admin/approvals')).find((p: any) => p.email === user.email).id;
  await page.goto('/#/dashboard');
  await expect(page.getByText('Starting your first job?')).toBeVisible();
  await page.getByText(/Try a sample first/).click();
  await page.getByText('Give an example and the result you expect').click();
  await expect(page.getByText(/Exactly. A reader/)).toBeVisible();
  await page.locator('first-steps').screenshot({ path: info.outputPath('fresher.png') });
  const [first, second] = await Promise.all(
    [1, 2].map(() => call(a, 'start', { mode: 'Initial assessment' })),
  );
  expect(first.id).toEqual(second.id);
  const list = (await call(a, 'session/' + first.id)).questions;
  expect(list.length).toBe(10);
  await page.goto('/#/session/' + first.id);
  await page.reload();
  await expect(page.getByText(/Question 1 of 10/)).toBeVisible();
  for (const q of list) {
    expect(q.options.length).toBeGreaterThan(1);
    expect(q.answer).toBeNull();
    expect(q.tests).toBeUndefined();
    await call(a, 'answer', { id: q.id, value: q.options[0], flag: false });
  }
  await call(a, 'finish/' + first.id, {});
  const state = await call(a, 'state');
  expect(state.measurement.accuracy.denominator).toBe(10);
  expect(state.measurement.assessments).toBe(1);
  expect(state.skills.some((x: any) => x.proof.status === 'Provisional')).toBeTruthy();
  await call(op, 'admin/approval', { ids: [id], action: 'Approve' });
  expect((await call(a, 'state')).xp).toBe(state.xp);
  const help = {
    action: 'Username',
    id,
    verified: true,
    value: 'qa' + randomUUID().replaceAll('-', ''),
    password: process.env.Admin__Password,
    reason: 'Identity correction',
  };
  await call(a, 'admin/support', { ...help, password: 'unused' }, 403);
  await call(op, 'admin/support', help);
  await call(a, 'state', undefined, 401);
  await call(a, 'auth/login', { email: help.value.toUpperCase(), password: user.password });
  const other = await browser.newContext({ baseURL }),
    u = await learner(other, 'Gaming', 'Game Tester');
  const id2 = (await call(op, 'admin/approvals')).find((p: any) => p.email === u.email).id;
  await call(op, 'admin/support', { ...help, id: id2, value: help.value.toUpperCase() }, 400);
  const reset = await call(op, 'admin/support', {
    ...help,
    action: 'Reset',
    reason: 'Lost access',
    value: '',
  });
  await call(a, 'state', undefined, 401);
  const change = { email: user.email, code: reset.code, password: 'B9!' + randomUUID() };
  await call(a, 'auth/recover', change);
  await call(a, 'auth/recover', change, 400);
  await call(a, 'auth/login', { email: user.email, password: change.password });
  expect((await call(a, 'state')).measurement.assessments).toBe(1);
  const audit = await call(op, 'admin/');
  expect(JSON.stringify(audit)).not.toContain(reset.code);
  await admin.close();
  await other.close();
});
test('No runner means editor only, with independent drafts', async ({ page }) => {
  const r = await call(page.request, 'runtimes');
  expect(r).toHaveLength(18);
  expect(r.every((x: any) => !x.id)).toBeTruthy();
  await page.goto('/#/code');
  const l = page.locator('code-lab select').first();
  await expect(page.getByText('Run isolated test')).toBeDisabled();
  const editor = page.locator('.cm-content');
  await expect(editor).toContainText('input()');
  await editor.click();
  await page.keyboard.type('custom');
  await l.selectOption('Go');
  await expect(editor).toContainText('package main');
  await l.selectOption('Python');
  await expect(editor).toContainText('custom');
});

test('Connected leaderboard reflects a second learner within three seconds', async ({
  page,
  browser,
  baseURL,
}) => {
  const remote = await browser.newContext({ baseURL }),
    api = remote.request;
  await learner(remote, 'Gaming', 'Game Tester');
  const state = await call(api, 'state'),
    alias = 'Live' + randomUUID().slice(0, 7);
  await call(api, 'profile', {
    profile: { ...state.profile, alias, public: true },
    goal: state.active,
    skills: [],
  });
  await page.goto('/#/leaderboard');
  await expect(page.getByText(/Live updates/).first()).toBeVisible();
  await page.getByPlaceholder('Search learners').fill(alias);
  const { id } = await call(api, 'start', { mode: 'Knowledge check', count: 1, format: 'Single choice' });
  const [q] = (await call(api, 'session/' + id)).questions;
  await call(api, 'answer', { id: q.id, value: q.options[0], flag: false });
  await call(api, 'finish/' + id, {});
  await expect(page.locator('tbody').getByText(new RegExp(alias))).toBeVisible({ timeout: 3000 });
  await call(api, 'profile', {
    profile: { ...state.profile, alias, public: false },
    goal: state.active,
    skills: [],
  });
  await expect(page.locator('tbody').getByText(new RegExp(alias))).toHaveCount(0, { timeout: 3000 });
  await remote.close();
});
