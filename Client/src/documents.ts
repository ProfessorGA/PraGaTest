import { compose } from './career';
export async function download(kind: string, value: any) {
  let bytes: any,
    ext = 'pdf';
  if (kind === 'DOCX') {
    const { zipSync, strToU8 } = await import('fflate');
    ext = 'docx';
    const p = compose(value)
      .split('\n')
      .map(
        (t) =>
          '<w:p><w:r><w:t xml:space="preserve">' +
          t.replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('>', '&gt;') +
          '</w:t></w:r></w:p>',
      )
      .join('');
    bytes = zipSync({
      '[Content_Types].xml': strToU8(
        '<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/></Types>',
      ),
      '_rels/.rels': strToU8(
        '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/></Relationships>',
      ),
      'word/document.xml': strToU8(
        '<w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:body>' +
          p +
          '</w:body></w:document>',
      ),
    });
  } else {
    const { PDFDocument, StandardFonts, rgb } = await import('pdf-lib');
    const pdf = await PDFDocument.create(),
      accent = rgb(0.34, 0.21, 0.86);
    const font = await pdf.embedFont(StandardFonts.Helvetica);
    let page = pdf.addPage([595, 842]),
      y = 776;
    async function line(t: string, size = 12, color = rgb(0.08, 0.11, 0.2)) {
      if (y < 55) {
        page = pdf.addPage([595, 842]);
        y = 776;
      }
      if (/[^\x20-\x7e\u00a0-\u00ff]/.test(t)) {
        const c = document.createElement('canvas');
        c.width = 1450;
        c.height = size * 5;
        const ctx = c.getContext('2d')!;
        ctx.font = size * 3 + 'px sans-serif';
        ctx.fillText(t, 0, size * 3.5, 1450);
        const img = await pdf.embedPng(c.toDataURL());
        page.drawImage(img, { x: 52, y: y - size * 0.5, width: 483, height: size * 1.66 });
      } else page.drawText(t, { x: 52, y, size, font, color });
      y -= size + 7;
    }
    if (kind === 'Certificate') {
      const QR = (await import('qrcode')).default;
      const url = location.origin + '/certificate/' + value.code;
      page.drawRectangle({ x: 24, y: 24, width: 547, height: 794, borderColor: accent, borderWidth: 2 });
      await line('PraGa Test', 25, accent);
      y -= 48;
      await line('Certificate of Achievement', 31);
      y -= 42;
      await line('Awarded to');
      await line(value.learner, 24, accent);
      y -= 18;
      await line(value.title, 18);
      await line(value.result);
      await line(new Date(value.created).toLocaleDateString());
      await line('Reference ' + value.code, 10);
      y -= 18;
      await line('A PraGa Test learning achievement only.');
      await line('No accreditation, professional qualification or clinical license is conferred.', 11);
      const image = await pdf.embedPng(await QR.toDataURL(url));
      page.drawImage(image, { x: 46, y: 140, width: 135, height: 135 });
      y = 110;
      await line(url, 9);
      y = 55;
      await line(
        '© ' +
          new Date().getFullYear() +
          ' PraGa Test. All rights reserved. Powered by Alen Mathew Zachariah',
        9,
        accent,
      );
    } else {
      let first = true;
      for (const paragraph of compose(value).replace(/\r/g, '').replace(/\t/g, '  ').split('\n')) {
        const heading = first || (paragraph === paragraph.toUpperCase() && paragraph.length < 30);
        const size = first ? 21 : heading ? 14 : 11;
        first = false;
        let buffer = '';
        for (const ch of paragraph) {
          if (
            buffer.length >= Math.floor(690 / size) ||
            font.widthOfTextAtSize((buffer + ch).replace(/[^ -~]/g, 'M'), size) > 480
          ) {
            await line(buffer, size);
            buffer = '';
          }
          buffer += ch;
        }
        await line(buffer, size, heading ? accent : undefined);
      }
    }
    bytes = await pdf.save();
  }
  const a = document.createElement('a');
  a.href = URL.createObjectURL(
    new Blob([bytes], {
      type:
        ext === 'pdf'
          ? 'application/pdf'
          : 'application/vnd.openxmlformats-officedocument.wordprocessingml.document',
    }),
  );
  a.download = (kind === 'Certificate' ? 'PraGa-Achievement' : 'Resume') + '.' + ext;
  a.click();
  setTimeout(() => URL.revokeObjectURL(a.href), 20000);
}
