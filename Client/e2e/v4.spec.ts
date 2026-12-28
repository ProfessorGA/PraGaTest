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
  await call(a, 'auth/register', { ...user, confirm: user.password, fullName: 'Synthetic Learner', accept: true });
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
import {PDFDocument} from 'pdf-lib';
import {strToU8,zipSync} from 'fflate';
test.beforeEach(async({page,baseURL})=>{
 expect(new URL(baseURL!).hostname).toBe('localhost');
 await learner(page.context(),'Gaming','Game Developer');
});
test('Long CV, multi-column, OCR, DOCX and multilingual exports',async({page},info)=>{
 test.setTimeout(115000);
 await page.setContent('<div style="font:52px Arial;padding:28px;background:white">Certified Logistics Specialist</div>');
 const image=await page.locator('div').screenshot();
 const pdf=await PDFDocument.create();
 for(let i=1;i<=16;i++){
 const p=pdf.addPage([600,800]);
 if(i===1){
 ['Synthetic Learner','Experience','Build 01/2019 - 12/2020','QA 01/2020 - 12/2021'].forEach((text,j)=>p.drawText(text,{x:24,y:760-j*25,size:12}));
 ['Skills','Python','Java','SQL'].forEach((text,j)=>p.drawText(text,{x:360,y:760-j*25,size:12}));
 }else if(i===2){p.drawImage(await pdf.embedPng(image),{x:10,y:610,width:570,height:50})}
 else if(i===16)p.drawText('Certifications\nFinalPage Qualification Sentinel',{x:20,y:700,size:14});
 else for(let j=0;j<30;j++)p.drawText('Managed the delivery process with several partner teams on day '+i+' row '+j,{x:20,y:720-j*20,size:11});
 }
 await page.goto('/#/resume');
 const input=page.locator('cv-review input[type=file]');
 await input.setInputFiles({name:'long.pdf',mimeType:'application/pdf',buffer:Buffer.from(await pdf.save())});
 await expect(page.getByText(/Original text · 16/)).toBeVisible({timeout:95000});
 await expect(page.getByText(/36 distinct months/)).toBeVisible();
 await expect(page.locator('[name=page1]')).toHaveValue(/Logistics/i);
 await expect(page.locator('[name=suggestedcertifications]')).toHaveValue(/FinalPage Qualification Sentinel/);
 await page.locator('cv-review').screenshot({path:info.outputPath('cv.png')});
 await page.locator('[name=acceptcertifications]').check();
 page.on('dialog',d=>d.accept());
 await page.getByText(/Apply selected fields/).click();
 const word=(s:string)=>strToU8('<w:document xmlns:w="urn:test"><w:body><w:tbl><w:tr><w:tc><w:p><w:r><w:t>'+s+'</w:t></w:r></w:p></w:tc></w:tr></w:tbl></w:body></w:document>');
 await input.setInputFiles({name:'bilingual.docx',mimeType:'application/vnd.openxmlformats-officedocument.wordprocessingml.document',buffer:Buffer.from(zipSync({'word/header1.xml':word('Synthetic Learner'),'word/document.xml':word('Projects: മലയാളം Test project')}))});
 await expect(page.locator('[name=page0]')).toHaveValue('Synthetic Learner');
 await expect(page.locator('[name=suggestedprojects]')).toHaveValue('മലയാളം Test project');
 await page.locator('[name=acceptprojects]').check();
 await page.getByText(/Apply selected fields/).click();
 await page.getByText('Save resume',{exact:true}).click();
 await expect(page.getByText(/Saved version/).first()).toBeVisible();
 for(const type of ['PDF','DOCX']){
 const pending=page.waitForEvent('download',{timeout:12000});
 await page.getByText('Download '+type,{exact:true}).click();
 const f=await pending;await f.saveAs(info.outputPath('resume.'+type.toLowerCase()));
 if(type==='DOCX'){const xml=Buffer.from(unzipSync(await readFile(await f.path()))['word/document.xml']).toString();expect(xml).toContain('മലയാളം Test project');expect(xml).toContain('FinalPage Qualification Sentinel')}
 else{await input.setInputFiles(await f.path().then(()=>info.outputPath('resume.pdf')));await expect(page.locator('[name=page0]')).toHaveValue(/FinalPage Qualification Sentinel/)}
 }
});
test('Communication practice checks SQL and coordinator retries',async({page},info)=>{
 await page.goto('/#/interviews');
 const card=page.locator('communication-challenge');
 const answer=async(text:string)=>{await card.locator('textarea').fill(text);await card.getByText('Review answer',{exact:true}).click();await expect(card.getByText('Try again')).toBeVisible()};
 await answer('We optimized SQL and fixed it.');
 await expect(card.getByText(/^You identified the component/)).toBeVisible();
 await card.getByText('Follow-up',{exact:true}).click();await expect(card.getByText('What did you measure before and after the change?')).toBeVisible();
 await card.locator('select').selectOption({label:'Stakeholder update'});
 await answer('The project will be late.');
 await card.getByText('Try again').click();
 await answer('The delay affects acceptance. Please confirm the revised scope by Friday. I will update you on Monday.');
 await card.getByText('Compare versions').click();
 await expect(card.getByText(/New wording/)).toContainText('Friday');
 await card.screenshot({path:info.outputPath('interview.png')});
});
