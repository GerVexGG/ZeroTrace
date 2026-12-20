import type { AppSummary } from './messages'

export type Sort = 'name'|'size'|'installDate'|'kind'
export const filters = {
  all:'Все', HKLM:'Компьютер', HKCU:'Пользователь', verified:'MSI', protected:'Защищённые', system:'Системные'
}
export type Filter = keyof typeof filters
const collator = new Intl.Collator('ru',{numeric:true,sensitivity:'base'})

export function query(rows: AppSummary[], search:string, filter:Filter, sort:Sort, direction:number) {
  const key = search.toLowerCase().trim()
  return rows.filter(row => {
    const visible = filter==='all'||filter===row.scope|| (filter==='verified' && row.flags.msiVerified) ||
      (filter==='protected' && row.flags.protected) || (filter==='system' && row.flags.system)
    return visible && (!key || [row.name,row.publisher,row.installLocation].some(s=>s?.toLowerCase().includes(key)))
  }).sort((a,b)=>{
    const x = sort==='size'?a.estimatedBytes:a[sort]
    const y = sort==='size'?b.estimatedBytes:b[sort]
    if(x===null||y===null) return Number(x===null)-Number(y===null)
    return direction*(sort==='size' ? Math.sign(Number(BigInt(x)-BigInt(y))) : collator.compare(x,y))
  })
}
export function formatSize(bytes:string|number|null){
  if(bytes===null) return '—'
  let size=Number(bytes), unit=0
  while(size>=1024 && unit<5){size/=1024;unit++}
  return size.toLocaleString('ru',{maximumFractionDigits:2})+' '+['Б','КБ','МБ','ГБ','ТБ','ПБ'][unit]
}
export const dateText = (date:string|null) => date?.split('-').reverse().join('.')||'—'
export const isRestricted = (row:AppSummary)=>row.flags.system||row.flags.protected||row.flags.update
