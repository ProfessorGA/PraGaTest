export async function writeReport(type:string,rows:any[][]){
 let bytes:any;let mime='text/csv';
 if(type==='CSV'){
  const quote=(value:any)=>'"'+String(value).replace(/^[=+@-]/,"'$&").replace(/"/g,'""')+'"';
  bytes='\uFEFF'+rows.map(r=>r.map(quote).join(',')).join('\r\n');
 }else if(type==='Excel'){
  const Excel=(await import('exceljs')).default;
  const wb=new Excel.Workbook(),sheet=wb.addWorksheet('Report');sheet.addRows(rows);
  sheet.getRow(1).font={bold:true,size:15,color:{argb:'FF6142D9'}};sheet.getColumn(1).width=36;sheet.getColumn(2).width=58;
  bytes=await wb.xlsx.writeBuffer();mime='application/vnd.openxmlformats-officedocument.spreadsheetml.sheet';
 }else{
  const {PDFDocument,rgb}=await import('pdf-lib');const pdf=await PDFDocument.create();
  for(let start=0;start<rows.length;start+=32){
   const p=pdf.addPage();p.drawText('PraGa Test  /  Administrator report',{x:36,y:793,size:19,color:rgb(.35,.21,.9)});
   rows.slice(start,start+32).forEach((row,i)=>row.forEach((v:any,j:number)=>p.drawText(String(v).replace(/[^ -~]/g,' ').slice(0,40),{x:j?298:36,y:747-i*22,size:11})));
  }
  bytes=await pdf.save();mime='application/pdf';
 }
 const url=URL.createObjectURL(new Blob([bytes],{type:mime}));const a=document.createElement('a');a.download='PraGa-Test-'+new Date().toISOString().slice(0,10)+'.'+(type==='Excel'?'xlsx':type.toLowerCase());a.href=url;a.click();setTimeout(()=>URL.revokeObjectURL(url),30000);
}
