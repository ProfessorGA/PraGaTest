export async function writeReport(type: string, rows: any[][]) {
  let bytes: any;
  let mime = 'text/csv';
  if (type === 'CSV') {
    const quote = (value: any) =>
      '"' +
      String(value)
        .replace(/^\s*[=+@-]/, "'$&")
        .replace(/"/g, '""') +
      '"';
    bytes = '\uFEFF' + rows.map((r) => r.map(quote).join(',')).join('\r\n');
  } else if (type === 'Excel') {
    // A write-only workbook. Cells containing user text are always inline strings.
    const { zipSync, strToU8 } = await import('fflate');
    const escape = (v: unknown) =>
      String(v)
        .replace(/[\x00-\x08\x0b\x0c\x0e-\x1f]/g, '')
        .replaceAll('&', '&amp;')
        .replaceAll('<', '&lt;')
        .replaceAll('>', '&gt;');
    const ns = 'http://schemas.openxmlformats.org/',
      ss = ns + 'spreadsheetml/2006/main',
      rel = ns + 'officeDocument/2006/relationships';
    const links = (kind: string, path: string) =>
      strToU8(
        `<Relationships xmlns="${ns}package/2006/relationships"><Relationship Id="rId1" Type="${rel}/${kind}" Target="${path}"/></Relationships>`,
      );
    const data = rows
      .map(
        (r, i) =>
          `<row r="${i + 1}">${r
            .map((v, j) => {
              const ref = String.fromCharCode(65 + j) + (i + 1);
              return typeof v === 'number' && Number.isFinite(v)
                ? `<c r="${ref}"><v>${v}</v></c>`
                : `<c r="${ref}" t="inlineStr"><is><t xml:space="preserve">${escape(v)}</t></is></c>`;
            })
            .join('')}</row>`,
      )
      .join('');
    bytes = zipSync({
      '[Content_Types].xml': strToU8(
        `<Types xmlns="${ns}package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/></Types>`,
      ),
      '_rels/.rels': links('officeDocument', 'xl/workbook.xml'),
      'xl/workbook.xml': strToU8(
        `<workbook xmlns="${ss}" xmlns:r="${rel}"><sheets><sheet name="Report" sheetId="1" r:id="rId1"/></sheets></workbook>`,
      ),
      'xl/_rels/workbook.xml.rels': links('worksheet', 'worksheets/sheet1.xml'),
      'xl/worksheets/sheet1.xml': strToU8(
        `<worksheet xmlns="${ss}"><cols><col min="1" max="2" width="52" customWidth="1"/></cols><sheetData>${data}</sheetData></worksheet>`,
      ),
    });
    mime = 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet';
  } else {
    const { PDFDocument, rgb } = await import('pdf-lib');
    const pdf = await PDFDocument.create();
    for (let start = 0; start < rows.length; start += 32) {
      const p = pdf.addPage();
      p.drawText(
        '© ' +
          new Date().getFullYear() +
          ' PraGa Test. All rights reserved.    Powered by Alen Mathew Zachariah',
        { x: 36, y: 20, size: 9 },
      );
      p.drawText('PraGa Test  /  Administrator report', {
        x: 36,
        y: 793,
        size: 19,
        color: rgb(0.35, 0.21, 0.9),
      });
      rows.slice(start, start + 32).forEach((row, i) =>
        row.forEach((v: any, j: number) =>
          p.drawText(
            String(v)
              .replace(/[^ -~]/g, ' ')
              .slice(0, 40),
            { x: j ? 298 : 36, y: 747 - i * 22, size: 11 },
          ),
        ),
      );
    }
    bytes = await pdf.save();
    mime = 'application/pdf';
  }
  const url = URL.createObjectURL(new Blob([bytes], { type: mime }));
  const a = document.createElement('a');
  a.download =
    'PraGa-Test-' +
    new Date().toISOString().slice(0, 10) +
    '.' +
    (type === 'Excel' ? 'xlsx' : type.toLowerCase());
  a.href = url;
  a.click();
  setTimeout(() => URL.revokeObjectURL(url), 30000);
}
