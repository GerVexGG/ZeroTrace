import {useEffect,useLayoutEffect,useMemo,useRef,useState} from 'react'
import type {CSSProperties, KeyboardEvent} from 'react'
import type {AppSummary} from './messages'
import type {Inventory} from './inventory'
import {filters,query,dateText,formatSize,isRestricted} from './catalog'
import type {Filter,Sort} from './catalog'

const headings: [Sort,string][] = [['name','Программа'],['installDate','Установка'],['size','Размер'],['kind','Тип']]
function Details({row,close,index,msiComplete}:{row:AppSummary,close:()=>void,index:number,msiComplete:boolean}){
  const fields = [
    ['Издатель',row.publisher],['Версия',row.version],['Дата установки',dateText(row.installDate)],
    ['Размер по реестру',formatSize(row.estimatedBytes)],['Расположение',row.installLocation],
    ['Регистрация',row.scope+' · ветка '+row.registryView+' бит'],
    ['Тип',row.kind==='Unknown'?'Не определён':row.kind],
    ['Сверка MSI',row.flags.msiVerified?'Код подтверждён':msiComplete?'Нет совпадения':'Сверка неполная']
  ]
  const flags = [row.flags.system&&'Системный компонент',row.flags.protected&&'Защищено · NoRemove',row.flags.update&&'Обновление'].filter(Boolean)
  return <aside className="dossier" aria-label="Сведения о программе" tabIndex={0} key={row.id}>
    <div className="art texture">
      <span className="tag">ЦЕЛЬ / {String(index+1).padStart(3,'0')}</span>
      <button className="back" onClick={close}>← К списку</button>
      <div className="cross"><i/></div><div className="barcode"/>
    </div>
    <div className="data">
      <p className="eyebrow">// ДОСЬЕ ПРОГРАММЫ</p>
      <h2>{row.name}</h2>
      <div className="flagline">{flags.length?flags.map(x=><b key={String(x)}>{x}</b>):<span>Приложение</span>}</div>
      <dl>{fields.map(([key,value])=><div key={key}><dt>{key}</dt><dd>{value||'—'}</dd></div>)}</dl>
      {row.warnings.length>0 && <p className="note">Некоторые сведения недоступны или имеют неверный формат.</p>}
    </div>
    <div className="lock"><em>▰ ▰ ▰</em> Только просмотр · удаление недоступно</div>
  </aside>
}

function ProgramGrid({rows,focus,open,selected,toggle,sort,direction,order,compact}:{
  rows:AppSummary[],focus:number,open:(id:string,detail:boolean)=>void,selected:Set<string>,
  toggle:(id:string)=>void,sort:Sort,direction:number,order:(by:Sort)=>void,compact:boolean
}){
  const box=useRef<HTMLDivElement>(null)
  const [height,measure]=useState(500)
  const [top,scroll]=useState(0)
  const size=compact?36:50
  const first=Math.max(0,Math.floor(top/size)-4)
  const last=Math.min(rows.length,Math.ceil((top+height)/size)+4)
  useLayoutEffect(()=>{
    const el=box.current!
    const observer=new ResizeObserver(()=>measure(el.clientHeight))
    observer.observe(el)
    return ()=>observer.disconnect()
  },[])
  useLayoutEffect(()=>{
    const el=box.current!
    if(focus*size<el.scrollTop) el.scrollTop=focus*size
    if((focus+1)*size>el.scrollTop+height) el.scrollTop=(focus+1)*size-height
    scroll(el.scrollTop)
  },[focus,rows,size,height])

  function navigate(e:KeyboardEvent){
    const step=Math.max(1,Math.floor(height/size))
    const index=({ArrowDown:focus+1,ArrowUp:focus-1,Home:0,End:rows.length-1,PageUp:focus-step,PageDown:focus+step} as Record<string,number>)[e.key]
    const row=rows[focus]
    if(!row) return
    if(index!==undefined) open(rows[Math.min(rows.length-1,Math.max(0,index))].id,false)
    else if(e.key===' ')toggle(row.id)
    else if(e.key==='Enter')open(row.id,true)
    else return
    e.preventDefault()
  }

  return <div className={'table '+(compact?'compact':'')} role="grid" aria-label="Программы" aria-multiselectable="true"
    aria-rowcount={rows.length+1} aria-colcount={6}>
    <div className="columns gridLine" role="row" aria-rowindex={1}>
      <span role="columnheader" aria-label="Выбор"/>
      {headings.map(([by,label])=><span key={by} role="columnheader" className={by}
        aria-sort={by===sort?direction===1?'ascending':'descending':undefined}>
        <button onClick={()=>order(by)}>{label} {by===sort?(direction===1?'↑':'↓'):''}</button>
      </span>)}
      <span role="columnheader">Область</span>
    </div>
    <div className="scroller" ref={box} role="rowgroup" aria-label="Строки программ" tabIndex={0} onScroll={e=>scroll(e.currentTarget.scrollTop)}
      aria-activedescendant={focus>=first&&focus<last?'r'+focus:undefined} onKeyDown={navigate}>
      <div style={{height:size*rows.length}} role="presentation">
        {rows.slice(first,last).map((row,i)=>{
          const n=i+first
          const checked=selected.has(row.id)
          return <div className={'entry gridLine '+(focus===n?'current':'')} id={'r'+n} role="row"
            key={row.id} aria-rowindex={n+2} aria-selected={checked}
            style={{height:size,transform:'translateY('+size*n+'px)'}}
            onClick={()=>{box.current?.focus({preventScroll:true});open(row.id,true)}}>
            <span role="gridcell"><input type="checkbox" aria-label={'Выбрать '+row.name} tabIndex={-1}
              checked={checked} onClick={e=>e.stopPropagation()} onChange={()=>{open(row.id,false);toggle(row.id);box.current?.focus({preventScroll:true})}}/></span>
            <span role="gridcell" className="name colName">
              <b className="monoIcon" aria-hidden>{row.name.slice(0,2)}</b>
              <span><b title={row.name}>{row.name}</b>{!compact&&<small>{row.publisher||'Издатель не указан'}</small>}</span>
              {isRestricted(row)&&<span className="shield" title="Системная запись, обновление или защита" aria-label="Ограничено">◆</span>}
            </span>
            <span role="gridcell" className="installDate">{dateText(row.installDate)}</span>
            <span role="gridcell" className="size">{formatSize(row.estimatedBytes)}</span>
            <span role="gridcell" className={'kind '+(row.flags.msiVerified?'green':'')}>{row.kind==='Unknown'?'—':row.kind}</span>
            <span role="gridcell">{row.scope}·{row.registryView}</span>
          </div>
        })}
      </div>
    </div>
  </div>
}

const empty:AppSummary[]=[]
export function Programs({inv,active}:{inv:Inventory,active:boolean}){
  const {state,refresh,cancel,canCancel}=inv
  const {phase,stage,snapshot}=state
  const all=snapshot?.rows??empty
  const [search,setSearch]=useState('')
  const [filter,setFilter]=useState<Filter>('all')
  const [sort,setSort]=useState<Sort>('name')
  const [direction,dir]=useState(1)
  const [focused,focus]=useState('')
  const [selected,select]=useState(new Set<string>())
  const [details,show]=useState(false)
  const [compact,density]=useState(false)
  const [width,resize]=useState(35)
  const input=useRef<HTMLInputElement>(null)
  const rows=useMemo(()=>query(all,search,filter,sort,direction),[all,search,filter,sort,direction])
  const quantity = new Intl.PluralRules('ru').select(rows.length)
  const noun = quantity==='one'?'ЦЕЛЬ':quantity==='few'?'ЦЕЛИ':'ЦЕЛЕЙ'
  const current=Math.max(0,rows.findIndex(row=>row.id===focused))
  const row=rows[current]
  const busy=phase==='loading'||phase==='stopping'
  const picked=all.filter(a=>selected.has(a.id))
  const hiddenCount=picked.length-rows.filter(a=>selected.has(a.id)).length
  const [summary,expand]=useState(false)

  useEffect(()=>{select(new Set());show(false);focus('');expand(false)},[all])
  function close(){
    show(false)
    requestAnimationFrame(()=>document.querySelector<HTMLElement>('.scroller')?.focus({preventScroll:true}))
  }
  useEffect(()=>{
    if(!active) return
    function key(e:globalThis.KeyboardEvent){
      if(e.ctrlKey&&e.code==='KeyF'){e.preventDefault();show(false);requestAnimationFrame(()=>{input.current?.focus();input.current?.select()})}
      if(e.key==='F5'){e.preventDefault();if(!busy)refresh()}
      if(e.key==='Escape'){if(summary)expand(false);else if(details)close();else setSearch('')}
    }
    window.addEventListener('keydown',key)
    return ()=>window.removeEventListener('keydown',key)
  })
  function open(id:string,detail:boolean){
    focus(id)
    if(detail&&window.innerWidth<960){
      show(true)
      requestAnimationFrame(()=>document.querySelector<HTMLElement>('.back')?.focus())
    }
  }
  function toggle(id:string){
    const set=new Set(selected)
    if(set.has(id)) set.delete(id);else set.add(id)
    select(set)
    if(!set.size)expand(false)
  }
  function adjust(value:number){resize(Math.min(44,Math.max(29,value)))}
  return <section className={'programs '+(details&&row?'showDetails':'')} style={{'--detail':width+'%'} as CSSProperties}>
    <div className="workspace">
      <div className="intro">
        <div><p className="eyebrow">// 01 · ИНВЕНТАРИЗАЦИЯ</p>
          <h1><span>{snapshot?rows.length:'—'}</span> <em className="glitch" data-text={noun}>{noun}</em><span>.</span></h1>
          <p className="slogan"><s>Лишнее</s> под контролем</p>
        </div>
        <button className="action refresh" disabled={busy&&!canCancel||phase==='stopping'} onClick={busy?cancel:refresh}>
          <span aria-hidden>{busy?'■':'↻'}</span>{busy?'Отменить':'Обновить'}</button>
      </div>
      <div className="tools">
        <label className="search"><i aria-hidden/><input type="search" aria-label="Найти программу" ref={input} value={search}
          onChange={e=>{setSearch(e.target.value);focus('')}} placeholder="Название, издатель, путь…"/><kbd>Ctrl F</kbd></label>
        <select aria-label="Фильтр" value={filter} onChange={e=>{setFilter(e.target.value as Filter);focus('')}}>
          {Object.entries(filters).map(([key,name])=><option key={key} value={key}>{name}</option>)}
        </select>
        <button className="outline" aria-pressed={compact} title="Плотность списка" onClick={()=>density(!compact)}>{compact?'Обычно':'Плотно'}</button>
      </div>
      <div role="status" className="status">
        {phase!=='ready'&&<span className={phase==='error'?'warn':''}>{busy?'Чтение · ':''}{stage}{snapshot?' · предыдущий список':''}</span>}
        {snapshot?.partial&&<span className="warn">Неполный список · {snapshot.coverage.filter(x=>!x.endsWith(':ok')).join(', ')}</span>}
        {busy&&<progress value={state.total?state.done:undefined} max={state.total||1}/>}
      </div>
      {row?<ProgramGrid {...{rows,focus:current,open,selected,toggle,sort,direction,compact}}
        order={by=>{dir(by===sort?-direction:by==='size'?-1:1);setSort(by)}}/>:
        <div className="empty">{all.length?<><h2>Совпадений нет</h2><button className="outline" onClick={()=>{setSearch('');setFilter('all')}}>Сбросить фильтры</button></>:
          <h2>{busy?'Чтение реестра…':snapshot?.partial?'Не удалось проверить все ветки':phase==='ready'?'Регистраций не найдено':'Нет сохранённого списка'}</h2>}</div>}
      <div className="selection">
        {picked.length?<><button onClick={()=>expand(!summary)} aria-expanded={summary}>Выбрано · {picked.length} {summary?'↓':'↑'}</button>
          {hiddenCount>0&&<span className="warn">Скрыто · {hiddenCount}</span>}
          <button onClick={()=>{select(new Set());expand(false)}}>Снять выбор ×</button></>:<><span>{'Показано '+rows.length+' / '+all.length}</span><span>Только реестр · HKCU / HKLM</span></>}
        {summary&&picked.length>0&&<div className="picked" tabIndex={0}>{picked.map(a=><button key={a.id} onClick={()=>toggle(a.id)}>{a.name} · {a.scope} {a.registryView} ×</button>)}</div>}
      </div>
    </div>
    <div className="splitter" role="separator" aria-label="Ширина сведений" aria-orientation="vertical" aria-valuenow={Math.round(width)}
      aria-valuemin={29} aria-valuemax={44} tabIndex={0} onPointerDown={e=>e.currentTarget.setPointerCapture(e.pointerId)}
      onPointerMove={e=>{if(e.currentTarget.hasPointerCapture(e.pointerId))adjust(100-e.clientX/innerWidth*100)}}
      onKeyDown={e=>{if(e.key==='ArrowLeft')adjust(width+1);if(e.key==='ArrowRight')adjust(width-1)}}/>
    {row?<Details row={row} index={current} close={close} msiComplete={!!snapshot?.coverage.includes('MSI:ok')}/>:<aside className="idle texture"><h2>ZERO<em>//</em><br/>TRACE</h2></aside>}
  </section>
}
