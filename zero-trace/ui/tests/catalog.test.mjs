import test from 'node:test'
import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'
import {query, formatSize} from '../src/catalog.ts'
const entry=JSON.parse(readFileSync('../tests/fixtures/messages.json')).valid[2].payload.entries[0]
const rows=Array.from({length:10000},(_,i)=>({...entry,id:String(i),name:'Редактор '+i,estimatedBytes:String(i*1024)}))
test('фильтры и поиск по кириллице на 10 000 строках',()=>{
  assert.equal(query(rows,'РЕДАКТОР 99','all','name',1).length,111)
  assert.equal(query(rows,'пример','HKLM','name',1).length,0)
  assert.equal(query(rows,'','verified','size',-1)[0].id,'9999')
  assert.equal(rows[0].id,'0')
})
test('неизвестное значение отличается от нуля',()=>{
  assert.equal(formatSize(null),'—')
  assert.equal(formatSize('0'),'0 Б')
  assert.equal(query([{...entry,estimatedBytes:null},entry],'','all','size',-1)[0],entry)
})
