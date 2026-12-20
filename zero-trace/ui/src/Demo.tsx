import {useState,useEffect} from 'react'

const events=[
  ['FILE','%LocalAppData% / Studio / app.exe','84 МБ'],
  ['REG','HKCU / Software / Studio','ключ'],
  ['FILE','%AppData% / Studio / config.json','2 КБ'],
  ['LINK','Рабочий стол / Studio.lnk','1 КБ'],
  ['REG','HKCU / Software / Classes / .mix','ключ'],
  ['TASK','Studio Background Update','задача'],
  ['FILE','%LocalAppData% / Studio / icons.dat','47 КБ']
]
function Monitor(){
  const [seconds,tick]=useState(221)
  const [live,toggle]=useState(true)
  useEffect(()=>{
    if(!live)return
    const timer=setInterval(()=>tick(s=>s+1),1000)
    return ()=>clearInterval(timer)
  },[live])
  const pad=(n:number)=>String(n).padStart(2,'0')
  return <div className="monitor">
    <div className="timer">
      <p className="eyebrow">{live?'● Идёт симуляция':'Ⅱ Симуляция на паузе'}</p>
      <h1>{pad(Math.floor(seconds/60))}<em>:</em>{pad(seconds%60)}</h1>
      <h2>СТУДИЯ <em>4.3</em></h2>
      <p>StudioSetup.exe · PID 11904</p>
      <div className="meters">{['Файлов','Ключей реестра','Задача','Ярлыка'].map((k,i)=>
        <div key={k}><b>+{[1063+seconds,Math.floor(seconds*1.4),1,2][i]}</b>{k}</div>)}</div>
    </div>
    <div className="stream"><p className="eyebrow">// 02 · Поток изменений</p>
      <h2>ОНА <s>ПРОСТО</s> <em>ПИШЕТ</em> ВЕЗДЕ.</h2>
      {Array.from({length:10},(_,i)=>{
        const n=seconds-i, [kind,path,delta]=events[n%events.length]
        return <div className="event" key={n}><span>{pad(Math.floor(n/60))}:{pad(n%60)}</span><b className="green">+ {kind}</b><span>{path}</span><span>{delta}</span></div>
      })}
    </div>
    <div className="timeline">
      <div className="wave" aria-hidden>{Array.from({length:96},(_,i)=><i key={i} style={{height:(12+Math.abs(Math.sin((seconds+i)*1.3)*Math.cos((seconds+i)*0.13))*88)+'%'}}/>)}</div>
      <button className="action" onClick={()=>toggle(!live)}>{live?'Пауза симуляции':'Продолжить'}</button>
    </div>
  </div>
}

function Hunter(){
  const names=['Студия','Орбита','Вектор']
  const [index,pick]=useState(0)
  return <div className="hunter">
    <div className="matrix texture">{names.map((name,i)=><button key={name} className={'fake win'+i}
      aria-pressed={i===index} onClick={()=>pick(i)}>{name} .exe <span>—　□　×</span>{i===index&&<div className="cross"><i/></div>}</button>)}</div>
    <div><p className="eyebrow">// 03 · Охотник</p><h1>ЦЕЛЬ <em className="glitch" data-text="ЗАХВАЧЕНА">ЗАХВАЧЕНА</em></h1>
      <p>Выберите окно на макете</p>
      <h2>{names[index]}</h2>
      <dl><div><dt>Процесс</dt><dd>PID {1024+index*26}</dd></div>
        <div><dt>Память</dt><dd>{412+index*70} МБ</dd></div><div><dt>Дочерние процессы</dt><dd>{index+2}</dd></div></dl>
    </div>
  </div>
}
function Remains(){
  const [active,set]=useState('Все')
  const names=['Файлы','Реестр','Задачи']
  const groups=[['Studio / Cache','Studio / Update','Studio / Data','Common / Fonts'],['HKCU / Studio','HKLM / Studio','Classes / .mix','Classes / Audio'],['Studio Update','Audio Service','Studio Check','Audio Driver']]
  return <div className="demoBody"><p className="eyebrow">// 04 · Остатки</p>
    <div className="demoTitle"><h1><s>УДАЛЕНО.</s><br/><em>НЕ ДО КОНЦА.</em></h1><strong>12</strong></div>
    <div className="choices">{['Все','Высокая','Сомнение','Общие'].map(k=><button className="outline" aria-pressed={active===k} onClick={()=>set(k)} key={k}>{k}</button>)}</div>
    <div className="triptych">{groups.map((g,n)=><section key={n}><h2>{names[n]}</h2>{g.map((x,i)=>{
      const label=['Высокая','Высокая','Сомнение','Общие'][i]
      return (active==='Все'||active===label)&&<div key={x} className="candidate">{x}<b className={i<2?'green':i===2?'warn':'red'}>{'▮'.repeat(5-i)}　{label}</b></div>
    })}</section>)}</div>
  </div>
}
function Snapshots(){
  const [swap,set]=useState(false)
  return <div className="demoBody"><p className="eyebrow">// 05 · Снимки системы</p>
    <div className="compare">{(swap?['B','A']:['A','B']).map(k=><div className={'texture '+k} key={k}>
      <span className="tag">{k} · {k==='A'?'10:14':'10:27'}</span><h1>{k==='A'?'ДО':'ПОСЛЕ'}</h1></div>)}
      <button className="action" onClick={()=>set(!swap)} aria-label="Поменять местами">⇄</button></div>
    <h2>СРАВНЕНИЕ <em>//</em> {swap?'B → A':'A → B'}</h2>
    {['Файлы','Каталоги','Ключи реестра','Задачи'].map((label,i)=>{
      const before=[412908,61204,1204112,112][i],delta=[5194,815,3868,2][i]
      return <div className="delta" key={label}><b>{label}</b><span>{swap?before+delta:before}</span><span>{swap?before:before+delta}</span><em>{swap?'−':'+'}{delta}</em></div>
    })}
  </div>
}
function Browsers(){
  const [selected,choose]=useState([true,true,true])
  const amounts=[3.2,.91,.51]
  return <div className="demoBody"><p className="eyebrow">// 06 · Кэш браузеров</p>
    <div className="demoTitle"><h1>КЭШ <em>РАСТЁТ.</em><br/><s>НЕЗАМЕТНО.</s></h1>
      <strong>{amounts.reduce((total,a,i)=>total+(selected[i]?a:0),0).toFixed(2).replace('.',',')}<small> ГБ</small></strong></div>
    <div className="triptych">{['Chrome','Firefox','Edge'].map((name,i)=><section key={name}>
      <h2>{name}</h2><p>Пример профиля 0{i+1}</p>
      <div className="bar"><i style={{width:amounts[i]/3.2*100+'%'}}/></div>
      <h3>{amounts[i].toLocaleString('ru')} ГБ</h3>
      <button className="outline" aria-pressed={selected[i]} onClick={()=>choose(selected.map((x,j)=>i===j?!x:x))}>{selected[i]?'✓ В расчёте':'Включить в расчёт'}</button>
    </section>)}</div>
  </div>
}
function History(){
  const [all,toggle]=useState(true)
  return <div className="history">
    <div><p className="eyebrow">// 07 · Журнал операций</p><h1>06<br/><em>ОПЕРАЦИЙ</em></h1><h2 className="green">8,4 ГБ</h2><p>Освобождено в примере</p>
      <div className="histogram">{[48,24,33,60,58,80,38,72,57,89,74,95].map((n,i)=><i key={i} style={{height:n+'%'}}/>)}</div></div>
    <div><button className="outline" aria-pressed={!all} onClick={()=>toggle(!all)}>Только с копией</button>
      {['Студия','Орбита','Вектор','Импульс','Радар','Спектр'].map((name,i)=>
        (all||i%2===0)&&<div className="journal" key={i}><span>{19-i}.12.2026</span><b>{name}</b><span className="green">−{[2,1.1,.5,2.2,1.8,.8][i]} ГБ</span><span>{i%2?'Закрыто':'Есть копия'}</span></div>)}</div>
  </div>
}

export function Demo({tab}:{tab:number}){
  const Surface=[Monitor,Hunter,Remains,Snapshots,Browsers,History][tab-1]
  return <section className="demo" aria-label="Демонстрация"><Surface/></section>
}
