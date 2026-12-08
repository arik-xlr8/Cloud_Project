export function defaultSameDayTime(start:string):string {
  const [hour,minute]=start.split(':').map(Number);const total=Math.max(0,Math.min(8*60,hour*60+minute-30));
  return String(Math.floor(total/60)).padStart(2,'0')+':'+String(total%60).padStart(2,'0');
}
export function reminderError(date:string,time:string,sameDay:string|null,custom:string|null):string {
  const start=new Date(date+'T'+time+':00+03:00').getTime();
  if(sameDay!==null&&(!/^\d{2}:\d{2}$/.test(sameDay)||!Number.isFinite(new Date(date+'T'+sameDay+':00+03:00').getTime())||sameDay>=time))return time==='00:00'?'Gece yarısı randevusu için önceki gün veya özel hatırlatma seçin.':'Aynı gün hatırlatma saati randevu başlangıcından önce olmalıdır.';
  if(custom!==null&&(!custom||!Number.isFinite(new Date(custom+':00+03:00').getTime())||new Date(custom+':00+03:00').getTime()>=start))return 'Özel hatırlatma tarihi ve saati randevu başlangıcından önce olmalıdır.';
  return '';
}
