import {useEffect,useRef,useState} from 'react'
import type {AppSummary,Message} from './messages'

type Port = {
  postMessage(data: Message): void
  addEventListener(name:'message', cb:(event:MessageEvent<Message>)=>void):void
  removeEventListener(name:'message', cb:(event:MessageEvent<Message>)=>void):void
}
const port = (window as Window & { chrome?:{webview?:Port} }).chrome?.webview
type Snapshot = {rows:AppSummary[], time:string, coverage:string[], partial:boolean}
type Phase = 'ready'|'loading'|'stopping'|'error'|'cancelled'
type State = {phase:Phase, stage:string, done:number, total:number|null, snapshot?:Snapshot}
const id=()=>crypto.randomUUID().replaceAll('-','')

export function useInventory(){
  const [state,set] = useState<State>({phase:'loading',stage:'Подключение',done:0,total:null})
  const job = useRef('')
  const request = useRef('')
  const pending = useRef<AppSummary[]>([])
  const timer = useRef(0)
  const fail = (stage:string)=>{
    clearTimeout(timer.current)
    request.current=job.current=''
    pending.current=[]
    set(s=>({...s,phase:'error',stage}))
  }
  function refresh(){
    if(request.current) return
    if(!port) return fail('Откройте приложение ZeroTrace.exe для чтения реестра')
    pending.current=[]
    request.current=id()
    set(s=>({...s,phase:'loading',stage:'Подключение',done:0,total:null}))
    port.postMessage({v:1,type:'inventory.start',requestId:request.current})
    timer.current=window.setTimeout(()=>fail('Нет ответа от процесса чтения'),105000)
  }
  function cancel(){
    if(!job.current) return
    set(s=>({...s,phase:'stopping',stage:'Остановка'}))
    port?.postMessage({v:1,type:'inventory.cancel',requestId:id(),jobId:job.current})
  }
  useEffect(()=>{
    function receive(event:MessageEvent<Message>){
      const m=event.data
      if(m.v!==1) return
      if(m.type==='accepted' && m.requestId===request.current){
        job.current=m.jobId
        set(s=>({...s,stage:'Реестр'}))
      }
      if(m.type==='rejected' && m.requestId===request.current) return fail('Процесс занят. Повторите обновление')
      if(!('jobId' in m) || m.jobId!==job.current) return
      if(m.type==='progress') set(s=>s.phase==='stopping'?s:{...s,...m.payload})
      if(m.type==='items') pending.current.push(...m.payload.entries)
      if(m.type==='finished'){
        clearTimeout(timer.current)
        job.current=request.current=''
        const {status,count,coverage,error}=m.payload
        const rows=pending.current
        pending.current=[]
        if(status==='Cancelled') return set(s=>({...s,phase:'cancelled',stage:'Обновление отменено'}))
        if(status==='Failed'||count!==rows.length)
          return fail(error==='ProtocolMismatch'?'Несовместимая версия движка':'Не удалось прочитать список программ')
        set({phase:'ready',stage:'Готово',done:1,total:1,snapshot:{
          rows,coverage,partial:status==='Partial',time:new Date().toLocaleTimeString('ru')
        }})
      }
    }
    port?.addEventListener('message',receive)
    refresh()
    return ()=>{clearTimeout(timer.current);port?.removeEventListener('message',receive)}
  },[])
  return {state,refresh,cancel,canCancel:!!job.current}
}
export type Inventory = ReturnType<typeof useInventory>
