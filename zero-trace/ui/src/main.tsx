import {useEffect,useState} from 'react'
import {createRoot} from 'react-dom/client'
import {useInventory} from './inventory'
import {Programs} from './Programs'
import {Demo} from './Demo'
import '@fontsource/unbounded/600.css'
import '@fontsource/jetbrains-mono/400.css'
import '@fontsource/jetbrains-mono/700.css'
import './theme.css'
import './programs.css'
import './demo.css'

const tabs=['Программы','Монитор','Охотник','Остатки','Снимки','Браузеры','История']
function Clock(){
  const [time,set]=useState(new Date())
  useEffect(()=>{const t=setInterval(()=>set(new Date()),1000);return()=>clearInterval(t)},[])
  return <time>{time.toLocaleDateString('ru')}<b>{time.toLocaleTimeString('ru')}</b></time>
}

function App(){
  const [tab,change]=useState(0)
  const inv=useInventory()
  const rows=inv.state.snapshot?.rows
  return <div className="shell">
    <header>
      <div className="brand"><i className="mark"/>ZERO<em>//</em>TRACE</div>
      <nav aria-label="Разделы">
        {tabs.map((name,i)=><button key={name} aria-current={i===tab?'page':undefined}
          aria-label={name+(i?' · ДЕМО':'')} onClick={e=>{change(i);e.currentTarget.scrollIntoView({block:'nearest',inline:'nearest'})}}>
          <span>0{i+1}</span>{name}</button>)}
      </nav><Clock/>
    </header>
    <div className={'tape '+(tab?'demoTape':'')}>
      <b className="signal">{tab?'ДЕМО  //  БЕЗ СИСТЕМНЫХ ДЕЙСТВИЙ':'ТОЛЬКО ЧТЕНИЕ'}</b>
      {tab?<span>0{tab+1} / {tabs[tab]} · Пример данных · Изменения не сохраняются</span>:<>
        <span>Регистрации <strong>{rows?.length??'—'}</strong></span>
        <span>MSI подтверждены <strong>{rows?.filter(r=>r.flags.msiVerified).length??'—'}</strong></span>
        <span>Системные <b>{rows?.filter(r=>r.flags.system).length??'—'}</b></span>
        <span>Источник <b>Реестр + MSI</b></span>
        <span>Снимок <b>{inv.state.snapshot?.time??'—'}</b></span>
      </>}
    </div>
    <main>
      <div className="programPage" hidden={tab!==0}><Programs inv={inv} active={tab===0}/></div>
      {tab>0 && <Demo key={tab} tab={tab}/>}
    </main>
    <footer><span>ZERO<em>//</em>TRACE &nbsp; <b>01</b> · PREVIEW</span>
      <span>{tab?'ДЕМО  /  ЛОКАЛЬНЫЙ ПРИМЕР':'CTRL + F  ПОИСК   /   F5  ОБНОВИТЬ   /   ПРОБЕЛ  ВЫБОР'}</span>
      <span>WIN x64 &nbsp; <em>//</em> &nbsp; BCU 6.3</span>
    </footer>
  </div>
}
createRoot(document.getElementById('root')!).render(<App/>)
