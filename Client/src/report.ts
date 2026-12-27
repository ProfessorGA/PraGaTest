import { PDFDocument } from 'pdf-lib';

export async function progressReport(
  name: string,
  goal: string,
  filter: string,
  analysis: any,
  demo: boolean,
) {
  await document.fonts.ready;
  const pdf = await PDFDocument.create();
  pdf.setTitle('PraGa Test · Progress report');
  pdf.setAuthor('PraGa Test');
  const canvas = document.createElement('canvas');
  canvas.width = 1190;
  canvas.height = 1684;
  const ctx = canvas.getContext('2d')!;
  ctx.scale(2, 2);
  const ink = '#151c37',
    accent = '#5d42ed',
    muted = '#5b6479',
    green = '#098462';
  function text(value: string, x: number, y: number, size = 11, weight = 500, color = ink, width = 515) {
    ctx.font = weight + ' ' + size + 'px "Inter Variable",Arial,sans-serif';
    ctx.fillStyle = color;
    ctx.fillText(value, x, y, width);
  }
  function box(x: number, y: number, w: number, h: number, color: string, radius = 6) {
    ctx.beginPath();
    ctx.roundRect(x, y, w, h, radius);
    ctx.fillStyle = color;
    ctx.fill();
  }
  function pageTitle() {
    box(0, 0, 595, 842, 'white', 0);
    text('PraGa Test', 40, 45, 16, 750, accent);
    text(demo ? 'DEMONSTRATION DATA' : 'PROGRESS REPORT', 390, 43, 10, 650, muted, 165);
    text(name, 40, 94, 26, 710);
    text(goal, 40, 118, 13, 600);
    text(filter, 40, 139, 10, 500, muted);
    box(40, 790, 515, 1, '#e6e8ef');
    text(
      '© ' +
        new Date().getFullYear() +
        ' PraGa Test. All rights reserved.    Powered by Alen Mathew Zachariah',
      40,
      810,
      9,
      500,
      muted,
    );
    text('Page ' + (pdf.getPageCount() + 1), 511, 810, 9, 500, muted);
  }
  async function commit() {
    const image = await pdf.embedPng(canvas.toDataURL('image/png'));
    pdf.addPage([595, 842]).drawImage(image, { x: 0, y: 0, width: 595, height: 842 });
  }
  pageTitle();
  const last = analysis.sessions.at(-1);
  [
    ['Readiness', last.readiness + ' / 100'],
    ['Accuracy', analysis.accuracy + '%'],
    ['Time spent', analysis.minutes + ' min'],
    ['Change', (analysis.growth > 0 ? '+' : '') + analysis.growth + ' pts'],
  ].forEach(([label, value], i) => {
    const x = 40 + i * 131;
    box(x, 163, 122, 68, i === 0 ? accent : '#f3f4fb');
    text(label, x + 12, 185, 10, 520, i === 0 ? 'white' : muted);
    text(value, x + 12, 214, 20, 700, i === 0 ? 'white' : ink);
  });
  text('Readiness history', 40, 269, 15, 670);
  text('Last 14 assessments in this selection', 40, 289, 10, 500, muted);
  const sessions = analysis.sessions.slice(-14);
  sessions.forEach((s: any, i: number) => {
    const x = 40 + i * 37;
    box(x, 318, 28, 81, '#f1effe', 4);
    box(x, 399 - s.readiness * 0.81, 28, Math.max(2, s.readiness * 0.81), accent, 4);
    text(String(s.readiness), x + 5, 311, 9, 600, ink);
    text(s.submitted.slice(5, 10), x, 416, 8, 500, muted);
  });
  let y = 458;
  function header() {
    text('Skill accuracy', 40, y, 14, 670);
    text('Missed / total', 460, y, 10, 600, muted);
    y += 32;
  }
  header();
  for (const s of analysis.skills) {
    if (y > 760) {
      await commit();
      pageTitle();
      y = 185;
      header();
    }
    text(s.name, 40, y, 11, 610, ink, 175);
    box(224, y - 8, 153, 7, '#ebedf5');
    if (s.score) box(224, y - 8, s.score * 1.53, 7, s.score >= 75 ? green : accent);
    text(s.score + '%', 392, y, 10, 610);
    text(s.errors + ' / ' + s.total, 467, y, 10, 550, muted);
    y += 29;
  }
  await commit();
  const bytes = await pdf.save();
  const url = URL.createObjectURL(new Blob([new Uint8Array(bytes)], { type: 'application/pdf' }));
  const link = document.createElement('a');
  link.href = url;
  link.download = 'PraGa Test-progress.pdf';
  link.click();
  setTimeout(() => URL.revokeObjectURL(url), 60000);
}
